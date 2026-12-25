"""Blender 4.5 source generator for JET's Mountain and City theatres.

Run:
  blender.exe -b -P ArtSource/NewMaps/build_maps.py

Coordinates in this file are Unity world coordinates (X, Z horizontal, Y up).
The same block convention as ArtSource/Archipelago/islands.py is used, so the
result keeps the game's voxel / cut-block visual identity after FBX import.
The generated JSON is consumed by Assets/Editor/NewMapBuild.cs.
"""
import bpy
import json
import math
import random
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
ASSETS = ROOT / "Assets" / "Islands"
SEED = 23107
# Horizontal world scale: terrain footprints and air-wall extents are halved
# on both axes (area = 1/4). Heights, model sizes and building dimensions are
# not scaled; buildings move as rigid clusters to the scaled anchors.
MAP_SCALE = 0.5
CENTER_Z = 7000.0
OLD_PAD_CENTERS = [(-3300, 7000), (-1100, 7000), (1100, 7000), (3300, 7000),
                   (-1190, 4080), (1190, 4080), (-1190, 9920), (1190, 9920)]
def map_x(x):
    return x * MAP_SCALE
def map_z(z):
    return CENTER_Z + (z - CENTER_Z) * MAP_SCALE
def map_xz(x, z):
    return (map_x(x), map_z(z))


class Builder:
    def __init__(self):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        self.scene = bpy.context.scene
        self.materials = {}
        self.v = []
        self.f = []
        self.colors = []
        self.models = {}
        self.items = []

    def mat(self, hexname):
        if hexname in self.materials:
            return hexname
        m = bpy.data.materials.new(hexname)
        m.use_nodes = True
        c = [(int(hexname[i:i + 2], 16) / 255.0) ** 2.2 for i in (0, 2, 4)] + [1.0]
        m.diffuse_color = c
        bs = m.node_tree.nodes.get("Principled BSDF")
        if bs:
            bs.inputs["Base Color"].default_value = c
            bs.inputs["Roughness"].default_value = 0.84
        self.materials[hexname] = m
        return hexname

    def box(self, x, y, z, w, h, d, color):
        """Axis-aligned block. y is the bottom, matching islands.py's B()."""
        self.mat(color)
        i = len(self.v)
        for a, b, g in [(-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1),
                        (-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)]:
            self.v.append((-(x + a * w * 0.5), -(z + g * d * 0.5), y + b * h * 0.5))
        for face in [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1),
                     (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]:
            self.f.append([i + n for n in face])
            self.colors.append(color)

    def save(self, name):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.v, [], self.f)
        mesh.update()
        slots = list(dict.fromkeys(self.colors))
        for color in slots:
            mesh.materials.append(self.materials[color])
        for poly, color in zip(mesh.polygons, self.colors):
            poly.material_index = slots.index(color)
        obj = bpy.data.objects.new(name, mesh)
        self.scene.collection.objects.link(obj)
        self.models[name] = obj
        self.v.clear()
        self.f.clear()
        self.colors.clear()
        return obj

    def surface(self, name, xs, zs, heights, color_at):
        """Continuous low-poly terrain sheet. Winding follows the same top-face
        convention as box(); OpenGL/D3D back-face culling is kept single-sided."""
        self.v = []
        self.f = []
        self.colors = []
        nx = len(xs)
        for j, z in enumerate(zs):
            for i, x in enumerate(xs):
                self.v.append((-x, -z, heights[j][i]))
        for j in range(len(zs) - 1):
            for i in range(nx - 1):
                # (x0,z1) -> (x0,z0) -> (x1,z0) -> (x1,z1) is +Y facing after FBX import.
                a = j * nx + i
                b = (j + 1) * nx + i
                self.f.append([b, a, a + 1, b + 1])
                hm = (heights[j][i] + heights[j][i + 1] + heights[j + 1][i] + heights[j + 1][i + 1]) * .25
                self.colors.append(color_at(hm, i, j))
        return self.save(name)

    def place(self, name, x, y, z, s=1):
        self.items.append(dict(name=name, x=x, y=y, z=z, s=s))


# ---------------------------------------------------------------------------
# Shared helpers
# ---------------------------------------------------------------------------

def smoothstep(a, b, x):
    if a == b:
        return 0.0 if x < a else 1.0
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def hash01(ix, iz, salt=0):
    n = math.sin(ix * 127.1 + iz * 311.7 + salt * 74.7) * 43758.5453123
    return n - math.floor(n)


def value_noise(x, z, salt=0):
    ix, iz = math.floor(x), math.floor(z)
    fx, fz = x - ix, z - iz
    ux, uz = fx * fx * (3 - 2 * fx), fz * fz * (3 - 2 * fz)
    a = hash01(ix, iz, salt)
    b = hash01(ix + 1, iz, salt)
    c = hash01(ix, iz + 1, salt)
    d = hash01(ix + 1, iz + 1, salt)
    return (a * (1 - ux) + b * ux) * (1 - uz) + (c * (1 - ux) + d * ux) * uz


def fbm(x, z, octaves=4, salt=0):
    value, amp = 0.0, 0.52
    for n in range(octaves):
        value += value_noise(x, z, salt + n * 3.17) * amp
        x = x * 2.03 + 17.3
        z = z * 2.03 + 9.1
        amp *= 0.49
    return value


PAD_CENTERS = [map_xz(x, z) for x, z in OLD_PAD_CENTERS]
ALPINE_LAKES = [(-2320, 2860, 500, 340), (2310, 10840, 520, 360),
                (-2680, 11120, 380, 260), (2680, 2920, 390, 270)]


def airport_items():
    """The shared functional airport kit, kept at the same gameplay anchors
    used by bots, parking, ground crew, shops and fuel logic."""
    out = []
    for side, zbase, suffix in [("Blue", map_z(0), "Blue"), ("Red", map_z(14000), "Red")]:
        out.append(dict(name="Strip" + suffix, x=0, y=0, z=zbase, s=1))
        out.append(dict(name="Depot", x=-48, y=8, z=zbase, s=1))
        for dz in [-242, -150, 126, 218]:
            out.append(dict(name="Hangar" + side, x=-99, y=8, z=zbase + dz, s=1))
        out.append(dict(name="Tower" + side, x=-76, y=8, z=zbase - 78, s=1))
        for dz in [-690, 0, 690]:
            out.append(dict(name="Pump", x=39, y=8, z=zbase + dz, s=1))
    for x, z in PAD_CENTERS:
        out.append(dict(name="Pump", x=x + 39, y=8, z=z, s=1))
    return out


# ---------------------------------------------------------------------------
# MOUNTAIN THEATRE
# ---------------------------------------------------------------------------

def mountain_raw(x, z):
    n = fbm(x * 0.00155 + 11.3, z * 0.00155 + 8.4, 5, 1.2)
    ridge = 1.0 - abs(2.0 * fbm(x * 0.00105 + 2.0, z * 0.00105 - 5.0, 4, 4.7) - 1.0)
    ridge = max(0.0, ridge)
    high = fbm(x * 0.0042 + 4.0, z * 0.0042 + 3.0, 3, 8.9) - 0.5
    # Two massifs concentrated to the east and west of the central valley.
    flank = smoothstep(330.0, 1100.0, abs(x))
    h = 8.0 + flank * (135.0 + 620.0 * (ridge ** 1.27) * (0.46 + 0.54 * n))
    h += flank * (185.0 * high + 80.0 * n)
    h += 24.0 * (1.0 - flank)
    return max(8.0, h)


def rect_flat(x, z, rect, margin):
    cx, cz, hx, hz = rect
    dx = max(abs(x - cx) - hx, 0.0)
    dz = max(abs(z - cz) - hz, 0.0)
    dist = math.sqrt(dx * dx + dz * dz)
    return 1.0 - smoothstep(0.0, margin, dist)


FLAT_RECTS = [
    (0, map_z(0), 170, 870, 280), (0, map_z(14000), 170, 870, 280),
] + [(x, z, 315, 475, 210) for x, z in PAD_CENTERS]
FLAT_RECTS += [(0, CENTER_Z, 110, 130, 150)]


def flat_weight(x, z):
    w = 0.0
    for rect in FLAT_RECTS:
        w = max(w, rect_flat(x, z, rect[:4], rect[4]))
    corridor = 1.0 - smoothstep(75.0, 260.0, abs(x))
    return min(1.0, max(w, corridor * 0.97))


def lake_weight(x, z):
    w = 0.0
    for cx, cz, rx, rz in ALPINE_LAKES:
        q = math.sqrt(((x - cx) / rx) ** 2 + ((z - cz) / rz) ** 2)
        w = max(w, 1.0 - smoothstep(.76, 1.02, q))
    return w


def mountain_height(x, z):
    # Sample the original height field at its pre-scale position so the relief
    # silhouette is compressed by half on X/Z while peaks keep their old height.
    ox = x / MAP_SCALE
    oz = CENTER_Z + (z - CENTER_Z) / MAP_SCALE
    h = mountain_raw(ox, oz)
    lw = lake_weight(ox, oz)
    h = h * (1.0 - lw) + 8.0 * lw
    m = flat_weight(x, z)
    return h * (1.0 - m) + 8.0 * m


def build_mountain():
    rng = random.Random(SEED)
    b = Builder()
    xmin, xmax = map_x(-5950.0), map_x(5950.0)
    zmin, zmax = map_z(-2380.0), map_z(16600.0)
    nx, nz = 112, 156
    xs = [xmin + (xmax - xmin) * i / nx for i in range(nx + 1)]
    zs = [zmin + (zmax - zmin) * j / nz for j in range(nz + 1)]
    hs = [[mountain_height(x, z) for x in xs] for z in zs]
    high_points = []
    for j in range(nz):
        for i in range(nx):
            h = (hs[j][i] + hs[j][i + 1] + hs[j + 1][i] + hs[j + 1][i + 1]) / 4.0
            xc = (xs[i] + xs[i + 1]) * .5
            zc = (zs[j] + zs[j + 1]) * .5
            # Low-frequency coherent colour masks (not per-cell random salt) so
            # the valley reads as meadows/rock bands rather than a checkerboard.
            ox, oz = xc / MAP_SCALE, CENTER_Z + (zc - CENTER_Z) / MAP_SCALE
            sn = value_noise(ox * .00145 + 3.4, oz * .00145 + 8.8, 17) * .68 + value_noise(ox * .0047 + 5.0, oz * .0047 + 2.0, 9) * .32
            lw = lake_weight(ox, oz)
            if lw > .77:
                color = "3A83A1" if value_noise(xc * .009, zc * .009, 21) > .46 else "4BAFC6"
            elif lw > .46:
                color = "9EDCE7" if sn > .46 else "C7D8E0"
            elif h < 26:
                color = "7CB565" if sn > .47 else "589B57"
            elif h < 98:
                color = ("7CB565" if sn > .60 else "589B57") if sn > .42 else ("6E756F" if sn > .30 else "4D5962")
            elif h < 205:
                color = "6E756F" if sn < .46 else ("8A8E88" if sn < .64 else "4D5962")
            elif h < 340:
                color = "8A8E88" if sn < .45 else ("C7D8E0" if sn < .62 else "6E756F")
            elif h < 485:
                color = "C7D8E0" if sn < .55 else ("D9E2E5" if sn < .78 else "8A8E88")
            else:
                color = "D9E2E5" if sn < .5 else "E4EBEC"
            # Store the per-face color choice keyed by grid cell; consumed by surface().
            b.mat(color)
            b.colors.append(color)
            if h > 330.0 and -2500 < xc < 2500 and 3700 < zc < 10350:
                high_points.append((h, xc, zc))
    flat_colors = b.colors
    b.colors = []
    def color_at(hm, i, j):
        return flat_colors[j * nx + i]
    b.surface("MountainTerrain", xs, zs, hs, color_at)
    print("MOUNTAIN cells", nx * nz, "max height", max(p[0] for p in high_points))

    # Alpine maintenance lodges at every neutral plateau.
    b.box(0, 0, 0, 30, 1.0, 24, "8A8E88")
    b.box(0, 1.0, 0, 17, 10, 13, "6E513F")
    b.box(0, 11, 0, 21, 1.6, 17, "E4EBEC")
    b.box(0, 12.6, 0, 12, 1.6, 11, "C7D8E0")
    b.box(5.0, 13.0, 4.0, 2.4, 8.0, 2.4, "4D5962")
    for x in (-5.5, 0, 5.5):
        b.box(x, 4.4, 6.6, 3.2, 2.2, 0.14, "FFD37A")
    b.box(-9, 0.8, 9.5, 1.2, 13, 1.2, "4D5962")
    b.box(-9, 13.8, 9.5, 3.2, 3.2, 3.2, "FBB421")
    b.box(16, 1.0, 0, 20, 2.4, 22, "6E756F")
    b.box(16, 3.4, 0, 8, 4.2, 14, "4D5962")
    b.box(16, 7.8, 0, 10, 0.6, 16, "F15B2D")
    b.mat("FFD37A")
    b.save("Outpost")
    for x, z in PAD_CENTERS:
        b.place("Outpost", x + 258, 8.0, z - 405, 1.0)

    # Snow-roof chalets make each neutral plateau read as a tiny alpine hamlet.
    b.box(0, 0, 0, 24, 1, 19, "8A8E88")
    b.box(0, 1, 0, 15, 6, 11, "6E513F")
    b.box(0, 7, 0, 12, 4, 9, "7C5A44")
    b.box(0, 11, 0, 17, 1.4, 13, "E4EBEC")
    b.box(0, 12.4, 0, 12, 1.2, 9, "D9E2E5")
    b.box(0, 13.6, 0, 5, 1.0, 5, "C7D8E0")
    b.box(6, 1, 4, 1.5, 8, 1.5, "4D5962")
    for x in (-4, 0, 4):
        b.box(x, 4.1, 5.6, 2.4, 1.8, .16, "FFD37A")
    b.box(0, 1, 7, 2.2, 3.4, .22, "4D5962")
    b.box(0, 4.5, 7, 2.8, .3, .35, "FBB421")
    b.save("Chalet")
    for x, z in PAD_CENTERS:
        b.place("Chalet", x - 268, 8.0, z - 392, .92)
        b.place("Chalet", x - 268, 8.0, z + 392, .82)

    # Frostline Alpine Institute: the mountain theatre's central landmark.
    b.box(0, 0, 4, 168, 2.0, 212, "8A8E88")
    b.box(0, 2, 4, 150, 1.0, 192, "6E756F")
    for wing in (-1, 1):
        bx = wing * 46.0
        b.box(bx, 3, 43, 56, 16, 74, "6E513F")
        b.box(bx, 19, 43, 50, 4, 66, "7C5A44")
        b.box(bx, 23, 43, 64, 1.6, 78, "E4EBEC")
        b.box(bx, 24.6, 43, 42, 1.2, 54, "D9E2E5")
        b.box(bx, 25.8, 43, 18, 1.0, 26, "C7D8E0")
        for wy in (8.2, 13.0, 17.8):
            b.box(bx, wy, 43, 57, 2.3, 75, "FFD37A")
    b.box(0, 3, 43, 37, 22, 68, "7C5A44")
    b.box(0, 25, 43, 46, 1.5, 76, "E4EBEC")
    b.box(0, 26.5, 43, 27, 1.2, 52, "D9E2E5")
    b.box(0, 8, 78.4, 14, 13, .5, "314B5B")
    b.box(0, 7.4, 78.8, 18, 1.0, .8, "FBB421")
    b.box(-46, 23, 58, 4, 13, 4, "4D5962")
    b.box(-46, 36, 58, 6, 3, 6, "C7D8E0")
    b.box(48, 25, 70, 3, 15, 3, "4D5962")
    b.box(48, 40, 70, 5, 4, 5, "F15B2D")
    # Observatory tiers under a snow-capped dome.
    b.box(0, 3, -48, 102, 14, 98, "59646D")
    b.box(0, 17, -48, 84, 7, 80, "8C969B")
    b.box(0, 24, -48, 68, 6, 66, "C6B08B")
    b.box(0, 30, -48, 56, 10, 54, "4C839B")
    b.box(0, 40, -48, 44, 8, 44, "FBB421")
    b.box(0, 48, -48, 32, 6, 32, "FBB421")
    b.box(0, 54, -48, 20, 4, 20, "FFD37A")
    b.box(0, 58, -48, 6, 9, 6, "E4EBEC")
    for s in (-1, 1):
        b.box(s * 34, 8, -86, 6, 18, 1.4, "4C839B")
        b.box(s * 39, 3, 92, 34, 1.0, 1.0, "4D5962")
        b.box(s * 39, 3, 96, 34, 1.0, 1.0, "4D5962")
    b.box(-70, 3, -74, 2.2, 52, 2.2, "4D5962")
    b.box(-70, 42, -74, 9, .8, .9, "FBB421")
    b.box(-70, 55, -74, 5, 5, 5, "F15B2D")
    b.save("AlpineStation")
    b.place("AlpineStation", 0, 8.0, 7000, 1.25)

    # Summit relay masts: choose separated high columns from the generated field.
    picked = []
    for h, x, z in sorted(high_points, reverse=True):
        if all((x - px) ** 2 + (z - pz) ** 2 > 625 ** 2 for _, px, pz in picked):
            picked.append((h, x, z))
        if len(picked) >= 4:
            break
    b.box(0, 0, 0, 12, 3, 12, "8A8E88")
    for sx in (-3.4, 3.4):
        for sz in (-3.4, 3.4):
            b.box(sx, 3, sz, 1.6, 17, 1.6, "4D5962")
    b.box(0, 17, 0, 10, 1.8, 10, "6E756F")
    b.box(0, 18.8, 0, 2.0, 20, 2.0, "C7D8E0")
    b.box(0, 27.0, 0, 9, 0.9, 1.0, "FBB421")
    b.box(0, 31.0, 0, 6, 0.8, 7.4, "F15B2D")
    b.box(0, 39.0, 0, 3.2, 3.6, 3.2, "57D5E0")
    b.save("SummitTower")
    for h, x, z in picked:
        b.place("SummitTower", x, h, z, 1.0)
    print("MOUNTAIN summits", picked)

    # Sub-alpine trees: only on gentle low slopes, never on flat pads or in the corridor.
    trees = 0
    for _ in range(5200):
        if trees >= 390:
            break
        x = rng.uniform(-2600, 2600)
        z = rng.uniform(2750, 11300)
        h = mountain_height(x, z)
        if h < 16 or h > 330 or flat_weight(x, z) > 0.08:
            continue
        # avoid very steep cells
        if abs(mountain_height(x + 35, z) - h) > 85 or abs(mountain_height(x, z + 35) - h) > 85:
            continue
        b.place("Tree" + str(rng.randrange(3)), x, h, z, round(rng.uniform(.7, 1.7) * MAP_SCALE, 2))
        trees += 1
    print("MOUNTAIN trees", trees)

    b.items = [dict(name="MountainTerrain", x=0, y=0, z=0, s=1)] + b.items
    b.items += airport_items()
    return b


# ---------------------------------------------------------------------------
# CITY THEATRE
# ---------------------------------------------------------------------------

WALL_COLORS = ["D8D4C8", "A8ADB0", "6A7C8C", "3D5468", "9E7962", "C6B08B",
               "4E7D8E", "7D8F9A", "BDB8AC", "556D7C"]
WINDOW_COLORS = ["233B4E", "315A72", "4C839B", "233B4E", "FFD37A", "E6F2EE"]
LIT_WINDOWS = ["FFD37A", "FFD37A", "E6F2EE", "FFC166"]
NEON = ["57D5E0", "FBB421", "F15B2D", "8BE9EA"]
ROAD = "3A4652"
PAVING = "8C969B"
PLAZA = "B9B5A9"

CITY_Z0, CITY_Z1, CITY_STEP = -2000.0, 16000.0, 100.0
BASE_ZONES = [(-240, 200, -920, 920), (-240, 200, 13080, 14920)]
SPIRE_ZONE = (-125, 125, 6875, 7125)


def city_half(z):
    return 1000.0 + 3000.0 * math.exp(-((z - 7000.0) / 3500.0) ** 2)


def city_land_half(z):
    return max(900.0, round(city_half(z) / CITY_STEP) * CITY_STEP)


def in_zone(cx, cz, x0, x1, z0, z1, margin=0.0):
    return x0 - margin <= cx <= x1 + margin and z0 - margin <= cz <= z1 + margin


def city_pad_rects(margin=0.0):
    return [(x - 320 - margin, x + 320 + margin, z - 480 - margin, z + 480 + margin)
            for x, z in PAD_CENTERS]


def city_reserved(cx, cz, margin=0.0):
    for x0, x1, z0, z1 in city_pad_rects(margin):
        if x0 <= cx <= x1 and z0 <= cz <= z1:
            return True
    for x0, x1, z0, z1 in BASE_ZONES:
        if x0 - margin <= cx <= x1 + margin and z0 - margin <= cz <= z1 + margin:
            return True
    x0, x1, z0, z1 = SPIRE_ZONE
    return x0 - margin <= cx <= x1 + margin and z0 - margin <= cz <= z1 + margin


def build_city():
    rng = random.Random(SEED + 99)
    b = Builder()
    row_count = int((CITY_Z1 - CITY_Z0) / CITY_STEP)
    pad_rects = city_pad_rects()
    spire = SPIRE_ZONE
    park_blocks = set()
    for iz in range(0, row_count, 5):
        for ix in range(-38, 38, 5):
            if ((ix // 5) * 3 + (iz // 5) * 5) % 7 == 2:
                park_blocks.add((ix, iz))

    # Ground: a block-cut land plate on the shared ocean. Top and plinth are
    # separate non-coplanar layers (top 0.10 m proud) so no z-fighting returns.
    cells = 0
    for iz in range(row_count):
        zc = CITY_Z0 + (iz + 0.5) * CITY_STEP
        half = int(city_land_half(zc))
        b.box(0, -2.5, zc, 2 * half, 10.4, CITY_STEP, "4D5962")
        for ix in range(-half // int(CITY_STEP), half // int(CITY_STEP)):
            cx = (ix + 0.5) * CITY_STEP
            cells += 1
            # top material: reserved plazas, roads, parks, ordinary city blocks
            if city_reserved(cx, zc):
                if any(x0 <= cx <= x1 and z0 <= zc <= z1 for x0, x1, z0, z1 in pad_rects):
                    col = PLAZA
                else:
                    col = PAVING
            elif ix % 5 == 0 or iz % 5 == 0:
                col = ROAD
            elif (ix // 2, iz // 2) in (park_blocks if False else set()):
                col = "589B57"
            elif any(ix0 <= ix <= ix0 + 4 and iz0 <= iz <= iz0 + 4 for ix0, iz0 in park_blocks):
                col = "589B57" if hash01(ix // 2, iz // 2, 4) < .55 else "7CB565"
            else:
                col = PAVING if hash01(ix // 2, iz // 2, 7) < .55 else "A7AEAA"
            b.box(cx, 7.90, zc, CITY_STEP, 0.10, CITY_STEP, col)
    b.save("CityGround")
    print("CITY ground cells", cells)

    # Central civic spire - a strong silhouette visible from every side.
    cx, cz = 0, 7000
    b.box(cx, 8, cz, 132, 20, 132, "59646D")
    b.box(cx, 28, cz, 88, 8, 88, "8C969B")
    b.box(cx, 36, cz, 70, 142, 70, "315A72")
    for k in range(9):
        b.box(cx, 42 + k * 15.0, cz, 74, 3.4, 74, "4C839B" if k % 2 == 0 else "233B4E")
    b.box(cx, 178, cz, 86, 10, 86, "59646D")
    b.box(cx, 188, cz, 46, 55, 46, "4C839B")
    b.box(cx, 243, cz, 58, 6, 58, "FBB421")
    b.box(cx, 249, cz, 24, 14, 24, "FBB421")
    b.box(cx, 263, cz, 5.0, 70, 5.0, "C7D8E0")
    b.box(cx, 330, cz, 10, 5, 10, "F15B2D")
    for sx in (-1, 1):
        b.box(cx + sx * 44, 8, cz, 10, 220, 34, "59646D")
        b.box(cx + sx * 46.5, 32, cz, 3.0, 112, 3.0, "57D5E0")
        b.box(cx, 8, cz + sx * 44, 34, 190, 10, "59646D")
        b.box(cx, 34, cz + sx * 46.5, 3.0, 94, 3.0, "57D5E0")

    # City fabric: skyline clusters, mid-rise blocks and street-level podiums.
    buildings = 0
    for ix in range(-38, 38, 2):
        for iz in range(0, row_count - 1, 2):
            cx = (ix + 1.0) * CITY_STEP
            cz = CITY_Z0 + (iz + 1.0) * CITY_STEP
            # building only where all four cells are on land and none is road/park/reserved
            if not all(abs((ix + dx + 0.5) * CITY_STEP) < city_land_half(CITY_Z0 + (iz + dz + 0.5) * CITY_STEP) - CITY_STEP * 0.8
                       for dx in (0, 1) for dz in (0, 1)):
                continue
            if city_reserved(cx, cz, 20):
                continue
            ix0, iz0 = ix, iz
            is_road = any((ix + dx) % 5 == 0 or (iz + dz) % 5 == 0 for dx in (0, 1) for dz in (0, 1))
            is_park = any(any(pix <= ix + dx <= pix + 4 and piz <= iz + dz <= piz + 4 for pix, piz in park_blocks)
                          for dx in (0, 1) for dz in (0, 1))
            if is_road or is_park or rng.random() > .90:
                continue
            # keep street corridors open on all sides
            w = rng.uniform(58, 86)
            d = rng.uniform(58, 86)
            jx, jz = rng.uniform(-6, 6), rng.uniform(-6, 6)
            bx, bz = cx + jx, cz + jz
            downtown = math.exp(-((cz - 7000.0) / 2500.0) ** 2) * math.exp(-(abs(cx) / 2900.0) ** 2)
            # Two nearer gateway skylines make the city readable from both sortie starts.
            downtown = max(downtown, .82 * math.exp(-((cz - 2900.0) / 720.0) ** 2) * math.exp(-(abs(cx) / 1250.0) ** 2))
            downtown = max(downtown, .82 * math.exp(-((cz - 11100.0) / 720.0) ** 2) * math.exp(-(abs(cx) / 1250.0) ** 2))
            roll = rng.random()
            if roll < .075 + .58 * downtown:
                h = rng.uniform(108, 205 + 65 * downtown)
            elif roll < .46 + .20 * downtown:
                h = rng.uniform(38, 98)
            else:
                h = rng.uniform(15, 38)
            wall = rng.choice(WALL_COLORS)
            b.box(bx, 8, bz, w, h, d, wall)
            floor_gap = 5.2 if h > 40 else 4.4
            bands = max(1, int(h / floor_gap))
            win = rng.choice(WINDOW_COLORS) if rng.random() < .68 else rng.choice(WINDOW_COLORS)
            for band in range(1, bands):
                by = 8 + band * (h / bands) - .65
                if h < 26 and band % 2 == 1 and rng.random() < .55:
                    continue
                b.box(bx, by, bz, w + .55, 1.25, d + .55, win)
            # roof cap + plant room / antenna on taller blocks
            b.box(bx, 8 + h, bz, w * .62, 1.7, d * .62, "59646D")
            if h > 60:
                b.box(bx, 8 + h + 1.7, bz, 3.0, rng.uniform(5, 18), 3.0, "C7D8E0")
            if h > 90 and rng.random() < .50:
                b.box(bx - w * .5 - .45, 12, bz - d * .5 - .45, 1.6, h * .62, 1.6, rng.choice(NEON))
            if h < 38 and rng.random() < .30:
                # corner shop awning / neon slab
                b.box(bx, 8.25, bz + d * .5 + 1.2, w * .72, 1.8, 2.0, rng.choice(NEON))
            buildings += 1
    b.save("CityBuildings")
    print("CITY buildings", buildings)

    # Small street trees in the park blocks.
    trees = 0
    for pix, piz in list(park_blocks):
        for _ in range(4):
            if trees >= 170:
                break
            cx = (pix + rng.uniform(.5, 4.0)) * CITY_STEP
            cz = CITY_Z0 + (piz + rng.uniform(.5, 4.0)) * CITY_STEP
            if city_reserved(cx, cz, 25):
                continue
            if abs(cx) + 35 > city_land_half(cz):
                continue
            b.place("Tree" + str(rng.randrange(3)), cx, 8.0, cz, round(rng.uniform(.45, .9), 2))
            trees += 1
    print("CITY trees", trees)

    b.items = [dict(name="CityGround", x=0, y=0, z=0, s=1),
               dict(name="CityBuildings", x=0, y=0, z=0, s=1)] + b.items
    b.items += airport_items()
    return b


def build_city_v2():
    """Higher-density, more varied second-generation city layout."""
    rng = random.Random(SEED + 199)
    b = Builder()
    row_count = int((CITY_Z1 - CITY_Z0) / CITY_STEP)
    pad_rects = city_pad_rects()
    park_blocks = set()
    for iz in range(0, row_count, 5):
        for ix in range(-38, 38, 5):
            if ((ix // 5) * 3 + (iz // 5) * 5) % 7 == 2:
                park_blocks.add((ix, iz))
    park_pools = set()
    for pix, piz in park_blocks:
        for dx, dz in [(1, 2), (2, 2), (2, 1), (3, 2), (2, 3)]:
            park_pools.add((pix + dx, piz + dz))

    def in_park(ix, iz):
        return any(pix <= ix <= pix + 4 and piz <= iz <= piz + 4 for pix, piz in park_blocks)

    cells = 0
    for iz in range(row_count):
        zc = CITY_Z0 + (iz + 0.5) * CITY_STEP
        half = int(city_land_half(zc))
        b.box(0, -2.5, zc, 2 * half, 10.4, CITY_STEP, "4D5962")
        for ix in range(-half // int(CITY_STEP), half // int(CITY_STEP)):
            cx = (ix + 0.5) * CITY_STEP
            cells += 1
            if city_reserved(cx, zc):
                if any(x0 <= cx <= x1 and z0 <= zc <= z1 for x0, x1, z0, z1 in pad_rects):
                    col = PLAZA
                else:
                    col = PAVING
            elif ix % 5 == 0 or iz % 5 == 0:
                col = ROAD
            elif (ix, iz) in park_pools:
                col = "3F8FA6" if (ix + iz) % 2 else "4BAFC6"
            elif in_park(ix, iz):
                col = "589B57" if hash01(ix // 2, iz // 2, 4) < .55 else "7CB565"
            else:
                col = PAVING if hash01(ix // 2, iz // 2, 7) < .55 else "A7AEAA"
            b.box(cx, 7.90, zc, CITY_STEP, 0.10, CITY_STEP, col)
    # Twin harbor piers extend from the central east/west waterfront.
    for side in (-1, 1):
        px = side * 4180
        b.box(px, -2.5, 7000, 360, 10.4, 520, "4D5962")
        b.box(px, 7.90, 7000, 360, .10, 520, "7D8F9A")
        b.box(px, 8.0, 6756, 330, 2.0, 18, "B9B5A9")
        b.box(px, 8.0, 7244, 330, 2.0, 18, "B9B5A9")
    b.save("CityGround")
    print("CITY2 ground cells", cells)

    # Central civic spire with additional observation rings and glowing fins.
    cx, cz = 0, 7000
    b.box(cx, 8, cz, 148, 20, 148, "59646D")
    b.box(cx, 28, cz, 104, 6, 104, "8C969B")
    b.box(cx, 34, cz, 80, 132, 80, "315A72")
    for k in range(8):
        b.box(cx, 42 + k * 15.0, cz, 84, 3.4, 84, "4C839B" if k % 2 == 0 else "233B4E")
    b.box(cx, 166, cz, 104, 8, 104, "59646D")
    b.box(cx, 174, cz, 114, 2.4, 114, "FBB421")
    b.box(cx, 176, cz, 76, 8, 76, "8C969B")
    b.box(cx, 184, cz, 52, 46, 52, "4C839B")
    for k in range(3):
        b.box(cx, 190 + k * 12, cz, 56, 2.8, 56, "233B4E" if k % 2 == 0 else "57D5E0")
    b.box(cx, 230, cz, 64, 6, 64, "FBB421")
    b.box(cx, 236, cz, 28, 14, 28, "FBB421")
    b.box(cx, 250, cz, 5.0, 76, 5.0, "C7D8E0")
    b.box(cx, 313, cz, 10, 5, 10, "F15B2D")
    for sx in (-1, 1):
        b.box(cx + sx * 47, 8, cz, 12, 214, 36, "59646D")
        b.box(cx + sx * 50, 30, cz, 3.0, 118, 3.0, "57D5E0")
        b.box(cx, 8, cz + sx * 47, 36, 190, 12, "59646D")
        b.box(cx, 32, cz + sx * 50, 3.0, 100, 3.0, "57D5E0")
        # four illuminated approach pylons at the spire base
        b.box(cx + sx * 66, 8, cz + sx * 66, 6, 24, 6, "59646D")
        b.box(cx + sx * 66, 32, cz + sx * 66, 10, 4, 10, "FBB421")

    def add_tier(x0, y0, z0, ww, dd, hh, wallc, winc):
        b.box(x0, y0, z0, ww, hh, dd, wallc)
        bands = max(1, int(hh / (5.2 if hh > 27 else 4.4)))
        for band in range(1, bands):
            by = y0 + band * (hh / bands) - .65
            if hh < 27 and band % 2 == 1 and rng.random() < .5:
                continue
            b.box(x0, by, z0, ww + .55, 1.25, dd + .55, winc)

    buildings = 0
    for ix in range(-38, 38):
        for iz in range(0, row_count):
            cx = (ix + .5) * CITY_STEP
            cz = CITY_Z0 + (iz + .5) * CITY_STEP
            if abs(cx) + 68 > city_land_half(cz):
                continue
            if city_reserved(cx, cz, 10) or ix % 5 == 0 or iz % 5 == 0 or in_park(ix, iz):
                continue
            downtown = .82 * math.exp(-((cz - 2900.0) / 760.0) ** 2) * math.exp(-(abs(cx) / 1280.0) ** 2)
            downtown = max(downtown, .82 * math.exp(-((cz - 11100.0) / 760.0) ** 2) * math.exp(-(abs(cx) / 1280.0) ** 2))
            downtown = max(downtown, math.exp(-((cz - 7000.0) / 2600.0) ** 2) * math.exp(-(abs(cx) / 2900.0) ** 2))
            if rng.random() > .18 + .10 * downtown:
                continue
            w = rng.uniform(56, 82)
            d = rng.uniform(56, 82)
            bx = cx + rng.uniform(-5, 5)
            bz = cz + rng.uniform(-5, 5)
            roll = rng.random()
            if roll < .08 + .62 * downtown:
                h = rng.uniform(105, 190 + 80 * downtown)
            elif roll < .48 + .20 * downtown:
                h = rng.uniform(38, 98)
            else:
                h = rng.uniform(16, 38)
            wall = rng.choice(WALL_COLORS)
            win = rng.choice(WINDOW_COLORS)
            if h > 72:
                h1, h2 = h * .60, h * .24
                h3 = h - h1 - h2
                # retail podium + double ribbon shopfront
                b.box(bx, 8, bz, w + 11, 8.4, d + 11, "59646D")
                b.box(bx, 9.0, bz, w + 11.7, 2.2, d + 11.7, "233B4E" if rng.random() < .55 else "315A72")
                b.box(bx, 13.0, bz, w + 11.6, .7, d + 11.6, rng.choice(NEON))
                add_tier(bx, 8, bz, w, d, h1, wall, win)
                add_tier(bx, 8 + h1, bz, w * .79, d * .79, h2, rng.choice(WALL_COLORS), win)
                b.box(bx, 8 + h1 + h2, bz, w * .56, h3, d * .56, "59646D")
                crown_y = 8 + h1 + h2
                b.box(bx, crown_y + h3 - 1.8, bz, w * .56 + .6, 1.5, d * .56 + .6, rng.choice(["FBB421", "57D5E0", "C7D8E0"]))
                roof_y = 8 + h
                b.box(bx, roof_y, bz, w * .43, 2.2, d * .43, "8C969B")
                if h > 115:
                    b.box(bx, roof_y + 2.2, bz, 2.4, rng.uniform(12, 30), 2.4, "C7D8E0")
                    b.box(bx, roof_y + 34.5, bz, 5.0, 4.0, 5.0, "F15B2D")
                if rng.random() < .55:
                    b.box(bx - w * .5 - .6, 16, bz - d * .5 - .6, 2.0, h * .50, 2.0, rng.choice(NEON))
                if rng.random() < .48:
                    b.box(bx + w * .5 + .6, 18, bz + d * .5 + .6, 2.0, h1 * .60, 2.0, rng.choice(NEON))
            else:
                add_tier(bx, 8, bz, w, d, h, wall, win)
                roof_y = 8 + h
                b.box(bx, roof_y, bz, w * .60, 1.7, d * .60, "59646D")
                if h > 25:
                    b.box(bx + w * .22, roof_y + 1.7, bz - d * .18, w * .26, 3.4, d * .25, "8C969B")
                if h < 32 and rng.random() < .35:
                    b.box(bx, 8.25, bz + d * .5 + 1.4, w * .72, 1.8, 2.2, rng.choice(NEON))
            # Rooftop billboards on a subset of mid-rise roofs.
            roof_y = 8 + h
            if 30 < h < 125 and rng.random() < .17:
                pw = min(w * .78, 34)
                pcol = rng.choice(NEON + ["E6F2EE", "FFD37A"])
                b.box(bx, roof_y + 1.0, bz, pw, 11.0, 1.6, pcol)
                b.box(bx, roof_y + 3.0, bz - 1.0, pw - 5.0, 5.4, .5, "233B4E")
                b.box(bx, roof_y + 3.0, bz + 1.0, pw - 5.0, 5.4, .5, "233B4E")
                b.box(bx - pw * .3, roof_y, bz, 2.0, 2.0, 4.0, "59646D")
                b.box(bx + pw * .3, roof_y, bz, 2.0, 2.0, 4.0, "59646D")
            buildings += 1

    # Harbor: four gantry cranes, container stacks and small customs sheds.
    for side in (-1, 1):
        px = side * 4180
        for row in range(4):
            for col in range(2):
                if rng.random() < .25:
                    continue
                hx = px + side * (-120 + col * 46)
                hz = 6800 + row * 124
                stack = rng.choice([1, 1, 2])
                for s in range(stack):
                    b.box(hx, 8.0 + s * 6.0, hz, 30, 5.5, 62, rng.choice(["F15B2D", "3279BE", "FBB421", "789399", "4C839B", "C84038"]))
        for cz2 in (6810, 7190):
            gx = px + side * 84
            for sx in (-15, 15):
                for sz in (-18, 18):
                    b.box(gx + sx, 8, cz2 + sz, 4.0, 43, 4.0, "FBB421")
            b.box(gx, 51, cz2, 47, 5, 45, "FBB421")
            b.box(gx + side * 62, 52, cz2, 108, 4, 8, "F15B2D")
            b.box(gx + side * 4, 57, cz2, 18, 8, 20, "57D5E0")
            b.box(gx + side * 105, 27, cz2, 1.6, 50, 1.6, "4D5962")
            b.box(gx + side * 105, 22, cz2, 12, 10, 30, rng.choice(["3279BE", "FBB421"]))
    b.save("CityBuildings")
    print("CITY2 buildings", buildings)

    trees = 0
    for pix, piz in sorted(park_blocks):
        for _ in range(7):
            if trees >= 240:
                break
            cx = (pix + rng.uniform(.4, 4.6)) * CITY_STEP
            cz = CITY_Z0 + (piz + rng.uniform(.4, 4.6)) * CITY_STEP
            ix, iz = int(math.floor(cx / CITY_STEP)), int(math.floor((cz - CITY_Z0) / CITY_STEP))
            if (ix, iz) in park_pools or city_reserved(cx, cz, 25) or abs(cx) + 35 > city_land_half(cz):
                continue
            b.place("Tree" + str(rng.randrange(3)), cx, 8.0, cz, round(rng.uniform(.45, .95), 2))
            trees += 1
    print("CITY2 trees", trees)

    b.items = [dict(name="CityGround", x=0, y=0, z=0, s=1),
               dict(name="CityBuildings", x=0, y=0, z=0, s=1)] + b.items
    b.items += airport_items()
    return b


def build_city_v3():
    """Quarter-area city: 50 m ground cells over the half-size footprint while
    towers keep their original footprint/height. Buildings occupy a 100 m lot
    lattice with reserved airport/pad/spire zones so every model stays intact."""
    rng = random.Random(SEED + 299)
    b = Builder()
    STEP = 50.0
    z0 = map_z(CITY_Z0)
    z1 = map_z(CITY_Z1)
    row_count = int(round((z1 - z0) / STEP))

    def new_half(z):
        return city_half(CENTER_Z + (z - CENTER_Z) / MAP_SCALE) * MAP_SCALE
    def land_half(z):
        return max(450.0, round(new_half(z) / STEP) * STEP)

    # City pads only host a pump; keep their reserved paving compact. Main base
    # aprons keep their original footprint so the fixed-size airport kit fits.
    pad_rects = [(x - 160, x + 160, z - 240, z + 240) for x, z in PAD_CENTERS]
    base_zones = [(-240, 200, map_z(0) - 920, map_z(0) + 920),
                  (-240, 200, map_z(14000) - 920, map_z(14000) + 920)]
    spire_zone = (-125, 125, 6875, 7125)

    def reserved(cx, cz, margin=0.0):
        for x0, x1, z0, z1 in pad_rects:
            if x0 - margin <= cx <= x1 + margin and z0 - margin <= cz <= z1 + margin:
                return True
        for x0, x1, z0, z1 in base_zones:
            if x0 - margin <= cx <= x1 + margin and z0 - margin <= cz <= z1 + margin:
                return True
        x0, x1, z0, z1 = spire_zone
        return x0 - margin <= cx <= x1 + margin and z0 - margin <= cz <= z1 + margin

    park_blocks = set()
    for iz in range(0, row_count, 5):
        for ix in range(-38, 38, 5):
            if ((ix // 5) * 3 + (iz // 5) * 5) % 7 == 2:
                park_blocks.add((ix, iz))
    park_pools = set()
    for pix, piz in park_blocks:
        for dx, dz in [(1, 2), (2, 2), (2, 1), (3, 2), (2, 3)]:
            park_pools.add((pix + dx, piz + dz))

    def in_park(ix, iz):
        return any(pix <= ix <= pix + 4 and piz <= iz <= piz + 4 for pix, piz in park_blocks)

    cells = 0
    for iz in range(row_count):
        zc = z0 + (iz + 0.5) * STEP
        half = int(land_half(zc))
        b.box(0, -2.5, zc, 2 * half, 10.4, STEP, "4D5962")
        for ix in range(-half // int(STEP), half // int(STEP)):
            cx = (ix + 0.5) * STEP
            cells += 1
            if reserved(cx, zc):
                if any(x0 <= cx <= x1 and z0 <= zc <= z1 for x0, x1, z0, z1 in pad_rects):
                    col = PLAZA
                else:
                    col = PAVING
            elif ix % 5 == 0 or iz % 5 == 0:
                col = ROAD
            elif (ix, iz) in park_pools:
                col = "3F8FA6" if (ix + iz) % 2 else "4BAFC6"
            elif in_park(ix, iz):
                col = "589B57" if hash01(ix // 2, iz // 2, 4) < .55 else "7CB565"
            else:
                col = PAVING if hash01(ix // 2, iz // 2, 7) < .55 else "A7AEAA"
            b.box(cx, 7.90, zc, STEP, 0.10, STEP, col)
    # Harbor piers sit on the scaled shoreline and keep their old structure size.
    for side in (-1, 1):
        px = side * (new_half(CENTER_Z) + 180)
        b.box(px, -2.5, 7000, 360, 10.4, 520, "4D5962")
        b.box(px, 7.90, 7000, 360, .10, 520, "7D8F9A")
        b.box(px, 8.0, 6756, 330, 2.0, 18, "B9B5A9")
        b.box(px, 8.0, 7244, 330, 2.0, 18, "B9B5A9")
    b.save("CityGround")
    print("CITY3 ground cells", cells)

    # Central spire, unchanged dimensions, stays the visual pivot.
    cx, cz = 0, CENTER_Z
    b.box(cx, 8, cz, 148, 20, 148, "59646D")
    b.box(cx, 28, cz, 104, 6, 104, "8C969B")
    b.box(cx, 34, cz, 80, 132, 80, "315A72")
    for k in range(8):
        b.box(cx, 42 + k * 15.0, cz, 84, 3.4, 84, "4C839B" if k % 2 == 0 else "233B4E")
    b.box(cx, 166, cz, 104, 8, 104, "59646D")
    b.box(cx, 174, cz, 114, 2.4, 114, "FBB421")
    b.box(cx, 176, cz, 76, 8, 76, "8C969B")
    b.box(cx, 184, cz, 52, 46, 52, "4C839B")
    for k in range(3):
        b.box(cx, 190 + k * 12, cz, 56, 2.8, 56, "233B4E" if k % 2 == 0 else "57D5E0")
    b.box(cx, 230, cz, 64, 6, 64, "FBB421")
    b.box(cx, 236, cz, 28, 14, 28, "FBB421")
    b.box(cx, 250, cz, 5.0, 76, 5.0, "C7D8E0")
    b.box(cx, 313, cz, 10, 5, 10, "F15B2D")
    for sxm in (-1, 1):
        b.box(cx + sxm * 47, 8, cz, 12, 214, 36, "59646D")
        b.box(cx + sxm * 50, 30, cz, 3.0, 118, 3.0, "57D5E0")
        b.box(cx, 8, cz + sxm * 47, 36, 190, 12, "59646D")
        b.box(cx, 32, cz + sxm * 50, 3.0, 100, 3.0, "57D5E0")
        b.box(cx + sxm * 66, 8, cz + sxm * 66, 6, 24, 6, "59646D")
        b.box(cx + sxm * 66, 32, cz + sxm * 66, 10, 4, 10, "FBB421")

    def add_tier(x0, y0, z0, ww, dd, hh, wallc, winc):
        b.box(x0, y0, z0, ww, hh, dd, wallc)
        bands = max(1, int(hh / (5.2 if hh > 27 else 4.4)))
        for band in range(1, bands):
            by = y0 + band * (hh / bands) - .65
            if hh < 27 and band % 2 == 1 and rng.random() < .5:
                continue
            b.box(x0, by, z0, ww + .55, 1.25, dd + .55, winc)

    def lot_ok(cx, cz):
        # Footprints are 56..93 m wide; the 200 m block interior hosts two
        # lots per axis at 50/150 m from the road edge (100 m pitch).
        if abs(cx) + 55 > min(land_half(cz - 50), land_half(cz + 50)):
            return False
        if reserved(cx, cz, 55):
            return False
        ix0 = int(math.floor((cx - 47) / STEP))
        ix1 = int(math.floor((cx + 47) / STEP))
        iz0 = int(math.floor((cz - 47 - z0) / STEP))
        iz1 = int(math.floor((cz + 47 - z0) / STEP))
        for tx in range(ix0, ix1 + 1):
            for tz in range(iz0, iz1 + 1):
                if tx % 5 == 0 or tz % 5 == 0 or in_park(tx, tz):
                    return False
        return True

    buildings = 0
    for block_x in range(-40, 40, 5):
        for block_z in range(0, row_count, 5):
            for offx in (2, 4):
                for offz in (2, 4):
                    cx = (block_x + offx) * STEP
                    cz = z0 + (block_z + offz) * STEP
                    if not lot_ok(cx, cz):
                        continue
                    downtown = .82 * math.exp(-((cz - map_z(2900)) / 380.0) ** 2) * math.exp(-(abs(cx) / 640.0) ** 2)
                    downtown = max(downtown, .82 * math.exp(-((cz - map_z(11100)) / 380.0) ** 2) * math.exp(-(abs(cx) / 640.0) ** 2))
                    downtown = max(downtown, math.exp(-((cz - 7000.0) / 1300.0) ** 2) * math.exp(-(abs(cx) / 1450.0) ** 2))
                    if rng.random() > .22 + .30 * downtown:
                        continue
                    w = rng.uniform(56, 82)
                    d = rng.uniform(56, 82)
                    bx = cx + rng.uniform(-2, 2)
                    bz = cz + rng.uniform(-2, 2)
                    roll = rng.random()
                    if roll < .08 + .62 * downtown:
                        h = rng.uniform(105, 190 + 80 * downtown)
                    elif roll < .48 + .20 * downtown:
                        h = rng.uniform(38, 98)
                    else:
                        h = rng.uniform(16, 38)
                    wall = rng.choice(WALL_COLORS)
                    win = rng.choice(WINDOW_COLORS)
                    if h > 72:
                        h1, h2 = h * .60, h * .24
                        h3 = h - h1 - h2
                        b.box(bx, 8, bz, w + 11, 8.4, d + 11, "59646D")
                        b.box(bx, 9.0, bz, w + 11.7, 2.2, d + 11.7, "233B4E" if rng.random() < .55 else "315A72")
                        b.box(bx, 13.0, bz, w + 11.6, .7, d + 11.6, rng.choice(NEON))
                        add_tier(bx, 8, bz, w, d, h1, wall, win)
                        add_tier(bx, 8 + h1, bz, w * .79, d * .79, h2, rng.choice(WALL_COLORS), win)
                        b.box(bx, 8 + h1 + h2, bz, w * .56, h3, d * .56, "59646D")
                        crown_y = 8 + h1 + h2
                        b.box(bx, crown_y + h3 - 1.8, bz, w * .56 + .6, 1.5, d * .56 + .6, rng.choice(["FBB421", "57D5E0", "C7D8E0"]))
                        roof_y = 8 + h
                        b.box(bx, roof_y, bz, w * .43, 2.2, d * .43, "8C969B")
                        if h > 115:
                            b.box(bx, roof_y + 2.2, bz, 2.4, rng.uniform(12, 30), 2.4, "C7D8E0")
                            b.box(bx, roof_y + 34.5, bz, 5.0, 4.0, 5.0, "F15B2D")
                        if rng.random() < .55:
                            b.box(bx - w * .5 - .6, 16, bz - d * .5 - .6, 2.0, h * .50, 2.0, rng.choice(NEON))
                        if rng.random() < .48:
                            b.box(bx + w * .5 + .6, 18, bz + d * .5 + .6, 2.0, h1 * .60, 2.0, rng.choice(NEON))
                    else:
                        add_tier(bx, 8, bz, w, d, h, wall, win)
                        roof_y = 8 + h
                        b.box(bx, roof_y, bz, w * .60, 1.7, d * .60, "59646D")
                        if h > 25:
                            b.box(bx + w * .22, roof_y + 1.7, bz - d * .18, w * .26, 3.4, d * .25, "8C969B")
                        if h < 32 and rng.random() < .35:
                            b.box(bx, 8.25, bz + d * .5 + 1.4, w * .72, 1.8, 2.2, rng.choice(NEON))
                    roof_y = 8 + h
                    if 30 < h < 125 and rng.random() < .17:
                        pw = min(w * .78, 34)
                        pcol = rng.choice(NEON + ["E6F2EE", "FFD37A"])
                        b.box(bx, roof_y + 1.0, bz, pw, 11.0, 1.6, pcol)
                        b.box(bx, roof_y + 3.0, bz - 1.0, pw - 5.0, 5.4, .5, "233B4E")
                        b.box(bx, roof_y + 3.0, bz + 1.0, pw - 5.0, 5.4, .5, "233B4E")
                        b.box(bx - pw * .3, roof_y, bz, 2.0, 2.0, 4.0, "59646D")
                        b.box(bx + pw * .3, roof_y, bz, 2.0, 2.0, 4.0, "59646D")
                    buildings += 1

    # Harbor: same cranes/container stacks with fixed model sizes at new piers.
    for side in (-1, 1):
        px = side * (new_half(CENTER_Z) + 180)
        for row in range(4):
            for col in range(2):
                if rng.random() < .25:
                    continue
                hx = px + side * (-120 + col * 46)
                hz = 6800 + row * 124
                stack = rng.choice([1, 1, 2])
                for s in range(stack):
                    b.box(hx, 8.0 + s * 6.0, hz, 30, 5.5, 62, rng.choice(["F15B2D", "3279BE", "FBB421", "789399", "4C839B", "C84038"]))
        for cz2 in (6810, 7190):
            gx = px + side * 84
            for sxm in (-15, 15):
                for szm in (-18, 18):
                    b.box(gx + sxm, 8, cz2 + szm, 4.0, 43, 4.0, "FBB421")
            b.box(gx, 51, cz2, 47, 5, 45, "FBB421")
            b.box(gx + side * 62, 52, cz2, 108, 4, 8, "F15B2D")
            b.box(gx + side * 4, 57, cz2, 18, 8, 20, "57D5E0")
            b.box(gx + side * 105, 27, cz2, 1.6, 50, 1.6, "4D5962")
            b.box(gx + side * 105, 22, cz2, 12, 10, 30, rng.choice(["3279BE", "FBB421"]))
    b.save("CityBuildings")
    print("CITY3 buildings", buildings)

    trees = 0
    for pix, piz in sorted(park_blocks):
        for _ in range(7):
            if trees >= 240:
                break
            cx = (pix + rng.uniform(.4, 4.6)) * STEP
            cz = z0 + (piz + rng.uniform(.4, 4.6)) * STEP
            ix, iz = int(math.floor(cx / STEP)), int(math.floor((cz - z0) / STEP))
            if (ix, iz) in park_pools or reserved(cx, cz, 25.0) or abs(cx) + 35 > land_half(cz):
                continue
            b.place("Tree" + str(rng.randrange(3)), cx, 8.0, cz, round(rng.uniform(.45, .95) * MAP_SCALE, 2))
            trees += 1
    print("CITY3 trees", trees)

    b.items = [dict(name="CityGround", x=0, y=0, z=0, s=1),
               dict(name="CityBuildings", x=0, y=0, z=0, s=1)] + b.items
    b.items += airport_items()
    return b


def finish_map(builder, name):
    bpy.ops.object.select_all(action="SELECT")
    fbx = ASSETS / (name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=str(fbx), object_types={"MESH"},
                             bake_space_transform=True, apply_scale_options="FBX_SCALE_UNITS",
                             bake_anim=False)
    with open(ASSETS / (name + ".json"), "w", encoding="utf-8") as f:
        json.dump(dict(items=builder.items), f, separators=(",", ":"))
    # Keep a real Blender source file with all generated geometry.
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / (name + ".blend")))
    print("WROTE", fbx, "items", len(builder.items))


def main():
    ASSETS.mkdir(parents=True, exist_ok=True)
    mountain = build_mountain()
    finish_map(mountain, "Mountain")
    city = build_city_v3()
    finish_map(city, "City")
    print("NEW_MAPS_BLENDER_OK")


if __name__ == "__main__":
    main()
