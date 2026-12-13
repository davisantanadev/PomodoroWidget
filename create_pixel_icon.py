import os
from PIL import Image

# 8-bit Pixel Art Tomato Icon (24x24)
# Colors:
# . = Transparent
# B = Dark Outline
# R = Tomato Red
# D = Dark Red Shadow
# L = Light Red
# W = Specular White
# G = Green
# K = Dark Green
# H = Light Green
# S = Stem

COLOR_MAP = {
    '.': (0, 0, 0, 0),
    'B': (26, 15, 15, 255),
    'R': (228, 45, 45, 255),
    'D': (155, 18, 28, 255),
    'L': (255, 105, 95, 255),
    'W': (255, 255, 255, 255),
    'G': (60, 179, 70, 255),
    'K': (35, 110, 45, 255),
    'H': (130, 215, 110, 255),
    'S': (25, 75, 30, 255),
}

PIXELS_RAW = [
    "...........SS...........",
    "..........SHS...........",
    ".........BBKBB..........",
    ".......BBHGGKGBB........",
    "......BHKGKKGGKKB.......",
    ".....BHKKBBBBKKKHB......",
    "....BKKBBBRRRBBBKKKB....",
    "...BKBBRRRRRRRRRBBKB...",
    "..BBRRRRRRRRRRRRRRRRBB..",
    ".BRRLWWLLRRRRRRRRRRRRB.",
    ".BRWWWWLLRRRRRRRRRRRRB.",
    "BRRWWWWLLRRRRRRRRRRRRDDB",
    "BRRLLLLRRRRRRRRRRRRRDDDB",
    "BRRRRRRRRRRRRRRRRRRDDDDB",
    "BRRRRRRRRRRRRRRRRRRDDDDB",
    "BRRRRRRRRRRRRRRRRRRDDDDB",
    ".BRRRRRRRRRRRRRRRRDDDDB.",
    ".BRRRRRRRRRRRRRRRDDDDB.",
    "..BBRRRRRRRRRRRRDDDDBB..",
    "...BBRRRRRRRRRRDDDDBB...",
    "....BBBBRRRRRRDDDDBB....",
    "......BBBBBBBBBBBB......",
]

# Let's inspect length of each line and pad to 24 chars
clean_rows = []
for idx, r in enumerate(PIXELS_RAW):
    if len(r) < 24:
        # pad symmetrically
        diff = 24 - len(r)
        left = diff // 2
        right = diff - left
        r = ("." * left) + r + ("." * right)
    elif len(r) > 24:
        r = r[:24]
    clean_rows.append(r)

# Ensure 24 rows
while len(clean_rows) < 24:
    if len(clean_rows) % 2 == 0:
        clean_rows.append("." * 24)
    else:
        clean_rows.insert(0, "." * 24)

base_img = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
for y in range(24):
    for x in range(24):
        c = clean_rows[y][x]
        base_img.putpixel((x, y), COLOR_MAP.get(c, (0, 0, 0, 0)))

preview = base_img.resize((256, 256), Image.Resampling.NEAREST)
preview.save(r"C:\Users\davis\pomodoro-lite\app_preview.png")

sizes = [16, 24, 32, 48, 64, 128, 256]
icon_images = [base_img.resize((s, s), Image.Resampling.NEAREST) for s in sizes]

target_ico = r"C:\Users\davis\pomodoro-lite\icon.ico"
icon_images[-1].save(
    target_ico,
    format="ICO",
    sizes=[(s, s) for s in sizes],
    append_images=icon_images[:-1]
)

# Also copy directly to published folder if it exists
pub_ico = r"C:\Users\davis\PomodoroWidget\icon.ico"
icon_images[-1].save(
    pub_ico,
    format="ICO",
    sizes=[(s, s) for s in sizes],
    append_images=icon_images[:-1]
)

# Export icon.png for web folder
web_icon = base_img.resize((64, 64), Image.Resampling.NEAREST)
web_icon.save(r"C:\Users\davis\pomodoro-lite\web\icon.png")
web_icon.save(r"C:\Users\davis\PomodoroWidget\web\icon.png")

print(f"Icon generated successfully at {target_ico} and {pub_ico} and web/icon.png")
