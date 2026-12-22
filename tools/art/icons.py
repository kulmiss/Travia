"""Makes the app icons from a picture of the camel, and the small white bell for reminders. Needs Pillow.
Usage: python tools/art/icons.py Builds/Shots/icon-1.png camel.png   (camel.png: the plain camel sign, for phones that colour all icons the same)"""
import sys, os
from PIL import Image, ImageDraw
to = "Assets/Travia/Art"; os.makedirs(to, exist_ok=True); p = Image.open(sys.argv[1]).convert("RGB")
w = p.width; q = p.crop((w * 14 // 100, w * 14 // 100, w * 86 // 100, w * 86 // 100))      # phones cut a new-style icon to its middle, so the old style shows that middle
q.resize((512, 512), Image.LANCZOS).save(f"{to}/icon.png"); p.resize((432, 432), Image.LANCZOS).save(f"{to}/icon_fg.png"); Image.new("RGB", (432, 432), "#2a98f0").save(f"{to}/icon_bg.png")
k = 8; b = Image.new("L", (96 * k, 96 * k)); d = ImageDraw.Draw(b); box = lambda *a: [v * k for v in a]
d.ellipse(box(42, 8, 54, 20), 255); d.ellipse(box(23, 13, 73, 63), 255); d.rectangle(box(23, 38, 73, 62), 255); d.polygon(box(23, 58, 73, 58, 84, 74, 12, 74), 255); d.ellipse(box(38, 72, 58, 92), 255); d.rectangle(box(12, 74, 84, 78), 0)
a = b.resize((96, 96), Image.LANCZOS); m = Image.new("RGBA", (96, 96), (255, 255, 255, 0)); m.putalpha(a); m.save(f"{to}/bell.png")
z = Image.open(sys.argv[2]).convert("RGBA").split()[3]; z = z.crop(z.getbbox()); z.thumbnail((210, 210), Image.LANCZOS); a = Image.new("L", (432, 432)); a.paste(z, ((432 - z.width) // 2, (432 - z.height) // 2)); m = Image.new("RGBA", (432, 432), (255, 255, 255, 0)); m.putalpha(a); m.save(f"{to}/icon_mono.png")
