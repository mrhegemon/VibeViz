"""Rebuild the website trailers with Python 3, ffmpeg, ffprobe and cwebp.

Run tools/web/player-film.cjs first to capture both browser sizes.
The second half of the landscape tour uses scripted Unity input. All sound
comes from the project’s existing 112 BPM Arcane Synth recording.
"""
import json
from pathlib import Path
import subprocess
import tempfile


MEDIA = Path(__file__).resolve().parents[2] / "docs" / "media"
PREVIEW = MEDIA.parents[1] / "Builds" / "Preview"
SOUND = MEDIA / "quest-sim-reel.mp4"
FPS = 30
BPM = 112

# (source, duration in beats). Match the capture clock in player-film.cjs.
REEL = [(PREVIEW / "desktop.mp4", 20), (MEDIA / "hand-controls.mp4", 20)]
PORTRAIT = [(PREVIEW / "phone.mp4", 20)]


def ffmpeg(*args):
    subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", *args],
                   check=True)


def poster(movie, frame):
    # Homebrew's basic ffmpeg build omits the WebP encoder.
    with tempfile.TemporaryDirectory() as tmp:
        still = Path(tmp) / "poster.png"
        ffmpeg("-ss", f"{frame / FPS:.6f}", "-i", movie, "-frames:v", "1", still)
        subprocess.run(["cwebp", "-quiet", "-q", "85", still, "-o", movie.with_suffix(".webp")],
                       check=True)


def make_reel(name, shots, poster_frame, portrait=False):
    inputs = []
    filters = []
    beats = frames = 0
    for index, (source, length) in enumerate(shots):
        beats += length
        cut = round(beats * 60 * FPS / BPM)
        inputs += ["-threads", "2", "-i", source]
        filters.append(f"[{index}:v]trim=end_frame={cut - frames},"
                       f"setpts=PTS-STARTPTS,setsar=1[v{index}]")
        frames = cut

    # One continuous Arcane Synth performance. Skip the silent lead-in.
    # Preserve stereo and leave headroom for AAC peaks on consumer devices.
    inputs += ["-i", SOUND]
    duration = frames / FPS
    filters.append(f"[{len(shots)}:a]atrim=start=0.13:duration={duration},"
                   f"asetpts=PTS-STARTPTS,volume=-3dB,afade=in:d=0.005,"
                   f"afade=out:st={duration - 0.7}:d=0.7[audio]")
    sequence = "".join(f"[v{i}]" for i in range(len(shots)))
    filters.append(f"{sequence}concat=n={len(shots)}:v=1:a=0,"
                   f"fade=out:s={frames - 14}:n=13[video]")

    movie = MEDIA / f"{name}.mp4"
    ffmpeg(*inputs, "-filter_complex_threads", "4", "-filter_complex", ";".join(filters),
           "-map", "[video]", "-map", "[audio]", "-r", str(FPS),
           "-c:v", "libx264", "-pix_fmt", "yuv420p", "-threads", "4", "-g", "60",
           "-crf", "21", "-preset", "medium", "-maxrate", "4M", "-bufsize", "6M",
           "-c:a", "aac", "-b:a", "160k",
           "-movflags", "+faststart", movie)

    data = subprocess.check_output([
        "ffprobe", "-v", "error", "-show_streams", "-of", "json", movie])
    video, audio = json.loads(data)["streams"]
    size = (720, 1280) if portrait else (1280, 720)
    if ((video["width"], video["height"]) != size or
            int(video["nb_frames"]) != frames or
            abs(float(audio["duration"]) - duration) > 1 / FPS):
        raise RuntimeError(f"Check capture lengths and framing for {movie.name}")
    poster(movie, poster_frame)
    print(f"{name}: {frames} frames, {duration:.2f}s, {movie.stat().st_size / 1e6:.2f} MB")


if __name__ == "__main__":
    make_reel("vision-portrait", PORTRAIT, poster_frame=24, portrait=True)
    make_reel("vision-reel", REEL, poster_frame=22)
