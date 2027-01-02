"""The two butcher's shops that turn green once enough pigs of the Town are free, made from the drawn ones: the green
   shop's awning, door, ivy and baskets on the old house, a new name on the old sign. Its butcher in a green apron comes from paint-town.py.
   python tools/paint-green-shops.py [folder, to look at them first]"""
import os, sys, numpy as np
from scipy import ndimage as nd
from PIL import Image, ImageDraw, ImageFilter, ImageFont
R = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'unity/Assets/HappyHerd/Resources/')
OUT = sys.argv[1] + '/' if len(sys.argv) > 1 else None
load = lambda n: Image.open(R + n + '.png').convert('RGBA')
def save(im, n):
    im.save(OUT + n.split('/')[-1] + '.png' if OUT else R + n + '.png'); print(n, im.size)
green, opened = load('Places/town-shop-green'), load('Places/town-shop-green-open')
W, H = green.size

def area(points, soft=1.2):
    m = Image.new('L', (W * 2, H * 2), 0); ImageDraw.Draw(m).polygon([(x * 2, y * 2) for x, y in points], fill=255)
    return np.asarray(m.resize((W, H), Image.LANCZOS).filter(ImageFilter.GaussianBlur(soft))).astype(np.float32) / 255
def over(base, top, m):
    a, b = np.asarray(base).astype(np.float32), np.asarray(top).astype(np.float32); m = m[..., None]
    return Image.fromarray(np.clip(a * (1 - m) + b * m, 0, 255).astype(np.uint8), 'RGBA')

g = np.asarray(green).astype(int)
leafy = (g[..., 1] > g[..., 0] + 12) & (g[..., 1] > g[..., 2] + 25)
grow = lambda m, n: nd.binary_dilation(m, iterations=n)
yy, xx = np.mgrid[0:H, 0:W]
# The ivy on both posts, with its dark line.
ivy = leafy & (((xx < 100) | (xx > 612)) & (yy > 250)); ivy = nd.binary_closing(grow(ivy, 3), iterations=2)
ivy = np.clip(nd.gaussian_filter(ivy.astype(np.float32), 0.8), 0, 1)
awning = area([(58, 104), (668, 104), (716, 196), (716, 240), (700, 254), (10, 254), (4, 240), (4, 196)], 0.8)
# Only as far down as its scallops hang.
solid = np.asarray(green)[..., 3] > 128
door = area([(456, 262), (574, 262), (574, 484), (456, 484)])
doorway = area([(456, 262), (574, 262), (574, 250), (646, 250), (646, 510), (560, 510), (560, 484), (456, 484)])
# Each basket by its own outline, so that the old shelves show between them.
baskets = np.maximum.reduce([
    area([(92, 358), (95, 345), (104, 341), (109, 334), (120, 332), (126, 335), (134, 331), (140, 334), (150, 332), (156, 334), (150, 341), (157, 344), (161, 357), (157, 364), (152, 380), (142, 387), (112, 387), (102, 380), (96, 363)], 0.5),
    area([(163, 363), (169, 361), (179, 345), (186, 343), (186, 334), (196, 332), (204, 332), (212, 332), (222, 334), (230, 333), (237, 335), (235, 347), (226, 348), (234, 352), (239, 356), (238, 371), (229, 387), (164, 387)], 0.5),
    area([(242, 363), (244, 358), (243, 345), (250, 344), (256, 334), (262, 337), (270, 332), (278, 334), (286, 332), (292, 337), (300, 332), (309, 334), (309, 343), (312, 344), (304, 353), (309, 358), (309, 374), (306, 387), (242, 387)], 0.5)])

def scallops():
    """The awning's own pixels: the green and cream cloth and its dark line, down to the last scallop."""
    cloth = (awning > 0.5) & solid
    low = np.zeros(W, int)
    for x in range(W):
        col = [y for y in range(205, 256) if cloth[y, x]]
        light = [y for y in col if g[y, x].max() > 110 and (leafy[y, x] or g[y, x, 2] > 150)]
        low[x] = max(light) if light else 215
    low = nd.minimum_filter1d(nd.maximum_filter1d(low, 3), 3)
    return np.clip(nd.gaussian_filter((cloth & (yy <= low[None, :] + 5)).astype(np.float32), 0.6), 0, 1)
cloth = scallops()

def sign(im, box, text, colour, edge=None):
    a = np.asarray(im).astype(np.float32).copy(); x0, y0, x1, y1 = box
    left, right = a[y0:y1, x0 - 6:x0, :3].mean(1), a[y0:y1, x1:x1 + 6, :3].mean(1)
    t = np.linspace(0, 1, x1 - x0)[None, :, None]; a[y0:y1, x0:x1, :3] = left[:, None] * (1 - t) + right[:, None] * t
    im = Image.fromarray(a.astype(np.uint8), 'RGBA')
    size = 200; font = ImageFont.truetype(R + 'Fonts/LilitaOne-Regular.ttf', size); b = font.getbbox(text)
    word = Image.new('L', (b[2] + 20, b[3] + 20), 0); ImageDraw.Draw(word).text((10, 10), text, font=font, fill=255); word = word.crop(word.getbbox())
    k = min((y1 - y0 - 8) / word.height, (x1 - x0 + 60) / word.width); word = word.resize((round(word.width * k), round(word.height * k)), Image.LANCZOS)
    im.paste(Image.new('RGBA', word.size, colour + (255,)), ((x0 + x1 - word.width) // 2, (y0 + y1 - word.height) // 2), word)
    return im

def turned(name, box, text, colour, stars=False):
    im = load('Places/town-shop-' + name)
    if stars:   # the red stars on the sign turn green
        a = np.asarray(im).astype(np.float32).copy(); red = (a[..., 0] > a[..., 1] + 70) & (a[..., 0] > a[..., 2] + 60) & (yy < 104) & ((xx < 150) | (xx > 590))
        m = nd.gaussian_filter(red.astype(np.float32), 0.7)[..., None]; lum = a[..., :3].max(2, keepdims=True) / 235
        a[..., :3] = a[..., :3] * (1 - m) + np.array([92, 176, 66]) * lum * m; im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA')
    im = sign(im, box, text, colour)
    im = over(im, green, cloth); im = over(im, green, baskets); im = over(im, green, ivy)
    save(over(im, green, door), f'Places/town-shop-{name}-green')
    save(over(im, opened, doorway), f'Places/town-shop-{name}-green-open')

turned('grill', (232, 32, 496, 88), 'VEGGIE GRILL', (52, 122, 48))
turned('mart', (212, 32, 542, 88), 'GREEN MART', (44, 116, 44), stars=True)
