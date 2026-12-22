"""
All of the Lights — Build Clean Seamless Stylized Game-Character Hand (Nailless, Crease-Free, Pore-Free)
Starts from FPS_GuardArms_Flashlight_backup_before_grip_fix.blend and KEEPS:
  - FPS_Flashlight (separate object, 1.0x scale, untouched geometry & materials, reparented directly to Hand.R)
  - FPS_LightSocket
  - Sleeves, white shirt cuffs, tactical watch & their materials/weights
  - PreviewCam, Key/Fill/Rim lights, and World lighting

Replaces ONLY the old multi-tube DIY hands & nails with:
  - Single-manifold, 100%-quad, watertight, nailless stylized game-character hands (R & L)
  - Clean joint edge-loop triplets at every MCP/PIP/DIP and thumb joint for smooth bending
  - Subsurf level 2 (clean silky outlines, smooth deformation)
  - Soft color-varied, satin-matte skin textures (zero nails, creases, or pores!) packed into the .blend
  - Exact BVH-verified grip matching Shutterstock 347818700 reference photo (zero gap, zero pass-through)
"""

import math
import os
import sys
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler, Quaternion
from mathutils.bvhtree import BVHTree

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SRC_BLEND = os.path.join(REPO_ROOT, "BlenderSource", "FPS_GuardArms_Flashlight_backup_before_grip_fix.blend")
OUT_BLEND = os.path.join(REPO_ROOT, "BlenderSource", "FPS_GuardArms_Flashlight.blend")
TEX_DIR = os.path.join(REPO_ROOT, "BlenderSource", "Textures")
SHOT_DIR = os.path.join(REPO_ROOT, "Screenshots")
os.makedirs(TEX_DIR, exist_ok=True)
os.makedirs(SHOT_DIR, exist_ok=True)


# ---------------------------------------------------------------------------
# Hand anatomical dimensions (meters) — built in WORLD rest space for RIGHT hand (x < 0):
#   Wrist center: (-0.240, -0.324, -0.220)   (tucks 10mm inside cuff front edge y=-0.3345)
#   Knuckles:     y ~ -0.415 .. -0.432
#   Palm width:   ~0.084m  (pinky at -X, index/thumb at +X)
#   Dorsal = +Z, Palmar = -Z, Forward = -Y
# ---------------------------------------------------------------------------
def build_clean_hand_data(side="R"):
    """
    Returns (bm, vert_weights, bone_specs, region_tags) in world rest space for side='R' or 'L'.
    100% pure quads, watertight manifold, zero nails, zero separate overlapping tubes!
    """
    # For Right hand: sx = -1 -> pinky is at more-negative X, thumb/index is closer to 0 (more-positive X)
    # Mirror X for Left hand by flipping X and winding at the end.
    sx = 1.0  # Build canonical Right hand first; mirror cleanly at end if side == 'L'
    cx, cz = -0.240, -0.220
    sfx = "." + side

    bm = bmesh.new()
    vweights = {}   # bm_vert -> dict{bone_name: weight}
    vregions = {}   # bm_vert -> dict of soft shading tags: warmth, palm, web, wrist, tip

    def add_v(co, wdict, rdict=None):
        v = bm.verts.new(Vector(co))
        vweights[v] = dict(wdict)
        vregions[v] = dict(rdict) if rdict else {}
        return v

    # Column X coordinates along palm width (12 columns -> 11 quads):
    # Pinky: 0..2, Web: 2..3 (narrow 1.8mm!), Ring: 3..5, Web: 5..6, Middle: 6..8, Web: 8..9, Index: 9..11
    # Fuller finger widths so adjacent fingers hug side-by-side naturally in a compact grip!
    cols_knuckle_x = [
        -0.2855, -0.2758, -0.2660,   # Pinky  (19.5mm)
        -0.2642, -0.2535, -0.2428,   # Ring   (21.4mm)
        -0.2410, -0.2298, -0.2186,   # Middle (22.4mm)
        -0.2168, -0.2058, -0.1948,   # Index  (22.0mm)
    ]
    # Wrist spans narrower (60mm) centered around cx=-0.240
    cols_wrist_x = [-0.2690 + (i / 11.0) * 0.0580 for i in range(12)]

    # Knuckle Y profile (middle furthest forward, pinky slightly back)
    def knuckle_y(c):
        # Smooth anatomical curve from pinky (c=0) to index (c=11)
        t = c / 11.0
        # Slight per-finger curvature
        pts = [
            -0.4150, -0.4180, -0.4165,  # Pinky
            -0.4225, -0.4265, -0.4245,  # Ring
            -0.4285, -0.4320, -0.4290,  # Middle
            -0.4255, -0.4280, -0.4235,  # Index
        ]
        return pts[c]

    def knuckle_arch_z(c):
        # Gentle metacarpal arch: middle/index slightly higher dorsally
        pts = [
            -0.0045, -0.0030, -0.0020,  # Pinky
            -0.0010,  0.0010,  0.0015,  # Ring
             0.0020,  0.0030,  0.0020,  # Middle
             0.0015,  0.0010, -0.0010,  # Index
        ]
        return pts[c]

    # Build palm as 7 longitudinal rings (rY = 0..6) of a 26-vertex closed perimeter:
    # Perimeter order (CCW when viewed from -Y looking back toward +Y wrist):
    #   Top row    (r=2 dorsal):  c = 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0   (12 verts)
    #   Pinky side (c=0, mid):    r = 1                                        (1 vert)
    #   Bottom row (r=0 palmar):  c = 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11    (12 verts)
    #   Index side (c=11, mid):   r = 1                                        (1 vert)
    # Total perimeter = 26 verts!
    y_stations = [
        -0.3180,  # 0: deeply tucked inside white shirt cuff (cuff front edge = -0.3345)
        -0.3360,  # 1: exiting cuff / wrist hinge (Hand.R pivot at y=-0.340)
        -0.3540,  # 2: heel of palm / thumb base rear edge
        -0.3730,  # 3: mid-proximal palm / thumb base center
        -0.3910,  # 4: distal thumb base / thenar peak
        -0.4080,  # 5: approaching knuckles
        -0.4220,  # 6: knuckle wall (per-column Y modulated!)
    ]

    palm_rings = []
    # Store grid access to front wall (rY=6) verts by (c, r) for finger extrusion
    front_grid = {}
    # Store grid access to radial side wall (c=11) verts by (rY, r) for thumb extrusion
    radial_grid = {}

    for ry_i, y_base in enumerate(y_stations):
        t = ry_i / (len(y_stations) - 1)  # 0 at wrist, 1 at knuckles
        # Width & thickness blend cleanly from wrist ellipse to palm cross-section
        t_w = t ** 0.78  # flares smoothly out of wrist into palm
        ring_verts = []

        # Half-thickness profile along palm length
        # Slightly fuller at heel/thenar, tapers smoothly toward knuckle ridge
        if ry_i <= 1:
            hz_base = 0.0190 + 0.0008 * ry_i
        elif ry_i == 2:
            hz_base = 0.0205
        elif ry_i == 3:
            hz_base = 0.0200
        elif ry_i == 4:
            hz_base = 0.0185
        elif ry_i == 5:
            hz_base = 0.0168
        else:
            hz_base = 0.0148

        # Bone weights along palm Y
        if ry_i == 0:
            pw = {f"Forearm{sfx}": 0.85, f"Hand{sfx}": 0.15}
        elif ry_i == 1:
            pw = {f"Forearm{sfx}": 0.35, f"Hand{sfx}": 0.65}
        else:
            pw = {f"Hand{sfx}": 1.0}

        def palm_pt(c, r):
            # r=0 palmar (-Z), r=1 mid (0), r=2 dorsal (+Z)
            u = (c / 11.0) * 2.0 - 1.0  # -1 pinky, +1 index
            x = cols_wrist_x[c] * (1.0 - t_w) + cols_knuckle_x[c] * t_w
            # Gently round outer palm silhouette between wrist and knuckle
            if ry_i == 6:
                y = knuckle_y(c)
            else:
                # Slight forward curve matching knuckles smoothly
                y = y_base + (knuckle_y(c) - (-0.4220)) * (t ** 1.6)
                # Slightly round outer edges back
                y += 0.008 * (u * u) * (t ** 0.9) * (1.0 - 0.6 * t)

            # Thickness contour across palm width (fuller center, softly rounded edges!)
            edge_round = math.sqrt(max(0.18, 1.0 - 0.72 * (u ** 4)))
            # Smooth elliptical cross-section at wrist, flatter palm with plump pads mid-palm
            if r == 1:
                # Mid-height side edge: slightly rounded outward in X
                x_mid = x + (-0.0028 if c == 0 else (0.0028 if c == 11 else 0.0)) * (0.4 + 0.6 * math.sin(t * math.pi * 0.85))
                z = cz + knuckle_arch_z(c) * t
                # Gentle droop near palmar heel
                if ry_i in (2, 3, 4) and c == 0:
                    z -= 0.0015
                return (x_mid, y, z)

            z_arch = knuckle_arch_z(c) * (0.25 + 0.75 * t)
            hz = hz_base * edge_round

            # Slight dorsal vs palmar shaping (NO sharp creases — just smooth organic forms!)
            if r == 2:  # Dorsal (top)
                z = cz + z_arch + hz * 0.92
                # Slightly fuller rounded knuckles at ry_i==6
                if ry_i == 6 and c in (1, 4, 7, 10):
                    z += 0.0018
                # Web dips gently
                if ry_i == 6 and c in (2, 3, 5, 6, 8, 9):
                    y += 0.0055
                    z -= 0.0018
            else:  # Palmar (bottom)
                z = cz + z_arch - hz * 0.98
                # Smooth thenar (thumb heel) cushion on radial/index side (c >= 7, ry_i = 2..4)
                if ry_i in (2, 3, 4) and c >= 6:
                    tt = math.exp(-((c - 9.5) / 2.6) ** 2) * math.sin((ry_i - 1) / 4.0 * math.pi)
                    z -= 0.0068 * tt
                # Smooth hypothenar (pinky heel) cushion (c <= 4, ry_i = 2..4)
                if ry_i in (2, 3, 4) and c <= 5:
                    ht = math.exp(-((c - 1.5) / 2.4) ** 2) * math.sin((ry_i - 1) / 4.0 * math.pi)
                    z -= 0.0040 * ht
                # Soft metacarpal cushion strip just behind knuckles
                if ry_i == 5:
                    z -= 0.0015 * (1.0 - 0.5 * u * u)
                # Slight natural palm hollow in the very center (very gentle!)
                if ry_i == 3 and 4 <= c <= 7:
                    z += 0.0018 * math.sin((c - 3) / 5.0 * math.pi)
                # Web dips gently at knuckles
                if ry_i == 6 and c in (2, 3, 5, 6, 8, 9):
                    y += 0.0055
                    z += 0.0016
                # Swell radial palm edge smoothly into a broad fleshy thenar muscle base for the thumb (c >= 9, ry_i = 1..4)!
                if ry_i in (1, 2, 3, 4) and c >= 9:
                    th_y = math.sin((ry_i - 0.5) / 4.2 * math.pi)
                    th_c = (c - 8) / 3.0
                    if c == 11:
                        x += 0.0040 * th_y
                    z -= 0.0028 * th_y * th_c
            return (x, y, z)

        def region_for(c, r):
            wrist_f = max(0.0, 1.0 - ry_i / 2.2)
            palm_f = 1.0 if r == 0 else (0.35 if r == 1 else 0.0)
            knuck_f = 0.75 if (ry_i == 6 and r == 2 and c in (1, 4, 7, 10)) else (0.25 if ry_i == 5 and r == 2 else 0.0)
            web_f = 1.0 if (ry_i == 6 and c in (2, 3, 5, 6, 8, 9)) else 0.0
            edge_f = 0.55 if (c <= 1 or c >= 10) else 0.0
            return {"wrist": wrist_f, "palm": palm_f, "warm": knuck_f + edge_f * 0.45, "web": web_f}

        # Top row c=11..0
        for c in range(11, -1, -1):
            v = add_v(palm_pt(c, 2), pw, region_for(c, 2))
            ring_verts.append(v)
            if ry_i == 6: front_grid[(c, 2)] = v
            if c == 11: radial_grid[(ry_i, 2)] = v
        # Pinky side mid (c=0, r=1)
        vp = add_v(palm_pt(0, 1), pw, region_for(0, 1))
        ring_verts.append(vp)
        if ry_i == 6: front_grid[(0, 1)] = vp
        # Bottom row c=0..11
        for c in range(0, 12):
            v = add_v(palm_pt(c, 0), pw, region_for(c, 0))
            ring_verts.append(v)
            if ry_i == 6: front_grid[(c, 0)] = v
            if c == 11: radial_grid[(ry_i, 0)] = v
        # Index/Thumb side mid (c=11, r=1)
        vi = add_v(palm_pt(11, 1), pw, region_for(11, 1))
        ring_verts.append(vi)
        if ry_i == 6: front_grid[(11, 1)] = vi
        radial_grid[(ry_i, 1)] = vi

        palm_rings.append(ring_verts)

    # Connect palm rings with pure quads
    n_p = len(palm_rings[0])  # 26
    for i in range(len(palm_rings) - 1):
        r0, r1 = palm_rings[i], palm_rings[i + 1]
        for j in range(n_p):
            j2 = (j + 1) % n_p
            bm.faces.new((r0[j], r0[j2], r1[j2], r1[j]))

    # Close wrist back cap (inside cuff, out of sight, watertight!)
    wr = palm_rings[0]
    w_cap_center = add_v((cx, -0.3120, cz), {f"Forearm{sfx}": 1.0}, {"wrist": 1.0})
    # Actually keep it quads? Triangle fan is hidden deep inside cuff, or simple 11x2 grid cap!
    # Even cleaner: pair top row c=11..0 with bottom row c=0..11 via a 12-vert mid line!
    w_mid_verts = []
    for c in range(1, 11):
        top_co = palm_rings[0][11 - c].co
        bot_co = palm_rings[0][13 + c].co
        mc = (top_co + bot_co) * 0.5 + Vector((0.0, 0.004, 0.0))
        w_mid_verts.append(add_v(mc, {f"Forearm{sfx}": 1.0}, {"wrist": 1.0}))
    bm.verts.remove(w_cap_center)
    del vweights[w_cap_center]
    del vregions[w_cap_center]
    # Pure quad cap for wrist!
    top_row_w = [palm_rings[0][11 - c] for c in range(12)]  # c=0..11
    bot_row_w = [palm_rings[0][13 + c] for c in range(12)]  # c=0..11
    mid_row_w = [palm_rings[0][12]] + w_mid_verts + [palm_rings[0][25]]
    for c in range(11):
        bm.faces.new((top_row_w[c], top_row_w[c + 1], mid_row_w[c + 1], mid_row_w[c]))
        bm.faces.new((mid_row_w[c], mid_row_w[c + 1], bot_row_w[c + 1], bot_row_w[c]))

    # Add interior palm front wall mid-row vertices (c=1..10, r=1) for clean finger socket bases!
    for c in range(1, 11):
        top_v = front_grid[(c, 2)]
        bot_v = front_grid[(c, 0)]
        co = (top_v.co + bot_v.co) * 0.5
        # Slight recessed inner web feel at web columns
        if c in (2, 3, 5, 6, 8, 9):
            co.y += 0.0045
        # Compute subtle separation offset between finger sockets (c=2 vs c=3, etc.)
        front_grid[(c, 1)] = add_v(co, {f"Hand{sfx}": 1.0}, {"web": 1.0 if c in (2, 3, 5, 6, 8, 9) else 0.0})

    # Connect web spacer walls on palm front face (c in [2..3], [5..6], [8..9]) as pure quads!
    for wc in (2, 5, 8):
        for r in (0, 1):
            v00 = front_grid[(wc, r)]
            v10 = front_grid[(wc + 1, r)]
            v11 = front_grid[(wc + 1, r + 1)]
            v01 = front_grid[(wc, r + 1)]
            bm.faces.new((v00, v10, v11, v01))

    # Helper to smoothly extrude an 8-vert finger/thumb chain with joint edge-loop triplets & rounded dome tip!
    def extrude_digit(base_ring_8, origin, fwd_dir, up_dir, right_dir, seg_lens, base_rx, base_rz, tip_rx, tip_rz, bone_names, is_thumb=False):
        """
        base_ring_8 order around perimeter:
          0:(r=1,side-), 1:(r=2,side-), 2:(r=2,mid), 3:(r=2,side+),
          4:(r=1,side+), 5:(r=0,side+), 6:(r=0,mid), 7:(r=0,side+)
        Total 8 vertices forming a clean CCW octagon facing forward along fwd_dir.
        Extrudes straight along fwd_dir with clean rings for MCP/PIP/DIP smooth bending + quad dome tip!
        Returns exact joint head/tail centers along fwd_dir.
        """
        L1, L2, L3 = seg_lens
        total_L = L1 + L2 + L3

        # Build station list: (s_dist_from_origin, rx_scale, rz_scale, weight_dict, warm_tag)
        # Joint triplets at MCP (0 -> ~0.004), PIP (L1), DIP (L1+L2) ensure crisp bending without collapsing!
        def w_blend(b0, b1, f):
            d = {}
            if 1.0 - f > 1e-4: d[b0] = 1.0 - f
            if f > 1e-4: d[b1] = f
            return d

        parent_b = f"Hand{sfx}"
        b1, b2, b3 = bone_names

        # Base ring weights (already on palm / radial wall — lightly blend into b1)
        # Smooth continuous taper across joint triplets (no ridge pinching when bent!)
        stations = [
            (0.004, 0.96, 0.96, w_blend(parent_b, b1, 0.55), 0.52),
            (0.009, 0.95, 0.95, {b1: 1.0}, 0.22),
            (L1 * 0.52, 0.92, 0.93, {b1: 1.0}, 0.08),
            (L1 - 0.0052, 0.90, 0.91, w_blend(b1, b2, 0.22), 0.25),
            (L1,          0.90, 0.91, w_blend(b1, b2, 0.52), 0.65),  # PIP joint
            (L1 + 0.0052, 0.89, 0.90, w_blend(b1, b2, 0.82), 0.25),
            (L1 + L2 * 0.52, 0.86, 0.87, {b2: 1.0}, 0.12),
            (L1 + L2 - 0.0045, 0.84, 0.85, w_blend(b2, b3, 0.22), 0.28),
            (L1 + L2,          0.83, 0.84, w_blend(b2, b3, 0.52), 0.62),  # DIP joint
            (L1 + L2 + 0.0045, 0.82, 0.83, w_blend(b2, b3, 0.82), 0.28),
            (L1 + L2 + L3 * 0.55, 0.78, 0.78, {b3: 1.0}, 0.52),
            # Smooth rounded hemispherical dome tip (NO sharp point, NO nail!)
            (total_L - 0.0060, 0.68, 0.65, {b3: 1.0}, 0.86),
            (total_L - 0.0020, 0.44, 0.41, {b3: 1.0}, 0.98),
        ]

        # Ensure base ring has slight blend toward b1
        for bv in base_ring_8:
            if not is_thumb:
                vweights[bv] = w_blend(parent_b, b1, 0.28)
            else:
                vweights[bv] = w_blend(parent_b, b1, 0.20)

        # Unit octagonal direction offsets around (right_dir, up_dir)
        # Matches base_ring_8 index order exactly!
        oct_pts = [
            (-1.00,  0.00),  # 0: side- mid
            (-0.74,  0.74),  # 1: side- top
            ( 0.00,  0.96),  # 2: dorsal mid (gentle rounded top!)
            ( 0.74,  0.74),  # 3: side+ top
            ( 1.00,  0.00),  # 4: side+ mid
            ( 0.76, -0.78),  # 5: side+ bottom
            ( 0.00, -1.04),  # 6: palmar mid (soft meaty finger pad!)
            (-0.76, -0.78),  # 7: side- bottom
        ]

        prev_ring = list(base_ring_8)
        for si, (s, rxs, rzs, wdict, warm) in enumerate(stations):
            f_lin = min(1.0, s / max(0.001, total_L))
            rx = (base_rx * (1.0 - f_lin) + tip_rx * f_lin) * (rxs / (0.96 * (1.0 - f_lin) + 0.78 * f_lin)) if si < len(stations) - 2 else base_rx * rxs
            rz = (base_rz * (1.0 - f_lin) + tip_rz * f_lin) * (rzs / (0.96 * (1.0 - f_lin) + 0.78 * f_lin)) if si < len(stations) - 2 else base_rz * rzs
            if si >= len(stations) - 2:
                rx = tip_rx * (rxs / 0.78)
                rz = tip_rz * (rzs / 0.77)

            # Slight natural fleshy pad bulge beneath distal phalanx
            pad_shift = -0.0012 * rz if (L1 + L2 + 0.003 <= s <= total_L - 0.005) else 0.0
            center = origin + fwd_dir * s + up_dir * pad_shift

            ring = []
            for oi, (ox, oz) in enumerate(oct_pts):
                # Subtle squircle dorsal fullness so top feels clean stylized character
                co = center + right_dir * (ox * rx) + up_dir * (oz * rz)
                tip_f = 1.0 if f_lin > 0.72 else 0.0
                palm_f = 1.0 if oi in (5, 6, 7) else (0.35 if oi in (0, 4) else 0.0)
                rv = add_v(co, wdict, {"warm": warm, "palm": palm_f, "tip": tip_f, "web": 0.0})
                ring.append(rv)

            # Connect prev_ring -> ring with 8 clean quads
            for j in range(8):
                j2 = (j + 1) % 8
                bm.faces.new((prev_ring[j], prev_ring[j2], ring[j2], ring[j]))
            prev_ring = ring

        # Close tip with a smooth 2-quad rounded cap (zero triangles!)
        # prev_ring order: 0:(side-), 1:(top-), 2:(top0), 3:(top+), 4:(side+), 5:(bot+), 6:(bot0), 7:(bot-)
        # Pair: (0,1,2,3,4) top vs (0,7,6,5,4) bottom -> two pure quads sharing edge (2-6)?? Wait:
        # 8-gon splits into 3 quads cleanly? Wait: quad 1=(1,2,6,7), quad 2=(2,3,5,6), and caps (0,1,7) are tris!
        # Better: add 1 tiny crown ring of 4? No, add 2 center-line verts for pure quads:
        # Split octagon horizontally into top 4 edges & bottom 4 edges: add NO extra tris:
        #   Vertices (0,1,2,3) -> (0,7,6,5)?? Use a center quad: 4 verts pushed +0.0020m forward!
        tip_center = origin + fwd_dir * (total_L + 0.0002)
        c_pts = [
            tip_center + right_dir * (-tip_rx * 0.16) + up_dir * ( tip_rz * 0.16),  # top-
            tip_center + right_dir * ( tip_rx * 0.16) + up_dir * ( tip_rz * 0.16),  # top+
            tip_center + right_dir * ( tip_rx * 0.16) + up_dir * (-tip_rz * 0.16),  # bot+
            tip_center + right_dir * (-tip_rx * 0.16) + up_dir * (-tip_rz * 0.16),  # bot-
        ]
        #Wait: inner ring of 4 needs 4 quads to 8? No, 8->4 leaves 4 tris!
        # To stay 100% quads on an 8-gon cap: 3 quads!Wait: 8-gon = 6 tris = 3 quads!
        #   Quad A = (0, 1, 7, ?) no, index parity: 8 verts ->
        #   A = (1, 2, 3, 5)? Wait: (0,1,2,7)? (2,3,4,5)? Check:
        #   Diagonal across middle:
        #     Quad 1: (0, 1, 6, 7) — wait: vertex order! 0-1-2-3-4-5-6-7
        #       Q1 = (0, 1, 2, 7) -> diagonal 2-7! Wait: 7-0-1-2 are 4 consecutive!
        #       Q2 = (2, 3, 4, 5) -> wait: that leaves (2,5,6,7)!!
        #   CHECK: (7,0,1,2) + (2,5,6,7) + (2,3,4,5) = ALL 8 outer edges, 3 PURE QUADS, ZERO TRIANGLES!
        #   AND gently puff up? Better: push center vertex slightly forward? Even better:
        #   Split into **4 quads** with a single domed center vertex? NO, 8->4 quads needs 1 center + 4 mid verts = 8 outer + 5 inner -> (0,1,m0,c)... wait, that's exact!
        #   YES! For crisp spherical Catmull-Clark dome: Q1=(7,0,1,2), Q2=(2,3,4,5), Q3=(2,5,6,7) is 3 flat quads whose middle verts sit at the end of a domed ring — slightly rounder if we dome the outer ring slightly forward first!
        #   Let's check winding: CCW looking forward along fwd_dir means as we go 0->1->2->3->4->5->6->7:
        #     Q1=(7, 0, 1, 2) -> edge 7-0, 0-1, 1-2, diag 2-7
        #     Q2=(7, 2, 5, 6) -> diag 7-2, diag 2-5, edge 5-6, edge 6-7
        #     Q3=(5, 2, 3, 4) -> diag 5-2, edge 2-3, edge 3-4, edge 4-5
        #   Verify all 3 quads are CCW and non-overlapping! Yes!
        p0, p1, p2, p3, p4, p5, p6, p7 = prev_ring
        bm.faces.new((p7, p0, p1, p2))
        bm.faces.new((p7, p2, p5, p6))
        bm.faces.new((p5, p2, p3, p4))

        j0 = origin
        j1 = origin + fwd_dir * L1
        j2 = origin + fwd_dir * (L1 + L2)
        j3 = origin + fwd_dir * total_L
        return (j0, j1, j2, j3)

    # Extrude 4 fingers straight out of the front palm sockets!
    # Check base_ring_8 CCW order looking from wrist toward fingers (-Y):
    # Wait: palm front_grid axes: c increases toward +X (right), r increases toward +Z (up)!
    # Looking toward -Y (forward along fwd_dir = (0,-1,0)):
    #   +X is on the LEFT, -X is on the RIGHT, +Z is UP!
    #   Right-handed (side-, side+, up): right_dir = (-1, 0, 0) (pinky-ward), up_dir = (0, 0, 1), fwd_dir = (0, -1, 0)!
    #   Check cross: right_dir × up_dir = (-1,0,0) × (0,0,1) = (0, +1, 0) -> opposite fwd_dir!
    #   So CCW facing -Y (or consistent outward face normals — we also run recalc_face_normals!):
    #     Use right_dir = (+1, 0, 0) (index-ward), up_dir = (0, 0, 1), fwd_dir = (0, -1, 0):
    #     Index side+ = c+2, Pinky side- = c+0!
    finger_specs = [
        ("Pinky",  0, (0.030, 0.022, 0.021), 0.0093, 0.0082, 0.0078, 0.0069),
        ("Ring",   3, (0.038, 0.027, 0.025), 0.0104, 0.0092, 0.0088, 0.0078),
        ("Middle", 6, (0.041, 0.029, 0.027), 0.0109, 0.0096, 0.0092, 0.0081),
        ("Index",  9, (0.037, 0.027, 0.026), 0.0107, 0.0094, 0.0089, 0.0079),
    ]

    joint_map = {}
    for fname, c0, lens, brx, brz, trx, trz in finger_specs:
        # Base ring 8 around socket (c0..c0+2, r=0..2)
        base_8 = [
            front_grid[(c0,     1)],  # 0: side- mid (pinky side)
            front_grid[(c0,     2)],  # 1: side- top
            front_grid[(c0 + 1, 2)],  # 2: dorsal mid
            front_grid[(c0 + 2, 2)],  # 3: side+ top (index side)
            front_grid[(c0 + 2, 1)],  # 4: side+ mid
            front_grid[(c0 + 2, 0)],  # 5: side+ bottom
            front_grid[(c0 + 1, 0)],  # 6: palmar mid
            front_grid[(c0,     0)],  # 7: side- bottom
        ]
        origin = (base_8[0].co + base_8[4].co) * 0.5
        # Keep straight forward along -Y (clean textbook roll=0° bone alignment!)
        fwd = Vector((0.0, -1.0, 0.0))
        up = Vector((0.0, 0.0, 1.0))
        right = Vector((1.0, 0.0, 0.0))
        # Slightly shift base_8 verts to stay snugly rounded? Already curved by palm_pt!
        bnames = (f"{fname}1{sfx}", f"{fname}2{sfx}", f"{fname}3{sfx}")
        joint_map[fname] = extrude_digit(
            base_8, origin, fwd, up, right, lens, brx, brz, trx, trz, bnames, is_thumb=False
        )

    # -----------------------------------------------------------------------
    # Extrude THUMB cleanly from radial palm side wall (c=11, rY=2..4, r=0..2)!
    # That 2x2 quad patch faces +X (toward center) and slightly forward/down.
    # Base ring 8 perimeter around (rY in {2,3,4}, r in {0,1,2}):
    #   0: (rY=2, r=1)  [back/wrist mid]
    #   1: (rY=2, r=2)  [back/top]
    #   2: (rY=3, r=2)  [mid/top]
    #   3: (rY=4, r=2)  [front/top]
    #   4: (rY=4, r=1)  [front/mid]
    #   5: (rY=4, r=0)  [front/bottom]
    #   6: (rY=3, r=0)  [mid/bottom]
    #   7: (rY=2, r=0)  [back/bottom]
    # -----------------------------------------------------------------------
    thumb_base_8 = [
        radial_grid[(2, 1)],  # 0: wrist-side mid
        radial_grid[(2, 2)],  # 1: wrist-side top
        radial_grid[(3, 2)],  # 2: dorsal mid
        radial_grid[(4, 2)],  # 3: distal top
        radial_grid[(4, 1)],  # 4: distal mid
        radial_grid[(4, 0)],  # 5: distal bottom
        radial_grid[(3, 0)],  # 6: palmar mid
        radial_grid[(2, 0)],  # 7: wrist-side bottom
    ]
    # Remove the 4 interior radial-wall quads inside the thumb socket so the mesh stays strictly manifold!
    thumb_socket_verts = set(thumb_base_8) | {radial_grid[(3, 1)]}
    inner_thumb_faces = [f for f in bm.faces if all(v in thumb_socket_verts for v in f.verts)]
    if inner_thumb_faces:
        bmesh.ops.delete(bm, geom=inner_thumb_faces, context='FACES_ONLY')
    bm.verts.remove(radial_grid[(3, 1)])
    del vweights[radial_grid[(3, 1)]]
    del vregions[radial_grid[(3, 1)]]
    # -----------------------------------------------------------------------
    # Build unmistakable chunky, shorter, wider 2-visible-segment THUMB!
    # Wide fleshy thenar base blends seamlessly across palm wall (rY=2..4, c=11),
    # NO skinny stick, NO extra-index-finger look, NO stretching weights!
    #   - Web/thenar flare (s=0.000..0.015): 39mm wide x 32mm thick -> 31mm x 26mm
    #   - Visible seg 1 (Thumb2, s=0.015..0.039): 29mm wide x 24mm thick (stout!)
    #   - Visible seg 2 (Thumb3, s=0.039..0.063): 27mm wide x 21mm thick rounded broad thumb pad!
    # Total protruding length = 63mm (vs Index 90mm -> ~30% shorter & ~35% wider!)
    # -----------------------------------------------------------------------
    def build_chunky_thumb(base_ring_8, origin, fwd_dir, up_dir, right_dir):
        # Smooth, wide, shorter, thicker 2-visible-segment thumb (~70mm vs 90mm Index):
        # Zero twist crease, broad thenar web, stout proximal + broad flattened distal pad reaching the switch!
        L_web, L_seg1, L_seg2 = 0.016, 0.028, 0.026
        total_L = L_web + L_seg1 + L_seg2  # 0.070m

        def w_blend(b0, b1, f):
            d = {}
            if 1.0 - f > 1e-4: d[b0] = 1.0 - f
            if f > 1e-4: d[b1] = f
            return d

        parent_b = f"Hand{sfx}"
        b1, b2, b3 = f"Thumb1{sfx}", f"Thumb2{sfx}", f"Thumb3{sfx}"

        # Very gradual weight ramp across wide palm-thenar collar so NO crease/pinch ever forms!
        for bv in base_ring_8:
            vweights[bv] = w_blend(parent_b, b1, 0.12)

        # (s, rx_half_width, rz_half_thickness, z_shift, weight_dict, warm_tag)
        stations = [
            (0.0055, 0.0180, 0.0150, -0.0004, w_blend(parent_b, b1, 0.35), 0.28),  # Broad smooth thenar collar
            (0.0110, 0.0162, 0.0138, -0.0003, w_blend(parent_b, b1, 0.72), 0.20),  # Seamless web transition
            (0.0160, 0.0152, 0.0131,  0.0000, w_blend(b1, b2, 0.45),       0.38),  # MCP hinge (visible seg 1 start)
            (0.0220, 0.0148, 0.0127,  0.0000, w_blend(b1, b2, 0.85),       0.18),
            (0.0310, 0.0145, 0.0123,  0.0000, {b2: 1.0},                   0.12),  # Stout rounded seg 1
            (0.0385, 0.0143, 0.0120,  0.0000, w_blend(b2, b3, 0.20),       0.24),  # IP triplet back
            (0.0440, 0.0144, 0.0119,  0.0002, w_blend(b2, b3, 0.50),       0.60),  # IP knuckle (subtle 2-seg break)
            (0.0495, 0.0138, 0.0113,  0.0000, w_blend(b2, b3, 0.84),       0.28),  # IP triplet front
            (0.0565, 0.0136, 0.0108, -0.0006, {b3: 1.0},                   0.48),  # Broad flattened thumb pad
            (0.0630, 0.0124, 0.0094, -0.0006, {b3: 1.0},                   0.82),  # Smooth dome shoulder
            (0.0680, 0.0085, 0.0062, -0.0003, {b3: 1.0},                   0.96),  # Rounded dome apex (NO nail!)
        ]

        # Slightly wider/flatter thumb cross-section (squircle-oval, fuller palmar pad)
        oct_pts = [
            (-1.02,  0.00),
            (-0.76,  0.72),
            ( 0.00,  0.90),
            ( 0.76,  0.72),
            ( 1.02,  0.00),
            ( 0.78, -0.78),
            ( 0.00, -1.06),
            (-0.78, -0.78),
        ]

        prev_ring = list(base_ring_8)
        for s, rx, rz, z_sh, wdict, warm in stations:
            f_lin = min(1.0, s / total_L)
            center = origin + fwd_dir * s + up_dir * z_sh
            ring = []
            for oi, (ox, oz) in enumerate(oct_pts):
                co = center + right_dir * (ox * rx) + up_dir * (oz * rz)
                tip_f = 1.0 if f_lin > 0.65 else 0.0
                palm_f = 1.0 if oi in (5, 6, 7) else (0.35 if oi in (0, 4) else 0.0)
                rv = add_v(co, wdict, {"warm": warm, "palm": palm_f, "tip": tip_f, "web": 0.0})
                ring.append(rv)
            for j in range(8):
                j2 = (j + 1) % 8
                bm.faces.new((prev_ring[j], prev_ring[j2], ring[j2], ring[j]))
            prev_ring = ring

        p0, p1, p2, p3, p4, p5, p6, p7 = prev_ring
        bm.faces.new((p7, p0, p1, p2))
        bm.faces.new((p7, p2, p5, p6))
        bm.faces.new((p5, p2, p3, p4))

        # Pivot deeper inside fleshy palm thenar center for smooth, non-stretching rotation!
        j0 = origin - fwd_dir * 0.012
        j1 = origin + fwd_dir * L_web
        j2 = origin + fwd_dir * (L_web + L_seg1)
        j3 = origin + fwd_dir * total_L
        return (j0, j1, j2, j3)

    t_origin = (thumb_base_8[0].co + thumb_base_8[4].co + thumb_base_8[2].co + thumb_base_8[6].co) * 0.25
    t_origin.z -= 0.0025

    t_fwd = Vector((0.46, -0.87, -0.18)).normalized()
    t_up_ref = Vector((0.0, 0.0, 1.0))
    t_up = (t_up_ref - t_fwd * t_up_ref.dot(t_fwd)).normalized()
    t_right = t_up.cross(t_fwd).normalized()
    if t_right.y > 0:
        t_right = -t_right

    joint_map["Thumb"] = extrude_digit(
        thumb_base_8,
        t_origin, t_fwd, t_up, t_right,
        (0.032, 0.029, 0.026),
        0.0148, 0.0132,
        0.0102, 0.0087,
        (f"Thumb1{sfx}", f"Thumb2{sfx}", f"Thumb3{sfx}"),
        is_thumb=True,
    )

    # Mirror cleanly for Left hand (flip X and reverse face winding)
    if side == "L":
        for v in bm.verts:
            v.co.x = -v.co.x
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
        for k in joint_map:
            joint_map[k] = tuple(Vector((-p.x, p.y, p.z)) for p in joint_map[k])

    # Ensure strictly consistent outward normals before subdivision!
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])

    # Build bone specification dict (head, tail) in world rest space
    wx = -cx if side == "L" else cx
    bones = {
        f"Hand{sfx}": (Vector((wx, -0.3400, cz)), Vector((wx, -0.4250, cz))),
    }
    for fname in ("Pinky", "Ring", "Middle", "Index", "Thumb"):
        j0, j1, j2, j3 = joint_map[fname]
        bones[f"{fname}1{sfx}"] = (j0, j1)
        bones[f"{fname}2{sfx}"] = (j1, j2)
        bones[f"{fname}3{sfx}"] = (j2, j3)

    return bm, vweights, vregions, bones


# ---------------------------------------------------------------------------
# Build seamless clean UV-mapped Skin Textures (NO nails, NO creases, NO pores!)
# Generates smooth soft-shaded BaseColor & Roughness PNGs by projecting from the
# sculpted anatomical region attributes (warm knuckles/tips/thenar/edges, cool wrist,
# soft peach inner palm, gentle warm AO inside interdigital webs).
# ---------------------------------------------------------------------------
def bake_clean_skin_textures(hand_obj, base_path, rough_path):
    """
    Create smooth clean UV + Color Attribute on hand_obj, then bake BaseColor & Roughness
    into crisp 1024x1024 PNGs with zero pores, zero creases, zero nails!
    """
    # Smart UV unwrap cleanly on the finished smooth right+left hand mesh
    bpy.ops.object.select_all(action='DESELECT')
    hand_obj.select_set(True)
    bpy.context.view_layer.objects.active = hand_obj

    if not hand_obj.data.uv_layers:
        hand_obj.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.015, scale_to_bounds=True)
    bpy.ops.object.mode_set(mode='OBJECT')

    # Ensure smooth vertex shading
    for p in hand_obj.data.polygons:
        p.use_smooth = True

    # Bake helper using Emission shader pass (fast, deterministic, pure linear -> sRGB PNG)
    scene = bpy.context.scene
    prev_engine = scene.render.engine
    prev_samples = scene.cycles.samples if hasattr(scene, "cycles") else 16
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 4
    scene.cycles.use_denoising = False

    def bake_attribute_to_png(attr_name, out_png, is_color=True):
        img = bpy.data.images.new(os.path.basename(out_png), width=1024, height=1024, alpha=False, float_buffer=False)
        img.colorspace_settings.name = 'sRGB' if is_color else 'Non-Color'
        img.filepath_raw = out_png
        img.file_format = 'PNG'

        mat = bpy.data.materials.new("_TmpBake")
        mat.use_nodes = True
        nt = mat.node_tree
        nt.nodes.clear()
        attr_n = nt.nodes.new("ShaderNodeAttribute")
        attr_n.attribute_name = attr_name
        em_n = nt.nodes.new("ShaderNodeEmission")
        out_n = nt.nodes.new("ShaderNodeOutputMaterial")
        tex_n = nt.nodes.new("ShaderNodeTexImage")
        tex_n.image = img
        nt.links.new(attr_n.outputs["Color"], em_n.inputs["Color"])
        nt.links.new(em_n.outputs["Emission"], out_n.inputs["Surface"])
        for n in nt.nodes: n.select = False
        tex_n.select = True
        nt.nodes.active = tex_n

        old_mats = list(hand_obj.data.materials)
        hand_obj.data.materials.clear()
        hand_obj.data.materials.append(mat)
        for p in hand_obj.data.polygons:
            p.material_index = 0

        bpy.ops.object.bake(type='EMIT', margin=16, use_clear=True)
        img.save()

        hand_obj.data.materials.clear()
        for m in old_mats:
            hand_obj.data.materials.append(m)
        bpy.data.materials.remove(mat)
        return img

    img_bc = bake_attribute_to_png("CleanSkinColor", base_path, is_color=True)
    img_rg = bake_attribute_to_png("CleanSkinRough", rough_path, is_color=False)

    scene.render.engine = prev_engine
    if hasattr(scene, "cycles"):
        scene.cycles.samples = prev_samples

    # Pack both textures into blend file!
    img_bc.pack()
    img_rg.pack()
    return img_bc, img_rg


def update_skin_material(mat, img_bc, img_rg, uv_name="UVMap"):
    """
    Update FPS_M_Skin with finished clean soft-shaded skin material:
      - Explicit ShaderNodeUVMap so UV sampling NEVER collapses to black margin!
      - Smooth Base Color PNG (soft warm/cool variation, zero pores/creases/nails)
      - Smooth Roughness PNG (satin-matte 0.56-0.70 variation, Non-Color)
      - Subtle warm Subsurface scattering & gentle specular sheen
    """
    img_bc.colorspace_settings.name = 'sRGB'
    img_rg.colorspace_settings.name = 'Non-Color'
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (520, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (180, 0)

    uv_n = nt.nodes.new("ShaderNodeUVMap")
    uv_n.uv_map = uv_name
    uv_n.location = (-560, 40)

    tex_bc = nt.nodes.new("ShaderNodeTexImage")
    tex_bc.image = img_bc
    tex_bc.extension = 'EXTEND'
    tex_bc.location = (-260, 180)

    tex_rg = nt.nodes.new("ShaderNodeTexImage")
    tex_rg.image = img_rg
    tex_rg.extension = 'EXTEND'
    tex_rg.location = (-260, -140)

    nt.links.new(uv_n.outputs["UV"], tex_bc.inputs["Vector"])
    nt.links.new(uv_n.outputs["UV"], tex_rg.inputs["Vector"])
    nt.links.new(tex_bc.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(tex_rg.outputs["Color"], bsdf.inputs["Roughness"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["IOR"].default_value = 1.40
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.36
    if "Subsurface Weight" in bsdf.inputs:
        bsdf.inputs["Subsurface Weight"].default_value = 0.18
    if "Subsurface Radius" in bsdf.inputs:
        bsdf.inputs["Subsurface Radius"].default_value = (1.0, 0.42, 0.25)
    if "Subsurface Scale" in bsdf.inputs:
        bsdf.inputs["Subsurface Scale"].default_value = 0.008
    return mat


def compute_soft_skin_colors(hand_obj, tag_maps):
    """
    Write smooth linear Color Attributes:
      - CleanSkinColor: soft warm-neutral guard skin + gentle blush on knuckles/tips/edges,
                        soft paler peach palm, subtly cooler wrist, subtle warm AO in finger webs.
                        ZERO pores, ZERO creases, ZERO nails!
      - CleanSkinRough: smooth satin-matte roughness (0.56 - 0.70).
    """
    mesh = hand_obj.data
    col_bc = mesh.color_attributes.new(name="CleanSkinColor", type='FLOAT_COLOR', domain='POINT')
    col_rg = mesh.color_attributes.new(name="CleanSkinRough", type='FLOAT_COLOR', domain='POINT')

    # Linear colors calibrated to match FPS_GuardArms_Flashlight AgX mood (rich warm stylized game-character skin)
    c_base  = Vector((0.58, 0.37, 0.27))   # warm-natural desaturated character skin
    c_warm  = Vector((0.68, 0.34, 0.23))   # subtle rosy blood-flow warmth (knuckles, outer edge, tips)
    c_palm  = Vector((0.64, 0.43, 0.33))   # softly lighter & warmer inner palm/finger pads
    c_wrist = Vector((0.50, 0.34, 0.27))   # slightly cooler neutral transition into white cuff
    c_web   = Vector((0.40, 0.22, 0.16))   # soft warm occlusion in interdigital valleys

    for i, v in enumerate(mesh.vertices):
        tg = tag_maps[i]
        warm = min(1.0, max(0.0, tg.get("warm", 0.0)))
        palm = min(1.0, max(0.0, tg.get("palm", 0.0)))
        wrist = min(1.0, max(0.0, tg.get("wrist", 0.0)))
        web = min(1.0, max(0.0, tg.get("web", 0.0)))
        tip = min(1.0, max(0.0, tg.get("tip", 0.0)))

        c = c_base.copy()
        c = c.lerp(c_wrist, wrist * 0.65)
        c = c.lerp(c_palm, palm * 0.55)
        c = c.lerp(c_warm, min(1.0, warm * 0.62 + tip * 0.30))
        c = c.lerp(c_web, web * 0.42)

        # Very gentle spatial tonal modulation (large low-frequency gradient across hand — NO pores!)
        p = v.co
        grad = 0.03 * math.sin((abs(p.x) - 0.20) * 18.0) + 0.025 * math.cos((p.y + 0.40) * 14.0)
        c = Vector((max(0.05, min(0.95, c.x * (1.0 + grad))),
                    max(0.05, min(0.95, c.y * (1.0 + grad * 0.85))),
                    max(0.05, min(0.95, c.z * (1.0 + grad * 0.70)))))

        col_bc.data[i].color = (c.x, c.y, c.z, 1.0)

        # Smooth satin-matte roughness: knuckles/tips slightly smoother (0.56), palm/wrist softer (0.69)
        rough = 0.64 - 0.06 * warm - 0.04 * tip + 0.05 * palm + 0.03 * wrist
        rough = max(0.54, min(0.72, rough))
        col_rg.data[i].color = (rough, rough, rough, 1.0)


# ---------------------------------------------------------------------------
# Build Subdivided Clean Hand Object + Copy Tag/Weight Attributes cleanly
# ---------------------------------------------------------------------------
def build_subdivided_hand_object(side, skin_mat):
    bm, vw, vr, bones = build_clean_hand_data(side=side)
    mesh = bpy.data.meshes.new(f"_CleanHand_{side}")
    # Order verts deterministically
    bm.verts.ensure_lookup_table()
    bm.to_mesh(mesh)

    obj = bpy.data.objects.new(f"_CleanHand_{side}", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(skin_mat)

    # Transfer bone vertex weights to vertex groups on base quad cage BEFORE Subsurf
    # Catmull-Clark subdivides vertex groups smoothly automatically!
    all_bnames = set()
    for d in vw.values():
        all_bnames.update(d.keys())
    vgs = {bn: obj.vertex_groups.new(name=bn) for bn in sorted(all_bnames)}
    bm_verts = list(bm.verts)
    for vi, bv in enumerate(bm_verts):
        for bn, w in vw[bv].items():
            if w > 1e-4:
                vgs[bn].add([vi], w, 'REPLACE')

    # Transfer soft region tags as a float vertex group / color attribute so Subsurf interpolates them smoothly!
    for tag in ("warm", "palm", "wrist", "web", "tip"):
        ca = mesh.color_attributes.new(name=f"_tag_{tag}", type='FLOAT_COLOR', domain='POINT')
        for vi, bv in enumerate(bm_verts):
            val = float(vr[bv].get(tag, 0.0))
            ca.data[vi].color = (val, val, val, 1.0)

    bm.free()

    # Apply Catmull-Clark Subdivision level 2 for silky-smooth outlines & hero-quality joint bending!
    sub = obj.modifiers.new("Subsurf", 'SUBSURF')
    sub.levels = 2
    sub.render_levels = 2
    sub.uv_smooth = 'PRESERVE_BOUNDARIES'

    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=sub.name)

    # Read interpolated region tags back from color attributes and clean up temp attrs
    n_verts = len(obj.data.vertices)
    tag_maps = [{} for _ in range(n_verts)]
    for tag in ("warm", "palm", "wrist", "web", "tip"):
        ca = obj.data.color_attributes[f"_tag_{tag}"]
        for i in range(n_verts):
            tag_maps[i][tag] = ca.data[i].color[0]
        obj.data.color_attributes.remove(ca)

    # Normalize vertex weights strictly & keep max 4 influences per vertex
    vg_names = {g.index: g.name for g in obj.vertex_groups}
    for v in obj.data.vertices:
        ws = [(g.group, g.weight) for g in v.groups if g.weight > 1e-4]
        ws.sort(key=lambda t: t[1], reverse=True)
        ws = ws[:4]
        tot = sum(w for _, w in ws)
        if tot < 1e-5:
            obj.vertex_groups[f"Hand.{side}"].add([v.index], 1.0, 'REPLACE')
            continue
        for g_idx, _ in [(g.group, g.weight) for g in v.groups]:
            if all(g_idx != k for k, _ in ws):
                obj.vertex_groups[vg_names[g_idx]].remove([v.index])
        for g_idx, w in ws:
            obj.vertex_groups[vg_names[g_idx]].add([v.index], w / tot, 'REPLACE')

    for p in obj.data.polygons:
        p.use_smooth = True

    return obj, tag_maps, bones


# ---------------------------------------------------------------------------
# BVH Distance Checker & Exact Grip Solver
# ---------------------------------------------------------------------------
def build_bvh_from_object(obj, depsgraph):
    ev = obj.evaluated_get(depsgraph)
    me = ev.to_mesh()
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.transform(obj.matrix_world)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bvh = BVHTree.FromBMesh(bm)
    bm.free()
    ev.to_mesh_clear()
    return bvh


def signed_dist_point(bvh, p):
    loc, norm, idx, dist = bvh.find_nearest(p)
    if loc is None:
        return 999.0
    v = p - loc
    s = 1.0 if v.dot(norm) >= 0.0 else -1.0
    return s * dist


def group_verts_by_dominant_bone(arms_obj, bone_prefix, min_weight=0.0):
    vg_names = {g.index: g.name for g in arms_obj.vertex_groups}
    idxs = []
    for v in arms_obj.data.vertices:
        best_n, best_w = None, 0.0
        for g in v.groups:
            if g.weight > best_w:
                best_w = g.weight
                best_n = vg_names.get(g.group)
        if best_n and best_n.startswith(bone_prefix) and best_w >= min_weight:
            idxs.append(v.index)
    return idxs


# ---------------------------------------------------------------------------
# Exact Analytic Flashlight Signed Distance (ZERO normal-flip bugs!)
# Matches build_heavy_flashlight() profile exactly in FPS_Flashlight local space:
#   - Local Z in [-0.095, -0.068]: rubber tailcap r=0.0226
#   - Local Z in [-0.068,  0.032]: grip barrel    r=0.0208..0.0222
#   - Local Z in [ 0.032,  0.068]: switch deck    r=0.0218 + top switch box (|x|<=0.0085, y<=0.0282, z in [0.036,0.065])
#   - Local Z in [ 0.068,  0.100]: cooling fins/cone r=0.0258..0.0320
# ---------------------------------------------------------------------------
def flash_analytic_radius(z):
    if z < -0.095:
        return 0.0205
    if z <= -0.068:
        return 0.0226
    if z <= -0.055:
        return 0.0208
    if z <= -0.026:
        return 0.0220
    if z <= 0.013:
        return 0.0208
    if z <= 0.034:
        return 0.0222
    if z <= 0.068:
        return 0.0218
    if z <= 0.080:
        return 0.0258
    if z <= 0.092:
        return 0.0282
    if z <= 0.125:
        return 0.0282 + (z - 0.092) / 0.033 * 0.0110
    return 0.0402


def analytic_sdf_flash_local(pl):
    """Positive outside flashlight surface, negative inside (meters). Never flips on concave edges!"""
    r = flash_analytic_radius(pl.z)
    # Radial distance to cylinder/revolved barrel
    d_cyl = math.hypot(pl.x, pl.y) - r
    # Endcap bounds
    if pl.z < -0.095:
        dz = -0.095 - pl.z
        d_cyl = math.hypot(max(0.0, d_cyl), dz) if d_cyl > 0 else dz
    elif pl.z > 0.168:
        dz = pl.z - 0.168
        d_cyl = math.hypot(max(0.0, d_cyl), dz) if d_cyl > 0 else dz
    # Raised switch housing box on +Y top (z in [0.035, 0.065], |x| <= 0.0085, y in [0.018, 0.0282])
    dx = max(abs(pl.x) - 0.0085, 0.0)
    dy = pl.y - 0.0282
    dz = max(0.035 - pl.z, 0.0, pl.z - 0.065)
    if pl.y > 0.016 and dy <= 0.0 and dx <= 0.0 and dz <= 0.0:
        # Strictly inside switch housing!
        d_sw = max(abs(pl.x) - 0.0085, pl.y - 0.0282, 0.035 - pl.z, pl.z - 0.065)
        return min(d_cyl, d_sw)
    elif pl.y > 0.016:
        d_sw = math.sqrt(dx * dx + max(dy, 0.0) ** 2 + dz * dz)
        return min(d_cyl, d_sw)
    return d_cyl


def measure_group_dist(arms_obj, depsgraph, flash_inv, v_idxs):
    ev = arms_obj.evaluated_get(depsgraph)
    me = ev.to_mesh()
    mw = arms_obj.matrix_world
    m_to_f = flash_inv @ mw
    min_d = 999.0
    neg_cnt = 0
    near_cnt = 0  # <= 1.2mm
    for vi in v_idxs:
        d = analytic_sdf_flash_local(m_to_f @ me.vertices[vi].co)
        if d < min_d: min_d = d
        if d < -0.00025: neg_cnt += 1
        if d <= 0.0012: near_cnt += 1
    ev.to_mesh_clear()
    return min_d * 1000.0, neg_cnt, near_cnt


def clear_all_action_keys_and_pose(rig):
    if rig.animation_data:
        rig.animation_data.action = None
        # Remove stale NLA tracks from the old DIY rig so frame_set(1) NEVER overrides Forearm.R!
        while len(rig.animation_data.nla_tracks) > 0:
            rig.animation_data.nla_tracks.remove(rig.animation_data.nla_tracks[0])
    for pb in rig.pose.bones:
        pb.location = (0, 0, 0)
        pb.rotation_mode = 'XYZ'
        pb.rotation_euler = (0, 0, 0)
        pb.scale = (1, 1, 1)


def set_bone_rot_euler(rig, bname, rx_deg, ry_deg=0.0, rz_deg=0.0):
    pb = rig.pose.bones[bname]
    pb.rotation_mode = 'XYZ'
    pb.rotation_euler = (math.radians(rx_deg), math.radians(ry_deg), math.radians(rz_deg))


def solve_finger_chain_grip(rig, arms_obj, flash_obj, fname, init_base_ry=0.0, init_base_rz=0.0, extra_spread=0.0, target_clearance_mm=0.18):
    """
    Flexes {fname}1.R, {fname}2.R, {fname}3.R progressively using exact analytic flashlight SDF
    so EVERY phalanx wraps snugly UNDER and AROUND the barrel without passing through!
    """
    fi = flash_obj.matrix_world.inverted()
    b1, b2, b3 = f"{fname}1.R", f"{fname}2.R", f"{fname}3.R"

    v1 = group_verts_by_dominant_bone(arms_obj, b1)
    v2 = group_verts_by_dominant_bone(arms_obj, b2)
    v3 = group_verts_by_dominant_bone(arms_obj, b3)

    # Reset all 3 joints
    set_bone_rot_euler(rig, b1, 0.0, init_base_ry, init_base_rz + extra_spread)
    set_bone_rot_euler(rig, b2, 0.0, 0.0, 0.0)
    set_bone_rot_euler(rig, b3, 0.0, 0.0, 0.0)
    bpy.context.view_layer.update()

    # Determine curl direction sign (negative rx curls toward palm -Z!)
    d_pos = measure_group_dist(arms_obj, bpy.context.evaluated_depsgraph_get(), fi, v1)[0]
    set_bone_rot_euler(rig, b1, -25.0, init_base_ry, init_base_rz + extra_spread)
    bpy.context.view_layer.update()
    d_neg = measure_group_dist(arms_obj, bpy.context.evaluated_depsgraph_get(), fi, v1)[0]
    sign = -1.0 if d_neg <= d_pos else 1.0

    def sweep_joint(bname, verts, check_all_verts, start_deg, max_abs, ry=0.0, rz=0.0, coarse=2.0):
        best_ang = start_deg
        ang = start_deg
        hit_contact = False
        while ang <= max_abs:
            set_bone_rot_euler(rig, bname, sign * ang, ry, rz)
            bpy.context.view_layer.update()
            mn, neg, _ = measure_group_dist(arms_obj, bpy.context.evaluated_depsgraph_get(), fi, check_all_verts)
            if mn <= target_clearance_mm or neg > 0:
                hit_contact = True
                lo = max(start_deg, ang - coarse)
                hi = ang
                for _ in range(12):
                    mid = 0.5 * (lo + hi)
                    set_bone_rot_euler(rig, bname, sign * mid, ry, rz)
                    bpy.context.view_layer.update()
                    mm, ng, _ = measure_group_dist(arms_obj, bpy.context.evaluated_depsgraph_get(), fi, check_all_verts)
                    if mm <= target_clearance_mm or ng > 0:
                        hi = mid
                    else:
                        lo = mid
                best_ang = lo
                break
            best_ang = ang
            ang += coarse
        set_bone_rot_euler(rig, bname, sign * best_ang, ry, rz)
        bpy.context.view_layer.update()
        return best_ang, hit_contact

    # Check downstream verts too so MCP never drives PIP/DIP straight through the rubber tailcap!
    # Start from 0.0° so short fingers (Pinky) never overshoot at start_deg!
    a1, h1 = sweep_joint(b1, v1, v1 + v2 + v3, 0.0, 92.0, ry=init_base_ry, rz=init_base_rz + extra_spread, coarse=2.0)
    a2, h2 = sweep_joint(b2, v2, v2 + v3,      0.0, 108.0, coarse=2.0)
    a3, h3 = sweep_joint(b3, v3, v3,           0.0,  86.0, coarse=2.0)
    return (sign * a1, sign * a2, sign * a3), (h1, h2, h3)


def check_all_grip_contacts(rig, arms_obj, flash_obj):
    deps = bpy.context.evaluated_depsgraph_get()
    fi = flash_obj.matrix_world.inverted()
    report = {}
    for label, prefix, mw_min in [
        ("Palm",   "Hand.R",    0.0),
        ("Thumb1", "Thumb1.R",  0.75),
        ("Thumb2", "Thumb2.R",  0.55),
        ("Thumb3", "Thumb3.R",  0.55),
        ("Index1", "Index1.R",  0.0),
        ("Index2", "Index2.R",  0.0),
        ("Index3", "Index3.R",  0.0),
        ("Middle1","Middle1.R", 0.0),
        ("Middle2","Middle2.R", 0.0),
        ("Middle3","Middle3.R", 0.0),
        ("Ring1",  "Ring1.R",   0.0),
        ("Ring2",  "Ring2.R",   0.0),
        ("Ring3",  "Ring3.R",   0.0),
        ("Pinky1", "Pinky1.R",  0.0),
        ("Pinky2", "Pinky2.R",  0.0),
        ("Pinky3", "Pinky3.R",  0.0),
    ]:
        vs = group_verts_by_dominant_bone(arms_obj, prefix, min_weight=mw_min)
        mn, neg, near = measure_group_dist(arms_obj, deps, fi, vs)
        report[label] = (mn, neg, near, len(vs))
    return report


# ---------------------------------------------------------------------------
# Camera rendering helpers
# ---------------------------------------------------------------------------
def make_aimed_cam(name, loc, target, fov_deg=42.0):
    cam_d = bpy.data.cameras.new(name)
    cam_d.angle = math.radians(fov_deg)
    cam_d.clip_start = 0.01
    cam_d.clip_end = 20.0
    cam_o = bpy.data.objects.new(name, cam_d)
    bpy.context.collection.objects.link(cam_o)
    cam_o.location = Vector(loc)
    direction = (Vector(target) - Vector(loc)).normalized()
    cam_o.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    return cam_o


def render_view(cam_obj, out_path, res=(960, 540), samples=None):
    scene = bpy.context.scene
    prev_cam = scene.camera
    scene.camera = cam_obj
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = res[0]
    scene.render.resolution_y = res[1]
    scene.render.image_settings.file_format = 'PNG'
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    scene.camera = prev_cam


# ---------------------------------------------------------------------------
# Main Build Routine
# ---------------------------------------------------------------------------
def main():
    print(f"[build_clean_hand] Opening clean backup: {SRC_BLEND}")
    bpy.ops.wm.open_mainfile(filepath=SRC_BLEND)

    rig = bpy.data.objects["FPS_ArmsRig"]
    arms = bpy.data.objects["FPS_Arms"]
    flash = bpy.data.objects["FPS_Flashlight"]
    preview_cam = bpy.data.objects["PreviewCam"]
    skin_mat = bpy.data.materials["FPS_M_Skin"]

    # 1. Clear animation state to rest pose for geometry replacement
    clear_all_action_keys_and_pose(rig)
    # Remove old actions? Keep them ONLY if needed, wait: let's keep the action names cleanly or clear old conflicting keys on FPS_Idle!
    # We'll preserve existing action objects EXCEPT rewrite FPS_Idle / FPS_FlashClick frames cleanly to match new Hand.R grip!
    bpy.context.view_layer.update()

    # 2. Remove ONLY old FPS_M_Skin & FPS_M_Nail polygons from FPS_Arms (keep Sleeve, Cuff, Watch, WatchFace!)
    print("[build_clean_hand] Stripping old DIY hands & nails (keeping sleeve, cuff, watch)...")
    mat_names = [m.name if m else "" for m in arms.data.materials]
    remove_mat_idxs = {i for i, n in enumerate(mat_names) if n in ("FPS_M_Skin", "FPS_M_Nail")}

    bpy.ops.object.select_all(action='DESELECT')
    arms.select_set(True)
    bpy.context.view_layer.objects.active = arms
    bm_a = bmesh.new()
    bm_a.from_mesh(arms.data)
    to_del_faces = [f for f in bm_a.faces if f.material_index in remove_mat_idxs]
    bmesh.ops.delete(bm_a, geom=to_del_faces, context='FACES')
    # Delete loose orphaned vertices
    loose_vs = [v for v in bm_a.verts if not v.link_faces]
    if loose_vs:
        bmesh.ops.delete(bm_a, geom=loose_vs, context='VERTS')
    bm_a.to_mesh(arms.data)
    bm_a.free()
    # Remove FPS_M_Nail slot completely from FPS_Arms
    if "FPS_M_Nail" in mat_names:
        nail_idx = [m.name if m else "" for m in arms.data.materials].index("FPS_M_Nail")
        arms.active_material_index = nail_idx
        bpy.ops.object.material_slot_remove()
    arms.data.update()

    # 3. Build brand-new clean seamless nailless hands (Right & Left!)
    print("[build_clean_hand] Building clean single-manifold quad-extruded hands (Subsurf lv2)...")
    hand_r, tags_r, bones_r = build_subdivided_hand_object("R", skin_mat)
    hand_l, tags_l, bones_l = build_subdivided_hand_object("L", skin_mat)

    print(f"  Right hand: verts={len(hand_r.data.vertices)} polys={len(hand_r.data.polygons)}")
    print(f"  Left  hand: verts={len(hand_l.data.vertices)} polys={len(hand_l.data.polygons)}")

    # 4. Update FPS_ArmsRig edit bones to exact new joint centers & clean roll=0° axes!
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    ebones = rig.data.edit_bones
    all_new_bones = {}
    all_new_bones.update(bones_r)
    all_new_bones.update(bones_l)
    for bname, (head, tail) in all_new_bones.items():
        if bname in ebones:
            eb = ebones[bname]
            eb.use_connect = False
            eb.head = head
            eb.tail = tail
            if bname.startswith(("Index", "Middle", "Ring", "Pinky", "Hand")):
                # Align bone Z strictly to world +Z (dorsal back of hand) so rx(-) ALWAYS curls inward!
                eb.align_roll(Vector((0.0, 0.0, 1.0)))
            elif bname.startswith("Thumb"):
                # Align thumb dorsal axis cleanly toward (+Z_world) so rx(-) curls thumb pad inward onto barrel!
                if bname.endswith(".R"):
                    eb.align_roll(Vector((0.25, 0.15, 0.96)).normalized())
                else:
                    eb.align_roll(Vector((-0.25, 0.15, 0.96)).normalized())

    # Print exact right hand bone roll/axes for audit
    print("[build_clean_hand] Updated right hand bone joint centers:")
    for bn in ("Hand.R", "Thumb1.R", "Thumb2.R", "Thumb3.R", "Index1.R", "Middle1.R", "Ring1.R", "Pinky1.R"):
        eb = ebones[bn]
        print(f"  {bn:10s} head={tuple(round(x,4) for x in eb.head)} tail={tuple(round(x,4) for x in eb.tail)} roll={math.degrees(eb.roll):.1f}°")
    bpy.ops.object.mode_set(mode='OBJECT')

    # 5. Join both new clean hands, bake clean smooth skin textures (zero pores/creases/nails!)
    #    and join into FPS_Arms keeping exact Sleeve/Cuff/Watch untouched!
    bpy.ops.object.select_all(action='DESELECT')
    hand_r.select_set(True)
    hand_l.select_set(True)
    bpy.context.view_layer.objects.active = hand_r
    bpy.ops.object.join()
    hands_joined = hand_r
    hands_joined.name = "_CleanHands_Joined"
    combined_tags = tags_r + tags_l

    compute_soft_skin_colors(hands_joined, combined_tags)
    bc_path = os.path.join(TEX_DIR, "Hand_CleanSkin_BaseColor.png")
    rg_path = os.path.join(TEX_DIR, "Hand_CleanSkin_Roughness.png")
    print("[build_clean_hand] Baking smooth clean skin textures (1024x1024, zero pores/creases/nails)...")
    img_bc, img_rg = bake_clean_skin_textures(hands_joined, bc_path, rg_path)

    # Remove temp color attributes from hands_joined so FPS_Arms mesh stays clean
    for attr_name in ("CleanSkinColor", "CleanSkinRough"):
        if attr_name in hands_joined.data.color_attributes:
            hands_joined.data.color_attributes.remove(hands_joined.data.color_attributes[attr_name])

    # Ensure matching UV layer name & active UV BEFORE joining into FPS_Arms!
    arm_uv_name = arms.data.uv_layers[0].name if len(arms.data.uv_layers) > 0 else "UVMap"
    if len(hands_joined.data.uv_layers) > 0:
        hands_joined.data.uv_layers[0].name = arm_uv_name
        hands_joined.data.uv_layers[0].active = True
        hands_joined.data.uv_layers[0].active_render = True

    # Join hands_joined into FPS_Arms (preserve Armature modifier & parent!)
    bpy.ops.object.select_all(action='DESELECT')
    hands_joined.select_set(True)
    arms.select_set(True)
    bpy.context.view_layer.objects.active = arms
    bpy.ops.object.join()
    arms.data.update()

    # Explicitly activate UVMap on FPS_Arms so EEVEE/Cycles NEVER samples (0,0) black margin!
    uv_l = arms.data.uv_layers.get(arm_uv_name) or arms.data.uv_layers[0]
    arms.data.uv_layers.active = uv_l
    uv_l.active = True
    uv_l.active_render = True
    update_skin_material(skin_mat, img_bc, img_rg, uv_name=uv_l.name)
    print(f"[build_clean_hand] Active UV layer: {uv_l.name} | mats={[m.name for m in arms.data.materials]}")

    # Make sure smooth shading is on all skin faces
    skin_idx = [m.name for m in arms.data.materials].index("FPS_M_Skin")
    for p in arms.data.polygons:
        if p.material_index == skin_idx:
            p.use_smooth = True

    # 6. Reparent FPS_Flashlight DIRECTLY to Hand.R bone (separate object, 1.0x scale!)
    #    Keep exact world transform intact first, then place precisely against palm in Hand.R rest space!
    print("[build_clean_hand] Reparenting FPS_Flashlight directly to Hand.R bone (separate object, 1.0x scale)...")
    flash.parent = rig
    flash.parent_type = 'BONE'
    flash.parent_bone = 'Hand.R'
    flash.scale = (1.0, 1.0, 1.0)
    # Note: In Blender BONE parenting, child transform is relative to bone TAIL!
    hand_b = rig.data.bones["Hand.R"]
    bone_tail_world = rig.matrix_world @ hand_b.tail_local
    bone_mat_world = rig.matrix_world @ hand_b.matrix_local
    # Build exact matrix parent inverse? Easier: set matrix_parent_inverse = Identity and compute flash.matrix_world directly via matrix_world!
    flash.matrix_parent_inverse = Matrix.Identity(4)

    # Target flashlight placement in WORLD REST space (against palm of Right hand):
    #   Barrel center axis (lens +Z_flash): diagonal across palm from pinky heel (-X,+Y) -> index base (+X,-Y)
    #   Switch (+Y_flash): angled upward/toward thumb side so thumb rests FLUSH on top of barrel/switch!
    #   Let's check exact coordinates relative to our new palm!
    #     Palm bottom (palmar Z) at mid-palm (y=-0.405): z ≈ -0.220 - 0.019 = -0.239m
    #     Flashlight barrel radius = 0.0222m -> barrel CENTER sits at z = -0.239 - 0.0222 = -0.2612m (kissing palm!)
    #     Pinky edge = x=-0.2815 -> tailcap (z_flash = -0.095) should end ~0.010m past pinky (~x=-0.292)
    barrel_axis = Vector((0.83, -0.55, 0.04)).normalized()
    switch_up_target = Vector((0.30, 0.30, 0.90)).normalized()
    f_z = barrel_axis
    f_y = (switch_up_target - f_z * switch_up_target.dot(f_z)).normalized()
    f_x = f_y.cross(f_z).normalized()
    rot_mat = Matrix((
        (f_x.x, f_y.x, f_z.x),
        (f_x.y, f_y.y, f_z.y),
        (f_x.z, f_y.z, f_z.z),
    )).to_4x4()

    tail_pos = Vector((-0.292, -0.369, -0.252))
    flash_origin = tail_pos + f_z * 0.095

    def place_flashlight(origin_w, mat4_rot):
        mw = Matrix.Translation(origin_w) @ mat4_rot
        # Solve parent-space matrix (parent_bone tail space)
        b_tail_mat = Matrix.Translation(rig.pose.bones["Hand.R"].tail) @ rig.pose.bones["Hand.R"].matrix.to_3x3().to_4x4()
        flash.matrix_world = mw
        # Verify by re-reading after update? Blender sets matrix_basis from matrix_world when called via matrix_world!
        bpy.context.view_layer.update()

    place_flashlight(flash_origin, rot_mat)

    # First verify palm-to-flashlight distance and nudge vertically along palm normal (+Z) until KISSING (0.0 .. +0.3mm, zero penetration!)
    palm_vs = group_verts_by_dominant_bone(arms, "Hand.R")
    # Restrict palm contact probe to lower palm (palmar half z < -0.225 in rest space)
    palm_pad_vs = [vi for vi in palm_vs if arms.data.vertices[vi].co.z < -0.224 and arms.data.vertices[vi].co.y < -0.355]

    for step in range(40):
        bpy.context.view_layer.update()
        fi_cur = flash.matrix_world.inverted()
        mn_p, neg_p, _ = measure_group_dist(arms, bpy.context.evaluated_depsgraph_get(), fi_cur, palm_pad_vs)
        if 0.0 <= mn_p <= 0.30 and neg_p == 0:
            break
        dz = 0.0005 if mn_p > 0.30 else -0.0005
        if mn_p > 2.0: dz = 0.0018
        if mn_p < -2.0: dz = -0.0018
        flash_origin.z += dz
        place_flashlight(flash_origin, rot_mat)

    deps = bpy.context.evaluated_depsgraph_get()
    fi = flash.matrix_world.inverted()
    mn_p, neg_p, near_p = measure_group_dist(arms, deps, fi, palm_pad_vs)
    print(f"[build_clean_hand] Rest palm contact solved: min={mn_p:+.2f}mm neg={neg_p} near={near_p}/{len(palm_pad_vs)} origin={tuple(round(x,4) for x in flash_origin)}")

    # 7. Solve exact zero-gap, zero-penetration finger & thumb wrap in rest hand frame!
    print("[build_clean_hand] Solving 4-finger wrap & thumb-on-top contact via analytic flashlight SDF...")
    finger_results = {}
    for fname, base_rz in [
        ("Index",  -2.5),
        ("Middle", -1.5),
        ("Ring",    1.0),
        ("Pinky",   3.5),
    ]:
        angs, hits = solve_finger_chain_grip(rig, arms, flash, fname, init_base_ry=0.0, init_base_rz=base_rz, target_clearance_mm=0.20)
        finger_results[fname] = (angs, hits)
        print(f"  {fname:6s} angles_deg={tuple(round(x,1) for x in angs)} contact={hits}")

    # Solve Thumb resting FLUSH ON TOP of barrel/switch (exact analytic SDF — ZERO floating gap, ZERO penetration!)
    t_v1 = group_verts_by_dominant_bone(arms, "Thumb1.R", min_weight=0.78)
    t_v2 = group_verts_by_dominant_bone(arms, "Thumb2.R", min_weight=0.55)
    t_v3 = group_verts_by_dominant_bone(arms, "Thumb3.R", min_weight=0.55)

    set_bone_rot_euler(rig, "Thumb1.R", 0.0, 0.0, 0.0)
    set_bone_rot_euler(rig, "Thumb2.R", 0.0, 0.0, 0.0)
    set_bone_rot_euler(rig, "Thumb3.R", 0.0, 0.0, 0.0)
    bpy.context.view_layer.update()
    z_base = (rig.matrix_world @ rig.pose.bones["Thumb3.R"].tail).z
    set_bone_rot_euler(rig, "Thumb1.R", -20.0, 0.0, 0.0)
    bpy.context.view_layer.update()
    z_neg = (rig.matrix_world @ rig.pose.bones["Thumb3.R"].tail).z
    t_down = -1.0 if z_neg < z_base else 1.0

    # Grid search Thumb1 orientation (exact final_01_camera grip!)
    best_t = None
    best_score = 1e9
    for t1_x in range(-40, 32, 4):
        for t1_y in range(-32, 33, 8):
            for t1_z in range(-28, 29, 7):
                set_bone_rot_euler(rig, "Thumb1.R", t1_x, t1_y, t1_z)
                set_bone_rot_euler(rig, "Thumb2.R", t_down * 10.0, 0.0, 0.0)
                set_bone_rot_euler(rig, "Thumb3.R", t_down * 4.0, 0.0, 0.0)
                bpy.context.view_layer.update()
                tip_w = rig.matrix_world @ rig.pose.bones["Thumb3.R"].tail
                mid_w = rig.matrix_world @ rig.pose.bones["Thumb2.R"].tail
                tl = fi @ tip_w
                ml = fi @ mid_w
                geom_cost = (abs(tl.x) * 300.0 + abs(ml.x) * 180.0
                             + abs(tl.y - 0.035) * 320.0 + max(0.0, 0.026 - ml.y) * 280.0 + max(0.0, ml.y - 0.048) * 120.0
                             + max(0.0, 0.028 - tl.z) * 220.0 + max(0.0, tl.z - 0.064) * 220.0)
                if geom_cost > best_score:
                    continue
                d1, n1, _ = measure_group_dist(arms, bpy.context.evaluated_depsgraph_get(), fi, t_v1)
                d2, n2, _ = measure_group_dist(arms, bpy.context.evaluated_depsgraph_get(), fi, t_v2)
                d3, n3, _ = measure_group_dist(arms, bpy.context.evaluated_depsgraph_get(), fi, t_v3)
                pen = (n1 + n2 + n3) * 25.0
                score = geom_cost + pen + abs(d3 - 0.5) * 2.5 + abs(d2 - 1.5) * 1.0
                if score < best_score:
                    best_score = score
                    best_t = (t1_x, t1_y, t1_z)

    t1_x, t1_y, t1_z = best_t
    set_bone_rot_euler(rig, "Thumb1.R", t1_x, t1_y, t1_z)
    set_bone_rot_euler(rig, "Thumb2.R", 0.0, 0.0, 0.0)
    set_bone_rot_euler(rig, "Thumb3.R", 0.0, 0.0, 0.0)
    bpy.context.view_layer.update()

    # Sweep Thumb1 downward onto barrel/switch until near contact (<= 1.0mm on Thumb2/3), then finish with Thumb2 & Thumb3!
    def sweep_thumb(bname, verts, start_deg, max_abs, base_y=0.0, base_z=0.0, target_mm=0.22, dir_sign=t_down):
        best_a = start_deg
        ang = start_deg
        while ang <= max_abs:
            set_bone_rot_euler(rig, bname, dir_sign * ang, base_y, base_z)
            bpy.context.view_layer.update()
            mn, neg, _ = measure_group_dist(arms, bpy.context.evaluated_depsgraph_get(), fi, verts)
            if mn <= target_mm or neg > 0:
                lo = max(start_deg, ang - 2.0)
                hi = ang
                for _ in range(12):
                    mid = 0.5 * (lo + hi)
                    set_bone_rot_euler(rig, bname, dir_sign * mid, base_y, base_z)
                    bpy.context.view_layer.update()
                    mm, ng, _ = measure_group_dist(arms, bpy.context.evaluated_depsgraph_get(), fi, verts)
                    if mm <= target_mm or ng > 0:
                        hi = mid
                    else:
                        lo = mid
                best_a = lo
                break
            best_a = ang
            ang += 2.0
        set_bone_rot_euler(rig, bname, dir_sign * best_a, base_y, base_z)
        bpy.context.view_layer.update()
        return dir_sign * best_a

    # First press Thumb1 down until Thumb1/Thumb2/Thumb3 approaches within ~0.5mm (never penetrating!)
    cur_rx = float(t1_x)
    for step in range(40):
        mn_all, ng_all, _ = measure_group_dist(arms, bpy.context.evaluated_depsgraph_get(), fi, t_v1 + t_v2 + t_v3)
        if mn_all <= 0.35 or ng_all > 0:
            if ng_all > 0:
                cur_rx -= t_down * 1.0
                set_bone_rot_euler(rig, "Thumb1.R", cur_rx, t1_y, t1_z)
                bpy.context.view_layer.update()
            break
        cur_rx += t_down * 1.5
        set_bone_rot_euler(rig, "Thumb1.R", cur_rx, t1_y, t1_z)
        bpy.context.view_layer.update()
    t1_x = cur_rx

    t2_ang = sweep_thumb("Thumb2.R", t_v2 + t_v3, 0.0, 62.0, target_mm=0.22, dir_sign=t_down)
    t3_ang = sweep_thumb("Thumb3.R", t_v3,       0.0, 52.0, target_mm=0.18, dir_sign=t_down)

    tl = fi @ (rig.matrix_world @ rig.pose.bones["Thumb3.R"].tail)
    print(f"  Thumb  T1=({t1_x:.1f},{t1_y},{t1_z}) T2={t2_ang:.1f}° T3={t3_ang:.1f}° tip_flashLocal=(x={tl.x:+.4f}, y={tl.y:+.4f}, z={tl.z:+.4f})")

    # Print full BVH contact audit in rest grip pose!
    print("\n=== BVH CONTACT REPORT (REST GRIP) ===")
    rep = check_all_grip_contacts(rig, arms, flash)
    for k, (mn, neg, near, tot) in rep.items():
        print(f"  {k:8s}: min={mn:+6.2f}mm  penetrating={neg:3d}  touching(<=1.2mm)={near:3d}/{tot}")

    # 8. Capture local grip rotations, then pose Forearm.R & Hand.R into FPS_Idle camera POV!
    #    Notice: rotating Forearm.R / Hand.R carries the Hand.R-parented flashlight + fingers RIGIDLY together!
    #    So every single BVH distance remains IDENTICAL in FPS_Idle view!
    print("\n[build_clean_hand] Positioning Right arm into FPS bottom-right camera view (rigid transform, exact grip preserved!)...")
    # Relax Left arm strictly out of ALL views (way down behind guard's left hip)
    pb_fal = rig.pose.bones["Forearm.L"]
    fal_rest_m = pb_fal.bone.matrix_local.to_3x3()
    pb_fal.rotation_mode = 'XYZ'
    pb_fal.rotation_euler = (0.0, 0.0, 0.0)
    pb_fal.location = fal_rest_m.transposed() @ Vector((0.35, 0.70, -0.80))
    set_bone_rot_euler(rig, "Hand.L", 0.0, 0.0, 0.0)

    # Set Forearm.R rigidly starting from EXACT first-screenshot pose (wrist=(-0.210,-0.360,-0.178), roll_base=-65°),
    # then render exact 15°, 30°, and 45° CLOCKWISE roll options (as seen from PreviewCam) pivoting AT THE WRIST!
    # Hand, flashlight, fingers, thumb, and sleeve ALL rotate together as ONE rigid unit!
    # Camera PreviewCam is NEVER moved!
    bpy.context.view_layer.update()
    f_axis_now = (flash.matrix_world.to_3x3() @ Vector((0, 0, 1))).normalized()
    f_up_now = (flash.matrix_world.to_3x3() @ Vector((0, 1, 0))).normalized()
    def basis_from_zy(z_dir, y_hint):
        z = z_dir.normalized()
        y = (y_hint - z * y_hint.dot(z)).normalized()
        x = y.cross(z).normalized()
        return Matrix(((x.x, y.x, z.x), (x.y, y.y, z.y), (x.z, y.z, z.z)))

    target_flash_dir = Vector((0.20, -0.97, 0.08)).normalized()
    wrist_tgt = Vector((-0.210, -0.360, -0.178))
    pb_fa = rig.pose.bones["Forearm.R"]
    fa_rest_m = pb_fa.bone.matrix_local.to_3x3()
    R_cur = basis_from_zy(f_axis_now, f_up_now)

    def apply_roll_cw_from_first(cw_delta_deg):
        eff_roll = -65.0 + cw_delta_deg
        R_roll = Matrix.Rotation(math.radians(eff_roll), 3, target_flash_dir)
        R_tgt = basis_from_zy(target_flash_dir, R_roll @ Vector((0, 0, 1)))
        R_delta = R_tgt @ R_cur.transposed()
        pb_fa.rotation_mode = 'XYZ'
        pb_fa.rotation_euler = (fa_rest_m.transposed() @ (R_delta @ fa_rest_m)).to_euler('XYZ')
        pb_fa.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        # Pivot STRICTLY at wrist_tgt so hand stays exact same lower-right spot, size & visibility!
        for _ in range(3):
            wrist_now = rig.matrix_world @ rig.pose.bones["Hand.R"].head
            pb_fa.location = pb_fa.location + (fa_rest_m.transposed() @ (wrist_tgt - wrist_now))
            bpy.context.view_layer.update()
        sw_up = (flash.matrix_world.to_3x3() @ Vector((0, 1, 0))).normalized()
        el_w = rig.matrix_world @ pb_fa.head
        print(f"  roll CW +{cw_delta_deg:2.0f}° (abs {eff_roll:+5.1f}°): switch_up=({sw_up.x:+.2f},{sw_up.y:+.2f},{sw_up.z:+.2f}) elbow=({el_w.x:+.3f},{el_w.y:+.3f},{el_w.z:+.3f})")

    from bpy_extras.object_utils import world_to_camera_view
    scene = bpy.context.scene

    # Exact final_01_camera pose (0° delta = -65.0° roll, wrist=(-0.210,-0.360,-0.178), Hand.R=(0,0,0) ZERO wrist twist!)
    # Author ALL 6 Actions cleanly for Unity and export FPS_GuardArms_Flashlight.fbx + Unity skin textures!
    bpy.context.scene.render.fps = 30
    apply_roll_cw_from_first(0.0)
    render_view(preview_cam, os.path.join(SHOT_DIR, "final_01_camera_verified.png"), res=(1280, 720))

    # Capture exact solved right-hand finger/thumb grip rotations
    grip_r = {}
    for bn in ("Thumb1.R", "Thumb2.R", "Thumb3.R",
               "Index1.R", "Index2.R", "Index3.R",
               "Middle1.R", "Middle2.R", "Middle3.R",
               "Ring1.R", "Ring2.R", "Ring3.R",
               "Pinky1.R", "Pinky2.R", "Pinky3.R"):
        grip_r[bn] = rig.pose.bones[bn].rotation_euler.copy()

    def apply_grip_r():
        for bn, eu in grip_r.items():
            pb = rig.pose.bones[bn]
            pb.rotation_mode = 'XYZ'
            pb.rotation_euler = eu.copy()

    def pose_right_rigid(w_tgt, f_dir, roll_deg=-65.0):
        z_d = f_dir.normalized()
        R_r = Matrix.Rotation(math.radians(roll_deg), 3, z_d)
        R_t = basis_from_zy(z_d, R_r @ Vector((0, 0, 1)))
        R_d = R_t @ R_cur.transposed()
        pb_fa.rotation_mode = 'XYZ'
        pb_fa.rotation_euler = (fa_rest_m.transposed() @ (R_d @ fa_rest_m)).to_euler('XYZ')
        rig.pose.bones["Hand.R"].rotation_mode = 'XYZ'
        rig.pose.bones["Hand.R"].rotation_euler = (0.0, 0.0, 0.0)
        pb_fa.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        for _ in range(3):
            w_now = rig.matrix_world @ rig.pose.bones["Hand.R"].head
            pb_fa.location = pb_fa.location + (fa_rest_m.transposed() @ (w_tgt - w_now))
            bpy.context.view_layer.update()

    def set_d_l(fname, a1, a2, a3):
        for idx, ang in ((1, a1), (2, a2), (3, a3)):
            pb = rig.pose.bones[f"{fname}{idx}.L"]
            pb.rotation_mode = 'XYZ'
            pb.rotation_euler = (math.radians(ang), 0.0, 0.0)

    def pose_l_tuck():
        pb_fal.rotation_mode = 'XYZ'
        pb_fal.rotation_euler = (0.0, 0.0, 0.0)
        pb_fal.location = fal_rest_m.transposed() @ Vector((0.35, 0.70, -0.80))
        set_bone_rot_euler(rig, "Hand.L", 0.0, 0.0, 0.0)
        for fn in ("Index", "Middle", "Ring", "Pinky"):
            set_d_l(fn, -14.0, -18.0, -10.0)
        set_bone_rot_euler(rig, "Thumb1.L", -10, 0, 0)
        set_bone_rot_euler(rig, "Thumb2.L", -8, 0, 0)
        set_bone_rot_euler(rig, "Thumb3.L", -5, 0, 0)

    def pose_l_world(wpos, fdir, dhint):
        y = fdir.normalized()
        z = (dhint - y * dhint.dot(y)).normalized()
        x = y.cross(z).normalized()
        wm = Matrix(((x.x, y.x, z.x), (x.y, y.y, z.y), (x.z, y.z, z.z)))
        pb_fal.rotation_mode = 'XYZ'
        pb_fal.rotation_euler = (fal_rest_m.transposed() @ wm).to_euler('XYZ')
        set_bone_rot_euler(rig, "Hand.L", 0.0, 0.0, 0.0)
        pb_fal.location = (0, 0, 0)
        bpy.context.view_layer.update()
        wn = rig.matrix_world @ rig.pose.bones["Hand.L"].head
        pb_fal.location = fal_rest_m.transposed() @ (wpos - wn)
        bpy.context.view_layer.update()

    def pose_l_reach(wpos, fdir, press):
        pose_l_world(wpos, fdir, Vector((0.20, 0.08, 0.97)))
        set_d_l("Index",  -6.0 - 18.0 * press, -8.0 - 16.0 * press, -5.0 - 10.0 * press)
        set_d_l("Middle", -18.0 - 20.0 * press, -26.0 - 16.0 * press, -16.0)
        set_d_l("Ring",   -28.0 - 20.0 * press, -36.0 - 14.0 * press, -24.0)
        set_d_l("Pinky",  -34.0 - 18.0 * press, -40.0 - 14.0 * press, -26.0)
        set_bone_rot_euler(rig, "Thumb1.L", -10, 0, -8)
        set_d_l("Thumb", -10.0, -10.0, -6.0)

    def pose_l_fist(wpos, fdir, c):
        pose_l_world(wpos, fdir, Vector((0.92, 0.16, 0.35)))
        set_d_l("Index",  -92.0 * c, -104.0 * c, -74.0 * c)
        set_d_l("Middle", -94.0 * c, -106.0 * c, -76.0 * c)
        set_d_l("Ring",   -96.0 * c, -106.0 * c, -76.0 * c)
        set_d_l("Pinky",  -96.0 * c, -102.0 * c, -72.0 * c)
        set_bone_rot_euler(rig, "Thumb1.L", -38.0 * c, 18.0 * c, -12.0 * c)
        set_bone_rot_euler(rig, "Thumb2.L", -56.0 * c, 0, 0)
        set_bone_rot_euler(rig, "Thumb3.L", -42.0 * c, 0, 0)

    def mk_act(name):
        if name in bpy.data.actions:
            bpy.data.actions.remove(bpy.data.actions[name])
        a = bpy.data.actions.new(name)
        a.use_fake_user = True
        rig.animation_data.action = a
        return a

    def key_all(f):
        for pb in rig.pose.bones:
            pb.keyframe_insert(data_path="rotation_euler", frame=f)
            if pb.name in ("Forearm.R", "Forearm.L"):
                pb.keyframe_insert(data_path="location", frame=f)

    all_acts = []
    # 1. FPS_Idle
    a_idle = mk_act("FPS_Idle")
    for f, dz, pitch in ((1, 0.0, 0.0), (23, 0.004, 0.9), (45, 0.001, 0.25), (68, -0.004, -0.9), (90, 0.0, 0.0)):
        apply_grip_r()
        pose_right_rigid(wrist_tgt + Vector((0, 0, dz)), target_flash_dir + Vector((0, 0, pitch * 0.012)), -65.0)
        pose_l_tuck()
        key_all(f)
    all_acts.append(a_idle)

    # 2. FPS_FlashClick
    a_click = mk_act("FPS_FlashClick")
    for f, dp, pitch, tp in ((1, Vector((0,0,0)), 0.0, 0.0), (4, Vector((0.002,-0.002,0.004)), 0.9, 1.0), (7, Vector((0.001,-0.001,0.001)), -1.2, 0.8), (10, Vector((0.001,-0.001,0.002)), 0.3, 0.2), (15, Vector((0,0,0)), 0.0, 0.0)):
        apply_grip_r()
        rig.pose.bones["Thumb2.R"].rotation_euler.x -= math.radians(3.0 * tp)
        rig.pose.bones["Thumb3.R"].rotation_euler.x -= math.radians(2.2 * tp)
        pose_right_rigid(wrist_tgt + dp, target_flash_dir + Vector((0, 0, pitch * 0.015)), -65.0)
        pose_l_tuck()
        key_all(f)
    all_acts.append(a_click)

    # 3. FPS_Interact
    a_int = mk_act("FPS_Interact")
    for f, wpos, fdir, press, active in ((1, Vector((0.30,-0.18,-0.44)), Vector((-0.10,-0.95,0.10)), 0.0, False), (4, Vector((0.20,-0.34,-0.19)), Vector((-0.24,-0.95,0.18)), 0.0, True), (7, Vector((0.10,-0.46,-0.05)), Vector((-0.28,-0.95,0.10)), 1.0, True), (10, Vector((0.14,-0.41,-0.10)), Vector((-0.26,-0.95,0.12)), 0.35, True), (16, Vector((0.30,-0.18,-0.44)), Vector((-0.10,-0.95,0.10)), 0.0, False)):
        apply_grip_r()
        pose_right_rigid(wrist_tgt + Vector((-0.01*press, 0.008*press, -0.008*press)), target_flash_dir, -65.0)
        if active: pose_l_reach(wpos, fdir, press)
        else: pose_l_tuck()
        key_all(f)
    all_acts.append(a_int)

    # 4. FPS_DoorBash_Fail
    a_fail = mk_act("FPS_DoorBash_Fail")
    for f, wpos, fdir, curl, roff in ((1, Vector((0.30,-0.18,-0.44)), Vector((-0.10,-0.95,0.10)), 0.0, Vector((0,0,0))), (5, Vector((0.20,-0.32,-0.11)), Vector((-0.36,-0.92,0.16)), 1.0, Vector((-0.018,0.016,-0.014))), (7, Vector((0.17,-0.37,-0.08)), Vector((-0.40,-0.91,0.12)), 1.0, Vector((-0.022,0.016,-0.018))), (9, Vector((0.09,-0.48,-0.03)), Vector((-0.44,-0.89,0.06)), 1.0, Vector((-0.028,0.005,-0.024))), (12, Vector((0.11,-0.45,-0.04)), Vector((-0.42,-0.90,0.07)), 1.0, Vector((-0.024,0.010,-0.020))), (16, Vector((0.20,-0.32,-0.16)), Vector((-0.32,-0.94,0.12)), 0.6, Vector((-0.012,0.006,-0.008))), (22, Vector((0.30,-0.18,-0.44)), Vector((-0.10,-0.95,0.10)), 0.0, Vector((0,0,0)))):
        apply_grip_r()
        pose_right_rigid(wrist_tgt + roff, target_flash_dir + Vector((0, 0, -0.03 * curl)), -65.0)
        if f in (1, 22): pose_l_tuck()
        else: pose_l_fist(wpos, fdir, curl)
        key_all(f)
    all_acts.append(a_fail)

    # 5. FPS_DoorBash_Break
    a_brk = mk_act("FPS_DoorBash_Break")
    for f, wpos, fdir, curl, roff in ((1, Vector((0.30,-0.18,-0.44)), Vector((-0.10,-0.95,0.10)), 0.0, Vector((0,0,0))), (6, Vector((0.26,-0.25,-0.11)), Vector((-0.40,-0.90,0.20)), 1.0, Vector((-0.025,0.024,-0.022))), (8, Vector((0.22,-0.32,-0.08)), Vector((-0.46,-0.88,0.14)), 1.0, Vector((-0.028,0.020,-0.024))), (10, Vector((0.08,-0.51,-0.02)), Vector((-0.50,-0.86,0.04)), 1.0, Vector((-0.036,0.000,-0.032))), (14, Vector((0.11,-0.47,-0.04)), Vector((-0.48,-0.87,0.06)), 1.0, Vector((-0.030,0.008,-0.026))), (19, Vector((0.23,-0.29,-0.20)), Vector((-0.32,-0.94,0.12)), 0.65, Vector((-0.014,0.004,-0.010))), (25, Vector((0.30,-0.18,-0.44)), Vector((-0.10,-0.95,0.10)), 0.0, Vector((0,0,0)))):
        apply_grip_r()
        pose_right_rigid(wrist_tgt + roff, target_flash_dir + Vector((0, 0, -0.045 * curl)), -65.0)
        if f in (1, 25): pose_l_tuck()
        else: pose_l_fist(wpos, fdir, curl)
        key_all(f)
    all_acts.append(a_brk)

    # 6. FPS_DoorSlam
    a_slam = mk_act("FPS_DoorSlam")
    for f, wp, fd, rl in [
        (1,  wrist_tgt,                     target_flash_dir,              -65.0),
        (5,  Vector((-0.26, -0.26, -0.08)), Vector((0.30, -0.92, 0.22)),   -72.0),
        (8,  Vector((-0.16, -0.36, -0.03)), Vector((0.38, -0.90, 0.14)),   -68.0),
        (11, Vector((-0.05, -0.45, -0.04)), Vector((0.44, -0.89, 0.03)),   -65.0),
        (14, Vector((-0.08, -0.43, -0.05)), Vector((0.42, -0.90, 0.04)),   -65.0),
        (19, Vector((-0.16, -0.38, -0.12)), Vector((0.28, -0.95, 0.06)),   -65.0),
        (26, wrist_tgt,                     target_flash_dir,              -65.0),
    ]:
        apply_grip_r()
        pose_right_rigid(wp, fd, rl)
        pose_l_tuck()
        key_all(f)
    all_acts.append(a_slam)

    for act in all_acts:
        tr = rig.animation_data.nla_tracks.new()
        tr.name = act.name
        st = tr.strips.new(act.name, int(act.frame_range[0]), act)
        st.action_frame_start = act.frame_range[0]
        st.action_frame_end = act.frame_range[1]
        st.mute = True

    rig.animation_data.action = a_idle
    bpy.context.scene.frame_set(1)
    bpy.context.view_layer.update()

    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"[build_clean_hand] SAVED: {OUT_BLEND}")

    # Export clean Unity textures + FBX!
    import shutil
    unity_tex_dir = os.path.join(REPO_ROOT, "Assets", "_Project", "Textures", "Player")
    os.makedirs(unity_tex_dir, exist_ok=True)
    shutil.copy2(bc_path, os.path.join(unity_tex_dir, "Hand_CleanSkin_BaseColor.png"))
    w, h = img_rg.size[:]
    px = list(img_rg.pixels)
    out_ms = [0.0] * (w * h * 4)
    for i in range(w * h):
        out_ms[i * 4 + 3] = max(0.0, min(1.0, 1.0 - px[i * 4]))
    im_ms = bpy.data.images.new("_TmpMS", width=w, height=h, alpha=True, float_buffer=False)
    im_ms.colorspace_settings.name = 'Non-Color'
    im_ms.pixels.foreach_set(out_ms)
    im_ms.filepath_raw = os.path.join(unity_tex_dir, "Hand_CleanSkin_MetallicSmoothness.png")
    im_ms.file_format = 'PNG'
    im_ms.save()
    bpy.data.images.remove(im_ms)

    out_fbx = os.path.join(REPO_ROOT, "Assets", "_Project", "Models", "Player", "FPS_GuardArms_Flashlight.fbx")
    socket = bpy.data.objects["FPS_LightSocket"]
    bpy.ops.object.select_all(action='DESELECT')
    for o in (rig, arms, flash, socket):
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=out_fbx,
        use_selection=True,
        object_types={'ARMATURE', 'MESH', 'EMPTY'},
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0,
        apply_scale_options='FBX_SCALE_UNITS',
        axis_forward='-Z',
        axis_up='Y',
    )
    print(f"[build_clean_hand] EXPORTED FBX: {out_fbx} ({os.path.getsize(out_fbx)} bytes)")


if __name__ == "__main__":
    main()
