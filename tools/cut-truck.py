"""The rescuers' truck, seen at an angle like the barn and the straw house (drawn on magenta: ArtSource/truck-3d.jpg):
   sanctuary-truck with nobody at the wheel, farm-truck with the vet waving, and farm-truck-snow, which lies on it.
   python tools/cut-truck.py"""
import os, numpy as np
from scipy import ndimage as nd
from PIL import Image, ImageDraw, ImageFilter
U = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'unity/')
P = U + 'Assets/HappyHerd/Resources/'
src = Image.open(U + 'ArtSource/truck-3d.jpg').convert('RGB')
a = np.asarray(src).astype(np.float32)
r, g, b = a[..., 0], a[..., 1], a[..., 2]
# How magenta each pixel is: the backdrop is 255, the pink heart about 110.
pink = np.minimum(r, b) - g
back = nd.binary_opening(pink > 150)
near = nd.binary_dilation(back, iterations=3)
alpha = np.where(near, 1 - np.clip((pink - 20) / 190, 0, 1), 1.0); alpha[back & (pink > 215)] = 0
# The gaps in the bracket and the bumper at the back are small: what is pink there goes too.
tail = (pink > 45) & (np.arange(1024)[None, :] > 905); alpha[tail] = 0
clean = a.copy(); spill = np.clip(pink, 0, None) * near
clean[..., 0] -= spill * 0.9; clean[..., 2] -= spill * 0.9
edge = near & (alpha < 0.97); clean[edge] = np.minimum(clean[edge], np.array([74, 50, 46]) + 40)
cut = Image.fromarray(np.dstack([np.clip(clean, 0, 255), alpha * 255]).astype(np.uint8), 'RGBA')
lab, n = nd.label(alpha > 0.1); big = 1 + np.argmax([(lab == i).sum() for i in range(1, n + 1)])
cut.putalpha(Image.fromarray(np.where(lab == big, alpha * 255, 0).astype(np.uint8)))
box = cut.getchannel('A').point(lambda v: 255 if v > 20 else 0).getbbox()
box = (box[0] - 4, box[1] - 4, box[2] + 4, box[3] + 4)

def save(im, name):
    im = im.crop(box); k = 720 / im.width
    out = im.convert('RGBa').resize((720, round(im.height * k / 4) * 4), Image.LANCZOS).convert('RGBA')
    out.save(P + 'Places/' + name + '.png'); print(name, out.size)

save(cut, 'sanctuary-truck')

def shape(points, blur=0.7):
    m = Image.new('L', (4096, 4096), 0); ImageDraw.Draw(m).polygon([(x * 4, y * 4) for x, y in points], fill=255)
    return m.resize((1024, 1024), Image.LANCZOS).filter(ImageFilter.GaussianBlur(blur))

# The vet sits behind the wheel and waves through the windscreen.
glass = shape([(349, 367), (420, 378), (528, 408), (530, 418), (521, 470), (512, 501), (500, 503), (420, 478), (326, 456), (322, 448), (334, 405)])
vet = Image.open(P + 'Characters/vet.png').convert('RGBA'); vet = vet.crop(vet.getchannel('A').getbbox()).transpose(Image.FLIP_LEFT_RIGHT)
tall = 176; vet = vet.resize((round(vet.width * tall / vet.height), tall), Image.LANCZOS)
seat = Image.new('RGBA', src.size, (0, 0, 0, 0)); seat.paste(vet, (470 - round(vet.width * 0.52), 384), vet)
# The hand is lifted into the window.
hand = vet.crop((0, round(tall * .45), round(vet.width * .3), round(tall * .66))); hand = hand.resize((round(hand.width * 1.15), round(hand.height * 1.15)), Image.LANCZOS)
seat.alpha_composite(hand, (404, 436))
m = np.asarray(seat.getchannel('A')).astype(np.float32) * np.asarray(glass) / 255
dark = a.mean(2) < 100; yy, xx = np.mgrid[0:1024, 0:1024]
wheel = dark & (xx > 458) & (xx < 520) & (yy > 455)   # the steering wheel and the dash before them
m *= 1 - nd.gaussian_filter(wheel.astype(np.float32), 0.5)
m *= 0.9                                               # a little of the glass shows
who = np.asarray(seat.convert('RGB')).astype(np.float32); base = np.asarray(cut.convert('RGB')).astype(np.float32); w = (m / 255)[..., None]
farm = Image.fromarray((base * (1 - w) + who * w).astype(np.uint8)).convert('RGBA'); farm.putalpha(cut.getchannel('A'))
save(farm, 'farm-truck')

# Snow on the roof, the bonnet, the wings and the straw: thick and white, blue below, with a wavy lower edge.
rng = np.random.default_rng(3)
def wavy(points, size=2.6):
    out = []; points = points + points[:1]
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        steps = max(1, int(np.hypot(x1 - x0, y1 - y0) / 7))
        for i in range(steps):
            t = i / steps; out.append((x0 + (x1 - x0) * t + rng.normal(0, size * .5), y0 + (y1 - y0) * t + rng.normal(0, size)))
    return out
drifts = [
    [(352, 345), (372, 322), (410, 303), (470, 297), (560, 306), (628, 330), (655, 352), (640, 372), (600, 372), (556, 392), (535, 392), (470, 368), (400, 352)],
    [(222, 522), (262, 496), (310, 480), (352, 488), (350, 502), (300, 530), (262, 566), (226, 602), (200, 606), (196, 570)],
    [(372, 496), (440, 506), (492, 524), (500, 546), (440, 560), (380, 590), (330, 628), (288, 642), (262, 628), (290, 580), (330, 530)],
    [(120, 590), (150, 560), (196, 546), (186, 572), (160, 596), (126, 604)],
    [(360, 664), (410, 628), (470, 618), (520, 636), (534, 664), (490, 652), (430, 660), (388, 684)],
    [(752, 510), (792, 466), (850, 452), (900, 470), (908, 500), (868, 480), (812, 486), (778, 520)],
    [(598, 250), (640, 226), (690, 222), (742, 250), (746, 262), (700, 262), (652, 276), (604, 262)],
    [(686, 218), (746, 200), (806, 212), (824, 228), (788, 234), (754, 246), (720, 226)],
    [(552, 292), (590, 276), (606, 296), (640, 318), (622, 320), (580, 306)], [(752, 300), (784, 302), (800, 318), (742, 330), (712, 338), (700, 328)],
    [(800, 284), (836, 262), (886, 272), (888, 284), (842, 292)],
]
m = np.zeros((1024, 1024), np.float32)
for d in drifts: m = np.maximum(m, np.asarray(shape(wavy(d), 1.1)).astype(np.float32) / 255)
m *= np.asarray(cut.getchannel('A')).astype(np.float32) / 255
low = np.clip(m - np.roll(nd.gaussian_filter(m, 2.5), -6, 0), 0, 1)       # the thick lower edge
soft = np.clip(1.25 - a.mean(2) / 255, 0, 1) * 0.25
white = np.array([250, 252, 255.]); blue = np.array([176, 200, 232.])
snow = white * (1 - (np.clip(low * 1.3, 0, 1) * .9 + soft * .5).clip(0, 1)[..., None]) + blue * (np.clip(low * 1.3, 0, 1) * .9 + soft * .5).clip(0, 1)[..., None]
save(Image.fromarray(np.dstack([snow, m * 255]).astype(np.uint8), 'RGBA'), 'farm-truck-snow')
