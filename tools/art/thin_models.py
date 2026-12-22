"""Makes the packed models lighter for phones: fewer triangles where the eye does not miss them.
Needs numpy and fast-simplification (MIT). Run: python tools/art/thin_models.py full.bytes Assets/Travia/Resources/Models/models.bytes"""
import struct, sys
import numpy as np
import fast_simplification

b = open(sys.argv[1], "rb").read(); at = 4; out = []; before = after = 0
def take(kind, n):
    global at
    a = np.frombuffer(b, kind, n, at); at += a.nbytes; return a
for _ in range(struct.unpack_from("<i", b)[0]):
    size = b[at]; name = b[at + 1:at + 1 + size].decode(); at += 1 + size; s, n, m = struct.unpack_from("<fii", b, at); at += 12
    p, r, c, t = take("<i2", n * 3).reshape(-1, 3), take("i1", n * 3).reshape(-1, 3), take("u1", n * 3).reshape(-1, 3), take("<u2", m).reshape(-1, 3); before += len(t); old = len(t)
    keep = 1 if name.startswith("c_") or name in ("light.m", "sheep.m", "medal.m") else .5 if old > 8000 else .6 if old > 1200 else 1      # the camel is always close, so it stays as it is
    if keep < 1:
        solid, where = np.unique(p, axis=0, return_inverse=True); w = where.reshape(-1)[t]; w = w[(w[:, 0] != w[:, 1]) & (w[:, 1] != w[:, 2]) & (w[:, 0] != w[:, 2])]
        v, f = fast_simplification.simplify((solid / 32767).astype("f4"), w.astype("i4"), target_reduction=1 - keep, agg=5)
        q = v * 32767; e = np.cross(q[f[:, 1]] - q[f[:, 0]], q[f[:, 2]] - q[f[:, 0]]); ok = np.linalg.norm(e, axis=1) > 0; f, e = f[ok], e[ok]; e /= np.linalg.norm(e, axis=1)[:, None]
        # every corner takes colour and light direction from the nearest old corner that faces the same way
        near = np.empty((len(v), 10), int); P = p.astype("f4")
        for i in range(0, len(v), 400): near[i:i + 400] = np.argpartition(((q[i:i + 400, None] - P[None]) ** 2).sum(2), 10, 1)[:, :10]
        N = r / np.maximum(np.linalg.norm(r, axis=1), 1)[:, None]; k = near[f]; far = np.sqrt(((P[k] - q[f][:, :, None]) ** 2).sum(3)); far -= far.min(2, keepdims=True)
        best = np.argmin(far / 700 + 1 - np.einsum("tckx,tx->tck", N[k], e), 2); src = np.take_along_axis(k, best[..., None], 2)[..., 0]
        corners = np.stack([f.reshape(-1), src.reshape(-1)], 1); u, back = np.unique(corners, axis=0, return_inverse=True)
        p, r, c, t = np.clip(np.round(q[u[:, 0]]), -32767, 32767).astype("<i2"), r[u[:, 1]], c[u[:, 1]], back.reshape(-1, 3).astype("<u2"); assert len(u) < 65536, name
    after += len(t); label = name.encode(); out.append(struct.pack("<B", len(label)) + label + struct.pack("<fii", s, len(p), t.size) + p.tobytes() + r.tobytes() + c.tobytes() + t.tobytes()); print(f"{name:16}{old:7} -> {len(t)}")
open(sys.argv[2], "wb").write(struct.pack("<i", len(out)) + b"".join(out)); print(before, "->", after, "triangles")
