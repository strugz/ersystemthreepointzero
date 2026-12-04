"""Builds the narrated ERS orientation video from the slides in deck/ (a copy of the ERS Orientation deck).
python make_video.py            -> ../../ERS Orientation.mp4 (1920x1080, 30 fps)
python make_video.py --stills   -> out/stills/<slide>.jpg, each slide fully shown, to check the layout
python make_video.py --music-only -> mixes the music again over out/narrated.mp4 (the last build without music)
Background music: music.py's track, or your own file in MUSIC (looped), ducked under the voice.
Each item comes in as it is spoken (render.js), slides change with a crossfade or slide. Voice clips are kept in
out/voice; delete a slide's clips there when its narration changes. Needs what ../README.txt lists plus Node 22+
and Chrome or Edge (CHROME may point to either)."""
import asyncio, json, os, shutil, subprocess, sys
import edge_tts
from narration import NARRATION
import music

HERE = os.path.dirname(os.path.abspath(__file__))
DECK = os.path.join(HERE, "deck")
OUT = os.path.join(HERE, "out")
VIDEO = os.path.normpath(os.path.join(HERE, "..", "..", "ERS Orientation.mp4"))
NARRATED = os.path.join(OUT, "narrated.mp4")
MIXED = os.path.join(OUT, "with-music.mp4")
MUSIC_LUFS = -21          # music level before ducking (voice is -16)
FFMPEG = os.environ.get("FFMPEG") or shutil.which("ffmpeg") or "ffmpeg"
FFPROBE = os.environ.get("FFPROBE") or shutil.which("ffprobe") or "ffprobe"
VOICE = "en-US-AndrewNeural"
FPS, NF = 30, 15          # an item's entrance takes NF frames
LEAD, TAIL = 0.35, 0.45   # silence before and after each spoken piece
END_HOLD = 1.3            # all items back to full before the slide changes
XFADE = 0.6
INTRO = 9.6              # seconds of the animated opening (intro.html, ERS logo), music only
# Transition into a slide (ffmpeg xfade names); others fade.
INTO = {"goal": "fadeblack", "signatory": "smoothleft", "verifier": "smoothleft", "finance": "smoothleft",
        "admin": "smoothleft", "paper": "fadeblack", "close": "fadeblack", "journey": "circleopen"}

PAGE = """<!doctype html><html><head><meta charset="utf-8">
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Space+Grotesk:wght@400..700&family=Inter:wght@400;600&display=block">
<style>{css}
html, body {{ margin: 0; background: #0B101C; }}
section {{ width: 1920px; height: 1080px; position: relative; overflow: hidden; }}
section:not(.on) {{ display: none; }}
.rise {{ animation: none !important; }}
aside {{ display: none; }}
x-icon {{ display: block; }}
x-shape {{ display: block; flex: none; transform-origin: left center;
  clip-path: polygon(0 32%, 58% 32%, 58% 0, 100% 50%, 58% 100%, 58% 68%, 0 68%); }}
</style></head><body>
{slides}
<script>{js}
window.ready = Promise.all(['400 32px Inter', '600 32px Inter', '600 72px "Space Grotesk"', '700 120px "Space Grotesk"']
  .map((f) => document.fonts.load(f)));
</script></body></html>"""


def run(*args):
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", *args], check=True)


def duration(path):
    r = subprocess.run([FFPROBE, "-v", "error", "-show_entries", "format=duration", "-of", "json", path],
                       capture_output=True, text=True, check=True)
    return float(json.loads(r.stdout)["format"]["duration"])


async def tts(text, path):
    for attempt in range(4):
        try:
            await edge_tts.Communicate(text, VOICE, rate="-6%").save(path)
            return
        except edge_tts.exceptions.NoAudioReceived:
            if os.path.exists(path):
                os.remove(path)
            await asyncio.sleep(3 * (attempt + 1))
    raise RuntimeError(f"no audio for: {text[:40]}")


def build_page(order):
    with open(os.path.join(DECK, "deck.css"), encoding="utf-8") as f:
        css = f.read()
    with open(os.path.join(HERE, "intro.html"), encoding="utf-8") as f:
        slides = [f.read()]
    for sid in order:
        with open(os.path.join(DECK, "slides", f"{sid}.html"), encoding="utf-8") as f:
            slides.append(f.read())
    with open(os.path.join(HERE, "render.js"), encoding="utf-8") as f:
        js = f.read()
    page = os.path.join(OUT, "page.html")
    with open(page, "w", encoding="utf-8") as f:
        f.write(PAGE.format(css=css, slides="\n".join(slides), js=js))
    return page


def frames(page, jobs):
    path = os.path.join(OUT, "jobs.json")
    with open(path, "w", encoding="utf-8") as f:
        json.dump(jobs, f)
    subprocess.run(["node", os.path.join(HERE, "frames.mjs"), page, path], check=True)


def clip(images, hold, mp3, length, path):
    """Frames at FPS, the last one held for `hold` s, with the voice after LEAD; exactly `length` s."""
    lst = path[:-4] + ".txt"
    with open(lst, "w", encoding="utf-8") as f:
        for k, img in enumerate(images):
            f.write(f"file '{img.replace(os.sep, '/')}'\nduration {hold if k == len(images) - 1 else 1 / FPS:.4f}\n")
        f.write(f"file '{images[-1].replace(os.sep, '/')}'\n")
    audio = ["-i", mp3] if mp3 else ["-f", "lavfi", "-i", "anullsrc=r=48000:cl=stereo"]
    af = f"[1:a]adelay={int(LEAD * 1000)}|{int(LEAD * 1000)},apad,aresample=48000[a]" if mp3 else "[1:a]anull[a]"
    run("-f", "concat", "-safe", "0", "-i", lst, *audio, "-filter_complex", f"[0:v]fps={FPS},format=yuv420p[v];{af}",
        "-map", "[v]", "-map", "[a]", "-t", f"{length:.3f}", "-c:v", "libx264", "-preset", "veryfast", "-crf", "14",
        "-c:a", "aac", "-b:a", "192k", "-ac", "2", path)


def add_music():
    total = duration(NARRATED)
    own = os.environ.get("MUSIC")
    if own:
        # Repeat the track with a 4 s crossfade at each seam until it covers the video.
        src, copies = os.path.join(OUT, "music-loop.wav"), 1 + int(total // (duration(own) - 4))
        chain = "[0:a]" + "".join(f"[{k}:a]acrossfade=d=4[x{k}];" + (f"[x{k}]" if k < copies - 1 else "")
                                  for k in range(1, copies)) if copies > 1 else "[0:a]anull[x0];"
        last = f"[x{copies - 1}]" if copies > 1 else "[x0]"
        run(*[a for _ in range(copies) for a in ("-i", own)], "-filter_complex", chain.rstrip(";"),
            "-map", last, "-ar", "48000", src)
        color = ""
    else:
        src = os.path.join(OUT, "music.wav")
        music.make(total, src)
        color = "aecho=0.8:0.7:60|120:0.18|0.1,lowpass=f=9000,"
    fc = (f"[1:a]aresample=48000,aformat=channel_layouts=stereo,{color}"
          f"loudnorm=I={MUSIC_LUFS}:TP=-6,atrim=0:{total:.3f},"
          f"afade=t=in:d=2,afade=t=out:st={total - 4:.3f}:d=4[m];"
          "[0:a]aresample=48000,aformat=channel_layouts=stereo,asplit=2[v][sc];"
          "[m][sc]sidechaincompress=threshold=0.03:ratio=2:attack=20:release=900[md];"
          "[v][md]amix=inputs=2:duration=first:normalize=0,loudnorm=I=-16:TP=-1.5:LRA=11[a]")
    run("-i", NARRATED, "-i", src, "-filter_complex", fc, "-map", "0:v", "-map", "[a]", "-c:v", "copy",
        "-c:a", "aac", "-b:a", "128k", "-ar", "48000", "-movflags", "+faststart", MIXED)
    try:
        os.replace(MIXED, VIDEO)
    except PermissionError:
        sys.exit(f"{VIDEO} is open in another program; close it and run --music-only again ({MIXED} is ready)")
    print("total", round(duration(VIDEO), 1), "s ->", VIDEO)


def main():
    if "--music-only" in sys.argv:
        add_music()
        return
    with open(os.path.join(DECK, "deck.json"), encoding="utf-8") as f:
        order = json.load(f)["order"]
    for d in ("voice", "frames", "clips", "stills"):
        os.makedirs(os.path.join(OUT, d), exist_ok=True)
    page = build_page(order)

    if "--stills" in sys.argv:
        frames(page, [{"t": INTRO, "out": os.path.join(OUT, "stills", "intro.jpg")}] +
               [{"id": s, "beat": len(NARRATION[s]) - 1, "p": 1, "ending": True,
                 "out": os.path.join(OUT, "stills", f"{s}.jpg")} for s in order])
        print("stills in", os.path.join(OUT, "stills"))
        return

    # 1. Voice, and the length of every beat.
    beats = {}
    for sid in order:
        pieces, beats[sid] = NARRATION[sid], []
        for k, text in enumerate(pieces):
            mp3 = os.path.join(OUT, "voice", f"{sid}_{k}.mp3")
            if not os.path.exists(mp3):
                asyncio.run(tts(text, mp3))
            beats[sid].append((mp3, max(LEAD + duration(mp3) + TAIL, NF / FPS + 0.3)))

    # 2. Frames: each beat's entrance, then each slide's return to full.
    intro = [os.path.join(OUT, "frames", f"intro_{f:03d}.jpg") for f in range(int(INTRO * FPS))]
    jobs = [{"t": f / FPS, "out": img} for f, img in enumerate(intro)]
    for sid in order:
        for b in range(len(beats[sid])):
            jobs += [{"id": sid, "beat": b, "p": f / NF, "ending": False,
                      "out": os.path.join(OUT, "frames", f"{sid}_{b:02d}_{f:02d}.jpg")} for f in range(1, NF + 1)]
        jobs += [{"id": sid, "beat": len(beats[sid]) - 1, "p": f / NF, "ending": True,
                  "out": os.path.join(OUT, "frames", f"{sid}_end_{f:02d}.jpg")} for f in range(1, NF + 1)]
    frames(page, jobs)

    # 3. One clip per slide.
    clips = [os.path.join(OUT, "clips", "intro.mp4")]
    clip(intro, 1 / FPS, None, INTRO, clips[0])
    durs, chapters, t = [INTRO], [{"slide": "intro", "start": 0.0}], INTRO - XFADE
    for i, sid in enumerate(order):
        parts = []
        for b, (mp3, length) in enumerate(beats[sid] + [(None, END_HOLD + NF / FPS)]):
            tag = "end" if mp3 is None else f"{b:02d}"
            images = [os.path.join(OUT, "frames", f"{sid}_{tag}_{f:02d}.jpg") for f in range(1, NF + 1)]
            part = os.path.join(OUT, "clips", f"{i:02d}_{sid}_{tag}.mp4")
            clip(images, length - (NF - 1) / FPS, mp3, length, part)
            parts.append(part)
        lst, out = os.path.join(OUT, "clips", f"{i:02d}.txt"), os.path.join(OUT, "clips", f"{i:02d}_{sid}.mp4")
        with open(lst, "w", encoding="utf-8") as f:
            f.writelines(f"file '{p.replace(os.sep, '/')}'\n" for p in parts)
        run("-f", "concat", "-safe", "0", "-i", lst, "-c", "copy", out)
        clips.append(out)
        durs.append(duration(out))
        chapters.append({"slide": sid, "start": round(t, 1)})
        print(f"{i:02d} {sid:10s} {t:6.1f}s  +{durs[-1]:.1f}s")
        t += durs[-1] - XFADE
    with open(os.path.join(OUT, "chapters.json"), "w", encoding="utf-8") as f:
        json.dump(chapters, f, indent=1)

    # 4. Join with transitions.
    inputs = [a for c in clips for a in ("-i", c)]
    vf = [f"[{k}:v]fps={FPS},settb=AVTB,format=yuv420p[n{k}]" for k in range(len(clips))]
    af, off, v, a = [], 0.0, "[n0]", "[0:a]"
    names = ["intro"] + order
    for k in range(1, len(clips)):
        off += durs[k - 1] - XFADE
        vf.append(f"{v}[n{k}]xfade=transition={INTO.get(names[k], 'fade')}:duration={XFADE}:offset={off:.3f}[v{k}]")
        af.append(f"{a}[{k}:a]acrossfade=d={XFADE}[a{k}]")
        v, a = f"[v{k}]", f"[a{k}]"
    af.append(f"{a}loudnorm=I=-16:TP=-1.5:LRA=11[aout]")
    run(*inputs, "-filter_complex", ";".join(vf + af), "-map", v, "-map", "[aout]", "-c:v", "libx264",
        "-preset", "slow", "-crf", "22", "-r", str(FPS), "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "96k",
        "-ac", "1", "-ar", "48000", NARRATED)
    add_music()


if __name__ == "__main__":
    main()
