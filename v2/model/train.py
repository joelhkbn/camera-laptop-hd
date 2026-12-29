"""Latih Peredaman noise AI dan Super-resolution 2x dari fungsi analitik saja."""
import os
os.environ["OPENBLAS_NUM_THREADS"] = "1"
os.environ["OMP_NUM_THREADS"] = "1"
from pathlib import Path
import sys
import numpy as np

rng = np.random.default_rng(1207)

def samples(n):
    def uniform(lo, hi):
        return rng.uniform(lo, hi, (n, 1)).astype("f")
    def normal(shape):
        return rng.standard_normal(shape, dtype=np.float32)
    y, x = np.mgrid[-3:4, -3:4].astype("f").reshape(2, 1, 49)
    px, py = np.array([[-1, 1, -1, 1], [-1, -1, 1, 1]], dtype="f") * .25
    blur = uniform(.5, 1.75)
    width = uniform(.38, 1.65)
    angle = uniform(0, 2*np.pi)
    u, v = np.cos(angle), np.sin(angle)
    pos = uniform(-3, 3)
    amp = uniform(10, 60) * np.sign(normal((n, 1)))
    slope = normal((n, 2)) * 1.6
    freq, phase = uniform(.36, 1.95), uniform(-3, 3)
    pattern = uniform(0, 1)

    def field(x, y, sigma):
        z = x*u + y*v + pos
        w = np.sqrt(width**2 + 1.65*sigma**2)
        edge = np.tanh(z/w)
        line = np.exp(-.5*(z/w)**2)*width/w
        stripes = .65*np.sin(z*freq+phase)*np.exp(-.5*(freq*sigma)**2)
        corner = edge * np.tanh((x*v-y*u+phase)/w)
        detail = np.select([pattern<.20,pattern<.56,pattern<.75,pattern<.90],
                           [0,edge,line,stripes], default=corner)
        return amp*detail + x*slope[:,:1] + y*slope[:,1:]

    src = field(x,y,blur)
    clean = field(px,py,0)
    noise = normal((n,7,7))
    corr = .5*sum(np.roll(noise,j,axis=k) for j in (-1,1) for k in (1,2))
    src += uniform(.25,3.7)*noise.reshape(n,49) + uniform(0,2.5)*corr.reshape(n,49)
    return (src-src[:,24:25])/32, (clean-src[:,24:25])/32

def train(path):
    examples = [samples(8192) for _ in range(40)]
    x,y = [np.concatenate(a) for a in zip(*examples)]
    del examples
    params = []
    for i,j in [(49,32),(32,24),(24,4)]:
        params += [rng.normal(0, (.12/i)**.5, (i,j)).astype("f"), np.zeros(j,"f")]
    m = [np.zeros_like(p) for p in params]
    v = [np.zeros_like(p) for p in params]
    w1,b1,w2,b2,w3,b3 = params
    for step in range(1,6001):
        rows = rng.integers(len(x), size=1024)
        a = x[rows]
        h = np.maximum(0, a@w1+b1)
        k = np.maximum(0, h@w2+b2)
        diff = k@w3+b3-y[rows]
        out = diff / np.sqrt(diff*diff+.005) / len(rows)
        dk = (out@w3.T)*(k>0)
        dh = (dk@w2.T)*(h>0)
        grads = [a.T@dh,dh.sum(0),h.T@dk,dk.sum(0),k.T@out,out.sum(0)]
        lr = .0028 if step<=3500 else .0009 if step<=5200 else .00025
        for p, first, second, g in zip(params,m,v,grads):
            first[:] = .9*first+.1*g
            second[:] = .999*second+.001*g*g
            p -= lr*(first/(1-.9**step))/(np.sqrt(second/(1-.999**step))+1e-7)
        if step%1500 == 0:
            print(step, "MAE", round(float(abs(diff).mean()*32),3), flush=True)
    np.concatenate([p.ravel() for p in params]).astype("<f4").tofile(path)

if __name__ == "__main__":
    train(Path(sys.argv[1]))
