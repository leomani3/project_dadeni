import argparse
import re
import shutil
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / "Captures" / "card_art"
STYLE_REFERENCE = ROOT / "Assets/_GameAssets/Sprites/CardIllustrations/attack_subject.png"

STYLE = " Style: dark fairy tale comic for a stylized action game, exactly the rendering of the attached image. Exaggerated chunky shapes, very thick tapering black outlines, few large flat cel-shaded colour blocks with blue-violet shadows, warm orange rim light. No texture. No text, no border, no frame."
GREEN = " The whole background is one perfectly flat pure green #00FF00, with no gradient, no shadow, no scenery and no light cast on it. Nothing in the subject is bright green. The entire subject is inside the image with a clear green margin on every side and is never cropped. Every shape, including flames, sparks and streaks, is solid and hard-edged with a closed black outline: no soft glow, no transparency, no blur."


def generate(name, subject, is_background):
    prompt = ("Use the built-in image_gen tool exactly once, then report the saved file path. Do not edit any project file and do not run anything else. "
              "The attached image is a style reference only. Prompt: Square 1:1 image. ")
    prompt += subject + STYLE if is_background else "An isolated cut-out sprite: " + subject + GREEN + STYLE
    result = subprocess.run(["codex.cmd", "exec", "--sandbox", "read-only", f"--image={STYLE_REFERENCE}", "-"], input=prompt, cwd=ROOT,
                            capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=900)
    log = result.stdout + "\n" + result.stderr
    session = re.search(r"session id:\s*([0-9a-f-]+)", log)
    images = sorted((Path.home() / ".codex/generated_images" / session.group(1)).glob("*.png")) if session else []
    if not images:
        raise SystemExit(log[-2000:] + "\nCodex made no image.")
    WORK.mkdir(parents=True, exist_ok=True)
    raw = WORK / f"{name}_raw.png"
    shutil.copyfile(images[-1], raw)
    print(raw)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("name")
    parser.add_argument("subject")
    parser.add_argument("--background", action="store_true")
    arguments = parser.parse_args()
    generate(arguments.name, arguments.subject, arguments.background)
