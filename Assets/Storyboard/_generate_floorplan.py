# -*- coding: utf-8 -*-
from PIL import Image, ImageDraw, ImageFont
import math
import os

OUT = r"D:\Exhibition\Assets\Storyboard\floorplan_unity_blockout.png"
W, H, S = 2700, 1600, 3
img = Image.new("RGB", (W * S, H * S), "white")
d = ImageDraw.Draw(img)


def font(size, bold=False):
    path = r"C:\Windows\Fonts\malgunbd.ttf" if bold else r"C:\Windows\Fonts\malgun.ttf"
    return ImageFont.truetype(path, size * S)


F_TITLE = font(36)
F_HEAD = font(26, True)
F_LABEL = font(22)
F_SMALL = font(18)
F_TINY = font(15)


def xy(p):
    return tuple(int(v * S) for v in p)


def box(b):
    return tuple(int(v * S) for v in b)


def sw(v):
    return int(v * S)


def text(x, y, value, fnt=F_SMALL, fill="#111", anchor=None):
    d.text(xy((x, y)), value, font=fnt, fill=fill, anchor=anchor)


def line(points, fill="#111", width=2):
    d.line([xy(p) for p in points], fill=fill, width=sw(width), joint="curve")


def rect(b, fill=None, outline="#111", width=2):
    d.rectangle(box(b), fill=fill, outline=outline, width=sw(width))


def polygon(points, fill=None, outline="#111", width=2):
    d.polygon([xy(p) for p in points], fill=fill)
    if outline:
        line(points + [points[0]], outline, width)


def rounded(b, radius, fill=None, outline="#111", width=2):
    d.rounded_rectangle(box(b), radius=sw(radius), fill=fill, outline=outline, width=sw(width))


def arc(center, radius, start, end, fill="#111", width=3):
    cx, cy = center
    d.arc(
        (int((cx - radius) * S), int((cy - radius) * S), int((cx + radius) * S), int((cy + radius) * S)),
        start=start,
        end=end,
        fill=fill,
        width=sw(width),
    )


def text_center(b, value, fnt=F_SMALL, fill="#111"):
    x1, y1, x2, y2 = b
    lines = value.split("\n")
    heights = [d.textbbox((0, 0), line, font=fnt)[3] for line in lines]
    total = sum(heights) + (len(lines) - 1) * 7 * S
    yy = (y1 + y2) * S / 2 - total / 2
    for line_text, h in zip(lines, heights):
        tw = d.textbbox((0, 0), line_text, font=fnt)[2]
        d.text((int((x1 + x2) * S / 2 - tw / 2), int(yy)), line_text, font=fnt, fill=fill)
        yy += h + 7 * S


def wall(points, width=16):
    line(points, "#111", width)
    line(points, "#777", 2)


def door_gap(b):
    rounded(b, 4, "white", "#bbb", 1)


def door_swing(cx, cy, r, start, end):
    arc((cx, cy), r, start, end, "#c8c8c8", 1)
    x = cx + r * math.cos(math.radians(start))
    y = cy + r * math.sin(math.radians(start))
    line([(cx, cy), (x, y)], "#c8c8c8", 1)


def artwork(x, y, w, h, code, label, vertical=False):
    rect((x, y, x + w, y + h), "#f5f5f5", "#111", 1)
    text(x + 6, y + 5, code, F_TINY, "#7b211b")
    text_center((x + 6, y + 24, x + w - 6, y + h - 4), label, F_TINY)
    if vertical:
        line([(x + w + 5, y), (x + w + 5, y + h)], "#999", 1)
    else:
        line([(x, y + h + 5), (x + w, y + h + 5)], "#999", 1)


def track(points):
    line(points, "#555", 5)
    for x, y in points:
        d.ellipse((int((x - 11) * S), int((y - 11) * S), int((x + 11) * S), int((y + 11) * S)),
                  fill="#555", outline="#111", width=sw(1))


def spot(x, y, direction="down"):
    d.ellipse((int((x - 9) * S), int((y - 9) * S), int((x + 9) * S), int((y + 9) * S)),
              fill="#666", outline="#111", width=sw(1))
    if direction == "down":
        pts = [(x, y + 10), (x - 34, y + 70), (x + 34, y + 70)]
    elif direction == "up":
        pts = [(x, y - 10), (x - 34, y - 70), (x + 34, y - 70)]
    elif direction == "left":
        pts = [(x - 10, y), (x - 70, y - 34), (x - 70, y + 34)]
    else:
        pts = [(x + 10, y), (x + 70, y - 34), (x + 70, y + 34)]
    line(pts + [pts[0]], "#aaa", 1)


def bench(x, y, w, h):
    rounded((x, y, x + w, y + h), 5, "#d8d8d8", "#111", 1)
    line([(x + 8, y + h + 7), (x + w - 8, y + h + 7)], "#777", 1)


def arrow(points, fill="#b3261e", width=5):
    line(points, fill, width)
    x1, y1 = points[-2]
    x2, y2 = points[-1]
    a = math.atan2(y2 - y1, x2 - x1)
    size = 24
    p1 = (x2 - size * math.cos(a - math.pi / 7), y2 - size * math.sin(a - math.pi / 7))
    p2 = (x2 - size * math.cos(a + math.pi / 7), y2 - size * math.sin(a + math.pi / 7))
    polygon([(x2, y2), p1, p2], fill, None, 0)


def node(x, y, label):
    d.ellipse((int((x - 18) * S), int((y - 18) * S), int((x + 18) * S), int((y + 18) * S)),
              fill="white", outline="#111", width=sw(2))
    text(x, y - 1, str(label), F_TINY, "#111", "mm")


# Blueprint title and marks.
text(120, 70, "Romanticism: Sublime Passage", F_TITLE)
text(120, 115, "Unity blockout guide: walls / artwork placement / lighting plan", F_LABEL, "#555")

for label, a, b in [
    ("A", (180, 1480), (120, 1420)), ("B", (160, 360), (105, 305)), ("C", (780, 90), (780, 165)),
    ("D", (90, 940), (165, 940)), ("A", (1760, 350), (1700, 410)), ("B", (1880, 1480), (1825, 1425)),
    ("C", (780, 1510), (780, 1435)), ("D", (2210, 940), (2135, 940)),
]:
    line([a, b], "#111", 4)
    text(a[0] - 14, a[1] - 16, label, F_SMALL)

# Overall building footprint, single level.
outer = [
    (245, 1320), (245, 800), (350, 640), (350, 455), (610, 230), (760, 360),
    (950, 260), (1260, 575), (1570, 420), (2010, 790), (2010, 1370),
    (1740, 1370), (1685, 1460), (520, 1460), (430, 1370)
]
polygon(outer, None, "#111", 7)
polygon([(x + 10, y + 10) for x, y in outer], None, "#777", 2)

# Main room fields.
room1 = [(310, 1260), (310, 820), (420, 680), (625, 555), (720, 725), (600, 965), (540, 1240)]
room2 = [(625, 555), (760, 360), (950, 430), (1125, 625), (1000, 790), (720, 725)]
room3 = [(1125, 625), (1570, 420), (1940, 820), (1940, 1270), (1665, 1200), (1425, 935), (1000, 790)]
room4 = [(705, 1190), (1000, 1030), (1425, 935), (1665, 1200), (1685, 1460), (780, 1460)]
foyer = [(310, 1260), (430, 1370), (520, 1460), (780, 1460), (705, 1190), (540, 1240)]
for poly, fill in [(room1, "#fbfbfb"), (room2, "#fbfbfb"), (room3, "#fbfbfb"), (room4, "#f3f3f3"), (foyer, "#fbfbfb")]:
    polygon(poly, fill, "#222", 2)

# Central curved semi-round transition space, no height change.
center = (1025, 930)
arc(center, 355, 145, 392, "#111", 18)
arc(center, 250, 130, 405, "#111", 10)
arc(center, 450, 130, 385, "#cfcfcf", 2)
arc(center, 515, 125, 375, "#cfcfcf", 2)
text(920, 940, "중앙 곡선형\n감상 홀", F_SMALL, "#444")
text(905, 1005, "동일층 순환", F_TINY, "#777")

# Curved partial display partitions.
arc((1025, 930), 305, 225, 290, "#111", 8)
arc((1025, 930), 305, 310, 375, "#111", 8)
arc((1025, 930), 410, 160, 205, "#111", 8)
arc((1025, 930), 410, 330, 370, "#111", 8)

# Internal straight partitions.
wall([(625, 555), (720, 725), (600, 965)], 10)
wall([(1000, 790), (1125, 625)], 10)
wall([(1425, 935), (1665, 1200)], 10)
wall([(705, 1190), (780, 1460)], 10)

# Doors and openings.
door_gap((470, 1308, 590, 1385))
door_gap((600, 720, 700, 790))
door_gap((1000, 755, 1110, 830))
door_gap((1385, 900, 1485, 985))
door_gap((1660, 1265, 1760, 1350))
door_swing(470, 1308, 85, 270, 360)
door_swing(600, 720, 85, 15, 90)
door_swing(1000, 755, 90, 0, 70)
door_swing(1385, 900, 90, 0, 70)

# Exterior facade / stairs / glazing hints.
for i in range(10):
    line([(255, 830 + i * 30), (350, 830 + i * 30)], "#d0d0d0", 1)
for i in range(13):
    rect((1760 + i * 18, 1325, 1772 + i * 18, 1456), None, "#ccc", 1)
for i in range(8):
    rect((1942, 835 + i * 48, 2005, 858 + i * 48), None, "#aaa", 1)
for i in range(11):
    rect((620 + i * 80, 1408, 682 + i * 80, 1450), None, "#aaa", 1)

# Artwork and display placement.
artwork(385, 705, 180, 44, "A1", "프리드리히")
artwork(330, 980, 48, 180, "A2", "터너 눈보라", True)
artwork(585, 1210, 180, 44, "A3", "비, 증기, 속도")
artwork(430, 1215, 130, 38, "A4", "노예선")
artwork(485, 845, 42, 150, "A5", "빙해", True)
artwork(690, 470, 180, 44, "B1", "제리코")
artwork(945, 565, 180, 44, "B2", "자유의 여신")
artwork(760, 745, 42, 145, "B3", "오필리아", True)
artwork(1305, 610, 180, 44, "C1", "퓌슬리")
artwork(1800, 815, 44, 180, "C2", "블레이크", True)
artwork(1800, 1040, 44, 180, "C3", "고야 / 존 마틴", True)
artwork(1335, 1160, 170, 42, "C4", "파우스트")
artwork(1415, 1368, 210, 42, "D1", "대표 6명 비교")
artwork(1045, 1370, 210, 42, "D2", "낭만주의 연표")
artwork(815, 1310, 160, 42, "D3", "보조 작품 카드")

# Lighting tracks and spots.
for pts in [
    [(430, 760), (365, 1080), (555, 1255)],
    [(710, 445), (950, 570), (800, 780)],
    [(1320, 585), (1810, 840), (1810, 1190)],
    [(820, 1290), (1120, 1370), (1600, 1370)],
]:
    track(pts)
for args in [
    (445, 760, "down"), (365, 1080, "right"), (555, 1255, "up"),
    (710, 445, "down"), (950, 570, "down"), (800, 780, "left"),
    (1320, 585, "down"), (1810, 840, "left"), (1810, 1190, "left"),
    (820, 1290, "up"), (1120, 1370, "up"), (1600, 1370, "up"),
]:
    spot(*args)

# Benches.
bench(770, 1020, 150, 42)
bench(1120, 1045, 160, 42)
bench(1325, 1300, 170, 42)

# Room labels.
text(360, 780, "1관 Landscape", F_TINY)
text(720, 560, "2관 History", F_TINY)
text(1455, 735, "3관 Fantasy", F_TINY)
text(1180, 1335, "4관 Archive", F_TINY)
text(505, 1485, "입구", F_TINY)
text(1845, 1390, "퇴장", F_TINY)

# Legend / title block.
text(2125, 875, "Unity Blockout Plan", F_TITLE)
text(2125, 950, "Single-floor layout", F_SMALL)
text(2125, 995, "No ramp / no height change", F_SMALL)
text(2125, 1040, "Keep only walls, doors,", F_SMALL)
text(2125, 1085, "art panels, lights, benches", F_SMALL)
text(2125, 1130, "Use as scene blocking guide", F_SMALL)

text(2125, 1315, "0   1   2.5                         10 m", F_SMALL)
rect((2125, 1347, 2175, 1362), "#111", "#111", 1)
rect((2175, 1347, 2235, 1362), "white", "#111", 1)
rect((2235, 1347, 2385, 1362), "#111", "#111", 1)
rect((2385, 1347, 2615, 1362), "#111", "#111", 1)

d.ellipse((2285 * S, 1390 * S, 2410 * S, 1515 * S), outline="#ddd", width=sw(2))
line([(2345, 1475), (2345, 1410)], "#111", 7)
polygon([(2345, 1390), (2320, 1437), (2370, 1437)], "#111", None, 0)
text(2300, 1463, "N", font(46), "#111")

rounded((95, 1490, 1390, 1565), 8, None, "#aaa", 1)
text(120, 1515, "Legend", F_SMALL)
artwork(285, 1505, 70, 40, "A", "art")
text(375, 1515, "artwork / digital panel", F_TINY)
track([(650, 1530), (735, 1530)])
text(755, 1515, "lighting track", F_TINY)
bench(975, 1515, 80, 28)
text(1075, 1515, "bench", F_TINY)
rect((1245, 1512, 1310, 1548), None, "#111", 4)
text(1330, 1515, "wall / partition", F_TINY)

img = img.resize((W, H), Image.Resampling.LANCZOS)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
img.save(OUT)
print(OUT)
