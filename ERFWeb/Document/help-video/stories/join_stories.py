"""Joins the six ERS story videos into one: ../../ERS Stories.mp4.
The first story keeps its logo opening; the others start at their cover (CUT seconds in, after the opening's
crossfade), each joined with a fade through black, and every story is a chapter. Run after the six builds:
python join_stories.py
"""
import json, os, shutil, subprocess

HERE = os.path.dirname(os.path.abspath(__file__))
DOCS = os.path.normpath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(DOCS, "ERS Stories.mp4")
FFMPEG = os.environ.get("FFMPEG") or shutil.which("ffmpeg") or "ffmpeg"
FFPROBE = os.environ.get("FFPROBE") or shutil.which("ffprobe") or "ffprobe"
CUT = 9.6    # the logo opening (make_video.py INTRO); its crossfade into the cover ends here
FADE = 1.0
STORIES = [
    ("Employee", "My first report"),
    ("Level 1", "A report is waiting for you"),
    ("Level 2", "The final say"),
    ("Expense Verifier", "Checking the facts"),
    ("Finance", "From approved to cleared"),
    ("System Administrator", "Setting the rules of the road"),
]


def duration(path):
    r = subprocess.run([FFPROBE, "-v", "error", "-show_entries", "format=duration", "-of", "json", path],
                       capture_output=True, text=True, check=True)
    return float(json.loads(r.stdout)["format"]["duration"])


def main():
    files = [os.path.join(DOCS, f"ERS Story - {role}.mp4") for role, _ in STORIES]
    lengths = [duration(f) - (0 if i == 0 else CUT) for i, f in enumerate(files)]

    parts, starts, t = [], [], 0.0
    for i in range(len(files)):
        start = 0 if i == 0 else CUT
        parts.append(f"[{i}:v]trim=start={start},setpts=PTS-STARTPTS,format=yuv420p[v{i}];"
                     f"[{i}:a]atrim=start={start},asetpts=PTS-STARTPTS[a{i}];")
        starts.append(t)
        t += lengths[i] - FADE
    chain, v, a = "", "[v0]", "[a0]"
    for i in range(1, len(files)):
        offset = starts[i]
        chain += (f"{v}[v{i}]xfade=transition=fadeblack:duration={FADE}:offset={offset:.3f}[vx{i}];"
                  f"{a}[a{i}]acrossfade=d={FADE}[ax{i}];")
        v, a = f"[vx{i}]", f"[ax{i}]"

    meta = os.path.join(HERE, "out", "stories_chapters.txt")
    total = t + FADE
    with open(meta, "w", encoding="utf-8") as f:
        f.write(";FFMETADATA1\ntitle=ERS Stories\n")
        for i, (role, title) in enumerate(STORIES):
            end = starts[i + 1] if i + 1 < len(STORIES) else total
            f.write(f"[CHAPTER]\nTIMEBASE=1/1000\nSTART={int(starts[i] * 1000)}\nEND={int(end * 1000)}\n"
                    f"title={role}: {title}\n")

    inputs = [x for p in files for x in ("-i", p)]
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", *inputs, "-i", meta, "-map_metadata", str(len(files)),
                    "-map_chapters", str(len(files)), "-filter_complex", "".join(parts) + chain.rstrip(";"),
                    "-map", v, "-map", a, "-c:v", "libx264", "-preset", "medium", "-crf", "18",
                    "-c:a", "aac", "-b:a", "160k", "-ar", "48000", "-movflags", "+faststart", OUT], check=True)
    for i, (role, title) in enumerate(STORIES):
        m, s = divmod(int(starts[i]), 60)
        print(f"{m:2d}:{s:02d}  {role}: {title}")
    print("total", round(duration(OUT), 1), "s ->", OUT)


if __name__ == "__main__":
    main()
