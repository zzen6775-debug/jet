"""Detailed low-poly JET aviator.

Blender authors one rigid mesh per joint pivot.  The companion PilotBuild.cs
Editor script imports the FBX, rebuilds the hierarchy from Pilot.json and
saves Resources/Pilot.prefab.  Character space is Unity-style (+Z forward,
+Y up, +X right); the FBX vertex helper mirrors into Blender so the standard
FBX axes conversion lands back in character space in Unity.
"""
import bpy, math, json
from pathlib import Path
from mathutils import Vector, Euler

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
OUT = ROOT / "Assets" / "Flight" / "Pilot"
FBX = OUT / "Pilot.fbx"
LAYOUT = OUT / "Pilot.json"
BLEND = HERE / "pilot_v2.blend"
PREVIEW = HERE / "preview"
OUT.mkdir(parents=True, exist_ok=True)
PREVIEW.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

# Shared visual language with the existing aircraft / islands.
INK = "13283A"; SUIT_DARK = "183A55"; SUIT = "315573"; TEAL = "157E97"
CYAN = "8BE9EA"; SLATE = "35495A"; STEEL = "789399"; PALE = "DAE6DC"
WHITE = "EDF2EC"; CREAM = "FFF8DF"; GOLD = "FBB421"; ORANGE = "F15B2D"
RED = "C84038"; LIGHTBLUE = "3279BE"; GLASS = "0C1A27"; RUBBER = "090F15"

mats = {}
palette = [INK, SUIT_DARK, SUIT, TEAL, CYAN, SLATE, STEEL, PALE, WHITE, CREAM,
           GOLD, ORANGE, RED, LIGHTBLUE, GLASS, RUBBER]
for h in palette:
    m = bpy.data.materials.new("Pilot_" + h)
    m.use_nodes = True
    c = [(int(h[i:i+2], 16) / 255.0) ** 2.2 for i in (0, 2, 4)] + [1.0]
    m.diffuse_color = [int(h[i:i+2], 16) / 255.0 for i in (0, 2, 4)] + [1.0]
    bs = m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value = c
    bs.inputs["Roughness"].default_value = 0.42 if h not in (GLASS,) else 0.18
    if h == GLASS:
        bs.inputs["Roughness"].default_value = 0.12
    mats[h] = m


class Part:
    def __init__(self, name, parent, pivot):
        self.name = name
        self.parent = parent
        self.pivot = Vector(pivot)
        self.verts = []
        self.faces = []
        self.colors = []

    def add_mesh(self, verts, faces, colors):
        base = len(self.verts)
        self.verts.extend(tuple(v) for v in verts)
        if isinstance(colors, str):
            colors = [colors] * len(faces)
        for f, c in zip(faces, colors):
            self.faces.append(tuple(base + i for i in f))
            self.colors.append(c)


parts = {}
order = []


def part(name, parent=None, pivot=(0, 0, 0)):
    p = Part(name, parent, pivot)
    parts[name] = p
    order.append(name)
    return p


def rot_verts(corners, center, rot):
    if not rot:
        return corners
    e = Euler([math.radians(a) for a in rot], "XYZ")
    r = e.to_matrix()
    c = Vector(center)
    return [tuple(c + r @ (Vector(v) - c)) for v in corners]


def add_box(p, center, size, col, rot=None):
    cx, cy, cz = center
    sx, sy, sz = [s * 0.5 for s in size]
    # Same vertex order / winding as ArtSource/Archipelago/islands.py.
    vs = [(cx - sx, cy - sy, cz - sz), (cx + sx, cy - sy, cz - sz),
          (cx + sx, cy + sy, cz - sz), (cx - sx, cy + sy, cz - sz),
          (cx - sx, cy - sy, cz + sz), (cx + sx, cy - sy, cz + sz),
          (cx + sx, cy + sy, cz + sz), (cx - sx, cy + sy, cz + sz)]
    vs = rot_verts(vs, center, rot)
    fs = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1),
          (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    p.add_mesh(vs, fs, col)


def add_loft(p, rings, cols, n=12, caps=True):
    """Rings are (y, cx, cz, rx, rz) along Y, each a rounded cross-section."""
    vs = []
    fs = []
    cs = []
    for (y, cx, cz, rx, rz) in rings:
        for j in range(n):
            a = 2 * math.pi * j / n
            vs.append((cx + rx * math.cos(a), y, cz + rz * math.sin(a)))
    for i in range(len(rings) - 1):
        for j in range(n):
            a = i * n + j
            b = i * n + (j + 1) % n
            c = (i + 1) * n + (j + 1) % n
            d = (i + 1) * n + j
            fs.append((a, b, c, d))
            cs.append(cols[i] if isinstance(cols, (list, tuple)) else cols)
    if caps:
        bi = len(vs); y, cx, cz, rx, rz = rings[0]
        vs.append((cx, y, cz))
        ti = len(vs); y, cx, cz, rx, rz = rings[-1]
        vs.append((cx, y, cz))
        first = cols[0] if isinstance(cols, (list, tuple)) else cols
        last = cols[-1] if isinstance(cols, (list, tuple)) else cols
        for j in range(n):
            fs.append((bi, (j + 1) % n, j)); cs.append(first)
            fs.append((ti, (len(rings) - 1) * n + j, (len(rings) - 1) * n + (j + 1) % n)); cs.append(last)
    p.add_mesh(vs, fs, cs)


def add_ellipsoid(p, center, radii, col, lat0=-89, lat1=89, nlat=8, naz=14):
    cx, cy, cz = center
    rx, ry, rz = radii
    vs = []
    fs = []
    for i in range(nlat + 1):
        lat = math.radians(lat0 + (lat1 - lat0) * i / nlat)
        for j in range(naz):
            az = 2 * math.pi * j / naz
            vs.append((cx + rx * math.cos(lat) * math.sin(az),
                       cy + ry * math.sin(lat),
                       cz + rz * math.cos(lat) * math.cos(az)))
    for i in range(nlat):
        for j in range(naz):
            a = i * naz + j; b = i * naz + (j + 1) % naz
            c = (i + 1) * naz + (j + 1) % naz; d = (i + 1) * naz + j
            fs.append((a, b, c, d))
    bi = len(vs); vs.append((cx, cy + ry * math.sin(math.radians(lat0)), cz))
    ti = len(vs); vs.append((cx, cy + ry * math.sin(math.radians(lat1)), cz))
    for j in range(naz):
        fs.append((bi, (j + 1) % naz, j))
        fs.append((ti, nlat * naz + j, nlat * naz + (j + 1) % naz))
    p.add_mesh(vs, fs, col)


def add_ellipsoid_patch(p, center, radii, lat0, lat1, az0, az1, col, nlat=4, naz=8, thick=.005):
    """A closed, slightly proud curved slab on an ellipsoid (visor, mask, panels)."""
    cx, cy, cz = center
    rx, ry, rz = radii
    def pt(lat, az, off):
        la, aa = math.radians(lat), math.radians(az)
        return (cx + (rx + off) * math.cos(la) * math.sin(aa),
                cy + (ry + off) * math.sin(la),
                cz + (rz + off) * math.cos(la) * math.cos(aa))
    vs = []
    for i in range(nlat + 1):
        for j in range(naz + 1):
            lat = lat0 + (lat1 - lat0) * i / nlat
            az = az0 + (az1 - az0) * j / naz
            vs.append(pt(lat, az, thick))
    inner_base = len(vs)
    for i in range(nlat + 1):
        for j in range(naz + 1):
            lat = lat0 + (lat1 - lat0) * i / nlat
            az = az0 + (az1 - az0) * j / naz
            vs.append(pt(lat, az, .0007))
    fs = []
    def idx(i, j, inner=False):
        return (inner_base if inner else 0) + i * (naz + 1) + j
    for i in range(nlat):
        for j in range(naz):
            fs.append((idx(i, j), idx(i, j + 1), idx(i + 1, j + 1), idx(i + 1, j)))
            fs.append((idx(i + 1, j, True), idx(i + 1, j + 1, True), idx(i, j + 1, True), idx(i, j, True)))
    # perimeter side walls
    for j in range(naz):
        for i, outer in ((0, 0), (nlat, 1)):
            a, b = idx(i, j), idx(i, j + 1)
            ai, bi = idx(i, j, True), idx(i, j + 1, True)
            fs.append((a, ai, bi, b))
    for i in range(nlat):
        for j in (0, naz):
            a, b = idx(i, j), idx(i + 1, j)
            ai, bi = idx(i, j, True), idx(i + 1, j, True)
            fs.append((a, b, bi, ai))
    p.add_mesh(vs, fs, col)


def add_tube(p, a, b, r0, r1, col, n=8, caps=True, col1=None):
    a = Vector(a); b = Vector(b); axis = (b - a)
    if axis.length < 1e-6:
        return
    axis.normalize()
    helper = Vector((0, 1, 0)) if abs(axis.y) < .9 else Vector((1, 0, 0))
    u = axis.cross(helper).normalized()
    w = axis.cross(u).normalized()
    vs = []
    for k, (c, r) in enumerate(((a, r0), (b, r1))):
        for j in range(n):
            ang = 2 * math.pi * j / n
            vs.append(tuple(c + u * (math.cos(ang) * r) + w * (math.sin(ang) * r)))
    fs = []
    for j in range(n):
        fs.append((j, n + j, n + (j + 1) % n, (j + 1) % n))
    if caps:
        ci = len(vs); vs.append(tuple(a)); di = len(vs); vs.append(tuple(b))
        for j in range(n):
            fs.append((ci, j, (j + 1) % n))
            fs.append((di, n + (j + 1) % n, n + j))
    p.add_mesh(vs, fs, col)


# ---------------------------------------------------------------------------
# Character pivots (Unity-space heights: sole Y=0, helmet top < 1.90 m)
# ---------------------------------------------------------------------------
SPINE = Vector((0, .94, 0))
HEAD = Vector((0, 1.50, .0))
ARM_X = .285
ARM_Y = 1.425
ELBOW_Y = 1.155
WRIST_Y = .905
HIP_Y = .94; KNEE_Y = .535; ANKLE_Y = .14

root = part("PilotModel")
spine = part("Spine", "PilotModel", SPINE)
torso = part("Torso", "Spine", SPINE)
head = part("Head", "Spine", HEAD)

# ---------------------------------------------------------------------------
# Torso: tailored flight jacket, vest, harness, belt, pouches, back pack
# ---------------------------------------------------------------------------
add_loft(torso, [
    (.918, 0, 0, .163, .112), (.972, 0, 0, .170, .117),
    (1.045, 0, .003, .161, .112), (1.15, 0, .005, .184, .122),
    (1.28, 0, .004, .200, .132), (1.39, 0, .003, .205, .134),
    (1.46, 0, .002, .190, .122), (1.50, 0, 0, .152, .105),
    (1.535, 0, 0, .117, .094),
], [SUIT, SUIT, SUIT, SUIT, SUIT, SUIT, SUIT_DARK, SUIT_DARK], n=16)
# Dark survival vest, intentionally a slightly proud second shell.
add_loft(torso, [
    (1.175, 0, .003, .188, .128), (1.21, 0, .005, .207, .139),
    (1.34, 0, .006, .213, .141), (1.405, 0, .003, .211, .135),
], [SUIT_DARK, SUIT_DARK, SUIT_DARK], n=16)
# Soft raised collar with cream lining peeking under the helmet.
add_loft(torso, [
    (1.485, 0, .002, .156, .113), (1.53, 0, .002, .139, .099),
    (1.55, 0, 0, .112, .084),
], [SUIT_DARK, CREAM], n=16)
# Front zipper, pull tab and seam stitch.
add_box(torso, (0, 1.09, .118), (.018, .075, .014), INK)
add_box(torso, (0, 1.19, .137), (.018, .11, .014), STEEL)
add_box(torso, (0, 1.28, .148), (.018, .09, .012), INK)
add_box(torso, (0, 1.35, .147), (.018, .052, .012), STEEL)
add_box(torso, (0, 1.395, .153), (.032, .020, .012), GOLD)
# Ribbed side panels / hem tape.
for s in (-1, 1):
    add_box(torso, (s * .183, 1.16, .052), (.023, .13, .11), TEAL, rot=(0, 0, s * -9))
    add_box(torso, (s * .180, 1.055, .043), (.022, .10, .095), TEAL, rot=(0, 0, s * -7))
    # shoulder harness straps and gold quick-release buckles
    add_box(torso, (s * .110, 1.355, .136), (.048, .168, .030), INK, rot=(8, 0, s * -5))
    add_box(torso, (s * .103, 1.262, .151), (.056, .047, .026), GOLD)
    add_box(torso, (s * .103, 1.262, .169), (.029, .025, .010), SUIT_DARK)
    add_box(torso, (s * .105, 1.442, .105), (.050, .030, .125), INK, rot=(0, 0, s * -7))
    # lower chest pockets with teal flaps and brass snap
    add_box(torso, (s * .090, 1.235, .154), (.088, .076, .034), SLATE)
    add_box(torso, (s * .090, 1.272, .161), (.094, .024, .040), TEAL)
    add_box(torso, (s * .090, 1.268, .184), (.018, .018, .010), GOLD)
    add_box(torso, (s * .090, 1.205, .174), (.067, .010, .010), INK)
    # epaulette tabs
    add_box(torso, (s * .153, 1.477, .003), (.082, .020, .105), TEAL, rot=(0, 0, s * -5))
    add_box(torso, (s * .178, 1.484, .003), (.020, .021, .104), GOLD, rot=(0, 0, s * -5))
# Winged chest badge on the left chest (fine layered bars).
badge_x, badge_y, badge_z = -.090, 1.342, .158
add_box(torso, (badge_x, badge_y, badge_z), (.063, .042, .014), INK)
for s in (-1, 1):
    add_box(torso, (badge_x + s * .023, badge_y + .003, badge_z + .011), (.030, .012, .010), CREAM, rot=(0, 0, s * -17))
    add_box(torso, (badge_x + s * .035, badge_y - .007, badge_z + .011), (.025, .010, .010), GOLD, rot=(0, 0, s * -17))
add_box(torso, (badge_x, badge_y + .003, badge_z + .014), (.018, .022, .010), GOLD)
# Right chest name tape.
add_box(torso, (.095, 1.355, .152), (.078, .030, .014), CREAM)
add_box(torso, (.060, 1.355, .161), (.012, .021, .008), TEAL)
add_box(torso, (.095, 1.355, .161), (.033, .012, .008), INK)
# Utility belt, buckle and hip pouches.
add_loft(torso, [
    (.972, 0, 0, .178, .122), (1.020, 0, 0, .179, .123),
], [INK], n=16)
add_box(torso, (0, .997, .128), (.068, .046, .024), GOLD)
add_box(torso, (0, .997, .143), (.039, .025, .010), SUIT_DARK)
for s in (-1, 1):
    add_box(torso, (s * .185, .995, .022), (.050, .085, .092), SLATE, rot=(0, s * 7, 0))
    add_box(torso, (s * .193, 1.035, .022), (.052, .022, .099), TEAL, rot=(0, s * 7, 0))
    add_box(torso, (s * .197, 1.023, .060), (.016, .016, .012), GOLD)
# Compact survival pack / back plate.
add_loft(torso, [
    (1.13, 0, -.168, .095, .052), (1.19, 0, -.182, .112, .064),
    (1.34, 0, -.187, .116, .067), (1.425, 0, -.170, .088, .050),
], [SUIT_DARK, SLATE, SUIT_DARK], n=12)
add_box(torso, (0, 1.414, -.178), (.085, .028, .045), ORANGE)
add_box(torso, (0, 1.28, -.253), (.080, .064, .014), TEAL)
add_box(torso, (0, 1.285, -.263), (.044, .026, .010), CYAN)
add_box(torso, (0, 1.195, -.253), (.074, .024, .012), GOLD)
# Back wings/callsign crest.
for s in (-1, 1):
    add_box(torso, (s * .036, 1.348, -.251), (.052, .015, .012), CREAM, rot=(0, 0, s * -20))
    add_box(torso, (s * .057, 1.335, -.251), (.037, .013, .012), GOLD, rot=(0, 0, s * -20))
add_box(torso, (0, 1.346, -.257), (.026, .028, .012), GOLD)
# Shoulder blades/straps on the back, crossing the pack.
for s in (-1, 1):
    add_box(torso, (s * .115, 1.405, -.137), (.050, .080, .045), INK, rot=(-14, 0, s * 5))
    add_box(torso, (s * .140, 1.245, -.129), (.047, .170, .038), INK, rot=(8, 0, s * -6))
    add_box(torso, (s * .132, 1.185, -.150), (.050, .038, .028), GOLD)
# Side seams for readable silhouette from behind.
for s in (-1, 1):
    add_box(torso, (s * .193, 1.33, -.020), (.018, .17, .135), SUIT_DARK, rot=(0, 0, s * -8))
    add_box(torso, (s * .194, 1.29, -.020), (.012, .030, .138), CREAM, rot=(0, 0, s * -8))
    add_box(torso, (s * .194, 1.25, -.020), (.012, .014, .138), GOLD, rot=(0, 0, s * -8))

# ---------------------------------------------------------------------------
# Head: sculpted full-face racing/aviation helmet, visor, oxygen mask, headset
# ---------------------------------------------------------------------------
HC = Vector((0, 1.700, .005))
HR = Vector((.173, .186, .180))
# Neck seal visible under helmet, hidden by collar when looking around.
add_loft(head, [(1.49, 0, 0, .083, .076), (1.56, 0, 0, .075, .070)], [SUIT_DARK], n=12)
add_ellipsoid(head, HC, HR, WHITE, lat0=-63, lat1=89, nlat=8, naz=18)
# Slightly darker lower rear shell for layered armor.
add_ellipsoid_patch(head, HC, HR, -58, -12, 112, 248, SUIT_DARK, nlat=3, naz=8, thick=.0035)
# Rear white panel stripe.
add_ellipsoid_patch(head, HC, HR, -22, 23, 145, 215, TEAL, nlat=3, naz=6, thick=.0045)
# Bezel, wrap-around visor and a cool reflection slit.
add_ellipsoid_patch(head, HC, HR, -6, 28, -61, 61, SLATE, nlat=4, naz=12, thick=.0040)
add_ellipsoid_patch(head, HC, HR, -3, 25, -57, 57, GLASS, nlat=4, naz=12, thick=.0070)
add_ellipsoid_patch(head, HC, HR, 11, 14.5, -43, 43, CYAN, nlat=1, naz=10, thick=.0090)
add_ellipsoid_patch(head, HC, HR, 17, 19, -35, 36, STEEL, nlat=1, naz=9, thick=.0088)
# Top raised racing stripe, following the front-to-back meridian.
for deg in [-42, -25, -8, 9, 26, 43, 60, 77, 94, 111, 128, 145, 162, 179, 196, 213, 228]:
    a = math.radians(deg)
    # surface point and tangent on the ellipsoid
    yy = HC.y + (HR.y + .010) * math.sin(a)
    zz = HC.z + (HR.z + .010) * math.cos(a)
    ty, tz = HR.y * math.cos(a), -HR.z * math.sin(a)
    ang = math.atan2(-ty, tz)
    add_box(head, (0, yy, zz), (.050, .019, .079), RED, rot=(math.degrees(ang), 0, 0))
    if deg in (-8, 94, 196):
        yy2 = HC.y + (HR.y + .020) * math.sin(a)
        zz2 = HC.z + (HR.z + .020) * math.cos(a)
        add_box(head, (0, yy2, zz2), (.024, .012, .058), CREAM, rot=(math.degrees(ang), 0, 0))
# Rear vent ports.
for s in (-1, 1):
    for i, y in enumerate((1.80, 1.77, 1.74)):
        add_box(head, (s * (.045 + i * .010), y, -.165 + i * .012), (.022, .014, .022), INK, rot=(-28, 0, 0))
# Ear cups: layered discs + gold hubs and service markings.
for s in (-1, 1):
    add_tube(head, (s * .167, 1.69, .002), (s * .199, 1.69, .002), .066, .060, INK, n=14)
    add_tube(head, (s * .199, 1.69, .002), (s * .214, 1.69, .002), .060, .055, SLATE, n=14)
    add_tube(head, (s * .214, 1.69, .002), (s * .221, 1.69, .002), .054, .044, TEAL, n=14)
    add_tube(head, (s * .221, 1.69, .002), (s * .226, 1.69, .002), .022, .017, GOLD, n=10)
    add_box(head, (s * .222, 1.69, .050), (.011, .014, .036), CREAM)
# Oxygen mask curved lower shell, central regulator, side breather ports.
add_ellipsoid_patch(head, HC, HR, -55, -10, -35, 35, SLATE, nlat=4, naz=9, thick=.0080)
add_ellipsoid_patch(head, HC, HR, -38, -15, -23, 23, SUIT_DARK, nlat=3, naz=7, thick=.0105)
add_tube(head, (0, 1.615, .167), (0, 1.615, .205), .038, .034, INK, n=12)
add_tube(head, (0, 1.615, .205), (0, 1.615, .219), .034, .027, SLATE, n=12)
add_tube(head, (0, 1.615, .219), (0, 1.615, .228), .027, .021, GOLD, n=12)
for s in (-1, 1):
    add_tube(head, (s * .068, 1.612, .152), (s * .111, 1.586, .112), .019, .017, INK, n=8)
    add_tube(head, (s * .111, 1.586, .112), (s * .134, 1.566, .060), .017, .014, SLATE, n=8)
    add_tube(head, (s * .134, 1.566, .060), (s * .127, 1.590, .012), .014, .011, TEAL, n=8)
# Boom microphone from the left ear cup to just in front of the mask.
add_tube(head, (-.205, 1.675, .040), (-.172, 1.638, .122), .0075, .0065, INK, n=6)
add_tube(head, (-.172, 1.638, .122), (-.112, 1.603, .176), .0065, .0055, SLATE, n=6)
add_ellipsoid(head, (-.105, 1.600, .181), (.019, .016, .023), INK, nlat=4, naz=8)
add_ellipsoid(head, (-.101, 1.600, .195), (.013, .011, .014), GOLD, nlat=4, naz=8)
# Small antenna on the right headset.
add_tube(head, (.204, 1.735, -.002), (.196, 1.845, -.030), .008, .005, INK, n=6)
add_ellipsoid(head, (.196, 1.849, -.031), (.012, .015, .012), ORANGE, nlat=4, naz=8)

# ---------------------------------------------------------------------------
# Arms: shoulder ball, upper sleeve, elbow pad, gauntlet, articulated glove
# ---------------------------------------------------------------------------
for s, idx in ((-1, 0), (1, 1)):
    ap = Vector((s * ARM_X, ARM_Y, .005))
    ep = Vector((s * .290, ELBOW_Y, .015))
    wp = Vector((s * .291, WRIST_Y, .025))
    arm = part("Arm%d" % idx, "Spine", ap)
    fore = part("Elbow%d" % idx, "Arm%d" % idx, ep)
    hand = part("Wrist%d" % idx, "Elbow%d" % idx, wp)
    # Shoulder armor cap and sleeve.
    add_ellipsoid(arm, (s * ARM_X, ARM_Y, .003), (.110, .105, .111), SUIT, nlat=6, naz=12)
    az0, az1 = (50, 130) if s > 0 else (-130, -50)
    add_ellipsoid_patch(arm, (s * ARM_X, ARM_Y, .003), (.110, .105, .111), -17, 17, az0, az1, TEAL, nlat=2, naz=5, thick=.003)
    add_loft(arm, [
        (1.40, s * .286, .004, .080, .078), (1.33, s * .287, .004, .076, .074),
        (1.24, s * .288, .008, .068, .067), (1.18, s * .289, .012, .062, .062),
    ], [SUIT, SUIT, SUIT], n=12)
    # Raised orange sleeve band & outer shoulder tab.
    add_tube(arm, (s * .287, 1.365, .004), (s * .287, 1.326, .004), .082, .080, ORANGE, n=12)
    add_tube(arm, (s * .287, 1.326, .004), (s * .287, 1.312, .004), .080, .079, CREAM, n=12)
    add_box(arm, (s * .361, 1.293, .004), (.016, .072, .060), CREAM)
    add_box(arm, (s * .369, 1.293, .004), (.008, .039, .034), TEAL)
    add_box(arm, (s * .373, 1.293, .004), (.007, .025, .010), GOLD)
    # Elbow pad; a ball-like joint cover avoids a gap when the forearm folds.
    add_ellipsoid(arm, (s * .290, ELBOW_Y, .022), (.070, .072, .077), SLATE, nlat=6, naz=12)
    add_box(arm, (s * .290, ELBOW_Y, .095), (.070, .058, .022), TEAL, rot=(-8, 0, 0))
    add_box(arm, (s * .290, ELBOW_Y - .013, .108), (.028, .018, .012), GOLD, rot=(-8, 0, 0))
    # Forearm sleeve with dark gauntlet cuff.
    add_loft(fore, [
        (1.17, s * .290, .018, .064, .064), (1.10, s * .290, .021, .067, .067),
        (1.01, s * .291, .024, .058, .061), (.955, s * .291, .025, .052, .055),
        (.922, s * .291, .025, .047, .050),
    ], [SUIT, SUIT, SUIT, SUIT_DARK], n=12)
    add_tube(fore, (s * .291, .952, .025), (s * .291, .918, .025), .056, .054, SLATE, n=12)
    add_tube(fore, (s * .291, .934, .025), (s * .291, .922, .025), .059, .058, GOLD, n=12)
    add_box(fore, (s * .349, 1.035, .029), (.015, .075, .055), SLATE)
    add_box(fore, (s * .356, 1.035, .029), (.008, .045, .027), TEAL)
    add_box(fore, (s * .359, 1.035, .029), (.006, .030, .010), CREAM)
    # Glove: wrist guard, palm, knuckle plate, four fingers and a thumb.
    add_tube(hand, (s * .291, .910, .025), (s * .291, .875, .026), .050, .052, SLATE, n=12)
    add_loft(hand, [
        (.885, s * .291, .025, .045, .034), (.850, s * .292, .030, .053, .039),
        (.815, s * .292, .034, .052, .038), (.795, s * .292, .036, .047, .034),
    ], [SUIT_DARK, INK, INK], n=10)
    add_box(hand, (s * .329, .852, .031), (.021, .066, .060), SLATE)
    add_box(hand, (s * .341, .852, .031), (.010, .044, .036), GOLD)
    add_box(hand, (s * .347, .852, .031), (.007, .023, .014), CREAM)
    for k in range(4):
        fx = s * .291 + (k - 1.5) * .0235
        add_tube(hand, (fx, .802, .039), (fx + s * .002, .746 + (k - 1.5) * .004, .047), .0115, .0090, SLATE, n=6)
        add_tube(hand, (fx + s * .002, .746 + (k - 1.5) * .004, .047), (fx + s * .002, .731 + (k - 1.5) * .004, .050), .0090, .0070, INK, n=6)
        add_box(hand, (fx, .807, .048), (.014, .022, .015), CREAM)
    tx = s * (.291 - .048)
    add_tube(hand, (tx, .876, .036), (tx - s * .024, .832, .060), .014, .012, SLATE, n=6)
    add_tube(hand, (tx - s * .024, .832, .060), (tx - s * .020, .809, .053), .012, .009, INK, n=6)

# ---------------------------------------------------------------------------
# Legs: thigh cargo pocket, articulated knee, shin guard, detailed boot
# ---------------------------------------------------------------------------
for s, idx in ((-1, 0), (1, 1)):
    hp = Vector((s * .112, HIP_Y, 0))
    kp = Vector((s * .115, KNEE_Y, .012))
    ap = Vector((s * .115, ANKLE_Y, .012))
    leg = part("Boot%d" % idx, "PilotModel", hp)
    shin = part("Knee%d" % idx, "Boot%d" % idx, kp)
    foot = part("Ankle%d" % idx, "Knee%d" % idx, ap)
    # Tapered trouser thigh.
    add_loft(leg, [
        (.948, s * .112, 0, .095, .100), (.90, s * .112, .002, .098, .105),
        (.82, s * .113, .006, .093, .100), (.70, s * .114, .010, .084, .091),
        (.59, s * .115, .012, .078, .082), (.548, s * .115, .012, .075, .078),
    ], [SUIT, SUIT, SUIT, SUIT, SUIT], n=12)
    # Thigh strap, cargo pocket with teal flap and snap.
    add_tube(leg, (s * .114, .715, .010), (s * .114, .678, .010), .096, .094, INK, n=12)
    add_box(leg, (s * .202, .785, .002), (.035, .135, .105), SUIT_DARK)
    add_box(leg, (s * .211, .839, .002), (.040, .032, .111), TEAL)
    add_box(leg, (s * .226, .829, .030), (.016, .018, .016), GOLD)
    add_box(leg, (s * .222, .760, .002), (.020, .095, .056), SLATE)
    add_box(leg, (s * .226, .804, .002), (.012, .012, .039), CREAM)
    # Outer side seam stripe.
    add_box(leg, (s * .124, .86, .083), (.012, .13, .022), CREAM, rot=(0, 0, s * 4))
    # Padded knee joint (moves with the shin; overlaps only inside the thigh tube).
    add_ellipsoid(shin, (s * .115, .526, .050), (.078, .082, .058), SLATE, nlat=6, naz=12)
    add_box(shin, (s * .115, .527, .103), (.076, .060, .024), TEAL, rot=(-7, 0, 0))
    add_box(shin, (s * .115, .505, .118), (.038, .018, .014), GOLD, rot=(-7, 0, 0))
    # Calf section.
    add_loft(shin, [
        (.535, s * .115, .012, .073, .076), (.47, s * .116, .020, .078, .085),
        (.39, s * .116, .026, .071, .079), (.30, s * .116, .020, .061, .067),
        (.23, s * .116, .014, .056, .060), (.185, s * .116, .012, .053, .056),
    ], [SUIT, SUIT, SUIT, SUIT, SUIT_DARK], n=12)
    add_box(shin, (s * .115, .335, .097), (.088, .170, .028), SLATE, rot=(-3, 0, 0))
    add_box(shin, (s * .115, .392, .109), (.095, .024, .023), TEAL, rot=(-3, 0, 0))
    add_box(shin, (s * .115, .349, .115), (.022, .034, .016), GOLD, rot=(-3, 0, 0))
    # Boot cuff.
    add_loft(shin, [
        (.202, s * .116, .012, .057, .060), (.165, s * .115, .012, .064, .067),
    ], [INK], n=12)
    add_tube(shin, (s * .115, .177, .012), (s * .115, .153, .012), .067, .066, GOLD, n=12)
    # Boot: shaped sole, heel, instep, toe cap, laces, pull tab.
    add_box(foot, (s * .115, .027, .064), (.124, .054, .285), RUBBER)
    add_box(foot, (s * .115, .044, -.015), (.128, .042, .120), INK)
    add_box(foot, (s * .115, .034, .136), (.127, .050, .128), INK)
    add_box(foot, (s * .115, .108, -.010), (.112, .127, .102), SLATE)
    add_box(foot, (s * .115, .098, .055), (.116, .112, .125), SLATE)
    add_ellipsoid(foot, (s * .115, .074, .160), (.065, .071, .086), SLATE, nlat=5, naz=12)
    add_box(foot, (s * .115, .136, .073), (.092, .036, .125), SUIT_DARK, rot=(5, 0, 0))
    for k, z in enumerate((.060, .088, .116)):
        add_box(foot, (s * .115, .153 - k * .006, z), (.072, .012, .014), CREAM)
        add_box(foot, (s * .115 - s * .039, .148 - k * .006, z), (.014, .018, .018), GOLD)
    add_box(foot, (s * .115, .152, -.078), (.042, .058, .023), ORANGE)
    add_box(foot, (s * .115, .088, -.067), (.084, .026, .014), TEAL)
    # Small toe bumper.
    add_box(foot, (s * .115, .060, .231), (.090, .024, .023), SLATE)

# ---------------------------------------------------------------------------
# Fuel nozzle carried in the right glove (origin at the grip)
# ---------------------------------------------------------------------------
noz = part("Nozzle")
add_loft(noz, [
    (-.002, 0, 0, .030, .027), (-.055, 0, -.006, .034, .030),
    (-.085, 0, -.004, .031, .027),
], [INK, SLATE], n=10)
add_box(noz, (0, .052, .015), (.085, .035, .055), SUIT_DARK)
add_box(noz, (0, .052, .016), (.095, .010, .067), TEAL)
add_box(noz, (0, -.080, .012), (.044, .040, .045), GOLD)
add_box(noz, (0, -.045, .052), (.024, .085, .024), INK, rot=(16, 0, 0))
add_tube(noz, (0, .064, .045), (0, .064, .135), .030, .027, SUIT_DARK, n=12)
add_tube(noz, (0, .064, .125), (0, .064, .149), .034, .033, GOLD, n=12)
add_tube(noz, (0, .064, .149), (0, .064, .227), .025, .023, STEEL, n=12)
add_tube(noz, (0, .064, .219), (0, .064, .259), .035, .031, GOLD, n=12)
add_tube(noz, (0, .064, .251), (0, .064, .272), .028, .022, INK, n=12)
add_box(noz, (0, .100, .065), (.022, .017, .070), ORANGE)


def make_mesh(p):
    if not p.verts:
        return None
    local = [(x - p.pivot.x, y - p.pivot.y, z - p.pivot.z) for x, y, z in p.verts]
    bverts = [(-x, -z, y) for x, y, z in local]
    mesh = bpy.data.meshes.new(p.name)
    mesh.from_pydata(bverts, [], p.faces)
    mesh.update()
    slots = list(dict.fromkeys(p.colors))
    for h in slots:
        mesh.materials.append(mats[h])
    for poly, c in zip(mesh.polygons, p.colors):
        poly.material_index = slots.index(c)
    # Close solids are authored face-by-face; let Blender pick outward normals
    # per connected shell so FBX/Unity never shows inside-out faces.
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    ob = bpy.data.objects.new(p.name, mesh)
    scene.collection.objects.link(ob)
    return ob


objects = {}
for name in order:
    ob = make_mesh(parts[name])
    if ob:
        objects[name] = ob
        ob.select_set(False)

# Export only the pilot mesh objects.  Every object has its origin at zero;
# PilotBuild.cs reconstructs the pivot hierarchy from the JSON local offsets.
bpy.ops.object.select_all(action="DESELECT")
for ob in objects.values():
    ob.select_set(True)
bpy.context.view_layer.objects.active = objects["Torso"]
bpy.ops.export_scene.fbx(filepath=str(FBX), object_types={"MESH"},
                         use_selection=True, bake_space_transform=True,
                         apply_scale_options="FBX_SCALE_UNITS", bake_anim=False)

layout = []
for name in order:
    p = parts[name]
    par = parts[p.parent] if p.parent else None
    layout.append(dict(name=name, parent=p.parent or "",
                       pivot=[p.pivot.x, p.pivot.y, p.pivot.z],
                       local=[p.pivot.x - (par.pivot.x if par else 0),
                              p.pivot.y - (par.pivot.y if par else 0),
                              p.pivot.z - (par.pivot.z if par else 0)],
                       verts=len(p.verts), triangles=sum(max(1, len(f) - 2) for f in p.faces)))
LAYOUT.write_text(json.dumps(dict(parts=layout, height=1.9, forward="+Z"), indent=1), encoding="utf-8")
# Assemble the unparented preview/blend objects at their rest pivots.  The FBX
# itself was exported before this step with every object at the origin.
for name in order:
    if name in objects:
        pv = parts[name].pivot
        objects[name].location = (-pv.x, -pv.z, pv.y)
bpy.ops.wm.save_as_mainfile(filepath=str(BLEND))
tri_total = sum(x["triangles"] for x in layout)
print("PILOT_BUILT parts", len(objects), "vertices", sum(x["verts"] for x in layout), "triangles", tri_total)
print("PILOT_FBX", FBX)

# ---------------------------------------------------------------------------
# Studio previews (Blender Workbench; not part of the Unity export)
# ---------------------------------------------------------------------------
if "--preview" in __import__("sys").argv:
    world = bpy.data.worlds.new("PreviewWorld")
    world.use_nodes = False
    world.color = (.015, .022, .035)
    scene.world = world
    scene.render.engine = "BLENDER_WORKBENCH"
    sh = scene.display.shading
    sh.light = "STUDIO"; sh.color_type = "MATERIAL"
    sh.show_shadows = False; sh.show_cavity = True; sh.show_specular_highlight = True
    sh.background_type = "WORLD"
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = .5
    scene.render.resolution_x = 1000; scene.render.resolution_y = 1200
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    cd = bpy.data.cameras.new("PreviewCam"); cd.type = "ORTHO"; cd.ortho_scale = 2.15
    cam = bpy.data.objects.new("PreviewCam", cd); scene.collection.objects.link(cam)
    scene.camera = cam
    # Character vertical is Blender Z after the mapping (-x,-z,y).
    def shot(name, eye, target):
        cam.location = eye
        cam.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = str(PREVIEW / name)
        bpy.ops.render.render(write_still=True)
    shot("pilot_front.png", (-1.8, -4.3, 1.35), (0, 0, 1.0))
    shot("pilot_back.png", (1.75, 4.3, 1.32), (0, 0, 1.0))
    shot("pilot_side.png", (-4.4, -.1, 1.27), (0, 0, 1.0))
    print("PILOT_PREVIEW_OK", PREVIEW)
