"""Create local, typographic covers for the catalog fixtures."""

import re
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "wwwroot/images/books"
FONT = Path("C:/Windows/Fonts/arial.ttf")
BOLD = Path("C:/Windows/Fonts/arialbd.ttf")
PALETTES = [
    ("#f5ead8", "#70452f", "#c88155"),
    ("#e6eee7", "#31584a", "#87a590"),
    ("#ece8f2", "#524569", "#a18aaa"),
    ("#f5e7de", "#754736", "#d39b76"),
    ("#e7edf3", "#36526b", "#84a7bd"),
    ("#f2ecdb", "#64582d", "#c6ab65"),
    ("#e8ede9", "#394e43", "#8ca899"),
    ("#f3e8e9", "#704b52", "#c5909a"),
]


def wrapped(draw, title, font, max_width):
    lines = []
    line = ""
    for word in title.split():
        candidate = f"{line} {word}".strip()
        if line and draw.textlength(candidate, font=font) > max_width:
            lines.append(line)
            line = word
        else:
            line = candidate
    if line:
        lines.append(line)
    return lines


def cover(path, title, category, index):
    if path.exists():
        return
    background, ink, accent = PALETTES[index % len(PALETTES)]
    image = Image.new("RGB", (360, 480), background)
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, 360, 14), fill=ink)
    draw.ellipse((224, 42, 410, 228), fill=accent)
    draw.ellipse((258, 76, 376, 194), outline=background, width=3)
    draw.line((36, 113, 160, 113), fill=ink, width=3)
    small = ImageFont.truetype(str(FONT), 17)
    draw.text((36, 78), category.upper(), font=small, fill=ink)
    title_font = ImageFont.truetype(str(BOLD), 36)
    lines = wrapped(draw, title, title_font, 290)
    while len(lines) > 5:
        title_font = ImageFont.truetype(str(BOLD), title_font.size - 2)
        lines = wrapped(draw, title, title_font, 290)
    y = 231
    for line in lines:
        draw.text((35, y), line, font=title_font, fill=ink)
        y += title_font.size + 7
    draw.line((36, 430, 324, 430), fill=ink, width=2)
    draw.text((36, 442), "BOOKUS  /  SÁCH MẪU", font=ImageFont.truetype(str(FONT), 15), fill=ink)
    image.save(path, quality=84) if path.suffix == ".webp" else image.save(path, quality=88)
    assert path.exists() and path.stat().st_size > 1000


source = (ROOT / "Data/DemoSeed.cs").read_text(encoding="utf-8")
titles_block = source.split("private static readonly string[] Titles =", 1)[1].split("private static readonly string[] Categories", 1)[0]
titles = re.findall(r'"([^"]+)"', titles_block)
assert len(titles) == 48
categories = ["Văn học", "Kỹ năng sống", "Kinh tế", "Công nghệ", "Thiếu nhi", "Khoa học", "Ngoại ngữ", "Ẩm thực"]
OUTPUT.mkdir(parents=True, exist_ok=True)
for i, title in enumerate(titles):
    cover(OUTPUT / f"demo-{i + 1:04}.webp", title, categories[i // 6], i)

catalog = (ROOT / "Data/SeedCatalog.cs").read_text(encoding="utf-8")
fixtures = re.findall(r'new\(\d+, "[^"]+", "([^"]+)", "[^"]+", "[^"]+", \d+, \d+, "([^"]+)"', catalog)
assert len(fixtures) == 9
for i, (title, filename) in enumerate(fixtures):
    cover(OUTPUT / filename, title, "Tủ sách BookUs", i + 48)
print(f"Verified {len(titles) + len(fixtures)} local covers")
