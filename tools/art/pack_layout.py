"""Turns the design's layout files into one text file for the game.
Run: python tools/art/pack_layout.py <data folder> Assets/Travia/Resources/Models/layout.txt
Lines: "= name" starts a place, "p piece x y z turn scale" is a model, "s x y z turn colour" is a paving stone."""
import json, sys

def lines(pieces, stones):
    for p in pieces: yield f"p {p['piece']} {p['x']:g} {p['y']:g} {p['z']:g} {(p['rotY'] - 180) % 360:g} {p['scale']:g}"
    for x, y, z, r, c in stones: yield f"s {x:g} {y:g} {z:g} {r % 360:g} {c}"

m = json.load(open(sys.argv[1] + "/map_layout.json")); out = ["= map", *lines(m["pieces"], m["stones"])]
for s in json.load(open(sys.argv[1] + "/stage_layouts.json")): out += ["= " + s["region"], *lines(s["pieces"], s["stones"])]
open(sys.argv[2], "w", newline="\n").write("\n".join(out) + "\n"); print(len(out), "lines")
