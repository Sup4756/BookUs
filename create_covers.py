import html
import sqlite3
from pathlib import Path

root = Path(__file__).parent
out = root / 'wwwroot' / 'images' / 'books'
out.mkdir(parents=True, exist_ok=True)
designs = [
    (1, 've-di-tuoi-tho', 'Cho tôi xin một vé\nđi tuổi thơ', '#e8ad6d', '#744d78', '✦'),
    (2, 'nha-gia-kim', 'Nhà giả kim', '#d9a43b', '#68402b', '☀'),
    (3, 'dac-nhan-tam', 'Đắc nhân tâm', '#b9473e', '#f1d4ad', '✧'),
    (4, 'tam-ly-hoc-ve-tien', 'Tâm lý học\nvề tiền', '#173d39', '#d6bd78', '◈'),
    (5, 'rung-na-uy', 'Rừng Na Uy', '#355c45', '#e9d7bd', '●'),
    (6, 'clean-code', 'CLEAN\nCODE', '#243249', '#9bd2c1', '{ }'),
    (7, 'de-men-phieu-luu-ky', 'Dế Mèn\nphiêu lưu ký', '#a5b66c', '#365143', '✿'),
    (8, 'mat-biec', 'Mắt biếc', '#4e7892', '#e6d9b6', '◌'),
    (9, 'default', 'SÁCH', '#77778b', '#e8e2d6', '◆'),
]
db = sqlite3.connect(root / 'bookus.db')
for book_id, slug, title, background, accent, symbol in designs:
    lines = title.split('\n')
    spans = ''.join(f'<tspan x="150" dy="{0 if i == 0 else 48}">{html.escape(line)}</tspan>' for i, line in enumerate(lines))
    svg = f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 300 440">
<rect width="300" height="440" fill="{background}"/>
<rect x="19" y="19" width="262" height="402" rx="3" fill="none" stroke="{accent}" stroke-width="2" opacity=".75"/>
<circle cx="150" cy="150" r="82" fill="{accent}" opacity=".19"/>
<circle cx="150" cy="150" r="61" fill="none" stroke="{accent}" stroke-width="2" opacity=".7"/>
<text x="150" y="174" text-anchor="middle" fill="{accent}" font-family="Georgia,serif" font-size="68">{html.escape(symbol)}</text>
<text x="150" y="280" text-anchor="middle" fill="{accent}" font-family="Georgia,serif" font-weight="bold" font-size="29">{spans}</text>
<path d="M92 371h116" stroke="{accent}" stroke-width="2"/>
</svg>'''
    (out / f'{slug}.svg').write_text(svg, encoding='utf-8')
    db.execute('UPDATE Books SET CoverImageUrl = ? WHERE Id = ?', (f'/images/books/{slug}.svg', book_id))

db.execute("UPDATE Users SET Email = 'admin@gmail.com' WHERE Email = 'admin'")
db.commit()
print('Created', len(designs), 'covers; updated books and admin account')
