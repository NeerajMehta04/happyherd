"""The Sanctuary's rocks (Resources/Places/sanctuary-rock*.png), cut from the drawn floor of the Forest.
   python tools/cut-rocks.py"""
import os, numpy as np, cv2
from scipy import ndimage as nd
from PIL import Image
U = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'unity/')
src = cv2.imread(U + 'ArtSource/forest-floor.png')
Z = 5
for name, (x, y) in {'sanctuary-rock': (347, 346), 'sanctuary-rock-2': (201, 183), 'sanctuary-rock-3': (69, 274)}.items():
    x0, y0, w, h = x - 42, y - 34, 84, 68
    part = cv2.resize(src[y0:y0 + h, x0:x0 + w], None, fx=Z, fy=Z, interpolation=cv2.INTER_LANCZOS4)
    small = src[y0:y0 + h, x0:x0 + w].astype(int)
    hsv = cv2.cvtColor(src[y0:y0 + h, x0:x0 + w], cv2.COLOR_BGR2HSV)
    b, g, r = small[..., 0], small[..., 1], small[..., 2]
    grass = (g - r > 8) & (g - b > 14)
    m = np.full((h, w), cv2.GC_BGD, np.uint8)
    body = nd.binary_closing(~grass, iterations=1); lab, n = nd.label(body)
    near = np.hypot(*(np.mgrid[0:h, 0:w] - np.array([h / 2, w / 2])[:, None, None]) * np.array([1.5, 1])[:, None, None])
    keep = np.zeros_like(body)
    for k in range(1, n + 1):
        if near[lab == k].min() < 16: keep |= lab == k
    keep = nd.binary_fill_holes(keep)
    soft = cv2.resize(nd.gaussian_filter(keep.astype(np.float32), 0.7), None, fx=Z, fy=Z, interpolation=cv2.INTER_CUBIC)
    alpha = np.clip((soft - 0.5) * 6 + 0.5, 0, 1)
    sharp = np.clip(part.astype(np.float32) * 1.7 - cv2.GaussianBlur(part, (0, 0), 5).astype(np.float32) * 0.7, 0, 255)
    # No green left on the edge.
    cap = np.maximum(sharp[..., 2], sharp[..., 0]) + 6; sharp[..., 1] = np.minimum(sharp[..., 1], cap)
    out = Image.fromarray(np.dstack([cv2.cvtColor(sharp.astype(np.uint8), cv2.COLOR_BGR2RGB), (alpha * 255).astype(np.uint8)]), 'RGBA')
    out = out.crop(out.getchannel('A').point(lambda v: 255 if v > 20 else 0).getbbox())
    out.save(U + 'Assets/HappyHerd/Resources/Places/' + name + '.png'); print(name, out.size)

# The Forest's own floor has none: every rock to be seen in the game stands in the way, and between the trees there is
# no room for that.
a = cv2.cvtColor(src, cv2.COLOR_BGR2RGB); v = a.astype(int)
m = nd.binary_opening((v.max(2) - v.min(2) < 46) & (v.mean(2) > 70), iterations=2); lab, c = nd.label(m)
m = np.isin(lab, [i for i in range(1, c + 1) if (lab == i).sum() > 60])
Image.fromarray(cv2.inpaint(a, nd.binary_dilation(m, iterations=11).astype('uint8'), 6, cv2.INPAINT_TELEA)).save(U + 'Assets/HappyHerd/Resources/Places/forest-floor.png')
