"""Builds a narrated video for the ERFWeb Help page: python build.py [filing|approving|finance|verifier|admin|intro] [--hd]. Steps: README.txt here."""
import asyncio, importlib, json, os, shutil, subprocess, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import edge_tts

HERE = os.path.dirname(os.path.abspath(__file__))
SHOTS = os.path.join(HERE, "shots_redacted")
PUBLIC_HELP = os.path.normpath(os.path.join(HERE, "..", "..", "Frontend", "erfweb-client", "public", "help"))
# name: (scenes module, work folder, video file, chapters file, title-card subtitle, guide named on the end card)
VIDEOS = {
    "filing": ("scenes", "out", "erfweb-filing-guide.mp4", "chapters.json", "Employee filing guide",
               "ERFWeb Employee Filing Guide"),
    "approving": ("scenes_approving", os.path.join("out", "approving"), "erfweb-approving-guide.mp4",
                  "chapters_approving.json", "Signatory guide: Level 1 and Level 2", "ERFWeb Signatory Guide"),
    "finance": ("scenes_finance", os.path.join("out", "finance"), "erfweb-finance-guide.mp4",
                "chapters_finance.json", "Finance guide", "ERFWeb Finance Guide"),
    "verifier": ("scenes_verifier", os.path.join("out", "verifier"), "erfweb-verifier-guide.mp4",
                 "chapters_verifier.json", "Expense Verifier guide", "ERFWeb Expense Verifier Guide"),
    "admin": ("scenes_admin", os.path.join("out", "admin"), "erfweb-admin-guide.mp4",
              "chapters_admin.json", "System Administrator guide", "ERFWeb System Administrator Guide"),
    "intro": ("scenes_intro", os.path.join("out", "intro"), "erfweb-intro-guide.mp4",
              "chapters_intro.json", "Introduction  ·  What ERS is, and how it works",
              "role videos on the Help page"),
}
ARGS = [a for a in sys.argv[1:] if not a.startswith("--")]
NAME = ARGS[0] if ARGS else "filing"
# --hd: the 1920x1080 download copy (Download on the Help page). Reuses the voice clips of the normal build, so run that first.
HD = "--hd" in sys.argv
SCENES_MODULE, OUT_DIR, VIDEO_FILE, CHAPTERS_FILE, SUBTITLE, GUIDE = VIDEOS[NAME]
_MODULE = importlib.import_module(SCENES_MODULE)
SCENES = _MODULE.SCENES
# In a PACED video, scenes keyed "slide:<name>" draw a text slide from SLIDES[<name>]: {"title", "lines": [...]} or
# {"title", "flow": [...]}.
SLIDES = getattr(_MODULE, "SLIDES", {})
# PACED videos (intro) crossfade between scenes, hold each scene after its narration, reveal slide items one by
# one as they are spoken (narration given as a list of pieces) and draw only slides plus the title and end cards
# (no screenshots: new staff do not know the screens yet). A scene may carry a fourth item: {"hold": seconds}.
PACED = getattr(_MODULE, "PACED", False)
VOICE_DIR = os.path.join(HERE, OUT_DIR)
OUT = os.path.join(VOICE_DIR, "hd") if HD else VOICE_DIR
VIDEO = os.path.join(PUBLIC_HELP, VIDEO_FILE.replace(".mp4", "-hd.mp4") if HD else VIDEO_FILE)
FFMPEG = os.environ.get("FFMPEG") or shutil.which("ffmpeg") or "ffmpeg"
FFPROBE = os.environ.get("FFPROBE") or shutil.which("ffprobe") or "ffprobe"
VOICE = "en-US-AndrewNeural"
S = 1.5 if HD else 1.0
W, H = int(1280 * S), int(720 * S)
BG = (11, 16, 28)
ACCENT = (160, 190, 255)
FONT = r"C:\Windows\Fonts\segoeui.ttf"
FONT_B = r"C:\Windows\Fonts\segoeuib.ttf"
os.makedirs(OUT, exist_ok=True)


async def tts(text, path):
    for attempt in range(4):
        try:
            await edge_tts.Communicate(text, VOICE, rate="-8%").save(path)
            return
        except edge_tts.exceptions.NoAudioReceived:
            if os.path.exists(path):
                os.remove(path)
            await asyncio.sleep(3 * (attempt + 1))
    raise RuntimeError(f"no audio for: {text[:40]}")


def duration(path):
    r = subprocess.run([FFPROBE, "-v", "error", "-show_entries", "format=duration", "-of", "json", path],
                       capture_output=True, text=True, check=True)
    return float(json.loads(r.stdout)["format"]["duration"])


def card(title, sub):
    im = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(im)
    f1, f2 = ImageFont.truetype(FONT_B, int(54 * S)), ImageFont.truetype(FONT, int(28 * S))
    d.text((W // 2, H // 2 - int(30 * S)), title, font=f1, fill=(240, 244, 255), anchor="mm")
    d.text((W // 2, H // 2 + int(40 * S)), sub, font=f2, fill=ACCENT, anchor="mm")
    return im


# Paced videos use the ERFWeb "Ledger" palette (Frontend app/plugins/vuetify.ts, dark theme): brass is the accent,
# one colour per role, amber for rules people must follow. Teal is added for the Expense Verifier.
INK, INK2, DIM = (240, 244, 255), (163, 171, 189), (110, 120, 145)
BRASS, NAVY, GREEN, AMBER, TEAL, SLATE = (226, 183, 101), (156, 184, 239), (127, 207, 154), (233, 188, 108), (111, 199, 192), (163, 171, 189)
TONES = {"brass": BRASS, "navy": NAVY, "green": GREEN, "amber": AMBER, "teal": TEAL, "slate": SLATE}
ROLES = {"employee": NAVY, "signatory": BRASS, "verifier": TEAL, "finance": GREEN, "admin": SLATE}
_BACKDROP = {}


def tint(c, a):
    return tuple(int(BG[i] + (c[i] - BG[i]) * a) for i in range(3))


def font(size, bold=False):
    return ImageFont.truetype(FONT_B if bold else FONT, int(size * S))


def backdrop():
    """Dark page with a soft navy glow top left and a brass glow bottom right, like the app's dashboard."""
    if W not in _BACKDROP:
        g = Image.new("RGB", (W, H), BG)
        d = ImageDraw.Draw(g)
        d.ellipse([int(-300 * S), int(-400 * S), int(700 * S), int(400 * S)], fill=(31, 56, 100))
        d.ellipse([int(850 * S), int(380 * S), int(1600 * S), int(1100 * S)], fill=(60, 48, 24))
        _BACKDROP[W] = Image.blend(Image.new("RGB", (W, H), BG), g.filter(ImageFilter.GaussianBlur(160 * S)), 0.55)
    return _BACKDROP[W].copy()


def progress_bar(d, y, h, progress):
    d.rectangle([0, y, W, y + h], fill=(30, 42, 70))
    d.rectangle([0, y, int(W * progress), y + h], fill=BRASS)


def title_card(title, sub):
    im = backdrop()
    d = ImageDraw.Draw(im)
    x = int(110 * S)
    d.rounded_rectangle([x, int(240 * S), x + int(86 * S), int(306 * S)], radius=int(14 * S), fill=BRASS)
    d.text((x + int(43 * S), int(273 * S)), "ERS", font=font(28, True), fill=BG, anchor="mm")
    d.text((x + int(106 * S), int(258 * S)), "Expense Report System (ERS)", font=font(28, True), fill=INK, anchor="lm")
    d.text((x + int(106 * S), int(290 * S)), "ERFWeb", font=font(18), fill=INK2, anchor="lm")
    d.text((x, int(380 * S)), title, font=font(60, True), fill=INK, anchor="lm")
    d.rectangle([x, int(425 * S), x + int(120 * S), int(431 * S)], fill=BRASS)
    d.text((x, int(470 * S)), sub, font=font(26), fill=BRASS, anchor="lm")
    return im


def draw_r47(d):
    for k, off in enumerate((24, 12, 0)):
        x0, y0 = int((880 + off) * S), int((230 + off) * S)
        d.rounded_rectangle([x0, y0, x0 + int(250 * S), y0 + int(320 * S)], radius=int(10 * S),
                            fill=(238, 232, 218) if k == 2 else (200, 194, 180))
    d.text((int(1005 * S), int(268 * S)), "R47", font=font(30, True), fill=(31, 56, 100), anchor="mm")
    for r in range(6):
        d.rectangle([int(905 * S), int((310 + r * 28) * S), int((1105 - (r % 2) * 50) * S), int((318 + r * 28) * S)],
                    fill=(190, 184, 170))
    d.text((int(925 * S), int(510 * S)), "Signed: Employee", font=font(14, True), fill=(80, 80, 80), anchor="lm")
    d.text((int(925 * S), int(530 * S)), "Signed: Manager", font=font(14, True), fill=(80, 80, 80), anchor="lm")


def slide(spec, shown=None, current=None, kicker=None, progress=None):
    """shown: items revealed so far (None = all); current: the item being spoken, drawn bright while earlier ones dim.
    Spec options: tone (accent name), marker ("dot", "check" or "number"), dots (a tone or role per line),
    alert_last (last line as a filled bar), art ("r47"); a flow step may carry a tone as a third value."""
    im = backdrop()
    d = ImageDraw.Draw(im)
    side = int(110 * S)
    tone = TONES[spec.get("tone", "brass")]
    if kicker:
        d.text((side, int(72 * S)), kicker, font=font(18, True), fill=tone, anchor="lm")
    d.text((side, int(118 * S)), spec["title"], font=font(46, True), fill=INK, anchor="lm")
    d.rectangle([side, int(158 * S), side + int(90 * S), int(163 * S)], fill=tone)
    items = spec.get("flow") or spec["lines"]
    shown = len(items) + (1 if spec.get("note") else 0) if shown is None else shown

    def bright(i):
        return current is None or i == current

    if "flow" in spec:
        steps = spec["flow"]
        gap, top, bh = int(34 * S), int(290 * S), int(160 * S)
        bw = (W - 2 * side - gap * (len(steps) - 1)) // len(steps)
        for i, step in enumerate(steps[:shown]):
            who, what = step[0], step[1]
            c = TONES[step[2]] if len(step) > 2 else BRASS
            on, last = bright(i), i == len(steps) - 1
            col = c if on else tint(c, 0.45)
            x = side + i * (bw + gap)
            d.rounded_rectangle([x, top, x + bw, top + bh], radius=int(16 * S),
                                fill=col if last else tint(c, 0.14 if on else 0.07), outline=col, width=max(1, int(2 * S)))
            d.rectangle([x + int(16 * S), top + int(18 * S), x + int(46 * S), top + int(22 * S)], fill=BG if last else col)
            d.text((x + int(16 * S), top + int(52 * S)), who, font=font(24, True), fill=BG if last else (INK if on else DIM), anchor="lm")
            for j, part in enumerate(what.split("\n")):
                d.text((x + int(16 * S), top + int((92 + 26 * j) * S)), part, font=font(17),
                       fill=BG if last else (INK2 if on else DIM), anchor="lm")
            if i < len(steps) - 1 and i + 1 < shown:
                ax, ay = x + bw + int(7 * S), top + bh // 2
                d.polygon([(ax, ay - int(9 * S)), (ax + gap - int(14 * S), ay), (ax, ay + int(9 * S))], fill=INK2)
        if spec.get("note") and shown > len(steps):
            on, y0 = bright(len(steps)), int(520 * S)
            d.rounded_rectangle([side, y0, W - side, y0 + int(56 * S)], radius=int(12 * S), fill=tint(TEAL, 0.12 if on else 0.06))
            d.rectangle([side, y0, side + int(6 * S), y0 + int(56 * S)], fill=TEAL if on else tint(TEAL, 0.45))
            d.text((side + int(26 * S), y0 + int(28 * S)), spec["note"], font=font(20), fill=INK if on else DIM, anchor="lm")
    else:
        marker, lines = spec.get("marker", "dot"), spec["lines"]
        boxed = marker == "number"
        row_w = int(650 * S) if spec.get("art") else W - 2 * side
        step_y, size = (78, 24) if boxed else (66, 30)
        dots = spec.get("dots") or [None] * len(lines)
        for i, line in enumerate(lines[:shown]):
            on = bright(i)
            y = int((250 + step_y * i) * S)
            c = ROLES.get(dots[i]) or TONES.get(dots[i], tone)
            col = c if on else tint(c, 0.45)
            if spec.get("alert_last") and i == len(lines) - 1:
                d.rounded_rectangle([side, y - int(30 * S), side + row_w, y + int(30 * S)], radius=int(12 * S), fill=col)
                d.text((side + int(26 * S), y), "!  " + line, font=font(24, True), fill=BG, anchor="lm")
                continue
            if boxed:
                d.rounded_rectangle([side, y - int(28 * S), side + row_w, y + int(28 * S)], radius=int(12 * S),
                                    fill=tint(c, 0.10 if on else 0.05))
                d.ellipse([side + int(16 * S), y - int(15 * S), side + int(46 * S), y + int(15 * S)], fill=col)
                d.text((side + int(31 * S), y), str(i + 1), font=font(17, True), fill=BG, anchor="mm")
                tx = side + int(64 * S)
            elif marker == "check":
                d.ellipse([side, y - int(13 * S), side + int(26 * S), y + int(13 * S)], fill=col)
                d.line([(side + int(7 * S), y), (side + int(11 * S), y + int(5 * S)), (side + int(19 * S), y - int(5 * S))],
                       fill=BG, width=max(2, int(3 * S)))
                tx = side + int(44 * S)
            else:
                d.ellipse([side, y - int(8 * S), side + int(16 * S), y + int(8 * S)], fill=col)
                tx = side + int(38 * S)
            if spec.get("dots") and ":" in line:
                # "Role: what they do" lines show the role in its colour.
                head, rest = line.split(":", 1)
                d.text((tx, y), head + ":", font=font(size, True), fill=col, anchor="lm")
                tx += int(d.textlength(head + ":", font=font(size, True)))
                line = rest
            d.text((tx, y), line, font=font(size), fill=INK if on else DIM, anchor="lm")
        if spec.get("art") == "r47":
            draw_r47(d)
    if progress is not None:
        progress_bar(d, H - int(6 * S), int(6 * S), progress)
    return im


def frame(shot, caption, n, total):
    im = Image.new("RGB", (W, H), BG)
    top, side = int(630 * S), int(80 * S)
    pic = Image.open(os.path.join(SHOTS, shot)).convert("RGB").resize((W - 2 * side, top), Image.LANCZOS)
    pic = pic.filter(ImageFilter.UnsharpMask(radius=1.2 * S, percent=60, threshold=2))
    im.paste(pic, (side, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([0, top, W, H], fill=(16, 22, 38))
    d.rectangle([0, top, W, top + int(3 * S)], fill=ACCENT)
    d.text((side, int(675 * S)), caption, font=ImageFont.truetype(FONT_B, int(30 * S)), fill=(240, 244, 255), anchor="lm")
    d.text((W - side, int(675 * S)), f"{n} / {total}", font=ImageFont.truetype(FONT, int(22 * S)), fill=ACCENT, anchor="rm")
    return im


def main():
    clips, chapters, start = [], [], 0.0
    steps = [s for s in SCENES if s[0] not in ("title", "end")]
    for i, (key, caption, text) in enumerate(SCENES):
        mp3 = os.path.join(VOICE_DIR, f"{i:02d}.mp3")
        if not os.path.exists(mp3):
            if HD:
                raise SystemExit(f"missing {mp3}: run python build.py {NAME} first")
            asyncio.run(tts(text, mp3))
        dur = duration(mp3) + 0.9
        png = os.path.join(OUT, f"{i:02d}.png")
        if key == "title":
            card("ERFWeb: " + caption, SUBTITLE).save(png)
        elif key == "end":
            card(caption, f"Refer to the {GUIDE} for complete details").save(png)
        else:
            frame(key, caption, steps.index((key, caption, text)) + 1, len(steps)).save(png)
        mp4 = os.path.join(OUT, f"{i:02d}.mp4")
        subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-loop", "1", "-framerate", "30", "-i", png, "-i", mp3,
                        "-filter_complex",
                        f"[0:v]fade=t=in:st=0:d=0.35,fade=t=out:st={dur - 0.35:.2f}:d=0.35,format=yuv420p[v];"
                        f"[1:a]adelay=300|300,apad,aresample=48000[a]",
                        "-map", "[v]", "-map", "[a]", "-t", f"{dur:.2f}",
                        "-c:v", "libx264", "-preset", "medium", "-crf", "20", "-tune", "stillimage",
                        "-c:a", "aac", "-b:a", "128k", "-ac", "2", mp4], check=True)
        clips.append(mp4)
        chapters.append({"scene": key, "caption": caption, "start": round(start, 1)})
        start += duration(mp4)
        print(f"{i:02d} {dur:5.1f}s {caption}")
    if not HD:
        with open(os.path.join(HERE, CHAPTERS_FILE), "w", encoding="utf-8") as f:
            json.dump(chapters, f, indent=1)
    lst = os.path.join(OUT, "list.txt")
    with open(lst, "w", encoding="utf-8") as f:
        f.writelines(f"file '{c.replace(os.sep, '/')}'\n" for c in clips)
    raw = os.path.join(OUT, "raw.mp4")
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-f", "concat", "-safe", "0", "-i", lst, "-c", "copy", raw], check=True)
    # Streamed copy kept small for slow and mobile links: still screens need only 5 fps, one voice 32 kbps mono.
    # The HD download trades size for cleaner text and voice.
    crf, audio = ("22", ["-b:a", "96k", "-ac", "1", "-ar", "48000"]) if HD else ("30", ["-b:a", "32k", "-ac", "1", "-ar", "24000"])
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-i", raw,
                    "-c:v", "libx264", "-preset", "veryslow", "-crf", crf, "-tune", "stillimage", "-r", "5", "-g", "250",
                    "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-c:a", "aac", *audio,
                    "-movflags", "+faststart", VIDEO], check=True)
    print("total", round(duration(VIDEO), 1), "s ->", VIDEO)


XFADE = 0.4  # seconds of crossfade between scenes in a PACED video


def segment_clip(png, mp3, dur, lead, path):
    """One still image with its voice piece (or silence), exactly dur seconds long."""
    audio_in = ["-i", mp3] if mp3 else ["-f", "lavfi", "-i", "anullsrc=r=48000:cl=stereo"]
    audio_f = f"[1:a]adelay={int(lead * 1000)}|{int(lead * 1000)},apad,aresample=48000[a]" if mp3 else "[1:a]anull[a]"
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-loop", "1", "-framerate", "30", "-i", png, *audio_in,
                    "-filter_complex", f"[0:v]format=yuv420p[v];{audio_f}", "-map", "[v]", "-map", "[a]",
                    "-t", f"{dur:.2f}", "-c:v", "libx264", "-preset", "medium", "-crf", "20", "-tune", "stillimage",
                    "-c:a", "aac", "-b:a", "128k", "-ac", "2", path], check=True)


def main_paced():
    # 1. Voice pieces and the segments of every scene: (draw(progress) -> image, mp3 or None, seconds).
    scenes, steps = [], [s for s in SCENES if s[0] not in ("title", "end") and not s[0].startswith("slide:")]
    slide_keys = [s[0] for s in SCENES if s[0].startswith("slide:")]
    for i, scene in enumerate(SCENES):
        key, caption, text = scene[:3]
        opts = scene[3] if len(scene) > 3 else {}
        pieces = text if isinstance(text, list) else [text]
        mp3s = []
        for k, piece in enumerate(pieces):
            mp3 = os.path.join(VOICE_DIR, f"{i:02d}.mp3" if len(pieces) == 1 else f"{i:02d}_{k}.mp3")
            if not os.path.exists(mp3):
                if HD:
                    raise SystemExit(f"missing {mp3}: run python build.py {NAME} first")
                asyncio.run(tts(piece, mp3))
            mp3s.append(mp3)
        hold = opts.get("hold", 0.0)
        segs = []
        if key.startswith("slide:"):
            spec = SLIDES[key[6:]]
            n_items = len(spec.get("flow") or spec["lines"]) + (1 if spec.get("note") else 0)
            offset = len(pieces) - n_items  # 1 when the first piece is spoken over the title alone
            kicker = f"PART {slide_keys.index(key) + 1} OF {len(slide_keys)}"
            for k, mp3 in enumerate(mp3s):
                shown = max(0, k - offset + 1)
                cur = shown - 1 if len(pieces) > 1 and shown else None
                segs.append((lambda p, s=spec, sh=shown, c=cur, kk=kicker: slide(s, sh, c, kk, p), mp3,
                             duration(mp3) + 0.5))
            segs.append((lambda p, s=spec, kk=kicker: slide(s, None, None, kk, p), None, max(hold, 0.4)))
        else:
            def draw(p, key=key, caption=caption):
                # Paced videos are slides only; the only other scenes are the title and end cards.
                return title_card(caption, SUBTITLE if key == "title" else f"Refer to the {GUIDE} for complete details")
            segs.append((draw, mp3s[0], duration(mp3s[0]) + 0.9 + hold))
        scenes.append((caption, segs))
        print(f"{i:02d} {sum(s[2] for s in segs):5.1f}s {caption}")

    # 2. Scene clips, then one crossfaded video.
    total = sum(sum(s[2] for s in segs) for _, segs in scenes) - XFADE * (len(scenes) - 1)
    clips, durs, chapters, t = [], [], [], 0.0
    for i, (caption, segs) in enumerate(scenes):
        parts, seg_t = [], t
        for k, (draw, mp3, dur) in enumerate(segs):
            png, part = os.path.join(OUT, f"{i:02d}_{k}.png"), os.path.join(OUT, f"{i:02d}_{k}.mp4")
            draw(min(1.0, seg_t / total)).save(png)
            segment_clip(png, mp3, dur, 0.45 if k == 0 else 0.15, part)
            parts.append(part)
            seg_t += dur
        lst, clip = os.path.join(OUT, f"{i:02d}.txt"), os.path.join(OUT, f"{i:02d}.mp4")
        with open(lst, "w", encoding="utf-8") as f:
            f.writelines(f"file '{p.replace(os.sep, '/')}'\n" for p in parts)
        subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-f", "concat", "-safe", "0", "-i", lst, "-c", "copy", clip], check=True)
        clips.append(clip)
        durs.append(duration(clip))
        chapters.append({"scene": SCENES[i][0], "caption": caption, "start": round(t, 1)})
        t += durs[-1] - XFADE
    if not HD:
        with open(os.path.join(HERE, CHAPTERS_FILE), "w", encoding="utf-8") as f:
            json.dump(chapters, f, indent=1)
    inputs = [a for c in clips for a in ("-i", c)]
    # Clips joined by concat may report 29.97 fps; xfade needs identical rates and time bases.
    vf = [f"[{k}:v]fps=30,settb=AVTB,format=yuv420p[n{k}]" for k in range(len(clips))]
    af, off, v, a = [], 0.0, "[n0]", "[0:a]"
    for k in range(1, len(clips)):
        off += durs[k - 1] - XFADE
        vf.append(f"{v}[n{k}]xfade=transition=fade:duration={XFADE}:offset={off:.3f}[v{k}]")
        af.append(f"{a}[{k}:a]acrossfade=d={XFADE}[a{k}]")
        v, a = f"[v{k}]", f"[a{k}]"
    af.append(f"{a}loudnorm=I=-16:TP=-1.5:LRA=11[aout]")
    crf, audio = ("22", ["-b:a", "96k", "-ac", "1", "-ar", "48000"]) if HD else ("30", ["-b:a", "32k", "-ac", "1", "-ar", "24000"])
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", *inputs, "-filter_complex", ";".join(vf + af),
                    "-map", v, "-map", "[aout]", "-c:v", "libx264", "-preset", "veryslow", "-crf", crf,
                    "-tune", "stillimage", "-r", "5", "-g", "250", "-pix_fmt", "yuv420p", "-c:a", "aac", *audio,
                    "-movflags", "+faststart", VIDEO], check=True)
    print("total", round(duration(VIDEO), 1), "s ->", VIDEO)


if __name__ == "__main__":
    main_paced() if PACED else main()
