"""The Sanctuary's apple tree without its apples, and the five apples by themselves, so that the ones that fall have
   really left the tree. Made from the drawn map-farm-tree.   python tools/cut-apple-tree.py"""
import os, numpy as np, cv2
from scipy import ndimage as nd
from PIL import Image
P = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'unity/Assets/HappyHerd/Resources/Places/')
pic = np.asarray(Image.open(P + 'map-farm-tree.png').convert('RGBA'))
a = pic.astype(int); r, g, b, al = (a[..., k] for k in range(4))
red = nd.binary_opening((r > 150) & (r - g > 60) & (r - b > 60) & (al > 200))
lab, n = nd.label(red)
big = [k for k in range(1, n + 1) if (lab == k).sum() > 300]
# In the order they fall: the lowest first.
big.sort(key=lambda k: -nd.center_of_mass(lab == k)[0])
bare = cv2.cvtColor(pic[..., :3], cv2.COLOR_RGB2BGR)
only = np.zeros_like(pic)
mine = np.zeros(al.shape, int)
for i, k in enumerate(big):
    red1 = nd.binary_fill_holes(nd.binary_closing(lab == k, iterations=2))
    dark = (a[..., :3].sum(2) < 300) | ((r - g > 12) & (r - b > 12))
    # Its own dark edge belongs to it, and the little stalk over it.
    whole = red1 | (nd.binary_dilation(red1, iterations=3) & dark)
    y0, x0 = np.where(red1)[0].min(), int(nd.center_of_mass(red1)[1])
    stalk = np.zeros_like(red1); stalk[max(0, y0 - 7):y0 + 2, x0 - 6:x0 + 5] = True
    whole |= stalk & dark & (r >= g - 4)
    soft = nd.gaussian_filter(whole.astype(float), 0.55)
    take = np.clip(soft * 1.5, 0, 1)
    only[whole | (take > 0.05)] = pic[whole | (take > 0.05)]
    only[..., 3] = np.maximum(only[..., 3], (take * al).astype('uint8') * (take > 0.05))
    mine[whole] = i + 1
hole = nd.binary_dilation(mine > 0, iterations=1)
# Leaves from close by are laid into the holes: the shift whose rim fits best.
img = bare.astype(np.float32); out = img.copy()
for i in range(len(big)):
    h = nd.binary_dilation(mine == i + 1, iterations=1)
    ys, xs = np.where(h); rim = nd.binary_dilation(h, iterations=4) & ~hole
    ry, rx = np.where(rim); best = None
    for dy in range(-70, 71, 2):
        for dx in range(-90, 91, 2):
            Y, X = ys + dy, xs + dx
            if Y.min() < 0 or X.min() < 0 or Y.max() >= h.shape[0] or X.max() >= h.shape[1]: continue
            if hole[Y, X].any() or (al[Y, X] < 250).any(): continue
            RY, RX = np.clip(ry + dy, 0, h.shape[0] - 1), np.clip(rx + dx, 0, h.shape[1] - 1)
            if hole[RY, RX].mean() > 0.1: continue
            miss = np.abs(img[ry, rx] - img[RY, RX]).mean()
            if best is None or miss < best[0]: best = (miss, dy, dx)
    _, dy, dx = best
    print('apple', i, 'leaves from', dx, dy, round(float(best[0]), 1))
    w = np.clip(nd.gaussian_filter(h.astype(float), 1.0) * 1.9, 0, 1)
    src = np.roll(img, (-dy, -dx), (0, 1))
    zone = nd.binary_dilation(h, iterations=2)
    m = (w * zone)[..., None]; m[h] = 1
    out = out * (1 - m) + src * m
bare = cv2.cvtColor(np.clip(out, 0, 255).astype('uint8'), cv2.COLOR_BGR2RGB)
Image.fromarray(np.dstack([bare, pic[..., 3]]), 'RGBA').save(P + 'sanctuary-apple-tree.png')
Image.fromarray(only, 'RGBA').save(P + 'sanctuary-tree-apples.png')
for i in range(len(big)):
    ys, xs = np.where(nd.binary_dilation(mine == i + 1, iterations=2)); print(i, xs.min(), xs.max() + 1, ys.min(), ys.max() + 1)
