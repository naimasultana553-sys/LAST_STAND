from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageStat


ROOT = Path(__file__).resolve().parents[1] / "screenshots"
BACKGROUND = ROOT / "04-mansion-approach.png"
COMBAT = ROOT / "02-warehouse-combat.png"
OUTPUT = ROOT / "thumbnail.png"

WIDTH, HEIGHT = 1600, 900
BONE = (226, 222, 209, 255)
DIM = (170, 168, 158, 255)
BLOOD = (175, 34, 28, 255)


def fit_cover(image: Image.Image, size: tuple[int, int]) -> Image.Image:
    target_w, target_h = size
    source_w, source_h = image.size
    scale = max(target_w / source_w, target_h / source_h)
    resized = image.resize((int(source_w * scale), int(source_h * scale)), Image.Resampling.LANCZOS)
    left = (resized.width - target_w) // 2
    top = (resized.height - target_h) // 2
    return resized.crop((left, top, left + target_w, top + target_h))


def font(path: str, size: int) -> ImageFont.FreeTypeFont:
    candidates = [
        Path("C:/Windows/Fonts") / path,
        Path("/usr/share/fonts/truetype/dejavu") / path,
    ]
    for candidate in candidates:
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size)
    return ImageFont.load_default()


def readability_overlay(size: tuple[int, int]) -> Image.Image:
    width, height = size
    overlay = Image.new("RGBA", size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)

    # Left-side weight keeps the title readable while the environment stays visible.
    for x in range(width):
        t = x / max(1, width - 1)
        alpha = int(210 * (1 - t) ** 1.4 + 40)
        draw.line((x, 0, x, height), fill=(8, 7, 8, min(alpha, 220)))

    for y in range(height):
        t = y / max(1, height - 1)
        edge = abs(t - 0.5) * 2
        alpha = int(80 * edge ** 2)
        draw.line((0, y, width, y), fill=(0, 0, 0, alpha))

    return overlay


def add_glow(base: Image.Image, text: str, xy: tuple[int, int], fnt: ImageFont.FreeTypeFont) -> None:
    glow = Image.new("RGBA", base.size, (0, 0, 0, 0))
    glow_draw = ImageDraw.Draw(glow)
    glow_draw.text(xy, text, font=fnt, fill=(150, 20, 15, 130))
    glow = glow.filter(ImageFilter.GaussianBlur(18))
    base.alpha_composite(glow)


def main() -> None:
    for path in [BACKGROUND, COMBAT]:
        image = Image.open(path).convert("RGB")
        stat = ImageStat.Stat(image)
        print(f"{path.name}: mean RGB = {tuple(round(v, 1) for v in stat.mean)}")

    background = fit_cover(Image.open(BACKGROUND).convert("RGB"), (WIDTH, HEIGHT))
    combat = fit_cover(Image.open(COMBAT).convert("RGB"), (560, HEIGHT))

    canvas = background.convert("RGBA")
    canvas.alpha_composite(readability_overlay(canvas.size))

    # Small combat strip on the right reinforces that this is a playable FPS.
    strip_mask = Image.new("L", combat.size, 0)
    strip_draw = ImageDraw.Draw(strip_mask)
    strip_draw.polygon([(160, 0), (560, 0), (560, HEIGHT), (0, HEIGHT)], fill=190)
    combat_rgba = combat.convert("RGBA")
    combat_rgba.putalpha(strip_mask)
    canvas.alpha_composite(combat_rgba, (WIDTH - combat.width, 0))
    canvas.alpha_composite(Image.new("RGBA", (WIDTH, HEIGHT), (46, 5, 5, 35)))

    title_font = font("impact.ttf", 154)
    subtitle_font = font("arialbd.ttf", 38)
    small_font = font("arialbd.ttf", 25)
    tiny_font = font("arial.ttf", 22)

    draw = ImageDraw.Draw(canvas)
    draw.rectangle((62, 224, 72, 654), fill=BLOOD)
    draw.text((100, 232), "LAST STAND", font=title_font, fill=(0, 0, 0, 220), stroke_width=3, stroke_fill=(0, 0, 0, 220))
    draw.text((96, 228), "LAST STAND", font=title_font, fill=BONE, stroke_width=2, stroke_fill=(18, 10, 10, 255))
    draw.text((102, 418), "SURVIVAL HORROR  //  FPS", font=subtitle_font, fill=BLOOD)
    draw.text((102, 476), "Three waves. One rifle. No second chance.", font=small_font, fill=DIM)

    draw.rounded_rectangle((102, 552, 450, 606), radius=8, fill=(12, 10, 10, 210), outline=(120, 35, 30, 220), width=2)
    draw.text((120, 566), "MY FIRST UNITY PROJECT", font=small_font, fill=BONE)

    draw.text((102, 810), "UNITY URP  •  C#  •  PROCEDURAL ENVIRONMENT", font=tiny_font, fill=DIM)
    draw.text((WIDTH - 42, 810), "PLAYABLE PROTOTYPE", font=tiny_font, fill=BONE, anchor="ra")

    canvas.convert("RGB").save(OUTPUT, "PNG", optimize=True)
    print(f"wrote {OUTPUT}")


if __name__ == "__main__":
    main()
