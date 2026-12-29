"""Validasi bobot Super-resolution 2x terhadap data sintetis terpisah."""
import sys
from pathlib import Path
import numpy as np

path = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("v2/model/luma.bin")
assert path.stat().st_size == 2492 * 4
raw = np.fromfile(path, "<f4")
assert np.isfinite(raw).all()

def predict(x):
    z = (x - x[:, 24:25]) / 32
    pos = 0
    for i, j in [(49, 32), (32, 24), (24, 4)]:
        w = raw[pos:pos+i*j].reshape(i, j)
        pos += i*j
        z = z @ w + raw[pos:pos+j]
        pos += j
        if j != 4:
            z = np.maximum(0, z)
    return x[:, 24:25] + 32*z

rng = np.random.default_rng(443)
flat = np.full((1, 49), 86, dtype="f")
assert np.max(abs(predict(flat)-86)) < 0.7
noisy = flat + rng.normal(0, 4, (4096, 49)).astype("f")
denoised = predict(noisy)
assert denoised.std() < 2.6, denoised.std()
y, x = np.mgrid[-3:4, -3:4].reshape(2, 1, 49)
px, py = np.array([[-1, 1, -1, 1], [-1, -1, 1, 1]]) * .25
a = rng.uniform(0, 2*np.pi, (4096, 1))
d = rng.uniform(-2.5, 2.5, (4096, 1))
def edge(x, y, width):
    return 102 + 30*np.tanh((x*np.cos(a)+y*np.sin(a)+d)/width)
src = edge(x, y, 1.8) + rng.normal(0, 1.6, (4096, 49))
target = edge(px, py, .85)
pred = predict(src)
err = np.mean(abs(pred-target))
base = np.mean(abs(src[:, 24:25]-target))
assert err < .75*base, (err,base)
assert np.mean(abs(pred-target)) < np.mean(abs(pred.mean(1, keepdims=True)-target))
print("Model PASS, flat std %.2f, edge MAE %.2f -> %.2f" % (denoised.std(),base,err))
