"""Packs the Blender models (models.json from the design) into one small file that the game reads.
Run: python tools/art/pack_models.py models.json Assets/Travia/Resources/Models/models.bytes"""
import base64, json, struct, sys

data = json.load(open(sys.argv[1])); parts = [(k, q, o) for k, v in data.items() for q, o in v.items()]
with open(sys.argv[2], "wb") as f:
    f.write(struct.pack("<i", len(parts)))
    for name, part, o in parts:
        pos, nrm, col, idx = (base64.b64decode(o[x]) for x in ("p", "r", "c", "i"))
        n = len(pos) // 6; assert len(nrm) == len(col) == n * 3 and o["w"] == 2, name
        label = (name + "." + part).encode(); f.write(struct.pack("<B", len(label)) + label + struct.pack("<fii", o["s"], n, len(idx) // 2) + pos + nrm + col + idx)
print(len(parts), "models")
