"""Builds one ERS role story video from config.js (app, palette, logo, roles, stops, stories) and scenes/<story>.js
(storyboard and narration), with the animated cast of characters.js. Add --story <key> (default employee) to every
command below except --cast; outputs then go to out/<key>/ and the video to config.js stories[key].output.
python make_video.py --cast       -> out/cast/*.jpg: characters.html with each move (no voice)
python make_video.py --thumbs     -> out/thumbs/*.jpg: the end of every scene, timed from word counts (no voice)
python make_video.py --stills     -> out/stills/*.jpg: each scene early and late, plus every logo handover
python make_video.py              -> the mp4 named in config.js video.output (1920x1080, 30 fps)
python make_video.py --music-only -> mixes the music again over out/narrated.mp4 (the last build without music)
Every frame is drawn (the characters move all the time), so a full build takes a while; run it in the background.
Voice clips are cached in out/voice by a hash of their text, so only changed narration is sent again. Music: the
MUSIC environment variable, else config.js video.music, else music.py (synthesized); ducked under the voice.
Needs edge-tts, numpy, ffmpeg/ffprobe, Node 22+ and Chrome or Edge (CHROME may point to either)."""
import asyncio, hashlib, json, os, shutil, subprocess, sys
import edge_tts

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import music  # noqa: E402

# --story <key> picks scenes/<key>.js and config.js stories[key].output; out/<key> keeps its frames and voice.
STORY = sys.argv[sys.argv.index("--story") + 1] if "--story" in sys.argv else "employee"
SCENES_JS = os.path.join("scenes", f"{STORY}.js")
OUT = os.path.join(HERE, "out", STORY)
NARRATED = os.path.join(OUT, "narrated.mp4")
MIXED = os.path.join(OUT, "with-music.mp4")
MUSIC_LUFS = -21
FFMPEG = os.environ.get("FFMPEG") or shutil.which("ffmpeg") or "ffmpeg"
FFPROBE = os.environ.get("FFPROBE") or shutil.which("ffprobe") or "ffprobe"
FPS = 30
LEAD_IN = 0.9            # heading and cast come in before the first piece is spoken
LEAD, TAIL = 0.3, 0.5    # silence before and after each spoken piece
END_HOLD = 1.2
COVER_HOLD = 1.8         # the first scene's logo glides to the corner in its last 1.2 s
XFADE = 0.6
SCRIPTS = ("config.js", "characters.js", "stage.js", SCENES_JS, "intro.js", "player.js")

PAGE = """<!doctype html><html><head><meta charset="utf-8">
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Space+Grotesk:wght@400..700&family=Inter:wght@400;600;700&display=block">
<style>{css}
html, body {{ margin: 0; background: {bg}; overflow: hidden; }}
section#intro {{ width: 1920px; height: 1080px; display: none; flex-direction: column; box-sizing: border-box; }}
.frame .sms {{ animation: none; }}
</style></head><body>
<section id="intro"></section>
<div id="stage"></div>
<script>{js}
window.ready = Promise.all(['400 32px Inter', '600 32px Inter', '700 32px Inter', '600 72px "Space Grotesk"', '700 120px "Space Grotesk"']
  .map((f) => document.fonts.load(f, 'Aa ₱✓·')));
</script></body></html>"""


def run(*args):
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", *args], check=True)


def duration(path):
    r = subprocess.run([FFPROBE, "-v", "error", "-show_entries", "format=duration", "-of", "json", path],
                       capture_output=True, text=True, check=True)
    return float(json.loads(r.stdout)["format"]["duration"])


def read(name):
    with open(os.path.join(HERE, name), encoding="utf-8") as f:
        return f.read()


def load():
    js = ("global.window = {}; require(process.argv[1]); require(process.argv[2]);"
          "console.log(JSON.stringify({ config: window.VIDEO, scenes: window.SCENES }));")
    r = subprocess.run(["node", "-e", js, os.path.join(HERE, "config.js"), os.path.join(HERE, SCENES_JS)],
                       capture_output=True, text=True, check=True, encoding="utf-8")
    d = json.loads(r.stdout)
    return d["config"], d["scenes"]


CONFIG, SCENES = load()
VID = CONFIG["video"]
VIDEO = os.path.normpath(os.path.join(HERE, CONFIG.get("stories", {}).get(STORY, VID)["output"]))
INTRO = float(VID.get("intro", 9.6))


async def tts(text, path):
    for attempt in range(4):
        try:
            await edge_tts.Communicate(text, VID.get("voice", "en-US-AndrewNeural"), rate=VID.get("rate", "-6%")).save(path)
            return
        except edge_tts.exceptions.NoAudioReceived:
            if os.path.exists(path):
                os.remove(path)
            await asyncio.sleep(3 * (attempt + 1))
    raise RuntimeError(f"no audio for: {text[:40]}")


def build_page():
    css = read("characters.css") + read("stage.css")
    js = "\n".join(read(n) for n in SCRIPTS)
    page = os.path.join(OUT, "page.html")
    with open(page, "w", encoding="utf-8") as f:
        f.write(PAGE.format(css=css, js=js, bg=CONFIG["palette"]["bg"]))
    return page


def frames(page, jobs):
    path = os.path.join(OUT, "jobs.json")
    with open(path, "w", encoding="utf-8") as f:
        json.dump(jobs, f)
    env = dict(os.environ, CDP_PORT=os.environ.get("CDP_PORT") or str(VID.get("port", 9339)))
    subprocess.run(["node", os.path.join(HERE, "frames.mjs"), page, path], check=True, env=env)


def hold(i):
    return COVER_HOLD if i == 0 and SCENES[0].get("cover") else END_HOLD


def estimate():
    """Timing from word counts (about 2.6 words a second), for thumbnails before any voice exists."""
    plan = []
    for i, s in enumerate(SCENES):
        t, starts = LEAD_IN, []
        for text in s["say"]:
            starts.append(round(t, 3))
            t += max(LEAD + len(text.split()) / 2.6 + TAIL, 1.2)
        plan.append({"starts": starts, "clips": [], "total": round(t + hold(i), 3)})
    return plan


def timing():
    """Voice clips, and per scene the start of each piece and the scene's length."""
    plan = []
    for i, s in enumerate(SCENES):
        t, starts, clips = LEAD_IN, [], []
        for text in s["say"]:
            key = hashlib.sha1(f"{VID.get('voice')}|{VID.get('rate')}|{text}".encode()).hexdigest()[:10]
            mp3 = os.path.join(OUT, "voice", f"{s['id']}_{key}.mp3")
            if not os.path.exists(mp3):
                asyncio.run(tts(text, mp3))
            starts.append(round(t, 3))
            clips.append((mp3, t + LEAD))
            t += max(LEAD + duration(mp3) + TAIL, 1.2)
        plan.append({"starts": starts, "clips": clips, "total": round(t + hold(i), 3)})
    return plan


def show(i, t, p):
    return f"show({i}, {t:.4f}, {json.dumps(p['starts'])}, {p['total']})"


def music_source():
    return os.environ.get("MUSIC") or (os.path.join(HERE, VID["music"]) if VID.get("music") else "")


def add_music():
    total = duration(NARRATED)
    own = music_source()
    if own:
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


def cast_shots():
    d = os.path.join(HERE, "out", "cast")
    os.makedirs(d, exist_ok=True)
    os.makedirs(OUT, exist_ok=True)
    moves = ["idle", "walk", "wave", "talk", "approve", "return", "notify", "give", "explain"]
    jobs = [{"js": (f"(() => {{ document.querySelectorAll('#cast svg').forEach((s) => {{ s.setAttribute('class', 'p {m}'); }});"
                    "document.getAnimations().forEach((a) => { a.pause(); a.currentTime = 700; }); return 1080; })()"),
             "out": os.path.join(d, f"{m}.jpg")} for m in moves]
    frames(os.path.join(HERE, "characters.html"), jobs)
    print("cast shots in", d)


def main():
    if "--music-only" in sys.argv:
        add_music()
        return
    if "--cast" in sys.argv:
        cast_shots()
        return
    for d in ("voice", "frames", "clips", "stills", "thumbs"):
        os.makedirs(os.path.join(OUT, d), exist_ok=True)
    page = build_page()

    if "--thumbs" in sys.argv:
        plan = estimate()
        frames(page, [{"js": show(i, p["total"] - 0.05, p), "out": os.path.join(OUT, "thumbs", f"{i + 1:02d}_{s['id']}.jpg")}
                      for i, (s, p) in enumerate(zip(SCENES, plan))])
        print("thumbnails in", os.path.join(OUT, "thumbs"))
        return

    plan = timing()
    if "--stills" in sys.argv:
        jobs = [{"js": "intro(8.9)", "out": os.path.join(OUT, "stills", "00_intro_end.jpg")}]
        last = len(SCENES) - 1
        for i, (s, p) in enumerate(zip(SCENES, plan)):
            name = f"{i + 1:02d}_{s['id']}"
            jobs += [{"js": show(i, 0.5, p), "out": os.path.join(OUT, "stills", f"{name}_a.jpg")},
                     {"js": show(i, p["total"] - 0.05, p), "out": os.path.join(OUT, "stills", f"{name}_z.jpg")}]
            if s.get("cover") and i in (0, last):
                jobs.append({"js": show(i, p["total"] - 0.7 if i == 0 else 0.5, p),
                             "out": os.path.join(OUT, "stills", f"{name}_logo.jpg")})
        frames(page, jobs)
        print("stills in", os.path.join(OUT, "stills"))
        return

    shutil.rmtree(os.path.join(OUT, "frames"))
    jobs, dirs = [], []
    d = os.path.join(OUT, "frames", "00_intro")
    os.makedirs(d)
    jobs += [{"js": f"intro({f / FPS:.4f})", "out": os.path.join(d, f"{f:05d}.jpg")} for f in range(int(INTRO * FPS))]
    for i, (s, p) in enumerate(zip(SCENES, plan)):
        d = os.path.join(OUT, "frames", f"{i + 1:02d}_{s['id']}")
        os.makedirs(d)
        dirs.append(d)
        jobs += [{"js": show(i, f / FPS, p), "out": os.path.join(d, f"{f:05d}.jpg")}
                 for f in range(int(round(p["total"] * FPS)))]
    print(len(jobs), "frames")
    frames(page, jobs)

    clips = [os.path.join(OUT, "clips", "00_intro.mp4")]
    run("-framerate", str(FPS), "-i", os.path.join(OUT, "frames", "00_intro", "%05d.jpg"),
        "-f", "lavfi", "-i", "anullsrc=r=48000:cl=stereo", "-t", f"{INTRO:.3f}", "-c:v", "libx264", "-preset", "veryfast",
        "-crf", "14", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k", clips[0])
    durs, chapters, t = [INTRO], [{"scene": "intro", "start": 0.0}], INTRO - XFADE
    for i, (s, p, d) in enumerate(zip(SCENES, plan, dirs)):
        out = os.path.join(OUT, "clips", f"{i + 1:02d}_{s['id']}.mp4")
        inputs = [a for mp3, _ in p["clips"] for a in ("-i", mp3)]
        delays = ";".join(f"[{k + 1}:a]adelay={int(at * 1000)}|{int(at * 1000)},aresample=48000[a{k}]"
                          for k, (_, at) in enumerate(p["clips"]))
        mix = "".join(f"[a{k}]" for k in range(len(p["clips"])))
        run("-framerate", str(FPS), "-i", os.path.join(d, "%05d.jpg"), *inputs, "-filter_complex",
            f"{delays};{mix}amix=inputs={len(p['clips'])}:normalize=0,apad[a]", "-map", "0:v", "-map", "[a]",
            "-t", f"{p['total']:.3f}", "-c:v", "libx264", "-preset", "veryfast", "-crf", "14", "-pix_fmt", "yuv420p",
            "-c:a", "aac", "-b:a", "192k", "-ac", "2", out)
        clips.append(out)
        durs.append(duration(out))
        chapters.append({"scene": s["id"], "start": round(t, 1)})
        print(f"{i + 1:02d} {s['id']:15s} {t:6.1f}s  +{durs[-1]:.1f}s")
        t += durs[-1] - XFADE
    with open(os.path.join(OUT, "chapters.json"), "w", encoding="utf-8") as f:
        json.dump(chapters, f, indent=1)

    # Transition INTO each scene: its `into` (fade, fadeblack, smoothleft, ...; any ffmpeg xfade name), else fade.
    inputs = [a for c in clips for a in ("-i", c)]
    vf = [f"[{k}:v]fps={FPS},settb=AVTB,format=yuv420p[n{k}]" for k in range(len(clips))]
    af, off, v, a = [], 0.0, "[n0]", "[0:a]"
    into = ["fade"] + [s.get("into", "fade") for s in SCENES]
    for k in range(1, len(clips)):
        off += durs[k - 1] - XFADE
        vf.append(f"{v}[n{k}]xfade=transition={into[k]}:duration={XFADE}:offset={off:.3f}[v{k}]")
        af.append(f"{a}[{k}:a]acrossfade=d={XFADE}[a{k}]")
        v, a = f"[v{k}]", f"[a{k}]"
    af.append(f"{a}loudnorm=I=-16:TP=-1.5:LRA=11[aout]")
    run(*inputs, "-filter_complex", ";".join(vf + af), "-map", v, "-map", "[aout]", "-c:v", "libx264",
        "-preset", "slow", "-crf", "22", "-r", str(FPS), "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "96k",
        "-ac", "1", "-ar", "48000", NARRATED)
    add_music()


if __name__ == "__main__":
    main()
