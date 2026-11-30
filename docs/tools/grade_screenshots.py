from pathlib import Path
from PIL import Image, ImageEnhance, ImageStat


ROOT = Path(__file__).resolve().parents[1] / "screenshots"
GAMMA_GAMEPLAY = 0.50
GAMMA_PANELS = 0.68


def gamma_lut(gamma: float) -> list[int]:
    return [int(round(255 * ((i / 255) ** gamma))) for i in range(256)]


def grade(path: Path, gamma: float) -> None:
    image = Image.open(path).convert("RGB")
    before = tuple(round(v, 1) for v in ImageStat.Stat(image).mean)

    graded = image.point(gamma_lut(gamma) * 3)
    graded = ImageEnhance.Contrast(graded).enhance(1.06)
    graded = ImageEnhance.Color(graded).enhance(1.10)
    graded.save(path, "PNG", optimize=True)

    after = tuple(round(v, 1) for v in ImageStat.Stat(graded).mean)
    print(f"{path.name}: {before} -> {after}")


def main() -> None:
    for path in sorted(ROOT.glob("0*.png")):
        grade(path, GAMMA_PANELS if path.name >= "06" else GAMMA_GAMEPLAY)


if __name__ == "__main__":
    main()
