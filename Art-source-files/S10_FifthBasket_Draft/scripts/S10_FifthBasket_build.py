"""
S10_FifthBasket_build.py
========================

The Undelivered - S10 epilogue prop: the "fifth" old metal letter basket.

Procedurally builds the low-poly basket, its clipped notes and the clip,
assigns flat-colour materials, adds a preview stage (cameras, two light
rigs, ground), saves the .blend, exports the FBX for Unity and then checks
the export twice:

  1. Re-imports the FBX into an empty Blender scene and compares names,
     hierarchy, bounds, triangle counts, material slots, normals and UVs
     with the source objects.
  2. Parses the FBX file directly and reports what Unity will receive
     (axis settings, unit scale, node transforms, Unity-space bounds).

Run headless (Blender 5.2):

  blender -b --factory-startup --python-exit-code 1 ^
      --python S10_FifthBasket_build.py -- <output_dir>

<output_dir> defaults to the parent folder of this script.
Re-running rebuilds everything from the parameters below and OVERWRITES
S10_FifthBasket.blend / .fbx / _validation.json in <output_dir>.

Conventions
-----------
* Metres. Blender: +Z up, the basket front (side with the notes) faces -Y.
* Origin of the root empty = centre of the basket's bottom face.
* Unity after import (Convert Units on): +Y up, front faces +Z,
  root rotation (0,0,0), scale (1,1,1).
* No lights or cameras are exported (object_types = EMPTY, MESH and only
  the asset hierarchy is selected).
"""

import json
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

# ---------------------------------------------------------------------------
# Paths
# ---------------------------------------------------------------------------
SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
_ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT_DIR = os.path.abspath(_ARGS[0]) if _ARGS else os.path.dirname(SCRIPT_DIR)

ASSET = "S10_FifthBasket"
BLEND_PATH = os.path.join(OUT_DIR, ASSET + ".blend")
FBX_PATH = os.path.join(OUT_DIR, ASSET + ".fbx")
REPORT_PATH = os.path.join(OUT_DIR, ASSET + "_validation.json")

# ---------------------------------------------------------------------------
# Parameters (metres). Reference measurements taken in PostOffice.unity:
#   formal sorting basket (boxempty, box2/*): 0.628 W x 0.463 D x 0.230 H
#   largest envelope (Envelope_1):            0.371 x 0.255 x 0.016
#   gameplay letter (letternew):              0.336 x 0.187 x 0.008
#   desk top surface: y = 0.808
# ---------------------------------------------------------------------------
P = {
    # overall outer size, rim included
    "width": 0.470,          # ~75 % of the formal basket width
    "depth": 0.340,          # ~73 % of the formal basket depth
    "back_height": 0.146,    # ~63 % of the formal basket height
    "front_height": 0.098,   # lower front so the seated player sees inside
    # sheet construction
    "wall": 0.006,           # stylised "thin but real" sheet thickness
    "floor": 0.010,
    "flare": 0.10,           # outward lean of the walls (~5.7 deg, pressed-tray look)
    "corner_radius": 0.012,  # plan corner radius at floor level (tight, sheet-metal)
    "corner_segments": 2,
    "bottom_chamfer": 0.004,
    "inner_fillet": 0.004,
    # rolled / folded hem, measured from the outer wall face at the top
    "rim_crown": 0.003,      # rim top above the wall top
    "rim_out": 0.0035,       # how far the hem sticks out
    "rim_in": 0.001,         # how far the hem sticks in
    "rim_drop": 0.011,       # hem depth below the wall top
    # wear / deformation
    "dent_radius": 0.065,    # front-left top corner, slightly squashed
    "dent_down": 0.010,
    "dent_in": 0.008,
    "bend_out": 0.005,       # right side top edge, slight bend
    "bend_down": 0.007,
    "bend_center_y": 0.000,
    "bend_half_len": 0.090,
    # notes
    "paper_thickness": 0.0005,
}

# Straight-edge sample positions along the plan (patch boundaries / bend).
FRONT_X = [-0.165, -0.085, 0.060, 0.140]
RIGHT_Y = [-0.095, -0.035, 0.025, 0.085]
BACK_X = [0.120, 0.030, -0.055, -0.140]
LEFT_Y = [0.075, -0.005, -0.080]

# Scale of the inner floor ring that bounds the small rust spot (homothety
# towards the centre; keeps the tight corner radius valid).
FLOOR_RING_SCALE = 0.86

# ---------------------------------------------------------------------------
# Palette: sRGB hex (what Unity's _BaseColor will show) and roughness
# (Unity smoothness after FBX import = 1 - roughness). Metallic is 0 everywhere,
# matching the project's matte Solid_* materials.
# ---------------------------------------------------------------------------
PALETTE = {
    "S10_FifthBasket_Paint":       ("#3C5250", 0.88),  # outer old paint (Solid_metal_green #1F3D3D, greyer + lighter)
    "S10_FifthBasket_Paint_Inner": ("#2F4240", 0.90),  # inside, a little darker
    "S10_FifthBasket_Paint_Faded": ("#4F625F", 0.92),  # few large faded areas
    "S10_FifthBasket_Bare_Iron":   ("#585A59", 0.78),  # worn edges / chips
    "S10_FifthBasket_Rust":        ("#6A5143", 0.95),  # tiny low-saturation rust
    "S10_Note_Clip_Steel":         ("#6E7170", 0.75),  # the clip
    "S10_Note_Emilia_Paper":       ("#E0CFAA", 0.95),  # blank, slightly yellowed paper
    "S10_Note_Bodhi_Paper":        ("#E2D9C4", 0.95),  # blank, lighter slip
    "S10_Note_Paper_Back":         ("#D2C4A6", 0.95),  # backs + edges of both notes
}

PREVIEW_PALETTE = {
    "PREVIEW_Ground_Neutral": ("#8A8A88", 1.0),
    "PREVIEW_Ground_Desk":    ("#6B3B22", 0.85),
}


# ---------------------------------------------------------------------------
# Small helpers
# ---------------------------------------------------------------------------
def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hex_to_linear(h):
    h = h.lstrip("#")
    return tuple(srgb_to_linear(int(h[i:i + 2], 16) / 255.0) for i in (0, 2, 4))


def smooth01(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3.0 - 2.0 * x)


def bump(x):
    return max(0.0, 1.0 - x * x) ** 2


# ---------------------------------------------------------------------------
# Derived construction values
# ---------------------------------------------------------------------------
K = P["flare"]
T = P["wall"]
FT = P["floor"]
WTB = P["back_height"] - P["rim_crown"]   # wall top at the back
WTF = P["front_height"] - P["rim_crown"]  # wall top at the front
A0 = P["width"] / 2 - P["rim_out"] - K * WTB
B0 = (P["depth"] - 2 * P["rim_out"] - K * (WTF + WTB)) / 2
R0 = P["corner_radius"]


def top_h(y):
    """Wall-top height at plan y: high at the back, lower at the front."""
    f = max(0.0, min(1.0, (y + B0) / (2 * B0)))
    return WTF + (WTB - WTF) * f


def front_wall_y(z):
    """y of the flat front wall's outer face at height z."""
    return -(B0 + K * z)


def build_samples():
    """Closed CCW (seen from above) loop of plan samples on the outer wall at
    z = 0: front edge -> FR corner -> right -> BR -> back -> BL -> left -> FL."""
    ax, by = A0 - R0, B0 - R0
    s = []

    def line(points, normal, tag):
        for x, y in points:
            s.append({"p": Vector((x, y)), "n": Vector(normal), "tag": tag})

    def arc(cx, cy, a0, a1, tag):
        n_seg = P["corner_segments"]
        for i in range(n_seg + 1):
            a = math.radians(a0 + (a1 - a0) * i / n_seg)
            n = Vector((math.cos(a), math.sin(a)))
            s.append({"p": Vector((cx, cy)) + R0 * n, "n": n, "tag": tag})

    line([(x, -B0) for x in FRONT_X], (0, -1), "F")
    arc(ax, -by, -90, 0, "FR")
    line([(A0, y) for y in RIGHT_Y], (1, 0), "R")
    arc(ax, by, 0, 90, "BR")
    line([(x, B0) for x in BACK_X], (0, 1), "B")
    arc(-ax, by, 90, 180, "BL")
    line([(-A0, y) for y in LEFT_Y], (-1, 0), "L")
    arc(-ax, -by, 180, 270, "FL")
    for i, d in enumerate(s):
        d["i"] = i
    return s


S = build_samples()
N = len(S)


def idx(tag, k):
    """Index of the k-th sample carrying tag (corner arcs: 0 start, 1 mid, 2 end)."""
    return [d["i"] for d in S if d["tag"] == tag][k]


def at(sample, d):
    return sample["p"] + sample["n"] * d


# Quad i of a band connects sample i -> i+1. Named quads used for wear:
Q_FL_A = idx("FL", 0)            # FL arc, first half
Q_FL_B = idx("FL", 1)            # FL arc, second half
Q_FL_END = idx("FL", 2)          # FL arc end -> front, first straight piece
Q_LEFT_LAST = idx("L", 2)        # last left piece -> FL arc start
Q_FRONT = [idx("F", k) for k in range(4)]   # front pieces starting at FRONT_X[k]
Q_RIGHT = [idx("R", k) for k in range(4)]   # right pieces starting at RIGHT_Y[k]
Q_BR_A, Q_BR_B = idx("BR", 0), idx("BR", 1)

# Dent centre: outer top of the front-left corner.
_fl_mid = S[idx("FL", 1)]
DENT_C = Vector((*at(_fl_mid, K * WTF), WTF))


def deform(co):
    """Light, readable damage. Applied to body and rim with the same function
    so they stay attached."""
    x, y, z = co
    d = Vector((0.0, 0.0, 0.0))
    # 1) front-left top corner slightly squashed (down and in)
    rel = Vector((x, y, z)) - DENT_C
    r = P["dent_radius"]
    if rel.length < r:
        w = (1.0 - (rel.length / r) ** 2) ** 2
        inward = Vector((-DENT_C.x, -DENT_C.y, 0.0)).normalized()
        d += w * (inward * P["dent_in"] + Vector((0.0, 0.0, -P["dent_down"])))
    # 2) right side upper edge slightly bent outward / down
    hy = top_h(y)
    wx = smooth01((x - (A0 - 0.06)) / 0.04)
    wy = bump((y - P["bend_center_y"]) / P["bend_half_len"])
    wz = smooth01((z - 0.35 * hy) / (0.65 * hy))
    w2 = wx * wy * wz
    if w2 > 0.0:
        d += w2 * Vector((P["bend_out"], 0.0, -P["bend_down"]))
    return Vector((x, y, z)) + d


# ---------------------------------------------------------------------------
# bmesh helpers
# ---------------------------------------------------------------------------
def add_band(bm, L1, L2, spec):
    """Quads between two equal-length rings. spec(i) returns a material index,
    or ('split', diag, mat_a, mat_b):
       diag 0 -> a = lower-right tri, b = upper-left tri
       diag 1 -> a = lower-left tri,  b = upper-right tri
    ('lower' = L1 side, 'left' = sample i, as seen from outside)."""
    n = len(L1)
    for i in range(n):
        j = (i + 1) % n
        q = (L1[i], L1[j], L2[j], L2[i])
        sp = spec(i)
        if isinstance(sp, int):
            f = bm.faces.new(q)
            f.material_index = sp
        else:
            _, diag, ma, mb = sp
            if diag == 0:
                tris = (((q[0], q[1], q[2]), ma), ((q[0], q[2], q[3]), mb))
            else:
                tris = (((q[0], q[1], q[3]), ma), ((q[1], q[2], q[3]), mb))
            for verts, m in tris:
                f = bm.faces.new(verts)
                f.material_index = m


def box_uv(bm, scale=2.0):
    """Simple box projection (1 UV unit = 0.5 m). Overlapping; only meant as a
    sane UV0 for flat-colour materials / later grunge."""
    uv = bm.loops.layers.uv.verify()
    bm.normal_update()
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda a: abs(n[a]))
        for loop in f.loops:
            c = loop.vert.co
            if ax == 0:
                u, v = (c.y if n.x > 0 else -c.y), c.z
            elif ax == 1:
                u, v = (-c.x if n.y > 0 else c.x), c.z
            else:
                u, v = c.x, (c.y if n.z > 0 else -c.y)
            loop[uv].uv = (u * scale + 0.5, v * scale + 0.5)


def bm_to_object(bm, name, materials, collection, smooth=False, location=(0, 0, 0)):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in materials:
        me.materials.append(m)
    if not smooth:
        for poly in me.polygons:
            poly.use_smooth = False
    me.update()
    ob = bpy.data.objects.new(name, me)
    ob.location = location
    collection.objects.link(ob)
    return ob


# ---------------------------------------------------------------------------
# Basket body
# ---------------------------------------------------------------------------
M_PAINT, M_INNER, M_FADED, M_BARE, M_RUST = range(5)


def build_body():
    bm = bmesh.new()
    h = [top_h(s["p"].y) for s in S]
    m = [0.47 + 0.11 * math.sin(i * 2.39996 + 0.7) for i in range(N)]   # irregular patch line
    zm = [h[i] * m[i] for i in range(N)]
    bc, fil = P["bottom_chamfer"], P["inner_fillet"]

    def ring(zs, ds):
        out = []
        for i, s in enumerate(S):
            q = at(s, ds[i])
            out.append(bm.verts.new((q.x, q.y, zs[i])))
        return out

    Lb = ring([0.0] * N, [-bc] * N)
    Lo0 = ring([bc] * N, [K * bc] * N)
    Lo1 = ring(zm, [K * z for z in zm])
    Lo2 = ring(h, [K * z for z in h])
    Li2 = ring(h, [K * z - T for z in h])
    Li1 = ring(zm, [K * z - T for z in zm])
    zi0 = FT + fil
    Li0 = ring([zi0] * N, [K * zi0 - T] * N)
    d_floor = K * FT - T - fil
    Lf = ring([FT] * N, [d_floor] * N)
    # second floor ring (bounds the rust spot); a homothety, because an offset
    # would invert the small floor corner radius
    Lf2 = [bm.verts.new((v.co.x * FLOOR_RING_SCALE, v.co.y * FLOOR_RING_SCALE, FT)) for v in Lf]

    # bottom + floor centre n-gons
    f = bm.faces.new(list(reversed(Lb)))
    f.material_index = M_PAINT
    f = bm.faces.new(Lf2)
    f.material_index = M_INNER

    def outer_upper(i):
        if i == Q_FRONT[2] or i == Q_RIGHT[2]:
            return M_FADED
        if i == Q_RIGHT[1]:
            return ("split", 1, M_PAINT, M_FADED)
        if i == Q_FRONT[3] or i == Q_RIGHT[3]:
            return ("split", 0, M_PAINT, M_FADED)
        if i == Q_FL_A:
            return ("split", 1, M_PAINT, M_BARE)   # chip, upper-right of first half
        if i == Q_FL_B:
            return ("split", 0, M_PAINT, M_BARE)   # chip, upper-left of second half
        return M_PAINT

    def outer_lower(i):
        if i == Q_FL_B:
            return ("split", 1, M_RUST, M_PAINT)   # tiny rust at the dented corner base
        return M_PAINT

    def floor_edge(i):
        if i in (Q_FL_A, Q_FL_B):
            return M_RUST
        if i == Q_LEFT_LAST:
            return ("split", 0, M_RUST, M_INNER)
        if i == Q_FL_END:
            return ("split", 1, M_RUST, M_INNER)
        return M_INNER

    add_band(bm, Lb, Lo0, lambda i: M_PAINT)
    add_band(bm, Lo0, Lo1, outer_lower)
    add_band(bm, Lo1, Lo2, outer_upper)
    add_band(bm, Lo2, Li2, lambda i: M_PAINT)
    add_band(bm, Li2, Li1, lambda i: M_INNER)
    add_band(bm, Li1, Li0, lambda i: M_INNER)
    add_band(bm, Li0, Lf, lambda i: M_INNER)
    add_band(bm, Lf, Lf2, floor_edge)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for v in bm.verts:
        v.co = deform(v.co)
    for f in bm.faces:
        f.smooth = False
    box_uv(bm)
    return bm


# ---------------------------------------------------------------------------
# Rim (folded hem) - separate object, follows the deformed wall top
# ---------------------------------------------------------------------------
RIM_SECTION = [
    (-T - P["rim_in"], -0.007),           # R0 inner bottom
    (-T - P["rim_in"], 0.001),            # R1 inner top
    (-T + 0.001, P["rim_crown"]),         # R2 crown, inner edge
    (0.0015, P["rim_crown"]),             # R3 crown, outer edge
    (P["rim_out"], 0.0005),               # R4 outer face, top
    (P["rim_out"], -0.008),               # R5 outer face, bottom
    (0.0008, -P["rim_drop"]),             # R6 back onto the wall
]
R_PAINT, R_INNER, R_BARE = range(3)
RIM_FACE_MATS = [R_INNER, R_PAINT, R_PAINT, R_PAINT, R_PAINT, R_PAINT, R_INNER]
# segment -> worn section faces (1 inner chamfer, 2 crown, 3 outer top chamfer).
# Deliberately uneven so the wear never reads as matching corner caps.
Q_BR_END = idx("BR", 2)
RIM_WORN = {
    Q_FL_B: {1, 2, 3},      # dented corner, front half of the arc
    Q_FL_END: {2, 3},       # ... running onto the front edge
    Q_BR_B: {2, 3},         # back-right corner, back half only
    Q_BR_END: {2},          # ... a short worn crown along the back edge
    Q_RIGHT[1]: {2},        # crown worn where the side edge is bent
}


def build_rim():
    bm = bmesh.new()
    rings = []
    for (u, v) in RIM_SECTION:
        row = []
        for s in S:
            h = top_h(s["p"].y)
            q = at(s, K * h + u)
            row.append(bm.verts.new((q.x, q.y, h + v)))
        rings.append(row)
    ns = len(RIM_SECTION)
    for i in range(N):
        j = (i + 1) % N
        for a in range(ns):
            b = (a + 1) % ns
            f = bm.faces.new((rings[a][i], rings[a][j], rings[b][j], rings[b][i]))
            mat = RIM_FACE_MATS[a]
            if a in RIM_WORN.get(i, ()):
                mat = R_BARE
            f.material_index = mat
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for v in bm.verts:
        v.co = deform(v.co)
    for f in bm.faces:
        f.smooth = False
    box_uv(bm)
    return bm


# ---------------------------------------------------------------------------
# Notes (thin paper slabs with a clean 0-1 UV on the front)
# ---------------------------------------------------------------------------
def emilia_gap(z):
    """Distance of the paper's back face from the front wall's outer face."""
    z_hi = WTF - P["rim_drop"] - 0.002   # below this the paper leaves the hem
    z_lo = z_hi - 0.015
    hi, lo = P["rim_out"] + 0.0015, 0.0022
    if z >= z_hi:
        return hi
    if z <= z_lo:
        return lo
    return lo + (hi - lo) * (z - z_lo) / (z_hi - z_lo)


def corner_curl(side, amount, ws=0.035, wt=0.022):
    def f(s, t, W, H):
        sr = (side * s - (W / 2 - ws)) / ws
        tr = (t - (H - wt)) / wt
        if sr <= 0.0 or tr <= 0.0:
            return 0.0
        return amount * smooth01(sr) * smooth01(tr)
    return f


def build_note(W, H, cols, row_ts, x0, z_top, angle_deg, gap_fn, bow, curl_fn, curl_cell=None):
    """Returns (bmesh, pivot). Front faces: material 0, UV 0-1 upright as seen
    from the front. Back + edges: material 1. curl_cell = 'BR' or 'BL' splits
    that bottom corner cell along a dog-ear diagonal (so the lifted corner
    folds cleanly instead of depending on the exporter's quad split)."""
    bm = bmesh.new()
    th = P["paper_thickness"]
    a = math.radians(angle_deg)
    ca, sa = math.cos(a), math.sin(a)

    def pos(s, t, back):
        x = x0 + s * ca + t * sa
        z = z_top + s * sa - t * ca
        u = gap_fn(z) + bow * math.sin(math.pi * t / H) + curl_fn(s, t, W, H)
        if not back:
            u += th
        return Vector((x, front_wall_y(z) - u, z))

    ss = [-W / 2 + W * c / cols for c in range(cols + 1)]
    F = [[bm.verts.new(pos(s, t, False)) for s in ss] for t in row_ts]
    B = [[bm.verts.new(pos(s, t, True)) for s in ss] for t in row_ts]
    uv = bm.loops.layers.uv.verify()
    rows = len(row_ts)

    def uv_of(r, c):
        return (c / cols, 1.0 - row_ts[r] / H)

    def face(verts, rc, mat, smooth, mirror=False):
        f = bm.faces.new(verts)
        f.material_index = mat
        f.smooth = smooth
        for loop, (r, c) in zip(f.loops, rc):
            u, v = uv_of(r, c)
            loop[uv].uv = ((1.0 - u) if mirror else u, v)
        return f

    split_cell = None
    if curl_cell == "BR":
        split_cell = (rows - 2, cols - 1)
    elif curl_cell == "BL":
        split_cell = (rows - 2, 0)
    for r in range(rows - 1):
        for c in range(cols):
            rc = [(r + 1, c), (r + 1, c + 1), (r, c + 1), (r, c)]   # BL, BR, TR, TL
            if (r, c) == split_cell:
                if curl_cell == "BR":    # corner = BR, fold line BL-TR
                    parts = [[rc[0], rc[1], rc[2]], [rc[0], rc[2], rc[3]]]
                else:                    # corner = BL, fold line BR-TL
                    parts = [[rc[0], rc[1], rc[3]], [rc[1], rc[2], rc[3]]]
            else:
                parts = [rc]
            for part in parts:
                face([F[i][j] for i, j in part], part, 0, True)
                rcb = list(reversed(part))
                face([B[i][j] for i, j in rcb], rcb, 1, True, mirror=True)
    # edge strips
    perim = [(0, c) for c in range(cols + 1)] + [(r, cols) for r in range(1, rows)] + \
            [(rows - 1, c) for c in range(cols - 1, -1, -1)] + [(r, 0) for r in range(rows - 2, 0, -1)]
    for k in range(len(perim)):
        p0, p1 = perim[k], perim[(k + 1) % len(perim)]
        verts = [F[p0[0]][p0[1]], F[p1[0]][p1[1]], B[p1[0]][p1[1]], B[p0[0]][p0[1]]]
        face(verts, [p0, p1, p1, p0], 1, False)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    # sharp edges where the flat edge strips meet the smooth faces
    for e in bm.edges:
        if len(e.link_faces) == 2 and e.link_faces[0].smooth != e.link_faces[1].smooth:
            e.smooth = False
    pivot = pos(0.0, 0.0, False)
    for v in bm.verts:
        v.co -= pivot
    return bm, pivot


# ---------------------------------------------------------------------------
# Clip (small bulldog-style clip over the front hem)
# ---------------------------------------------------------------------------
def slab(bm, grid, offset):
    """Closed slab from a grid of front-face points (rows x cols) and a constant
    offset vector to the back face."""
    rows, cols = len(grid), len(grid[0])
    Fv = [[bm.verts.new(p) for p in row] for row in grid]
    Bv = [[bm.verts.new(p + offset) for p in row] for row in grid]
    for r in range(rows - 1):
        for c in range(cols - 1):
            bm.faces.new((Fv[r][c], Fv[r][c + 1], Fv[r + 1][c + 1], Fv[r + 1][c]))
            bm.faces.new((Bv[r + 1][c], Bv[r + 1][c + 1], Bv[r][c + 1], Bv[r][c]))
    perim = [(0, c) for c in range(cols)] + [(r, cols - 1) for r in range(1, rows)] + \
            [(rows - 1, c) for c in range(cols - 2, -1, -1)] + [(r, 0) for r in range(rows - 2, 0, -1)]
    for k in range(len(perim)):
        (r0, c0), (r1, c1) = perim[k], perim[(k + 1) % len(perim)]
        bm.faces.new((Fv[r0][c0], Fv[r1][c1], Bv[r1][c1], Bv[r0][c0]))


def build_clip():
    bm = bmesh.new()
    x_min, x_max = 0.000, 0.028
    y_face = front_wall_y(WTF)          # outer wall face at the front wall top

    def Y(u):                           # u > 0 = outward (towards the viewer)
        return y_face - u

    # hinge roll: hexagonal prism along X, resting on the hem crown
    hc_u, hc_z, hr = -0.002, P["front_height"] + 0.0035, 0.0040
    ring_l, ring_r = [], []
    for k in range(6):
        a = math.radians(30 + 60 * k)
        du, dz = hr * math.cos(a), hr * math.sin(a)
        ring_l.append(bm.verts.new((x_min - 0.001, Y(hc_u + du), hc_z + dz)))
        ring_r.append(bm.verts.new((x_max + 0.001, Y(hc_u + du), hc_z + dz)))
    for k in range(6):
        j = (k + 1) % 6
        bm.faces.new((ring_l[k], ring_l[j], ring_r[j], ring_r[k]))
    bm.faces.new(ring_l)
    bm.faces.new(list(reversed(ring_r)))

    th = Vector((0.0, 0.0012, 0.0))     # plate thickness, towards +Y (the wall)
    xs3 = [x_min, (x_min + x_max) / 2, x_max]
    # front jaw: visible plate over the note, top curls into the hinge
    # short jaw: grips the hem and only the top ~11 mm of the note
    front_rows = [(0.0880, 0.0090), (0.0910, 0.0080), (0.0995, 0.0080), (0.1045, 0.0030)]
    grid = []
    for z, u in reversed(front_rows):
        grid.append([Vector((x, Y(u + (0.0006 if k == 1 else 0.0)), z)) for k, x in enumerate(xs3)])
    slab(bm, grid, th)
    # back jaw: inside the basket, behind the hem
    xb = [x_min + 0.001, x_max - 0.001]
    back_rows = [(0.0890, -0.0082), (0.0990, -0.0082), (0.1040, -0.0048)]
    grid = [[Vector((x, Y(u), z)) for x in xb] for z, u in reversed(back_rows)]
    slab(bm, grid, th)
    # lever tab, angled up and out (towards the player, away from the opening)
    xl = [x_min + 0.003, x_max - 0.003]
    lever_rows = [(0.1040, 0.0048), (0.1125, 0.0150)]
    grid = [[Vector((x, Y(u), z)) for x in xl] for z, u in reversed(lever_rows)]
    slab(bm, grid, -th)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for f in bm.faces:
        f.smooth = False
    box_uv(bm, scale=10.0)
    pivot = Vector(((x_min + x_max) / 2, Y(hc_u), hc_z))
    for v in bm.verts:
        v.co -= pivot
    return bm, pivot


# ---------------------------------------------------------------------------
# Materials
# ---------------------------------------------------------------------------
def make_material(name, hex_srgb, roughness):
    mat = bpy.data.materials.new(name)
    try:
        mat.use_nodes = True
    except Exception:
        pass
    lin = hex_to_linear(hex_srgb)
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*lin, 1.0)
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.35
    if "Emission Color" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = (0.0, 0.0, 0.0, 1.0)
    if "Emission Strength" in bsdf.inputs:
        bsdf.inputs["Emission Strength"].default_value = 0.0
    mat.diffuse_color = (*lin, 1.0)
    mat.roughness = roughness
    mat.metallic = 0.0
    return mat


# ---------------------------------------------------------------------------
# Preview stage (saved in the .blend, never exported)
# ---------------------------------------------------------------------------
def look_at(ob, target):
    d = Vector(target) - ob.location
    ob.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()


def make_world(name, color_lin, strength):
    w = bpy.data.worlds.new(name)
    try:
        w.use_nodes = True
    except Exception:
        pass
    bg = w.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (*color_lin, 1.0)
    bg.inputs["Strength"].default_value = strength
    return w


def build_preview_stage(scene, mats):
    stage = bpy.data.collections.new("Preview_Stage")
    scene.collection.children.link(stage)
    cams = bpy.data.collections.new("Preview_Cameras")
    neutral = bpy.data.collections.new("Preview_Lights_Neutral")
    warm = bpy.data.collections.new("Preview_Lights_Warm")
    ground_col = bpy.data.collections.new("Preview_Ground")
    for c in (cams, neutral, warm, ground_col):
        stage.children.link(c)

    # ground (2 mm below the basket bottom to avoid coplanar faces)
    me = bpy.data.meshes.new("PREVIEW_Ground")
    bm = bmesh.new()
    s = 3.0
    vs = [bm.verts.new((x, y, -0.0005)) for x, y in ((-s, -s), (s, -s), (s, s), (-s, s))]
    bm.faces.new(vs)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mats["PREVIEW_Ground_Neutral"])
    ground = bpy.data.objects.new("PREVIEW_Ground", me)
    ground_col.objects.link(ground)

    def camera(name, loc, target, lens=50.0, ortho=None):
        cd = bpy.data.cameras.new(name)
        cd.lens = lens
        cd.sensor_width = 36.0
        cd.sensor_fit = "HORIZONTAL"
        cd.clip_start = 0.01
        cd.clip_end = 50.0
        if ortho:
            cd.type = "ORTHO"
            cd.ortho_scale = ortho
        ob = bpy.data.objects.new(name, cd)
        ob.location = loc
        look_at(ob, target)
        cams.objects.link(ob)
        return ob

    tgt = (0.0, 0.0, 0.065)

    def orbit(az_deg, el_deg, dist):
        az, el = math.radians(az_deg), math.radians(el_deg)
        return (tgt[0] + dist * math.sin(az) * math.cos(el),
                tgt[1] - dist * math.cos(az) * math.cos(el),
                tgt[2] + dist * math.sin(el))

    cam34 = camera("CAM_34_Front", orbit(-38, 30, 1.00), tgt, 50.0)
    camera("CAM_34_Rear", orbit(140, 30, 1.00), tgt, 50.0)
    # Same viewing direction as the in-game seated camera (Main Camera is
    # 1.046 m above the desk and ~1.79 m in front of the basket row, pitch 26).
    camera("CAM_PlayerPOV", (0.0, -1.79, 1.046), (0.0, 0.01, 0.055), 95.0)
    top = camera("CAM_Top_Fit", (0.0, 0.0, 1.5), (0.0, 0.0, 0.0), 50.0, ortho=0.70)
    top.rotation_euler = (0.0, 0.0, 0.0)
    scene.camera = cam34

    def light(col, name, kind, loc=None, direction=None, energy=1.0, color=(1, 1, 1), size=None, angle=None):
        ld = bpy.data.lights.new(name, kind)
        ld.energy = energy
        ld.color = color
        if size is not None:
            if kind == "AREA":
                ld.size = size
            else:
                ld.shadow_soft_size = size
        if angle is not None:
            ld.angle = math.radians(angle)
        ob = bpy.data.objects.new(name, ld)
        if loc is not None:
            ob.location = loc
        if direction is not None:
            ob.rotation_euler = Vector(direction).to_track_quat("-Z", "Y").to_euler()
        col.objects.link(ob)
        return ob

    def sun_dir(az_deg, el_deg):
        """Direction the light travels, for a sun standing at azimuth/elevation
        (azimuth measured from the front (-Y), positive towards +X)."""
        az, el = math.radians(az_deg), math.radians(el_deg)
        to_sun = Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el)))
        return -to_sun

    # Neutral: white key + fill, grey world, calibrated so a lit horizontal
    # face shows roughly its base colour
    light(neutral, "SUN_Neutral_Key", "SUN", direction=sun_dir(-35, 55), energy=2.0, angle=6.0)
    fill = light(neutral, "AREA_Neutral_Fill", "AREA", loc=(0.9, -0.6, 0.7), energy=4.0, size=1.2)
    look_at(fill, tgt)
    # Warm: low window sun + desk-lamp-like point light, warm bounce
    light(warm, "SUN_Warm_Window", "SUN", direction=sun_dir(-60, 38), energy=3.0,
          color=(1.0, 0.66, 0.38), angle=4.0)
    light(warm, "POINT_Warm_Lamp", "POINT", loc=(0.45, -0.35, 0.55), energy=12.0,
          color=(1.0, 0.78, 0.50), size=0.10)
    warm.hide_render = True
    warm.hide_viewport = True

    w_neutral = make_world("World_Preview_Neutral", (0.30, 0.30, 0.30), 1.0)
    w_warm = make_world("World_Preview_Warm", hex_to_linear("#C9A27C"), 0.55)
    scene.world = w_neutral
    # keep unassigned preview data in the saved .blend
    for idb in (w_neutral, w_warm, mats["PREVIEW_Ground_Neutral"], mats["PREVIEW_Ground_Desk"]):
        idb.use_fake_user = True


# ---------------------------------------------------------------------------
# Stats / validation helpers
# ---------------------------------------------------------------------------
def mesh_stats(ob):
    """World-space stats. Triangle count and volume are taken from a copy
    triangulated exactly like the FBX exporter does (bmesh.ops.triangulate
    defaults), so source and re-imported meshes are comparable."""
    me = ob.data
    mw = ob.matrix_world
    pts = [mw @ v.co for v in me.vertices]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    tbm = bmesh.new()
    tbm.from_mesh(me)
    bmesh.ops.triangulate(tbm, faces=tbm.faces[:])
    tbm.transform(mw)
    tris = len(tbm.faces)
    vol = 0.0
    for f in tbm.faces:
        a, b, c = (v.co for v in f.verts)
        vol += a.dot(b.cross(c)) / 6.0
    bmesh.ops.remove_doubles(tbm, verts=tbm.verts[:], dist=1e-6)   # FBX import splits UV seams
    non_manifold = sum(1 for e in tbm.edges if len(e.link_faces) != 2)
    min_area = min(f.calc_area() for f in tbm.faces)
    tbm.free()
    return {
        "triangles": tris,
        "non_manifold_edges": non_manifold,
        "min_triangle_area_mm2": round(min_area * 1e6, 4),
        "vertices": len(me.vertices),
        "bbox_min": [round(c, 5) for c in mn],
        "bbox_max": [round(c, 5) for c in mx],
        "size": [round(c, 5) for c in (mx - mn)],
        "signed_volume_cm3": round(vol * 1e6, 3),
        "materials": [m.name if m else None for m in me.materials],
    }


def note_uv_check(ob):
    """Front faces (material 0): UV range and orientation vs world X / Z."""
    me = ob.data
    uvl = me.uv_layers.active
    mw = ob.matrix_world
    us, vs, xs, zs = [], [], [], []
    for p in me.polygons:
        if p.material_index != 0:
            continue
        for li in p.loop_indices:
            uv = uvl.data[li].uv
            co = mw @ me.vertices[me.loops[li].vertex_index].co
            us.append(uv.x)
            vs.append(uv.y)
            xs.append(co.x)
            zs.append(co.z)

    def corr(a, b):
        ma, mb = sum(a) / len(a), sum(b) / len(b)
        num = sum((x - ma) * (y - mb) for x, y in zip(a, b))
        den = math.sqrt(sum((x - ma) ** 2 for x in a) * sum((y - mb) ** 2 for y in b))
        return num / den if den else 0.0

    return {
        "uv_u_range": [round(min(us), 4), round(max(us), 4)],
        "uv_v_range": [round(min(vs), 4), round(max(vs), 4)],
        "corr_u_worldX": round(corr(us, xs), 4),
        "corr_v_worldZ": round(corr(vs, zs), 4),
    }


def asset_bbox(stats):
    mn = [min(s["bbox_min"][a] for s in stats.values()) for a in range(3)]
    mx = [max(s["bbox_max"][a] for s in stats.values()) for a in range(3)]
    return {"min": [round(c, 5) for c in mn], "max": [round(c, 5) for c in mx],
            "size": [round(mx[a] - mn[a], 5) for a in range(3)]}


def parse_fbx_for_unity(path):
    """Read the FBX directly and derive what Unity will see."""
    from io_scene_fbx import parse_fbx

    root, version = parse_fbx.parse(path)

    def child(e, name):
        for c in e.elems:
            if c.id == name:
                return c
        return None

    def props70(e):
        out = {}
        p70 = child(e, b"Properties70")
        if p70 is None:
            return out
        for p in p70.elems:
            key = p.props[0].decode("utf-8", "replace")
            out[key] = list(p.props[4:])
        return out

    gs = props70(child(root, b"GlobalSettings"))
    objs = child(root, b"Objects")
    models, geoms, others = {}, {}, []
    for e in objs.elems:
        if e.id == b"Model":
            uid = e.props[0]
            name = e.props[1].split(b"\x00\x01")[0].decode()
            pr = props70(e)
            models[uid] = {
                "name": name,
                "type": e.props[2].decode(),
                "t": [float(x) for x in pr.get("Lcl Translation", [0, 0, 0])],
                "r": [float(x) for x in pr.get("Lcl Rotation", [0, 0, 0])],
                "s": [float(x) for x in pr.get("Lcl Scaling", [1, 1, 1])],
                "pre_rotation": [float(x) for x in pr.get("PreRotation", [0, 0, 0])],
            }
        elif e.id == b"Geometry":
            vt = child(e, b"Vertices")
            geoms[e.props[0]] = list(vt.props[0]) if vt is not None else []
        elif e.id in (b"NodeAttribute",):
            if e.props[2] in (b"Light", b"Camera"):
                others.append(e.props[2].decode())
    parent, geom_of = {}, {}
    for c in child(root, b"Connections").elems:
        if c.props[0] == b"OO":
            a, b = c.props[1], c.props[2]
            if a in models:
                parent[a] = b
            elif a in geoms and b in models:
                geom_of[b] = a

    def mat_of(uid):
        m = models[uid]
        rx, ry, rz = (math.radians(a) for a in m["r"])
        rot = Matrix.Rotation(rz, 4, "Z") @ Matrix.Rotation(ry, 4, "Y") @ Matrix.Rotation(rx, 4, "X")
        sc = Matrix.Diagonal((*m["s"], 1.0))
        return Matrix.Translation(m["t"]) @ rot @ sc

    def world(uid):
        mtx = mat_of(uid)
        p = parent.get(uid)
        while p in models:
            mtx = mat_of(p) @ mtx
            p = parent.get(p)
        return mtx

    unit = float(gs.get("UnitScaleFactor", [1.0])[0])
    unity_scale = unit / 100.0           # Unity "Convert Units"
    per_obj = {}
    all_pts = []
    for uid, m in models.items():
        info = {"type": m["type"], "lcl_translation": [round(v, 6) for v in m["t"]],
                "lcl_rotation_deg": [round(v, 4) for v in m["r"]],
                "lcl_scaling": [round(v, 6) for v in m["s"]],
                "parent": models[parent[uid]]["name"] if parent.get(uid) in models else None}
        if uid in geom_of:
            raw = geoms[geom_of[uid]]
            mw = world(uid)
            pts = []
            for k in range(0, len(raw), 3):
                v = mw @ Vector((raw[k], raw[k + 1], raw[k + 2]))
                pts.append(Vector((-v.x * unity_scale, v.y * unity_scale, v.z * unity_scale)))
            mn = [min(p[a] for p in pts) for a in range(3)]
            mx = [max(p[a] for p in pts) for a in range(3)]
            cen = [sum(p[a] for p in pts) / len(pts) for a in range(3)]
            info["unity_bbox_min"] = [round(v, 5) for v in mn]
            info["unity_bbox_max"] = [round(v, 5) for v in mx]
            info["unity_centroid"] = [round(v, 5) for v in cen]
            all_pts.extend(pts)
        per_obj[m["name"]] = info
    mn = [min(p[a] for p in all_pts) for a in range(3)]
    mx = [max(p[a] for p in all_pts) for a in range(3)]
    return {
        "fbx_version": version,
        "UpAxis": gs.get("UpAxis"), "UpAxisSign": gs.get("UpAxisSign"),
        "FrontAxis": gs.get("FrontAxis"), "FrontAxisSign": gs.get("FrontAxisSign"),
        "CoordAxis": gs.get("CoordAxis"), "CoordAxisSign": gs.get("CoordAxisSign"),
        "UnitScaleFactor": unit,
        "unity_file_scale": unity_scale,
        "lights_or_cameras": others,
        "unity_asset_bbox_min": [round(v, 5) for v in mn],
        "unity_asset_bbox_max": [round(v, 5) for v in mx],
        "unity_asset_size_xyz": [round(mx[a] - mn[a], 5) for a in range(3)],
        "objects": per_obj,
    }


# ---------------------------------------------------------------------------
# Main
# ---------------------------------------------------------------------------
def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0   # no .blend1 backups
    scene = bpy.context.scene
    scene.name = "S10_FifthBasket_Scene"
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.unit_settings.length_unit = "CENTIMETERS"

    mats = {n: make_material(n, h, r) for n, (h, r) in {**PALETTE, **PREVIEW_PALETTE}.items()}

    asset_col = bpy.data.collections.new(ASSET)
    scene.collection.children.link(asset_col)
    root = bpy.data.objects.new(ASSET, None)
    root.empty_display_type = "PLAIN_AXES"
    root.empty_display_size = 0.05
    asset_col.objects.link(root)

    body = bm_to_object(build_body(), "Basket_Body",
                        [mats[n] for n in ("S10_FifthBasket_Paint", "S10_FifthBasket_Paint_Inner",
                                           "S10_FifthBasket_Paint_Faded", "S10_FifthBasket_Bare_Iron",
                                           "S10_FifthBasket_Rust")], asset_col)
    rim = bm_to_object(build_rim(), "Basket_Rim",
                       [mats[n] for n in ("S10_FifthBasket_Paint", "S10_FifthBasket_Paint_Inner",
                                          "S10_FifthBasket_Bare_Iron")], asset_col)

    # Emilia's note: 2:1, top edge held under the clip just above the hem,
    # a fold row right under the hem, then flat on the wall.
    z_top_e = P["front_height"] + 0.001
    bm_e, piv_e = build_note(W=0.108, H=0.054, cols=4, row_ts=[0.0, 0.017, 0.032, 0.054],
                             x0=-0.012, z_top=z_top_e, angle_deg=-1.5, gap_fn=emilia_gap,
                             bow=0.0008, curl_fn=corner_curl(+1, 0.0045), curl_cell="BR")
    note_e = bm_to_object(bm_e, "Note_Emilia",
                          [mats["S10_Note_Emilia_Paper"], mats["S10_Note_Paper_Back"]],
                          asset_col, smooth=True, location=piv_e)
    # Bodhi's slip: 2:1, smaller, top edge tucked ~3-9 mm behind Emilia's note.
    bm_b, piv_b = build_note(W=0.076, H=0.038, cols=3, row_ts=[0.0, 0.019, 0.038],
                             x0=0.000, z_top=z_top_e - 0.054 + 0.006, angle_deg=2.5,
                             gap_fn=lambda z: 0.0006,
                             bow=0.0005, curl_fn=corner_curl(-1, 0.0030, ws=0.026, wt=0.016),
                             curl_cell="BL")
    note_b = bm_to_object(bm_b, "Note_Bodhi",
                          [mats["S10_Note_Bodhi_Paper"], mats["S10_Note_Paper_Back"]],
                          asset_col, smooth=True, location=piv_b)
    bm_c, piv_c = build_clip()
    clip = bm_to_object(bm_c, "Note_Clip", [mats["S10_Note_Clip_Steel"]], asset_col,
                        location=piv_c)

    asset_objs = [body, rim, note_e, note_b, clip]
    for ob in asset_objs:
        ob.parent = root

    build_preview_stage(scene, mats)
    bpy.context.view_layer.update()

    # ---- stats of the source objects (world space, Blender axes)
    src = {ob.name: mesh_stats(ob) for ob in asset_objs}
    src_parent = {ob.name: ob.parent.name for ob in asset_objs}
    src_uv = {ob.name: note_uv_check(ob) for ob in (note_e, note_b)}
    body_floor = {
        "inner_floor_flat_half_width": round(A0 + K * FT - T - P["inner_fillet"], 5),
        "inner_floor_flat_half_depth": round(B0 + K * FT - T - P["inner_fillet"], 5),
    }

    # ---- save .blend
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH, compress=False)

    # ---- export FBX (asset hierarchy only, no lights / cameras)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in [root] + asset_objs:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(
        filepath=FBX_PATH, check_existing=False, use_selection=True,
        object_types={"EMPTY", "MESH"},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", use_space_transform=True, bake_space_transform=True,
        use_mesh_modifiers=True, mesh_smooth_type="FACE", use_triangles=True,
        use_tspace=False, colors_type="NONE", use_custom_props=False,
        add_leaf_bones=False, bake_anim=False, path_mode="AUTO", embed_textures=False,
        use_metadata=True)

    # ---- validation 1: re-import into an empty scene
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=FBX_PATH, use_custom_normals=True,
                             bake_space_transform=True, use_image_search=False)
    bpy.context.view_layer.update()
    imp_objs = {ob.name: ob for ob in bpy.context.scene.objects}
    re = {"objects": sorted(imp_objs.keys()),
          "lights": [o.name for o in imp_objs.values() if o.type == "LIGHT"],
          "cameras": [o.name for o in imp_objs.values() if o.type == "CAMERA"],
          "checks": {}}
    ok = True
    for name, s in src.items():
        ob = imp_objs.get(name)
        if ob is None or ob.type != "MESH":
            re["checks"][name] = {"present": False}
            ok = False
            continue
        r = mesh_stats(ob)
        c = {
            "present": True,
            "parent": ob.parent.name if ob.parent else None,
            "parent_ok": (ob.parent.name if ob.parent else None) == src_parent[name],
            "triangles_src": s["triangles"], "triangles_fbx": r["triangles"],
            "bbox_max_abs_diff": round(max(max(abs(a - b) for a, b in zip(s["bbox_min"], r["bbox_min"])),
                                           max(abs(a - b) for a, b in zip(s["bbox_max"], r["bbox_max"]))), 6),
            "volume_src_cm3": s["signed_volume_cm3"], "volume_fbx_cm3": r["signed_volume_cm3"],
            "materials_src": s["materials"], "materials_fbx": r["materials"],
            "rotation_deg": [round(math.degrees(a), 4) for a in ob.matrix_world.to_euler()],
            "scale": [round(v, 5) for v in ob.matrix_world.to_scale()],
        }
        c["non_manifold_edges_src"] = s["non_manifold_edges"]
        c["non_manifold_edges_fbx"] = r["non_manifold_edges"]
        c["min_triangle_area_mm2_fbx"] = r["min_triangle_area_mm2"]
        c["pass"] = (c["parent_ok"] and c["triangles_src"] == c["triangles_fbx"]
                     and s["non_manifold_edges"] == 0 and r["non_manifold_edges"] == 0
                     and r["min_triangle_area_mm2"] > 0.0
                     and c["bbox_max_abs_diff"] < 1e-4 and r["signed_volume_cm3"] > 0
                     and abs(r["signed_volume_cm3"] - s["signed_volume_cm3"]) < 0.01 * abs(s["signed_volume_cm3"]) + 1e-3
                     and c["materials_src"] == c["materials_fbx"])
        if name.startswith("Note_") and name != "Note_Clip":
            c["uv"] = note_uv_check(ob)
            c["pass"] = c["pass"] and c["uv"]["uv_u_range"] == [0.0, 1.0] \
                and c["uv"]["uv_v_range"] == [0.0, 1.0] \
                and c["uv"]["corr_u_worldX"] > 0.95 and c["uv"]["corr_v_worldZ"] > 0.95
        ok = ok and c["pass"]
        re["checks"][name] = c
    root_ob = imp_objs.get(ASSET)
    re["root_present"] = root_ob is not None and root_ob.type == "EMPTY"
    ok = ok and re["root_present"] and not re["lights"] and not re["cameras"]
    re["all_pass"] = ok

    # ---- validation 2: what Unity will receive
    unity = parse_fbx_for_unity(FBX_PATH)

    report = {
        "asset": ASSET,
        "blender": bpy.app.version_string,
        "parameters": P,
        "palette": {k: {"hex_srgb": v[0], "roughness": v[1], "unity_smoothness": round(1 - v[1], 2)}
                    for k, v in PALETTE.items()},
        "source_objects_blender_space": src,
        "source_asset_bbox_blender": asset_bbox(src),
        "triangles_total": sum(s["triangles"] for s in src.values()),
        "inner_floor": body_floor,
        "notes_uv_source": src_uv,
        "reimport_check": re,
        "unity_view_from_fbx": unity,
        "files": {"blend": BLEND_PATH, "fbx": FBX_PATH},
    }
    with open(REPORT_PATH, "w", encoding="utf-8") as fh:
        json.dump(report, fh, indent=2)
    print("S10_BUILD_DONE all_pass=%s tris=%d" % (ok, report["triangles_total"]))
    print("S10_ASSET_BBOX", report["source_asset_bbox_blender"])
    print("S10_UNITY_SIZE", unity["unity_asset_size_xyz"])


main()
