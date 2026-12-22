"""Draws the numbers 1 to 30 for the level buttons. Needs Pillow. Run: python tools/art/draw_numbers.py"""
from PIL import Image, ImageDraw, ImageFont
CELL = 170; img = Image.new("L", (6 * CELL, 5 * CELL)); d = ImageDraw.Draw(img); font = ImageFont.truetype("Assets/Travia/Resources/Fonts/Baloo2-800.ttf", 160)
for i in range(30):
    n = str(i + 1); l, t, r, b = font.getbbox(n); d.text(((i % 6 + .5) * CELL - (l + r) / 2, (i // 6 + .5) * CELL - (t + b) / 2), n, 255, font)
out = Image.new("RGBA", img.size, (255, 255, 255, 0)); out.putalpha(img); out.save("Assets/Travia/Resources/Models/numbers.png"); print(out.size)
