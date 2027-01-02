"""The Town's street, its snow and its butchers, made from the drawn pictures: a floor with pavements and a cobbled road
   (and the same in the snow), bushes in wooden planters, snow on the shops and the wall, and a butcher of his own colours
   for each shop. The rows must match GameConfig.TownMap.
   python tools/paint-town.py [folder, to look at them first]"""
import os, sys, numpy as np
from scipy import ndimage as nd
from PIL import Image, ImageDraw, ImageFilter
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
R, SRC = ROOT + '/unity/Assets/HappyHerd/Resources/', ROOT + '/unity/ArtSource/'
OUT = sys.argv[1] + '/' if len(sys.argv) > 1 else None
rng = np.random.default_rng(7)
INK = np.array([74, 42, 32], np.float32)
arr = lambda im: np.asarray(im).astype(np.float32).copy()
pic = lambda a: Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
def save(im, n):
    im.save(OUT + n.split('/')[-1] + '.png' if OUT else R + n + '.png'); print(n, im.size)
def noise(h, w, size):
    n = rng.random((h // size + 3, w // size + 3)).astype(np.float32)
    return np.asarray(Image.fromarray(n).resize((w + size * 2, h + size * 2), Image.BICUBIC))[size:size + h, size:size + w]
def mix(a, colour, m): return a * (1 - m[..., None]) + np.asarray(colour, np.float32) * m[..., None]
smooth = lambda x, lo, hi: (lambda t: t * t * (3 - 2 * t))(np.clip((x - lo) / (hi - lo), 0, 1))

# ---- The floor: 1200 pixels for the field's 480, a square of the map is 60.
N, C = 1200, 60
ROAD = ((5 * C + 78, 9 * C), (13 * C + 78, 19 * C))          # from, to (rows); the rest is pavement
HOUSES = [(x * C, y * C, (x + 4) * C, (y + 3) * C) for y in (2, 10) for x in (2, 8, 14)]
stones = Image.open(SRC + 'town-floor.png').convert('RGB'); s = 640; stones = arr(stones.resize((s, s), Image.LANCZOS))
# Side by side along a seam that runs between the stones; each road takes another part of the picture, so nothing repeats near by.
lap = 120; cost = np.abs(stones[:, -lap:] - stones[:, :lap]).sum(2); way = cost.copy()
for q in range(1, s): way[q] += np.minimum(np.minimum(np.r_[1e9, way[q - 1, :-1]], way[q - 1]), np.r_[way[q - 1, 1:], 1e9])
cut = np.zeros(s, int); cut[-1] = way[-1].argmin()
for q in range(s - 2, -1, -1):
    lo = max(0, cut[q + 1] - 1); cut[q] = lo + way[q, lo:cut[q + 1] + 2].argmin()
blend = smooth(np.arange(lap)[None] - cut[:, None], -1.5, 1.5)[..., None]
strip = np.concatenate([stones[:, :-lap], stones[:, -lap:] * (1 - blend) + stones[:, :lap] * blend, stones[:, lap:]], 1)
strip = np.concatenate([strip, strip[:, ::-1]], 1)[:, :N] if strip.shape[1] < N else strip[:, :N]
road = np.zeros((N, N, 3), np.float32); at = 0
for a_, b_ in ROAD: road[a_:b_] = strip[at:at + b_ - a_]; at += b_ - a_
yy, xx = np.mgrid[0:N, 0:N]
slabs = np.zeros((N, N, 3), np.float32); base = np.array([206, 193, 170], np.float32)
line = np.zeros((N, N), np.float32)
d = Image.new('L', (N * 2, N * 2), 0); dd = ImageDraw.Draw(d)
wide, tall = 80, 52
for r, y in enumerate(range(-8, N, tall)):
    for x in range(-(r % 2) * wide // 2, N, wide):
        k = 1 + rng.uniform(-.055, .045); slabs[max(0, y):y + tall, max(0, x):x + wide] = base * k + rng.uniform(-1.5, 1.5, 3)
        dd.rounded_rectangle([x * 2 + 2, y * 2 + 2, (x + wide) * 2 - 2, (y + tall) * 2 - 2], 12, outline=255, width=4)
line = np.asarray(d.resize((N, N), Image.LANCZOS)).astype(np.float32) / 255
slabs *= (1 + .07 * (noise(N, N, 40) - .5) + .05 * (noise(N, N, 9) - .5))[..., None]
light = np.roll(line, (2, 2), (0, 1)); slabs = mix(slabs, [232, 222, 202], light * .55); slabs = mix(slabs, [126, 104, 84], line * .85)
on_road = np.zeros((N, N), np.float32)
for a, b in ROAD: on_road[a:b] = 1
floor = mix(slabs, [0, 0, 0], on_road) + road * on_road[..., None]
for a, b in ROAD:      # kerb stones, and the shade the pavement throws on the road
    for y0, down in ((a, 1), (b, -1)):
        if y0 >= 19 * C: continue
        k0 = y0 - 14 if down > 0 else y0
        floor[k0:k0 + 14] = np.array([222, 212, 192]) * (1 + .05 * (noise(14, N, 7) - .5))[..., None]
        floor[k0:k0 + 2] = floor[k0 + 12:k0 + 14] = INK * 1.35
        for x in range(0, N, 92): floor[k0 + 2:k0 + 12, x:x + 2] = [126, 104, 84]
        if down > 0:
            for i in range(12): floor[y0 + i] *= .74 + .26 * i / 12
for x0, y0, x1, y1 in HOUSES:      # the pavement is darker right before the shops, where people stand
    floor[y1:y1 + 20, x0:x1] *= (.84 + .16 * np.linspace(0, 1, 20) ** .7)[:, None, None]
save(pic(floor).convert('RGB'), 'Places/town-floor')

# In the snow: thick on the pavement and along the walls, trodden thin on the road.
solid = np.zeros((N, N), bool)
for x0, y0, x1, y1 in HOUSES: solid[y0:y1, x0:x1] = True
solid[:C] = solid[-C:] = True; solid[:, :C] = solid[:, -C:] = True
near = nd.distance_transform_edt(~solid)
n = .62 * noise(N, N, 74) + .27 * noise(N, N, 30) + .11 * noise(N, N, 15)
deep = n + np.where(on_road > 0, -.06, .13) + .42 * np.clip(1 - near / 46, 0, 1)
for y0 in (5 * C, 13 * C): deep[y0 + 8:y0 + 70] -= .24      # where the queues stand it is trodden down
cover = smooth(deep, .50, .535)
rim = smooth(deep, .47, .50) * (1 - cover)
relief = nd.gaussian_filter(deep, 3); shade = np.clip((relief - np.roll(relief, (-5, -4), (0, 1))) * 9, -1, 1)
snow = np.array([240, 246, 253]) + shade[..., None] * np.array([13, 9, 3])
snow = np.where(smooth(deep, .535, .60)[..., None] < 1, snow - (1 - smooth(deep, .535, .60))[..., None] * np.array([26, 16, 5]), snow)
winter = floor * np.array([.93, .97, 1.05]); winter = mix(winter, [120, 128, 150], rim * .45)
snow = mix(snow, [196, 210, 232], nd.gaussian_filter(line * (1 - on_road), 1) * .38)      # the slabs show through a little
winter = winter * (1 - cover[..., None] * .97) + snow * cover[..., None] * .97
save(pic(winter).convert('RGB'), 'Places/town-floor-winter')

# ---- Snow along the top of the wall: only over the ring (drawn over the walls), at 2 pixels for one of the field's.
M = 960; c = 48; y, x = np.mgrid[0:M, 0:M]
ins = np.minimum(np.minimum(x, M - 1 - x), np.minimum(y, M - 1 - y)).astype(np.float32)
wave = 9 * (noise(M, M, 40) - .5) + 5 * (noise(M, M, 13) - .5)
body = (ins > 5) & (ins < c * .58 + wave); body = nd.gaussian_filter(body.astype(np.float32), .8)
fall = smooth(ins, c * .58 - 12 + wave.mean(), c * .58 + 4)
a = np.zeros((M, M, 4), np.float32); a[..., :3] = np.array([243, 248, 254]) - fall[..., None] * np.array([40, 25, 8]); a[..., 3] = body * 250
edge = nd.binary_dilation(body > .5, iterations=2) & ~(body > .5) & (ins > 8); e = nd.gaussian_filter(edge.astype(np.float32), .6)
a[..., :3] = np.where((e > body)[..., None], np.array([96, 84, 110]), a[..., :3]); a[..., 3] = np.maximum(a[..., 3], e * 190)
save(pic(a), 'Places/town-wall-winter')

# ---- Bushes in wooden planters, drawn from the front like the shops.
bush = Image.open(SRC + 'map-town-hedge.png').convert('RGBA')
if np.asarray(bush)[..., 3].min() > 250: bush = Image.open(R + 'Places/map-town-hedge.png').convert('RGBA')
k = 3; W, H = 216, 236; bush = bush.resize((206 * k, int(206 * k * bush.height / bush.width)), Image.LANCZOS)
im = Image.new('RGBA', (W * k, H * k)); box = Image.new('RGBA', im.size); q = ImageDraw.Draw(box)
P = lambda *v: [(px * k, py * k) for px, py in v]; ink = (74, 42, 32, 255)
q.polygon(P((28, 158), (188, 158), (178, 230), (38, 230)), fill=ink)
q.polygon(P((33, 162), (183, 162), (174, 226), (42, 226)), fill=(176, 112, 62, 255))
for i in range(5):
    t0, t1 = i / 5, (i + 1) / 5; top, low = 33 + 150 * t0, 42 + 132 * t0; top1, low1 = 33 + 150 * t1, 42 + 132 * t1
    q.polygon(P((top, 162), (top1, 162), (low1, 226), (low, 226)), fill=[(182, 117, 66, 255), (168, 105, 57, 255)][i % 2])
    if i: q.line(P((top, 162), (low, 226)), fill=(104, 60, 36, 255), width=2 * k)
    q.line(P((top + 7, 176), (low + 7, 222)), fill=(208, 146, 92, 255), width=2 * k)
q.polygon(P((42, 215), (174, 215), (173, 226), (43, 226)), fill=(110, 62, 36, 90))
q.rounded_rectangle([22 * k, 146 * k, 194 * k, 168 * k], 5 * k, fill=ink)
q.rounded_rectangle([26 * k, 150 * k, 190 * k, 164 * k], 3 * k, fill=(201, 136, 80, 255))
q.rounded_rectangle([29 * k, 151 * k, 187 * k, 155 * k], 2 * k, fill=(226, 170, 114, 255))
leaves = Image.new('RGBA', im.size); leaves.paste(bush, (5 * k, 0), bush)
la = arr(leaves); cut = smooth(np.mgrid[0:H * k, 0:W * k][0] / k, 151 + 0, 152)    # the lowest twigs are in the box
la[..., 3] *= 1 - cut; leaves = pic(la)
im.alpha_composite(box); im.alpha_composite(leaves)
ba = arr(box); rim_ = Image.new('RGBA', im.size); rim_.paste(box.crop((0, 149 * k, W * k, H * k)), (0, 149 * k)); im.alpha_composite(rim_)
plant = im.resize((W, H), Image.LANCZOS); save(plant, 'Places/town-hedge')
# Its snow: on the top of the leaves and along the rim.
pa = arr(plant)[..., 3] > 128; Y, X = np.mgrid[0:H, 0:W]
n1 = noise(H, W, 15); cap = pa & (Y < 52 + 16 * (n1 - .5) * 2 + .0052 * (X - W / 2) ** 2 * -1 + 14)
tufts = pa & (Y < 128) & (noise(H, W, 13) > .70) & (Y > 50)
ledge = pa & (Y >= 148) & (Y < 156 + 5 * noise(H, W, 11)) & (X > 24) & (X < 192)
m = nd.binary_opening(cap | tufts | ledge, iterations=2); ms = nd.gaussian_filter(m.astype(np.float32), .8)
under = nd.gaussian_filter((nd.binary_dilation(m, iterations=2) & ~m & pa).astype(np.float32), .6)
low = m & ~np.roll(m, -6, 0); z = np.zeros((H, W, 4), np.float32)
z[..., :3] = [244, 249, 254]; z[..., :3] -= nd.gaussian_filter(low.astype(np.float32), 1.5)[..., None] * np.array([48, 28, 8])
z[..., :3] = np.where((under > ms)[..., None], np.array([60, 74, 92]), z[..., :3]); z[..., 3] = np.maximum(ms * 255, under * 170)
save(pic(z), 'Places/town-hedge-winter')

# ---- Snow on the shops: on top of the sign and the roof, and lying on the awning.
for key in ('family', 'green', 'prime', 'mart', 'grill', 'sausage'):
    f = arr(Image.open(R + f'Places/town-shop-{key}.png').convert('RGBA')); h, w = f.shape[:2]; on = f[..., 3] > 128
    Y, X = np.mgrid[0:h, 0:w]; top = np.where(on.any(0), on.argmax(0), h); thick = 13 + 9 * noise(h, w, 34)[0] + 4 * noise(h, w, 12)[1]
    cap = on & (Y < top + thick) & (Y < 100)
    left, right = 58 - (Y - 104) * .587, 668 + (Y - 104) * .52
    awn = on & (Y > 100) & (Y < 122 + 30 * noise(h, w, 46)[2] + 9 * noise(h, w, 15)[3]) & (X > left) & (X < right)
    m = nd.binary_opening(cap | awn, iterations=2); ms = nd.gaussian_filter(m.astype(np.float32), 1)
    under = nd.gaussian_filter((nd.binary_dilation(m, iterations=3) & ~m & on).astype(np.float32), .8)
    low = m & ~np.roll(m, -9, 0); z = np.zeros((h, w, 4), np.float32); z[..., :3] = [245, 249, 254]
    z[..., :3] -= nd.gaussian_filter(low.astype(np.float32), 2.5)[..., None] * np.array([52, 32, 9])
    z[..., :3] = np.where((under > ms)[..., None], np.array([78, 62, 76]), z[..., :3]); z[..., 3] = np.maximum(ms * 255, under * 190)
    save(pic(z).resize((w // 2, h // 2), Image.LANCZOS), f'Places/town-shop-{key}-snow')

# ---- The brick wall for a ring one square deep: its two copings with four rows of bricks between, so they stay big.
wall = Image.open(SRC + 'town-wall.png').convert('RGB'); wa = np.asarray(wall).astype(int)
brick = ~((wa[..., 1] > 180) & (wa[..., 0] < 120) & (wa[..., 2] < 120)); rows = np.where(brick.mean(1) > .5)[0]; t, b = rows[0], rows[-1]
keep = int((b - t) * .27); print('wall', wall.size, t, b)
strip = Image.new('RGB', (wall.width, keep * 2 + 60), (0, 255, 0)); strip.paste(wall.crop((0, t, wall.width, t + keep)), (0, 30)); strip.paste(wall.crop((0, b - keep, wall.width, b)), (0, 30 + keep))
save(strip, 'Places/town-wall')

# ---- The butchers: the same drawing, each in his shop's colours, two of them with a moustache.
#            apron            cap             moustache
LOOKS = {'prime':   ((66, 60, 66),    (206, 158, 62),  (44, 34, 34)),
         'mart':    ((74, 128, 196),  (240, 196, 66),  None),
         'grill':   ((238, 148, 168), (244, 236, 224), None),
         'sausage': ((176, 92, 54),   (122, 74, 44),   (176, 92, 40))}
GREEN = (96, 168, 74)
def dress(name, apron, cap, tash):
    a = arr(Image.open(R + f'Characters/{name}.png').convert('RGBA')); h, w = a.shape[:2]; Y, X = np.mgrid[0:h, 0:w]
    rgb = a[..., :3]; v, lo = rgb.max(2), rgb.min(2); on = a[..., 3] > 200; serving = 'serving' in name
    cut = .52 if serving else .46
    cream = (v > 165) & (v - lo < 62) & (rgb[..., 0] > rgb[..., 2] + 8) & (Y > h * cut) & on
    if serving: cream &= (X > w * .16) & (X < w * .70)
    if serving: cream |= (v > 105) & (v - lo < 88) & (Y > h * .86) & (X > w * .13) & (X < w * .68) & on
    else: cream |= (v > 105) & (v - lo < 92) & (rgb[..., 0] > rgb[..., 2] + 8) & (Y > h * .66) & (Y < h * .86) & (X > w * (.34 if 'raised' in name else .22)) & (X < w * .70) & on
    lab, n = nd.label(nd.binary_opening(cream, iterations=1)); sizes = nd.sum(cream, lab, range(1, n + 1))
    m = np.isin(lab, [i + 1 for i, q in enumerate(sizes) if q > (120 if serving else max(sizes) * .12)])
    m = nd.gaussian_filter(nd.binary_dilation(m, iterations=2).astype(np.float32), .8)[..., None]
    lum = (rgb.mean(2, keepdims=True) / 232) ** 1.35; rgb[:] = rgb * (1 - m) + np.array(apron, np.float32) * lum * m
    dark = (v < 138) & (v - lo < 44) & on; lab, n = nd.label(nd.binary_opening(dark, iterations=2))
    sizes = nd.sum(dark & (Y < h * .40), lab, range(1, n + 1)); m = lab == 1 + int(np.argmax(sizes)); m &= Y < h * .42
    m = nd.binary_fill_holes(nd.binary_closing(np.pad(m, 9), iterations=7))[9:-9, 9:-9] & on & (Y < h * .42) & (v < 150); inner = nd.gaussian_filter(nd.binary_dilation(m, iterations=1).astype(np.float32), .7)[..., None]
    grey = rgb.mean(2, keepdims=True); lum = np.clip((grey - 18) / 48, .0, 1.5) ** .8
    rgb[:] = rgb * (1 - inner) + (INK * .8 * (1 - np.clip(lum, 0, 1)) + np.array(cap, np.float32) * np.clip(lum, 0, 1.12)) * inner
    im = pic(a)
    if tash:
        ny, nx = NOSE[name]; u = w / 241; k = 4; t = Image.new('RGBA', (w * k, h * k)); q = ImageDraw.Draw(t)
        lit = tuple(min(255, int(c * 1.3 + 14)) for c in tash)
        for grow, colour in ((2.4, tuple(int(c) for c in INK * .7)), (0, tash), (-3.2, lit)):
            for side in (-1, 1):
                for i in range(41):      # thick beside the nose, then thinner, its tips curled up
                    z = i / 40; px, py = 4 + 25 * z, 5.5 * np.sin(z * 2.7) - 8 * z ** 3; r0 = 6.6 * (1 - z) ** .6 + 1.7 + grow
                    if grow < 0: py -= 1.8; r0 = 3.4 * (1 - z) - 1 if z < .8 else 0
                    if r0 > 0: q.ellipse([(nx + side * px * u - r0 * u) * k, (ny + py * u - r0 * u) * k, (nx + side * px * u + r0 * u) * k, (ny + py * u + r0 * u) * k], fill=colour + (255,))
        im.alpha_composite(t.resize((w, h), Image.LANCZOS))
    return im
# Where the middle of the moustache goes: row, column.
NOSE = {'butcher': (113, 117), 'butcher-raised': (126, 145), 'butcher-walk-1': (113, 117), 'butcher-walk-2': (113, 117), 'butcher-serving': (134, 120)}
for key, (apron, cap, tash) in LOOKS.items():
    for name in NOSE:
        save(dress(name, apron, cap, tash), 'Characters/' + name.replace('butcher', 'butcher-' + key, 1))
for key in ('grill', 'mart'): save(dress('butcher-serving', GREEN, LOOKS[key][1], LOOKS[key][2]), f'Characters/butcher-{key}-green-serving')
