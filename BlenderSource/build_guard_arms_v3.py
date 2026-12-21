"""
All of the Lights — Blender 5.3 Guard Viewmodel Polish & Animation Suite (v3)
Cleanly authors:
  1. Heavy-duty 4D-cell security guard flashlight (0.345m long, 0.047m barrel, 0.094m flared bezel,
     deep parabolic reflector, top-mounted power switch) -> both FPS_Flashlight and Prop_Flashlight.fbx.
  2. Clean, well-proportioned stylized guard arms & hands (closed tailored sleeves, inner cuffs,
     tactical watch, sculpted palms, rounded 12-sided fingers with knuckles & nails, zero toothpick slabs!).
  3. Clean textbook armature (FPS_ArmsRig) with exact predictable bone axes & smooth skin weights:
       Camera at (0,0,0) looking -Y, +Z UP, -X RIGHT, +X LEFT.
       Rest pose: both arms straight forward along -Y, dorsal +Z, palm -Z -> Rx(-angle) ALWAYS curls inward!
  4. Five real keyframed Blender Actions pushed to NLA tracks (30 fps):
       - FPS_Idle          (f1..90, seamless loop, AllOfTheLights_Trailer3 bottom-right POV)
       - FPS_FlashClick    (f1..15, crisp right-thumb press down onto TOP rubber power button)
       - FPS_Interact      (f1..16, snappy left-hand switch/door reach & tap)
       - FPS_DoorBash_Fail (f1..22, direct heavy clenched left-fist door knock/slam)
       - FPS_DoorBash_Break(f1..25, heavier breakthrough left-fist smash)
  5. Renders 8 inspection PNGs (including close-up right grip from top/side & clenched fist vs door).
     Only exports FPS_GuardArms_Flashlight.fbx when --export-fbx is passed (or always once verified).
"""

import math
import os
import sys
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler, Quaternion

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT_BLEND = os.path.join(REPO_ROOT, "BlenderSource", "FPS_GuardArms_Flashlight.blend")
OUT_ARMS_FBX = os.path.join(REPO_ROOT, "Assets", "_Project", "Models", "Player", "FPS_GuardArms_Flashlight.fbx")
OUT_PROP_FBX = os.path.join(REPO_ROOT, "Assets", "_Project", "Models", "Player", "Prop_Flashlight.fbx")
SHOT_DIR = os.path.join(REPO_ROOT, "Screenshots")
os.makedirs(SHOT_DIR, exist_ok=True)
os.makedirs(os.path.dirname(OUT_BLEND), exist_ok=True)

EXPORT_ARMS = "--export-fbx" in sys.argv


# ---------------------------------------------------------------------------
# Materials (clean liminal PBR, no textures needed, Unity-compatible names)
# ---------------------------------------------------------------------------
def make_mat(name, color, metallic=0.0, roughness=0.7, emission=None, emission_strength=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if emission is not None and emission_strength > 0.0:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    return m


def build_materials():
    # Grounded cinematic psychological-horror PBR palette — never blows out white under URP room spots!
    return {
        "Sleeve": make_mat("FPS_M_Sleeve", (0.075, 0.095, 0.125), metallic=0.0, roughness=0.88),
        "Cuff": make_mat("FPS_M_Cuff", (0.48, 0.50, 0.52), metallic=0.0, roughness=0.84),
        "Skin": make_mat("FPS_M_Skin", (0.54, 0.38, 0.29), metallic=0.0, roughness=0.76),
        "Watch": make_mat("FPS_M_Watch", (0.06, 0.065, 0.075), metallic=0.72, roughness=0.38),
        "WatchFace": make_mat("FPS_M_WatchFace", (0.58, 0.64, 0.66), metallic=0.10, roughness=0.22),
        "Nail": make_mat("FPS_M_Nail", (0.60, 0.46, 0.39), metallic=0.0, roughness=0.52),
        "FlashBody": make_mat("FPS_M_FlashBody", (0.052, 0.056, 0.064), metallic=0.76, roughness=0.38),
        "FlashMetal": make_mat("FPS_M_FlashMetal", (0.28, 0.30, 0.33), metallic=0.88, roughness=0.34),
        "FlashRubber": make_mat("FPS_M_FlashRubber", (0.026, 0.028, 0.032), metallic=0.0, roughness=0.92),
        "FlashLens": make_mat("FPS_M_FlashLens", (0.64, 0.66, 0.68), metallic=0.05, roughness=0.12,
                              emission=(0.85, 0.82, 0.72), emission_strength=0.10),
    }


# ---------------------------------------------------------------------------
# Chunky Tactical Security Guard Flashlight (0.265m long, 0.042m grip, 0.078m bezel!)
# Proportioned to sit SNUGLY inside the fist just like the reference photo:
#   - Tailcap ends neatly ~1cm past pinky (z = -0.095)
#   - Grip spans the 4 curled fingers (z = -0.065 .. +0.025)
#   - Raised power switch sits directly under the flat right thumb (z = +0.048, +Y top)
#   - Chunky flared bezel head projects cleanly ahead of thumb (z = +0.085 .. +0.170)
# ---------------------------------------------------------------------------
def build_heavy_flashlight(name, mats):
    bm = bmesh.new()
    segs = 40

    # (z, radius, mat_index: 0=Body, 1=Metal, 2=Rubber, 3=Lens)
    profile = [
        (-0.095, 0.002, 2),
        (-0.095, 0.0205, 2),
        (-0.089, 0.0226, 2),   # Chamfered rubber tailcap (tucks right at pinky!)
        (-0.068, 0.0226, 2),
        (-0.065, 0.0208, 0),
        (-0.056, 0.0208, 0),
        (-0.053, 0.0220, 2),   # Rear grip band under ring/pinky
        (-0.028, 0.0220, 2),
        (-0.025, 0.0208, 0),   # Smooth center barrel under middle/index
        ( 0.012, 0.0208, 0),
        ( 0.015, 0.0222, 2),   # Forward grip band under index
        ( 0.032, 0.0222, 2),
        ( 0.036, 0.0218, 0),   # Switch deck neck
        ( 0.068, 0.0218, 0),
        ( 0.074, 0.0258, 0),   # Cooling fin 1
        ( 0.080, 0.0240, 0),
        ( 0.086, 0.0282, 0),   # Cooling fin 2
        ( 0.092, 0.0265, 0),
        ( 0.100, 0.0320, 0),   # Flared tactical head cone
        ( 0.122, 0.0382, 0),
        ( 0.127, 0.0398, 1),   # Dark brushed titanium bezel crown (~8.0cm wide)
        ( 0.150, 0.0402, 1),
        ( 0.165, 0.0388, 1),   # Front crown chamfer
        ( 0.168, 0.0360, 1),
        ( 0.152, 0.0332, 1),   # Deep parabolic reflector dish
        ( 0.136, 0.0255, 1),
        ( 0.130, 0.0100, 1),
        ( 0.129, 0.0020, 1),
    ]

    rings = []
    for z, r, _ in profile:
        ring = []
        for s in range(segs):
            ang = 2.0 * math.pi * s / segs
            ring.append(bm.verts.new((math.cos(ang) * r, math.sin(ang) * r, z)))
        rings.append(ring)

    for i in range(len(profile) - 1):
        mi = profile[i + 1][2]
        r0, r1 = rings[i], rings[i + 1]
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
            f.material_index = mi
            f.smooth = True

    # Subtle recessed glass LED lens inside crown (z = +0.154)
    lens_ring = []
    lens_r = 0.0336
    for s in range(segs):
        ang = 2.0 * math.pi * s / segs
        lens_ring.append(bm.verts.new((math.cos(ang) * lens_r, math.sin(ang) * lens_r, 0.153)))
    lens_center = bm.verts.new((0.0, 0.0, 0.156))
    for s in range(segs):
        sn = (s + 1) % segs
        f = bm.faces.new((lens_ring[s], lens_ring[sn], lens_center))
        f.material_index = 3
        f.smooth = True

    # Sleek low-profile recessed rubber power switch on +Y (hugs barrel smoothly, never bulky!)
    def add_beveled_box(center, size, mat_idx, bevel_w=0.0022):
        res = bmesh.ops.create_cube(bm, size=1.0)
        verts = res["verts"]
        for v in verts:
            v.co.x = v.co.x * size[0] + center[0]
            v.co.y = v.co.y * size[1] + center[1]
            v.co.z = v.co.z * size[2] + center[2]
        edges = [e for e in bm.edges if e.verts[0] in verts and e.verts[1] in verts]
        faces = [f for f in bm.faces if all(v in verts for v in f.verts)]
        for f in faces:
            f.material_index = mat_idx
            f.smooth = True
        bmesh.ops.bevel(bm, geom=edges, offset=bevel_w, segments=3, affect='EDGES', clamp_overlap=True)

    # Smooth flush switch bezel + low-profile tactile rubber dome pad
    add_beveled_box((0.0, 0.0222, 0.049), (0.017, 0.007, 0.032), 2, bevel_w=0.0026)
    add_beveled_box((0.0, 0.0260, 0.050), (0.011, 0.004, 0.016), 2, bevel_w=0.0018)
    add_beveled_box((0.0, 0.0246, 0.050), (0.014, 0.0018, 0.020), 1, bevel_w=0.0008)

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.normal_update()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()

    for key in ("FlashBody", "FlashMetal", "FlashRubber", "FlashLens"):
        mesh.materials.append(mats[key])

    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    es = obj.modifiers.new("SharpEdges", type='EDGE_SPLIT')
    es.split_angle = math.radians(40.0)
    return obj


# ---------------------------------------------------------------------------
# Textbook Armature Layout (Rest pose: straight forward -Y, dorsal +Z, palm -Z!)
# ---------------------------------------------------------------------------
# Hand/finger dimensions modeled at realistic adult male security guard scale (~1.82m tall!)
FINGER_DEFS = [
    # (name, palm_x_offset_from_hand_center_sign, y_knuckle_len, l1, l2, l3, radius)
    # Note: sign_x = +1 means toward THUMB (medial), -1 means toward PINKY (lateral)
    ("Index",  +0.032, 0.088, 0.042, 0.028, 0.023, 0.0105),
    ("Middle", +0.010, 0.092, 0.047, 0.031, 0.024, 0.0108),
    ("Ring",   -0.012, 0.088, 0.043, 0.028, 0.022, 0.0100),
    ("Pinky",  -0.032, 0.080, 0.034, 0.022, 0.019, 0.0088),
]


def build_rig():
    arm_data = bpy.data.armatures.new("FPS_ArmsRig_Data")
    rig = bpy.data.objects.new("FPS_ArmsRig", arm_data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm_data.edit_bones

    def add_bone(name, head, tail, parent=None, roll=0.0):
        b = eb.new(name)
        b.head = Vector(head)
        b.tail = Vector(tail)
        b.roll = roll
        b.use_connect = False
        if parent:
            b.parent = eb[parent]
        return b

    # Root at camera origin
    root = add_bone("Root", (0, 0, 0), (0, -0.15, 0))
    root.align_roll(Vector((0, 0, 1)))

    # Build L (side=+1 -> X=+0.24, thumb toward -X) and R (side=-1 -> X=-0.24, thumb toward +X)
    for tag, side_x in (("L", +1.0), ("R", -1.0)):
        elbow = Vector((side_x * 0.24, -0.05, -0.22))
        wrist = Vector((side_x * 0.24, -0.34, -0.22))
        fa = add_bone(f"Forearm.{tag}", elbow, wrist, parent="Root")
        fa.align_roll(Vector((0, 0, 1)))

        hd = add_bone(f"Hand.{tag}", wrist, wrist + Vector((0, -0.090, 0)), parent=f"Forearm.{tag}")
        hd.align_roll(Vector((0, 0, 1)))

        # Medial direction (toward thumb) is -side_x!
        medial_dir = -side_x

        for fname, med_off, palm_len, l1, l2, l3, _ in FINGER_DEFS:
            kx = wrist.x + medial_dir * med_off
            p0 = Vector((kx, wrist.y - palm_len, wrist.z))
            p1 = p0 + Vector((0, -l1, 0))
            p2 = p1 + Vector((0, -l2, 0))
            p3 = p2 + Vector((0, -l3, 0))
            b1 = add_bone(f"{fname}1.{tag}", p0, p1, parent=f"Hand.{tag}")
            b2 = add_bone(f"{fname}2.{tag}", p1, p2, parent=f"{fname}1.{tag}")
            b3 = add_bone(f"{fname}3.{tag}", p2, p3, parent=f"{fname}2.{tag}")
            for bb in (b1, b2, b3):
                bb.align_roll(Vector((0, 0, 1)))

        # Thumb seated cleanly INSIDE the palm/thenar pad edge (zero exposed base cap!), angled forward-medial
        t0 = Vector((wrist.x + medial_dir * 0.030, wrist.y - 0.028, wrist.z - 0.006))
        t_dir = Vector((medial_dir * 0.28, -0.95, -0.10)).normalized()
        t1 = t0 + t_dir * 0.036
        t2 = t1 + t_dir * 0.032
        t3 = t2 + t_dir * 0.028
        tb1 = add_bone(f"Thumb1.{tag}", t0, t1, parent=f"Hand.{tag}")
        tb2 = add_bone(f"Thumb2.{tag}", t1, t2, parent=f"Thumb1.{tag}")
        tb3 = add_bone(f"Thumb3.{tag}", t2, t3, parent=f"Thumb2.{tag}")
        for bb in (tb1, tb2, tb3):
            bb.align_roll(Vector((0, 0, 1)))

        # Right-hand Flashlight Prop socket bone sitting DIAGONALLY ACROSS THE CURLED PALM!
        # Matches reference photo (media_1797870199778_e16924cd.png):
        #   - Tailcap emerges at pinky side (-X in Hand.R rest space)
        #   - Barrel runs diagonally across the palm toward index/thumb (+X, -Y)
        #   - 4 curled fingers wrap UNDERNEATH the barrel; thumb lies FLAT ON TOP of the switch!
        if tag == "R":
            p_head = wrist + Vector((0.006, -0.068, -0.036))
            # Diagonal palm grip axis: +X (toward thumb/index) and -Y (slightly forward)
            barrel_dir = Vector((0.86, -0.50, 0.05)).normalized()
            p_tail = p_head + barrel_dir * 0.120
            pr = add_bone("Prop.R", p_head, p_tail, parent="Hand.R")
            # Align Prop.R dorsal (+Z) toward thumb/wrist-top side so flash +Y switch faces thumb!
            pr.align_roll(Vector((0.28, 0.85, 0.44)).normalized())

    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    return rig


# ---------------------------------------------------------------------------
# Clean Stylized Smooth-Shaded Guard Arms Mesh (weighted directly to rig!)
# ---------------------------------------------------------------------------
def add_lofted_tube(bm, sections, mat_idx, vgroup_weights_fn, dlayer, segs=12, cap_start=True, cap_end=True, smooth=True):
    """
    sections: list of (center_vec, rx, rz, roll_quat_or_None) along -Y or arbitrary axis.
    Automatically builds smooth quad rings + optional rounded domed caps + vertex group weights.
    """
    rings = []
    for idx, (ctr, rx, rz, q) in enumerate(sections):
        ring = []
        rot = q.to_matrix() if q is not None else Matrix.Identity(3)
        for s in range(segs):
            ang = 2.0 * math.pi * s / segs
            local = Vector((math.cos(ang) * rx, 0.0, math.sin(ang) * rz))
            v = bm.verts.new(ctr + rot @ local)
            wmap = vgroup_weights_fn(idx, s, ang, v.co)
            for gi, w in wmap.items():
                v[dlayer][gi] = w
            ring.append(v)
        rings.append(ring)

    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
            f.material_index = mat_idx
            f.smooth = smooth

    def make_cap(ring, ctr, flip=False, dom_offset=Vector((0, 0, 0)), sec_idx=0):
        cv = bm.verts.new(ctr + dom_offset)
        wmap = vgroup_weights_fn(sec_idx, 0, 0.0, cv.co)
        for gi, w in wmap.items():
            cv[dlayer][gi] = w
        for s in range(segs):
            sn = (s + 1) % segs
            verts = (ring[sn], ring[s], cv) if flip else (ring[s], ring[sn], cv)
            f = bm.faces.new(verts)
            f.material_index = mat_idx
            f.smooth = smooth

    if cap_start:
        make_cap(rings[0], sections[0][0], flip=True, sec_idx=0)
    if cap_end:
        make_cap(rings[-1], sections[-1][0], flip=False, dom_offset=Vector((0, -0.0012, 0)), sec_idx=len(sections) - 1)


def build_arms_mesh(rig, mats):
    mesh = bpy.data.meshes.new("FPS_Arms_Mesh")
    obj = bpy.data.objects.new("FPS_Arms", mesh)
    bpy.context.scene.collection.objects.link(obj)

    mat_keys = ["Sleeve", "Cuff", "Skin", "Watch", "WatchFace", "Nail"]
    mi = {k: i for i, k in enumerate(mat_keys)}
    for k in mat_keys:
        mesh.materials.append(mats[k])

    # Create vertex groups matching every bone
    vg_idx = {}
    for b in rig.data.bones:
        vg_idx[b.name] = obj.vertex_groups.new(name=b.name).index

    bm = bmesh.new()
    dlayer = bm.verts.layers.deform.verify()

    for tag, side_x in (("L", +1.0), ("R", -1.0)):
        elbow = rig.data.bones[f"Forearm.{tag}"].head_local.copy()
        wrist = rig.data.bones[f"Hand.{tag}"].head_local.copy()
        medial_dir = -side_x

        g_fa = vg_idx[f"Forearm.{tag}"]
        g_hd = vg_idx[f"Hand.{tag}"]

        # 1. Tailored Dark Charcoal-Navy Guard Sleeve (28-sided smooth silhouette + soft beveled cuff!)
        sleeve_secs = [
            (elbow + Vector((0, 0.340, 0)), 0.080, 0.074, None),   # Deep past camera shoulder edge!
            (elbow + Vector((0, 0.210, 0)), 0.074, 0.069, None),
            (elbow + Vector((0, 0.085, 0)), 0.066, 0.062, None),
            (elbow + Vector((0, 0.020, 0)), 0.062, 0.058, None),
            (elbow + Vector((0, -0.065, 0)), 0.054, 0.050, None),
            (elbow + Vector((0, -0.150, 0)), 0.048, 0.043, None),
            (wrist + Vector((0, 0.060, 0)), 0.043, 0.037, None),
            (wrist + Vector((0, 0.038, 0)), 0.045, 0.039, None),   # Soft rounded sleeve cuff hem
            (wrist + Vector((0, 0.024, 0)), 0.045, 0.039, None),
            (wrist + Vector((0, 0.019, 0)), 0.043, 0.037, None),   # Beveled roll inward
            (wrist + Vector((0, 0.018, 0)), 0.035, 0.027, None),
        ]
        add_lofted_tube(bm, sleeve_secs, mi["Sleeve"], lambda i, s, a, co: {g_fa: 1.0}, dlayer, segs=28, cap_start=True, cap_end=True)

        # 2. Smooth Muted Off-White Inner Shirt Cuff seated deeply inside jacket sleeve (zero backface gap!)
        cuff_secs = [
            (wrist + Vector((0, 0.044, 0)), 0.039, 0.033, None),
            (wrist + Vector((0, 0.024, 0)), 0.039, 0.032, None),
            (wrist + Vector((0, 0.010, 0)), 0.038, 0.030, None),
            (wrist + Vector((0, 0.006, 0)), 0.036, 0.028, None),
            (wrist + Vector((0, 0.004, 0)), 0.032, 0.024, None),
        ]
        add_lofted_tube(bm, cuff_secs, mi["Cuff"], lambda i, s, a, co: {g_fa: 1.0}, dlayer, segs=28, cap_start=True, cap_end=True)

        # 3. Tactical Black Wristwatch on LEFT wrist (clearly forward of crisp white cuff!)
        if tag == "L":
            strap_secs = [
                (wrist + Vector((0, 0.001, 0)), 0.0355, 0.0278, None),
                (wrist + Vector((0, -0.019, 0)), 0.0355, 0.0272, None),
            ]
            add_lofted_tube(bm, strap_secs, mi["Watch"], lambda i, s, a, co: {g_fa: 0.72, g_hd: 0.28}, dlayer, segs=16, cap_start=True, cap_end=True)
            # Watch bezel + face on dorsal top (+Z)
            res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=18, radius1=0.0185, radius2=0.0178, depth=0.008)
            for v in res["verts"]:
                v.co += wrist + Vector((0.0, -0.009, 0.0285))
                v[dlayer][g_fa] = 0.72
                v[dlayer][g_hd] = 0.28
            for f in bm.faces:
                if all(v in res["verts"] for v in f.verts):
                    f.material_index = mi["Watch"]
                    f.smooth = True
            res_f = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=18, radius1=0.0150, radius2=0.0150, depth=0.0018)
            for v in res_f["verts"]:
                v.co += wrist + Vector((0.0, -0.009, 0.0326))
                v[dlayer][g_fa] = 0.72
                v[dlayer][g_hd] = 0.28
            for f in bm.faces:
                if all(v in res_f["verts"] for v in f.verts):
                    f.material_index = mi["WatchFace"]
                    f.smooth = False

        # 4. Wrist skin bridge + Sculpted Rounded Palm (smooth wrist blend, wide knuckles!)
        def palm_w(idx, s, a, co):
            if idx == 0:
                return {g_fa: 0.70, g_hd: 0.30}
            if idx == 1:
                return {g_fa: 0.35, g_hd: 0.65}
            return {g_hd: 1.0}

        palm_secs = [
            (wrist + Vector((0, 0.014, 0)), 0.035, 0.025, None),
            (wrist + Vector((0, -0.010, -0.001)), 0.039, 0.025, None),
            (wrist + Vector((medial_dir * 0.010, -0.036, -0.005)), 0.049, 0.026, None),
            (wrist + Vector((medial_dir * 0.006, -0.064, -0.004)), 0.050, 0.024, None),
            (wrist + Vector((0.0, -0.088, 0.000)), 0.046, 0.019, None),    # Rounded knuckle bridge
            (wrist + Vector((0.0, -0.096, 0.000)), 0.040, 0.014, None),
        ]
        add_lofted_tube(bm, palm_secs, mi["Skin"], palm_w, dlayer, segs=24, cap_start=True, cap_end=True)

        # Smooth fleshy thumb-to-index web bridge (seals the web completely so zero background gap ever shows!)
        web_secs = [
            (wrist + Vector((medial_dir * 0.016, -0.022, -0.008)), 0.018, 0.015, None),
            (wrist + Vector((medial_dir * 0.028, -0.048, -0.010)), 0.021, 0.016, None),
            (wrist + Vector((medial_dir * 0.030, -0.072, -0.008)), 0.017, 0.013, None),
            (wrist + Vector((medial_dir * 0.026, -0.086, -0.004)), 0.011, 0.009, None),
        ]
        g_t1 = vg_idx[f"Thumb1.{tag}"]
        def web_w(idx, s, a, co, g_hd=g_hd, g_t1=g_t1):
            if idx == 0: return {g_hd: 0.85, g_t1: 0.15}
            if idx == 1: return {g_hd: 0.60, g_t1: 0.40}
            if idx == 2: return {g_hd: 0.72, g_t1: 0.28}
            return {g_hd: 0.90, g_t1: 0.10}
        add_lofted_tube(bm, web_secs, mi["Skin"], web_w, dlayer, segs=16, cap_start=True, cap_end=True)

        # 5. Four sculpted rounded fingers (12-sided, smooth rounded knuckle bands & domed fingertips!)
        for fname, med_off, palm_len, l1, l2, l3, r0 in FINGER_DEFS:
            b1 = rig.data.bones[f"{fname}1.{tag}"]
            b2 = rig.data.bones[f"{fname}2.{tag}"]
            b3 = rig.data.bones[f"{fname}3.{tag}"]
            p0, p1, p2, p3 = b1.head_local, b2.head_local, b3.head_local, b3.tail_local
            g1, g2, g3 = vg_idx[b1.name], vg_idx[b2.name], vg_idx[b3.name]

            f_secs = [
                (p0 + Vector((0, 0.014, 0)), r0 * 1.04, r0 * 0.96, None),        # Buried smoothly in palm!
                (p0 + Vector((0, 0.005, 0)), r0 * 1.14, r0 * 1.04, None),
                (p0, r0 * 1.16, r0 * 1.06, None),                                # MCP knuckle
                (p0.lerp(p1, 0.5), r0 * 0.98, r0 * 0.92, None),
                (p1 + Vector((0, 0.004, 0)), r0 * 1.02, r0 * 0.95, None),
                (p1, r0 * 1.06, r0 * 0.98, None),                                # PIP knuckle
                (p1 - Vector((0, 0.004, 0)), r0 * 1.00, r0 * 0.93, None),
                (p1.lerp(p2, 0.5), r0 * 0.92, r0 * 0.86, None),
                (p2 + Vector((0, 0.003, 0)), r0 * 0.95, r0 * 0.88, None),
                (p2, r0 * 0.96, r0 * 0.88, None),                                # DIP knuckle
                (p2.lerp(p3, 0.55), r0 * 0.88, r0 * 0.80, None),
                (p2.lerp(p3, 0.88), r0 * 0.72, r0 * 0.62, None),                 # Rounded tip taper
                (p3, r0 * 0.36, r0 * 0.30, None),                                # Domed fingertip!
            ]

            def fw(idx, s, a, co, g_hd=g_hd, g1=g1, g2=g2, g3=g3):
                if idx == 0: return {g_hd: 0.92, g1: 0.08}
                if idx == 1: return {g_hd: 0.60, g1: 0.40}
                if idx == 2: return {g_hd: 0.25, g1: 0.75}
                if idx == 3: return {g1: 1.0}
                if idx == 4: return {g1: 0.75, g2: 0.25}
                if idx == 5: return {g1: 0.48, g2: 0.52}
                if idx == 6: return {g1: 0.20, g2: 0.80}
                if idx == 7: return {g2: 1.0}
                if idx == 8: return {g2: 0.75, g3: 0.25}
                if idx == 9: return {g2: 0.48, g3: 0.52}
                return {g3: 1.0}

            add_lofted_tube(bm, f_secs, mi["Skin"], fw, dlayer, segs=16, cap_start=True, cap_end=True)

            # Subtle recessed oval nail cap flush inside the rounded dorsal fingertip (zero boxy stick-out!)
            res_n = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
            for v in res_n["verts"]:
                v.co = Vector((v.co.x * r0 * 0.56, v.co.y * 0.0052, v.co.z * 0.0014)) + p2.lerp(p3, 0.58) + Vector((0, 0, r0 * 0.74))
                v[dlayer][g3] = 1.0
            for f in bm.faces:
                if all(v in res_n["verts"] for v in f.verts):
                    f.material_index = mi["Nail"]
                    f.smooth = True

        # 6. Sculpted thick rounded Thumb (deeply seated into thenar pad, smooth joints & rounded tip!)
        tb1 = rig.data.bones[f"Thumb1.{tag}"]
        tb2 = rig.data.bones[f"Thumb2.{tag}"]
        tb3 = rig.data.bones[f"Thumb3.{tag}"]
        t_axis = (tb1.tail_local - tb1.head_local).normalized()
        t_rot = Vector((0, -1, 0)).rotation_difference(t_axis)
        tg1, tg2, tg3 = vg_idx[tb1.name], vg_idx[tb2.name], vg_idx[tb3.name]
        tr = 0.0132

        t_secs = [
            (wrist + Vector((medial_dir * 0.012, -0.010, -0.005)), tr * 1.10, tr * 0.96, t_rot), # Deep inside wrist/palm!
            (tb1.head_local.lerp(wrist + Vector((medial_dir * 0.014, -0.012, -0.005)), 0.45), tr * 1.38, tr * 1.24, t_rot),
            (tb1.head_local, tr * 1.28, tr * 1.14, t_rot),
            (tb1.head_local.lerp(tb1.tail_local, 0.55), tr * 1.12, tr * 1.02, t_rot),
            (tb2.head_local - t_axis * 0.004, tr * 1.08, tr * 0.98, t_rot),
            (tb2.head_local, tr * 1.10, tr * 1.00, t_rot),
            (tb2.head_local + t_axis * 0.004, tr * 1.04, tr * 0.94, t_rot),
            (tb2.head_local.lerp(tb2.tail_local, 0.55), tr * 0.98, tr * 0.88, t_rot),
            (tb3.head_local, tr * 0.98, tr * 0.88, t_rot),
            (tb3.head_local.lerp(tb3.tail_local, 0.55), tr * 0.92, tr * 0.80, t_rot),
            (tb3.head_local.lerp(tb3.tail_local, 0.88), tr * 0.72, tr * 0.60, t_rot),
            (tb3.tail_local, tr * 0.34, tr * 0.28, t_rot),
        ]

        def tw(idx, s, a, co, g_hd=g_hd, tg1=tg1, tg2=tg2, tg3=tg3):
            if idx == 0: return {g_hd: 0.96, tg1: 0.04}
            if idx == 1: return {g_hd: 0.78, tg1: 0.22}
            if idx == 2: return {g_hd: 0.55, tg1: 0.45}
            if idx == 3: return {g_hd: 0.25, tg1: 0.75}
            if idx == 4: return {tg1: 0.65, tg2: 0.35}
            if idx == 5: return {tg1: 0.45, tg2: 0.55}
            if idx == 6: return {tg1: 0.20, tg2: 0.80}
            if idx == 7: return {tg2: 0.90, tg3: 0.10}
            if idx == 8: return {tg2: 0.48, tg3: 0.52}
            return {tg3: 1.0}

        add_lofted_tube(bm, t_secs, mi["Skin"], tw, dlayer, segs=16, cap_start=True, cap_end=True)

        # Subtle flush oval thumbnail
        res_tn = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
        for v in res_tn["verts"]:
            local = Vector((v.co.x * tr * 0.58, v.co.y * 0.0062, v.co.z * 0.0014))
            v.co = tb3.head_local.lerp(tb3.tail_local, 0.58) + t_rot @ (local + Vector((0, 0, tr * 0.75)))
            v[dlayer][tg3] = 1.0
        for f in bm.faces:
            if all(v in res_tn["verts"] for v in f.verts):
                f.material_index = mi["Nail"]
                f.smooth = True

    bm.normal_update()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()

    # Apply Subdivision Surface level 1 BEFORE adding Armature so smooth organic skin & weights bake cleanly into FBX!
    sub = obj.modifiers.new("SmoothOrganic", type='SUBSURF')
    sub.levels = 1
    sub.render_levels = 1
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier="SmoothOrganic")

    obj.parent = rig
    arm_mod = obj.modifiers.new("Armature", type='ARMATURE')
    arm_mod.object = rig
    return obj


# ---------------------------------------------------------------------------
# Clean Pose Helpers (exact predictable local axes!)
# ---------------------------------------------------------------------------
def reset_pose(rig):
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.location = (0, 0, 0)
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()


def set_bone_world(rig, name, pos, forward_dir, dorsal_hint):
    """Sets bone local +Y along forward_dir and local +Z toward dorsal_hint cleanly in world space."""
    pb = rig.pose.bones[name]
    y_ax = forward_dir.normalized()
    z_proj = dorsal_hint - y_ax * dorsal_hint.dot(y_ax)
    if z_proj.length < 1e-4:
        z_proj = Vector((0, 0, 1)) - y_ax * y_ax.z
    z_ax = z_proj.normalized()
    x_ax = y_ax.cross(z_ax).normalized()
    z_ax = x_ax.cross(y_ax).normalized()
    rot_m = Matrix((x_ax, y_ax, z_ax)).transposed()
    mat_w = Matrix.Translation(pos) @ rot_m.to_4x4()
    pb.matrix = rig.matrix_world.inverted() @ mat_w
    bpy.context.view_layer.update()


def curl_bone(rig, name, rx_deg, ry_deg=0.0, rz_deg=0.0):
    """In our textbook rest pose, NEGATIVE rx_deg curls fingers/thumb cleanly INWARD into the palm!"""
    pb = rig.pose.bones.get(name)
    if pb:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = Euler((math.radians(rx_deg), math.radians(ry_deg), math.radians(rz_deg)), 'XYZ').to_quaternion()


def key_all_bones(rig, frame):
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.keyframe_insert(data_path="location", frame=frame)
        pb.keyframe_insert(data_path="rotation_quaternion", frame=frame)


# ---------------------------------------------------------------------------
# Poses
# ---------------------------------------------------------------------------
def pose_right_flashlight_grip(rig, flash, pos_off=Vector((0, 0, 0)), pitch_deg=0.0, yaw_deg=0.0, thumb_press=0.0):
    """
    Aesthetic bottom-right FPS grip (Zero gap between palm/thumb & barrel; tricky lower fingers & tailcap
    tucked naturally past the bottom-right screen edge so ONLY the hero silhouette is visible!):
      - Flashlight sits solidly EMBEDDED against the palm cradle & thumb web (ZERO hollow floor peek!).
      - Thumb lays naturally smooth & flush along the top of the barrel (static sculpted grip — no twitchy thumb anim!).
      - Positioned further RIGHT & LOWER into the corner for clean horror framing.
    """
    rot_q = Euler((math.radians(pitch_deg), 0.0, math.radians(yaw_deg)), 'XYZ').to_quaternion()

    hand_fwd = (rot_q @ Vector((-0.34, -0.80, -0.49))).normalized()
    hand_dorsal = (rot_q @ Vector((-0.88, -0.16, 0.45))).normalized()

    # Pushed MORE TO THE RIGHT (-X) & LOWER (-Z) so underside fingers & tailcap drop neatly off bottom-right!
    wrist_pos = Vector((-0.215, -0.340, -0.172)) + pos_off
    elbow_pos = wrist_pos + (rot_q @ Vector((-0.255, 0.130, -0.055)))

    set_bone_world(rig, "Forearm.R", elbow_pos, (wrist_pos - elbow_pos).normalized(), (rot_q @ Vector((-0.68, -0.14, 0.72))).normalized())
    set_bone_world(rig, "Hand.R", wrist_pos, hand_fwd, hand_dorsal)

    # Seat Prop.R SOLIDLY INTO the palm cradle (zero gap between barrel & palm/thumb web!)
    bpy.context.view_layer.update()
    prop_pb = rig.pose.bones["Prop.R"]
    prop_pos = (rig.matrix_world @ prop_pb.matrix).translation + (rot_q @ Vector((-0.002, 0.004, 0.012)))
    torch_fwd = (rot_q @ Vector((0.24, -0.968, 0.065))).normalized()
    torch_up = (rot_q @ Vector((0.12, 0.05, 0.99))).normalized()
    set_bone_world(rig, "Prop.R", prop_pos, torch_fwd, torch_up)

    # Fingers hug tightly underneath the barrel with zero gaps
    curl_bone(rig, "Index1.R", -68, 0, -4)
    curl_bone(rig, "Index2.R", -78, 0, 0)
    curl_bone(rig, "Index3.R", -48, 0, 0)

    curl_bone(rig, "Middle1.R", -72, 0, -1)
    curl_bone(rig, "Middle2.R", -82, 0, 0)
    curl_bone(rig, "Middle3.R", -50, 0, 0)

    curl_bone(rig, "Ring1.R", -76, 0, 2)
    curl_bone(rig, "Ring2.R", -84, 0, 0)
    curl_bone(rig, "Ring3.R", -50, 0, 0)

    curl_bone(rig, "Pinky1.R", -78, 0, 5)
    curl_bone(rig, "Pinky2.R", -80, 0, 0)
    curl_bone(rig, "Pinky3.R", -46, 0, 0)

    # Sculpted static flush thumb resting seamlessly along the top barrel (NO interactive thumb twitch!)
    bpy.context.view_layer.update()
    switch_world = flash.matrix_world @ Vector((0.0, 0.028, 0.044))
    t1_head = (rig.matrix_world @ rig.pose.bones["Thumb1.R"].matrix).translation
    t_dir = (switch_world - t1_head).normalized()
    set_bone_world(rig, "Thumb1.R", t1_head, t_dir, torch_up)
    curl_bone(rig, "Thumb2.R", -12)
    curl_bone(rig, "Thumb3.R", -10)
    bpy.context.view_layer.update()


def pose_right_door_slam(rig, flash, wrist_pos, elbow_pos, torch_fwd, torch_up, hand_dorsal, grip_curl=1.0):
    """
    Poses the right arm swinging firmly forward/left to SLAM the steel Exit Stairs door shut,
    while keeping the heavy flashlight securely locked inside the right palm cradle (zero wrist clip!).
    """
    fwd_arm = (wrist_pos - elbow_pos).normalized()
    set_bone_world(rig, "Forearm.R", elbow_pos, fwd_arm, hand_dorsal)

    # Keep wrist & palm aligned smoothly with the flashlight grip axis so tailcap never clips wrist skin
    hand_fwd = (fwd_arm * 0.38 + torch_fwd * 0.62 + Vector((0, 0, -0.20))).normalized()
    set_bone_world(rig, "Hand.R", wrist_pos, hand_fwd, hand_dorsal)

    # Keep Prop.R + heavy flashlight solidly seated inside the right palm cradle!
    bpy.context.view_layer.update()
    prop_pb = rig.pose.bones["Prop.R"]
    prop_pos = (rig.matrix_world @ prop_pb.matrix).translation + Vector((0.008, 0.004, 0.008))
    set_bone_world(rig, "Prop.R", prop_pos, torch_fwd.normalized(), torch_up.normalized())

    c = grip_curl
    curl_bone(rig, "Index1.R", -68 * c, 0, -4)
    curl_bone(rig, "Index2.R", -78 * c, 0, 0)
    curl_bone(rig, "Index3.R", -48 * c, 0, 0)
    curl_bone(rig, "Middle1.R", -72 * c, 0, -1)
    curl_bone(rig, "Middle2.R", -82 * c, 0, 0)
    curl_bone(rig, "Middle3.R", -50 * c, 0, 0)
    curl_bone(rig, "Ring1.R", -76 * c, 0, 2)
    curl_bone(rig, "Ring2.R", -84 * c, 0, 0)
    curl_bone(rig, "Ring3.R", -50 * c, 0, 0)
    curl_bone(rig, "Pinky1.R", -78 * c, 0, 5)
    curl_bone(rig, "Pinky2.R", -80 * c, 0, 0)
    curl_bone(rig, "Pinky3.R", -46 * c, 0, 0)

    # Keep sculpted thumb seated cleanly on top of the barrel (zero twitch!)
    bpy.context.view_layer.update()
    switch_world = flash.matrix_world @ Vector((0.0, 0.028, 0.044))
    t1_head = (rig.matrix_world @ rig.pose.bones["Thumb1.R"].matrix).translation
    t_dir = (switch_world - t1_head).normalized()
    set_bone_world(rig, "Thumb1.R", t1_head, t_dir, torch_up.normalized())
    curl_bone(rig, "Thumb2.R", -12)
    curl_bone(rig, "Thumb3.R", -10)
    bpy.context.view_layer.update()


def pose_left_tucked(rig):
    """Parks left arm cleanly below/outside the bottom-left frame edge."""
    wrist_l = Vector((0.30, -0.18, -0.44))
    elbow_l = Vector((0.39, 0.08, -0.48))
    set_bone_world(rig, "Forearm.L", elbow_l, (wrist_l - elbow_l).normalized(), Vector((0.2, 0, 1)))
    set_bone_world(rig, "Hand.L", wrist_l, Vector((-0.1, -0.95, 0.1)).normalized(), Vector((0.2, 0, 1)))
    for fp in ("Index", "Middle", "Ring", "Pinky"):
        curl_bone(rig, f"{fp}1.L", -24)
        curl_bone(rig, f"{fp}2.L", -30)
        curl_bone(rig, f"{fp}3.L", -18)
    curl_bone(rig, "Thumb1.L", -14, -10, 12)
    curl_bone(rig, "Thumb2.L", -14)
    curl_bone(rig, "Thumb3.L", -8)


def pose_left_reach(rig, wrist_pos, fwd_dir, press=0.0):
    """Snappy open reaching left hand for quick light-switch / door interaction."""
    dorsal = Vector((0.45, -0.10, 0.88)).normalized()
    elbow_pos = wrist_pos - fwd_dir.normalized() * 0.285 + Vector((0.08, 0.03, -0.05))
    set_bone_world(rig, "Forearm.L", elbow_pos, (wrist_pos - elbow_pos).normalized(), dorsal)
    set_bone_world(rig, "Hand.L", wrist_pos, fwd_dir.normalized(), dorsal)

    curl_bone(rig, "Index1.L", -6 - press * 20)
    curl_bone(rig, "Index2.L", -8 - press * 18)
    curl_bone(rig, "Index3.L", -6 - press * 10)
    for fp, c1 in (("Middle", -16), ("Ring", -26), ("Pinky", -36)):
        curl_bone(rig, f"{fp}1.L", c1 - press * 14)
        curl_bone(rig, f"{fp}2.L", c1 - 12 - press * 10)
        curl_bone(rig, f"{fp}3.L", -14)
    # Keep open-reach thumb gentle so its base blends seamlessly into the thenar pad
    curl_bone(rig, "Thumb1.L", -6, -6, -6)
    curl_bone(rig, "Thumb2.L", -10)
    curl_bone(rig, "Thumb3.L", -6)


def pose_left_fist(rig, wrist_pos, fwd_dir, dorsal_hint=Vector((-0.42, -0.05, 0.90)), curl_amt=1.0):
    """
    Rock-solid clenched left fist matching user's knock/punch reference (media_1797861033226_30a842d5.jpg)!
    Dorsal hint faces UP + slightly toward center so player sees watch, dorsal wrist, and tightly clenched
    knuckles slamming straight into the door (no palm or thumbs-up!).
    """
    fwd = fwd_dir.normalized()
    dorsal = dorsal_hint.normalized()
    elbow_pos = wrist_pos - fwd * 0.290
    set_bone_world(rig, "Forearm.L", elbow_pos, fwd, dorsal)
    set_bone_world(rig, "Hand.L", wrist_pos, fwd, dorsal)

    for fp in ("Index", "Middle", "Ring", "Pinky"):
        curl_bone(rig, f"{fp}1.L", -90 * curl_amt)
        curl_bone(rig, f"{fp}2.L", -106 * curl_amt)
        curl_bone(rig, f"{fp}3.L", -78 * curl_amt)

    # Lock Thumb.L directly against the outside/side of the clenched index finger (zero guesswork!)
    bpy.context.view_layer.update()
    idx1_head = (rig.matrix_world @ rig.pose.bones["Index1.L"].matrix).translation
    idx2_head = (rig.matrix_world @ rig.pose.bones["Index2.L"].matrix).translation
    t1_head = (rig.matrix_world @ rig.pose.bones["Thumb1.L"].matrix).translation
    thumb_target = idx1_head.lerp(idx2_head, 0.55) + dorsal * 0.014
    t_to_knuckle = (thumb_target - t1_head).normalized()
    set_bone_world(rig, "Thumb1.L", t1_head, t_to_knuckle, dorsal)
    curl_bone(rig, "Thumb2.L", -28 * curl_amt)
    curl_bone(rig, "Thumb3.L", -18 * curl_amt)
    bpy.context.view_layer.update()


# ---------------------------------------------------------------------------
# Action Helpers
# ---------------------------------------------------------------------------
def create_action(rig, name):
    act = bpy.data.actions.new(name=name)
    act.use_fake_user = True
    if not rig.animation_data:
        rig.animation_data_create()
    rig.animation_data.action = act
    return act


def push_to_nla(rig, action):
    tr = rig.animation_data.nla_tracks.new()
    tr.name = action.name
    st = tr.strips.new(action.name, int(action.frame_range[0]), action)
    st.action_frame_start = action.frame_range[0]
    st.action_frame_end = action.frame_range[1]
    st.mute = True


def render_shot(scene, cam, rig, action, frame, path, cam_pos=Vector((0, 0, 0)), cam_target=Vector((0, -1, 0)), fov_deg=65.0, door_obj=None, show_door=False):
    if door_obj is not None:
        door_obj.hide_render = not show_door
    rig.animation_data.action = action
    scene.frame_set(frame)
    bpy.context.view_layer.update()

    cam.location = cam_pos
    cam.rotation_euler = (cam_target - cam_pos).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens_unit = 'FOV'
    cam.data.angle = math.radians(fov_deg)
    cam.data.clip_start = 0.02
    cam.data.clip_end = 40.0

    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = 30
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.image_settings.file_format = 'PNG'

    mats = build_materials()
    rig = build_rig()
    arms = build_arms_mesh(rig, mats)

    # Build chunky heavy-duty security flashlight (0.345m long, 0.094m bezel!)
    flash = build_heavy_flashlight("FPS_Flashlight", mats)
    flash.parent = rig
    flash.parent_type = 'BONE'
    flash.parent_bone = 'Prop.R'
    # Align Prop.R's +Y (forward barrel) to flash local +Z (lens), and Prop.R's +Z (thumb side = UP in grip!) to flash local +Y (TOP switch!)
    # Check: Rx(-90°) sends local (0,0,+1)->(0,+1,0) and local (0,+1,0)->(0,0,-1) -> wait, Ry(180°) flips Z!
    # Rx(+90°): local (0,0,+1)->(0,-1,0) (backwards!).
    # Exact orthonormal rotation matrix with columns: col0(X)=(-1,0,0), col1(Y)=(0,0,1), col2(Z)=(0,1,0) => det = +1!
    flash_rot_mat = Matrix(((-1, 0, 0), (0, 0, 1), (0, 1, 0)))
    flash.matrix_parent_inverse = Matrix.Identity(4)
    # Slide barrel squarely into the 4-finger fist: tailcap sits right at pinky, TOP switch sits right under thumb!
    flash.location = Vector((0.0, -0.088, 0.0))
    flash.rotation_euler = flash_rot_mat.to_euler('XYZ')

    # Check exact forward direction in world space after rotation!
    socket = bpy.data.objects.new("FPS_LightSocket", None)
    socket.empty_display_type = 'ARROWS'
    socket.empty_display_size = 0.04
    scene.collection.objects.link(socket)
    socket.parent = flash
    socket.location = Vector((0.0, 0.0, 0.168))

    # Export standalone Prop_Flashlight.fbx cleanly centered at origin (lens pointing +Z)
    bpy.ops.object.select_all(action='DESELECT')
    prop_copy = flash.copy()
    prop_copy.data = flash.data.copy()
    prop_copy.name = "Prop_Flashlight"
    prop_copy.parent = None
    prop_copy.location = Vector((0, 0, 0))
    prop_copy.rotation_euler = Euler((0, 0, 0), 'XYZ')
    scene.collection.objects.link(prop_copy)
    prop_sock = bpy.data.objects.new("LightSocket", None)
    prop_sock.parent = prop_copy
    prop_sock.location = Vector((0, 0, 0.190))
    scene.collection.objects.link(prop_sock)
    prop_copy.select_set(True)
    prop_sock.select_set(True)
    bpy.context.view_layer.objects.active = prop_copy
    bpy.ops.export_scene.fbx(
        filepath=OUT_PROP_FBX,
        use_selection=True,
        apply_scale_options='FBX_SCALE_UNITS',
        axis_forward='Z',
        axis_up='Y',
        use_mesh_modifiers=True,
    )
    bpy.data.objects.remove(prop_sock, do_unlink=True)
    bpy.data.objects.remove(prop_copy, do_unlink=True)

    # Pose mode -> author ALL 5 clean actions!
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='POSE')

    actions = []

    # 1. FPS_Idle (f1..90, 3.0s loop)
    a_idle = create_action(rig, "FPS_Idle")
    for f, dz, pitch in ((1, 0.0, 0.0), (23, 0.0045, 0.55), (45, 0.001, 0.2), (68, -0.0045, -0.55), (90, 0.0, 0.0)):
        reset_pose(rig)
        pose_right_flashlight_grip(rig, flash, pos_off=Vector((0, 0, dz)), pitch_deg=pitch)
        pose_left_tucked(rig)
        key_all_bones(rig, f)
    actions.append(a_idle)

    # 2. FPS_FlashClick (f1..15, 0.50s — clean subtle wrist/torch recoil nudge, zero thumb distortion!)
    a_click = create_action(rig, "FPS_FlashClick")
    for f, dp, pitch, tp in (
        (1,  Vector((0.0, 0.0, 0.0)),         0.0, 0.0),
        (4,  Vector((0.004, -0.004, 0.006)),  1.2, 0.0),
        (7,  Vector((0.002, -0.002, 0.002)), -1.4, 0.0),
        (10, Vector((0.001, -0.001, 0.003)),  0.5, 0.0),
        (15, Vector((0.0, 0.0, 0.0)),         0.0, 0.0),
    ):
        reset_pose(rig)
        pose_right_flashlight_grip(rig, flash, pos_off=dp, pitch_deg=pitch, thumb_press=tp)
        pose_left_tucked(rig)
        key_all_bones(rig, f)
    actions.append(a_click)

    # 3. FPS_Interact (f1..16, 0.53s snappy left-hand switch/door tap!)
    a_int = create_action(rig, "FPS_Interact")
    for f, wpos, fdir, press, active in (
        (1,  Vector((0.30, -0.18, -0.44)), Vector((-0.1, -0.95, 0.1)),   0.0, False),
        (4,  Vector((0.20, -0.34, -0.19)), Vector((-0.24, -0.95, 0.18)), 0.0, True),
        (7,  Vector((0.10, -0.46, -0.05)), Vector((-0.28, -0.95, 0.10)), 1.0, True),
        (10, Vector((0.14, -0.41, -0.10)), Vector((-0.26, -0.95, 0.12)), 0.35, True),
        (16, Vector((0.30, -0.18, -0.44)), Vector((-0.1, -0.95, 0.1)),   0.0, False),
    ):
        reset_pose(rig)
        pose_right_flashlight_grip(rig, flash, pos_off=Vector((-0.01 * press, 0.008 * press, -0.008 * press)))
        if active:
            pose_left_reach(rig, wpos, fdir, press=press)
        else:
            pose_left_tucked(rig)
        key_all_bones(rig, f)
    actions.append(a_int)

    # 4. FPS_DoorBash_Fail (f1..22, 0.73s simple hard direct left-fist knock/slam!)
    a_fail = create_action(rig, "FPS_DoorBash_Fail")
    for f, wpos, fdir, curl, roff in (
        (1,  Vector((0.30, -0.18, -0.44)), Vector((-0.1, -0.95, 0.1)),    0.2, Vector((0, 0, 0))),
        (5,  Vector((0.20, -0.32, -0.11)), Vector((-0.36, -0.92, 0.16)),  1.0, Vector((-0.018, 0.016, -0.014))),
        (7,  Vector((0.17, -0.37, -0.08)), Vector((-0.40, -0.91, 0.12)),  1.0, Vector((-0.022, 0.016, -0.018))),
        (9,  Vector((0.09, -0.48, -0.03)), Vector((-0.44, -0.89, 0.06)),  1.0, Vector((-0.028, 0.005, -0.024))),  # SOLID HIT ON DOOR!
        (12, Vector((0.11, -0.45, -0.04)), Vector((-0.42, -0.90, 0.07)),  1.0, Vector((-0.024, 0.010, -0.020))),  # Brief recoil rattle!
        (16, Vector((0.20, -0.32, -0.16)), Vector((-0.32, -0.94, 0.12)),  0.6, Vector((-0.012, 0.006, -0.008))),
        (22, Vector((0.30, -0.18, -0.44)), Vector((-0.1, -0.95, 0.1)),    0.0, Vector((0, 0, 0))),
    ):
        reset_pose(rig)
        pose_right_flashlight_grip(rig, flash, pos_off=roff, pitch_deg=-2.0 * curl)
        if f in (1, 22):
            pose_left_tucked(rig)
        else:
            pose_left_fist(rig, wpos, fdir, curl_amt=curl)
        key_all_bones(rig, f)
    actions.append(a_fail)

    # 5. FPS_DoorBash_Break (f1..25, 0.83s heavier breakthrough left-fist smash!)
    a_brk = create_action(rig, "FPS_DoorBash_Break")
    for f, wpos, fdir, curl, roff in (
        (1,  Vector((0.30, -0.18, -0.44)), Vector((-0.1, -0.95, 0.1)),    0.2, Vector((0, 0, 0))),
        (6,  Vector((0.26, -0.25, -0.11)), Vector((-0.40, -0.90, 0.20)),  1.0, Vector((-0.025, 0.024, -0.022))),
        (8,  Vector((0.22, -0.32, -0.08)), Vector((-0.46, -0.88, 0.14)),  1.0, Vector((-0.028, 0.020, -0.024))),
        (10, Vector((0.08, -0.51, -0.02)), Vector((-0.50, -0.86, 0.04)),  1.0, Vector((-0.036, 0.000, -0.032))),  # BREAKTHROUGH!
        (14, Vector((0.11, -0.47, -0.04)), Vector((-0.48, -0.87, 0.06)),  1.0, Vector((-0.030, 0.008, -0.026))),
        (19, Vector((0.23, -0.29, -0.20)), Vector((-0.32, -0.94, 0.12)),  0.65, Vector((-0.014, 0.004, -0.010))),
        (25, Vector((0.30, -0.18, -0.44)), Vector((-0.1, -0.95, 0.1)),    0.0, Vector((0, 0, 0))),
    ):
        reset_pose(rig)
        pose_right_flashlight_grip(rig, flash, pos_off=roff, pitch_deg=-3.2 * curl)
        if f in (1, 25):
            pose_left_tucked(rig)
        else:
            pose_left_fist(rig, wpos, fdir, curl_amt=curl)
        key_all_bones(rig, f)
    actions.append(a_brk)

    # 6. FPS_DoorSlam (f1..26, 0.83s — RIGHT arm drives across to SLAM the steel Exit Door shut!)
    a_slam = create_action(rig, "FPS_DoorSlam")
    slam_keys = [
        # (frame, wrist_pos, elbow_pos, torch_fwd, torch_up, hand_dorsal)
        (5,  Vector((-0.26, -0.25, -0.06)), Vector((-0.42,  0.02, -0.14)), Vector((0.32, -0.92, 0.20)), Vector((0.16, 0.18, 0.97)), Vector((-0.82, -0.18, 0.54))),   # Coiled back-right & high!
        (8,  Vector((-0.16, -0.35, -0.01)), Vector((-0.37, -0.06, -0.10)), Vector((0.40, -0.90, 0.12)), Vector((0.18, 0.10, 0.98)), Vector((-0.74, -0.20, 0.64))),   # Accelerating swing in!
        (11, Vector((-0.04, -0.43, -0.02)), Vector((-0.32, -0.18, -0.10)), Vector((0.44, -0.89, 0.03)), Vector((0.14, 0.04, 0.99)), Vector((-0.64, -0.20, 0.74))),   # HARD DOOR SLAM IMPACT!
        (14, Vector((-0.07, -0.41, -0.03)), Vector((-0.33, -0.16, -0.11)), Vector((0.42, -0.90, 0.04)), Vector((0.14, 0.05, 0.99)), Vector((-0.66, -0.20, 0.72))),   # Recoil shudder hold!
        (19, Vector((-0.17, -0.35, -0.11)), Vector((-0.41, -0.12, -0.17)), Vector((0.30, -0.95, 0.05)), Vector((0.12, 0.05, 0.99)), Vector((-0.78, -0.16, 0.60))),   # Controlled pull back
    ]
    reset_pose(rig)
    pose_right_flashlight_grip(rig, flash)
    pose_left_tucked(rig)
    key_all_bones(rig, 1)
    for f, wp, ep, tf, tu, hd in slam_keys:
        reset_pose(rig)
        pose_right_door_slam(rig, flash, wp, ep, tf, tu, hd)
        pose_left_tucked(rig)
        key_all_bones(rig, f)
    reset_pose(rig)
    pose_right_flashlight_grip(rig, flash)
    pose_left_tucked(rig)
    key_all_bones(rig, 26)
    actions.append(a_slam)

    bpy.ops.object.mode_set(mode='OBJECT')

    # Push all 6 Actions to NLA tracks (muted so FPS_Idle previews cleanly on open)
    # and export via bake_anim_use_all_actions=True so Blender 5.3 exports ALL 6 AnimationStacks!
    for act in actions:
        push_to_nla(rig, act)
    rig.animation_data.action = a_idle

    # Export FPS_GuardArms_Flashlight.fbx cleanly if requested!
    if EXPORT_ARMS:
        bpy.ops.object.select_all(action='DESELECT')
        for o in (rig, arms, flash, socket):
            o.select_set(True)
        bpy.context.view_layer.objects.active = rig
        bpy.ops.export_scene.fbx(
            filepath=OUT_ARMS_FBX,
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
        print(f"EXPORTED ARMS FBX: {OUT_ARMS_FBX}")

    # Set up studio lighting & temporary dark reference door for visual inspection renders!
    world = bpy.data.worlds.new("PreviewWorld")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.045, 0.056, 0.070, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.75

    def add_area(name, loc, target, energy, color=(1, 1, 1), size=1.0):
        ld = bpy.data.lights.new(name, type='AREA')
        ld.energy = energy
        ld.color = color
        ld.size = size
        lo = bpy.data.objects.new(name, ld)
        lo.location = loc
        lo.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        scene.collection.objects.link(lo)
        return lo

    add_area("Key", (0.55, 0.35, 0.85), (0, -0.45, -0.10), 16.0, (1.0, 0.96, 0.92), 1.3)
    add_area("Fill", (-0.65, 0.20, 0.45), (-0.15, -0.40, -0.15), 8.0, (0.72, 0.82, 0.96), 1.1)
    add_area("Rim", (-0.50, -0.95, 0.55), (0, -0.40, -0.12), 10.0, (0.62, 0.92, 0.86), 0.9)

    # Temp door plane sitting right in front of left-fist impact (~y = -0.62)
    bm_d = bmesh.new()
    bmesh.ops.create_cube(bm_d, size=1.0)
    for v in bm_d.verts:
        v.co = Vector((v.co.x * 1.4, v.co.y * 0.06 - 0.63, v.co.z * 2.2))
    md = bpy.data.meshes.new("_TempDoor_Mesh")
    bm_d.to_mesh(md); bm_d.free()
    door_mat = make_mat("_TempDoorMat", (0.08, 0.075, 0.075), metallic=0.1, roughness=0.55)
    md.materials.append(door_mat)
    door_obj = bpy.data.objects.new("_TempDoorPreview", md)
    scene.collection.objects.link(door_obj)

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    render_shot(scene, cam, rig, a_idle, 1, os.path.join(SHOT_DIR, "blender_v3_01_idle_pov.png"), door_obj=door_obj, show_door=False)
    # EXACT side-angle match to user's reference photo (media_1797870199778_e16924cd.png)!
    render_shot(scene, cam, rig, a_idle, 1, os.path.join(SHOT_DIR, "blender_v3_02_grip_top_side.png"),
                cam_pos=Vector((0.24, -0.34, -0.10)), cam_target=Vector((-0.16, -0.34, -0.15)), fov_deg=44.0, door_obj=door_obj, show_door=False)
    # Front-quarter beauty shot of heavy flashlight & curled fingers
    render_shot(scene, cam, rig, a_idle, 1, os.path.join(SHOT_DIR, "blender_v3_03_grip_front.png"),
                cam_pos=Vector((-0.30, -0.64, -0.02)), cam_target=Vector((-0.15, -0.34, -0.14)), fov_deg=42.0, door_obj=door_obj, show_door=False)
    render_shot(scene, cam, rig, a_click, 7, os.path.join(SHOT_DIR, "blender_v3_04_flash_click.png"),
                cam_pos=Vector((0.24, -0.34, -0.10)), cam_target=Vector((-0.16, -0.34, -0.15)), fov_deg=44.0, door_obj=door_obj, show_door=False)
    render_shot(scene, cam, rig, a_int, 7, os.path.join(SHOT_DIR, "blender_v3_05_interact_tap.png"), door_obj=door_obj, show_door=False)
    render_shot(scene, cam, rig, a_fail, 5, os.path.join(SHOT_DIR, "blender_v3_06_bash_windup.png"), door_obj=door_obj, show_door=True)
    render_shot(scene, cam, rig, a_fail, 9, os.path.join(SHOT_DIR, "blender_v3_07_bash_impact.png"), door_obj=door_obj, show_door=True)
    render_shot(scene, cam, rig, a_brk, 10, os.path.join(SHOT_DIR, "blender_v3_08_bash_break.png"), door_obj=door_obj, show_door=True)
    # Right-hand Door Slam renders at Unity-matched horizontal FOV (~78 deg H = 50 deg V)
    render_shot(scene, cam, rig, a_slam, 5, os.path.join(SHOT_DIR, "blender_slam_01_windup.png"), fov_deg=78.0, door_obj=door_obj, show_door=True)
    render_shot(scene, cam, rig, a_slam, 11, os.path.join(SHOT_DIR, "blender_slam_02_impact.png"), fov_deg=78.0, door_obj=door_obj, show_door=True)
    render_shot(scene, cam, rig, a_slam, 19, os.path.join(SHOT_DIR, "blender_slam_03_recover.png"), fov_deg=78.0, door_obj=door_obj, show_door=True)

    # Remove temp door plane before saving clean .blend!
    bpy.data.objects.remove(door_obj, do_unlink=True)
    rig.animation_data.action = a_idle
    scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"SAVED BLEND: {OUT_BLEND}")
    print(f"EXPORTED PROP FBX: {OUT_PROP_FBX}")
    print(f"ACTIONS: {[a.name for a in actions]}")
    print(f"ARMS VERTS: {len(arms.data.vertices)}, FLASH VERTS: {len(flash.data.vertices)}")


if __name__ == "__main__":
    main()
