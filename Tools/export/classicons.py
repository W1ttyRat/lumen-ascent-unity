# Draws the icons of the class weapons and abilities as white shapes the interface can tint: python Tools/export/classicons.py
from PIL import Image, ImageDraw; import math, os
S = 1024; W = (255, 255, 255, 255); G = (255, 255, 255, 140); N = (255, 255, 255, 0); OUT = 'Assets/Resources/Icons/'
class Pic:
    def __init__(s, turn=0): s.im = Image.new('RGBA', (S, S), N); s.d = ImageDraw.Draw(s.im); s.turn = math.radians(turn)
    def p(s, x, y): x -= 50; y -= 50; c, k = math.cos(s.turn), math.sin(s.turn); return ((50 + x * c - y * k) * S / 100, (50 + x * k + y * c) * S / 100)
    def poly(s, f, *v): s.d.polygon([s.p(*q) for q in v], fill=f)
    def line(s, f, w, *v):
        q = [s.p(*a) for a in v]; w = w * S / 100; s.d.line(q, fill=f, width=round(w), joint='curve')
        for a in q: s.d.ellipse([a[0] - w / 2, a[1] - w / 2, a[0] + w / 2, a[1] + w / 2], fill=f)
    def oval(s, f, x, y, rx, ry=None): ry = ry or rx; s.poly(f, *[(x + rx * math.cos(t / 60 * math.tau), y + ry * math.sin(t / 60 * math.tau)) for t in range(60)])
    def ring(s, f, x, y, r, w, a=0, b=360, ry=None): ry = ry or r; s.line(f, w, *[(x + r * math.cos(math.radians(a + (b - a) * t / 60)), y + ry * math.sin(math.radians(a + (b - a) * t / 60))) for t in range(61)])
    def star(s, f, x, y, r, n=4, k=.3, a=-90): s.poly(f, *[(x + (r if i % 2 == 0 else r * k) * math.cos(math.radians(a + i * 180 / n)), y + (r if i % 2 == 0 else r * k) * math.sin(math.radians(a + i * 180 / n))) for i in range(2 * n)])
    def save(s, name): s.im.resize((128, 128), Image.LANCZOS).save(OUT + name + '.png')
# weapons stand upright here and are turned like the others
def twinblade(p, t):
    w = 5 + t
    for s in (1, -1): f = lambda y: 50 - s * y; p.poly(W, (50 - w, f(12)), (50 - w, f(36 + 2 * t)), (50, f(46)), (50 + w, f(36 + 2 * t)), (50 + w, f(12))); p.poly(G, (38 - t * 2, f(12)), (62 + t * 2, f(12)), (58, f(8)), (42, f(8)))
    p.line(G, 6, (50, 42), (50, 58)); 
    if t: p.oval(W, 50, 50, 5)
def shield(p, t):
    o = [(24, 20), (50, 10 - t * 2), (76, 20), (78, 55), (68, 78), (50, 92), (32, 78), (22, 55)]; p.poly(G, *o); p.poly(W, o[0], o[1], (50, 92), o[6], o[7])
    if t: p.oval(N, 50, 45, 13); p.oval(W, 50, 45, 9)
    if t > 1: p.line(N, 4, (50, 62), (50, 82)); p.line(N, 4, (50, 14), (50, 28))
def anchor(p, t):
    p.ring(W, 50, 16, 7, 5); p.line(G, 6, (33, 32), (67, 32)); p.line(W, 8, (50, 26), (50, 86)); p.ring(W, 50, 54, 30, 8, 15, 165, 32)
    for s in (1, -1): p.poly(W, (50 + s * 36, 52), (50 + s * 18, 62), (50 + s * 35, 74))
    if t: p.oval(G, 50, 56, 8)
    if t > 1: p.poly(G, (50, 100), (40, 86), (60, 86))
def menhir(p, t):
    p.line(G, 8, (50, 60), (50, 96)); p.poly(W, (30, 62), (27, 30), (36, 10), (56, 4), (70, 14), (73, 44), (68, 62)); p.poly(G, (27, 56), (73, 56), (72, 64), (28, 64)); p.line(N, 4, (50, 18), (50, 48)); 
    if t: p.line(N, 4, (50, 20), (62, 30))
    if t > 1: p.line(N, 4, (50, 34), (62, 44)); p.line(N, 4, (38, 24), (38, 46))
def staff(p, t):
    p.line(G, 6, (50, 40), (50, 98)); p.ring(W, 50, 24, 17, 6, 20 - t * 14, 160 + t * 14); p.oval(W, 50, 22, 8 + t); 
    if t: p.poly(W, (50, 48), (42, 41), (58, 41))
    if t > 1: p.star(G, 50, 3, 6); p.star(G, 24, 14, 5); p.star(G, 76, 14, 5)
def orb(p, t):
    p.oval(W, 50, 40, 24); p.oval(N, 42, 32, 6); p.poly(G, (32, 66), (68, 66), (60, 78), (40, 78)); p.line(G, 8, (50, 78), (50, 94))
    if t: p.ring(G, 50, 40, 38, 5, 0, 360, 13)
    if t > 1: p.star(W, 88, 18, 8); p.star(W, 14, 62, 6)
def tome(p, t):
    p.poly(W, (50, 24), (14, 14), (14, 74), (50, 86)); p.poly(G, (50, 24), (86, 14), (86, 74), (50, 86)); p.line(N, 3, (50, 24), (50, 86))
    for i in range(3): p.line(N, 3, (22, 28 + i * 13), (42, 34 + i * 13))
    if t: p.star(N, 68, 46, 13)
    if t > 1: p.star(W, 50, 8, 9)
def lantern(p, t):
    p.ring(G, 50, 18, 11, 5, 180, 360); p.poly(W, (32, 34), (42, 20), (58, 20), (68, 34)); p.poly(G, (34, 38), (66, 38), (66, 74), (34, 74)); p.poly(W, (30, 76), (70, 76), (66, 86), (34, 86)); p.poly(N, (50, 42), (60, 60), (50, 71), (40, 60)); p.poly(W, (50, 47), (57, 60), (50, 68), (43, 60))
    if t:
        for s in (1, -1): p.line(W, 4, (50 + s * 27, 48), (50 + s * 36, 44)); p.line(W, 4, (50 + s * 27, 62), (50 + s * 36, 66))
    if t > 1: p.star(W, 50, 95, 6)
def bell(p, t):
    p.line(G, 8, (50, 6), (50, 24)); p.poly(W, (40, 24), (60, 24), (68, 36), (71, 62), (82, 78), (18, 78), (29, 62), (32, 36)); p.oval(G, 50, 85, 8)
    if t: p.line(N, 4, (30, 62), (70, 62))
    if t > 1: p.ring(G, 50, 50, 44, 4, -35, 20); p.ring(G, 50, 50, 44, 4, 160, 215)
def harp(p, t):
    p.line(W, 7, (26, 88), (26, 16)); p.line(W, 7, *[(26 + 50 * i / 20, 16 + 22 * i / 20 - 10 * math.sin(i / 20 * math.pi)) for i in range(21)]); p.line(G, 8, *[(26 + 50 * i / 20, 88 - 50 * (i / 20) ** 1.6) for i in range(21)])
    for i in range(1, 4 + t): x = 26 + 50 * i / (4 + t); k = i / (4 + t); p.line(W, 2.4, (x, 16 + 22 * k - 10 * math.sin(k * math.pi)), (x, 88 - 50 * k ** 1.6))
    if t > 1: p.star(W, 26, 9, 9)
for f, turn in ((twinblade, 45), (shield, 0), (anchor, 45), (menhir, 45), (staff, 45), (orb, 20), (tome, 0), (lantern, 0), (bell, 0), (harp, 0)):
    for t in range(3): p = Pic(turn); f(p, t); p.save(f'gear_{f.__name__}_{t}')
    p = Pic(turn); f(p, 1)
    if f is not shield: p.save(f.__name__) # the plain shield has an icon already
# abilities
p = Pic(); p.poly(W, (12, 42), (30, 42), (62, 20), (62, 80), (30, 58), (12, 58)); p.ring(G, 62, 50, 16, 5, -45, 45); p.ring(G, 62, 50, 28, 5, -45, 45); p.save('horn')
p = Pic(); p.oval(W, 50, 46, 17, 24); p.line(W, 8, (36, 34), (24, 28), (16, 40), (20, 54), (30, 56)); p.line(W, 8, (64, 34), (76, 28), (84, 40), (80, 54), (70, 56)); p.oval(N, 43, 46, 3); p.oval(N, 57, 46, 3); [p.line(G, 5, (x, 80), (x, 92)) for x in (36, 50, 64)]; p.save('ram')
p = Pic(); p.poly(G, *[(50 - 38 * math.cos(math.pi * i / 40), 72 - 52 * math.sin(math.pi * i / 40)) for i in range(41)]); p.ring(W, 50, 72, 38, 6, 180, 360, 52); p.line(W, 7, (10, 78), (90, 78)); p.poly(W, (50, 40), (60, 56), (50, 72), (40, 56)); p.save('dome')
p = Pic(); p.poly(W, (8, 84), (40, 22), (54, 48), (64, 36), (92, 84)); p.poly(N, (40, 22), (31, 40), (39, 46), (47, 40), (50, 42)); p.poly(G, (40, 26), (33, 38), (39, 42), (46, 37)); p.save('mountain')
p = Pic(); p.poly(G, (8, 10), (76, 50), (50, 76)); p.oval(W, 66, 66, 19); p.star(N, 66, 66, 11); p.save('comet')
p = Pic(); [p.line(W, 5, (50, 50), (50 + 38 * math.cos(a), 50 + 38 * math.sin(a))) for a in [math.radians(i * 60 + 30) for i in range(6)]]; [p.line(G, 5, (50 + 25 * math.cos(a) + 12 * math.cos(a + s * .9), 50 + 25 * math.sin(a) + 12 * math.sin(a + s * .9)), (50 + 23 * math.cos(a), 50 + 23 * math.sin(a))) for a in [math.radians(i * 60 + 30) for i in range(6)] for s in (1, -1)]; p.save('snow')
p = Pic(); p.star(G, 26, 60, 20); p.star(W, 68, 38, 28); [p.line(G, 4, (36 + i * 5, 76 - i * 1), (46 + i * 8, 66 - i * 3)) for i in range(3)]; p.save('blink')
p = Pic(); [(p.poly(G, (x - 16, y - 34), (x + 4, y - 4), (x - 5, y + 3)), p.star(W, x, y, r)) for x, y, r in ((34, 40, 13), (66, 50, 15), (40, 80, 14), (84, 84, 11))]; p.save('starfall')
p = Pic(); p.line(W, 7, (50, 34), (50, 74)); [(p.poly(W, (50 + s * 4, 42), (50 + s * 40, 20), (50 + s * 42, 46), (50 + s * 24, 56)), p.poly(G, (50 + s * 4, 54), (50 + s * 30, 60), (50 + s * 26, 80), (50 + s * 12, 78)), p.oval(N, 50 + s * 28, 38, 5), p.line(G, 3, (50 + s * 2, 32), (50 + s * 12, 18))) for s in (1, -1)]; p.save('moth')
p = Pic(); p.ring(G, 50, 78, 38, 5, 0, 360, 12); p.poly(W, (50, 14), (64, 42), (58, 62), (42, 62), (36, 42)); p.poly(N, (50, 36), (56, 48), (50, 57), (44, 48)); p.oval(W, 50, 76, 14, 5); p.save('sanctuary')
