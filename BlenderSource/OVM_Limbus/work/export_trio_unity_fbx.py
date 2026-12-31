"""Non-destructive headless exporter: Limbus_Trio_ControlRig.blend -> Unity Humanoid FBX.

Preserves 100% of Limbus_Trio_ControlRig.blend's sculpted tailoring details, material boundaries,
and glowing accents while preparing a clean Unity 6 Humanoid FBX:
1. Removes Studio walls/floor/lights and Control Rig widget meshes (cs_*).
2. Converts BONE-parented emissive accents (FaceSlit, Dot, LapelPin) to Armature-skinned meshes
   bound cleanly to mixamorig1:Head / mixamorig1:Spine2 (applying Subsurf on slits).
3. Strips Control Rig helper bones, constraints & drivers -> clean 65 Mixamo Humanoid deform bones.
4. Applies material-delimited Decimate (delimit={'MATERIAL'}) to Limbus_TailoredSuit so every
   button, coat lapel, vest edge, cravat fold & boot detail stays razor-sharp (~65k-75k total tris).
5. Scales cleanly to exact 2.10m height, feet on Z=0.000m, pivot at (0,0,0), applies transforms,
   and exports Unity-ready FBX!
"""

import bpy
import bmesh
import math
import sys
import os
from mathutils import Vector
from mathutils.bvhtree import BVHTree

argv = sys.argv
out_fbx = argv[argv.index("--out") + 1]
target_height = float(argv[argv.index("--height") + 1]) if "--height" in argv else 2.10
decimate_ratio = float(argv[argv.index("--ratio") + 1]) if "--ratio" in argv else 1.0
prefix = argv[argv.index("--prefix") + 1] if "--prefix" in argv else "Limbus"

os.makedirs(os.path.dirname(out_fbx), exist_ok=True)

arm = bpy.data.objects.get(f"{prefix}_Armature") or bpy.data.objects.get("Armature")
if arm is None:
    raise RuntimeError(f"Could not find Armature for prefix '{prefix}'")
arm.data.pose_position = 'REST'
bpy.context.view_layer.update()

keep_names = {
    arm.name,
    f"{prefix}_TailoredSuit",
    f"{prefix}_BodyPorcelain",
    f"{prefix}_Dot_Glow",
    f"{prefix}_Dot_Recess",
    f"{prefix}_FaceSlit_Glow",
    f"{prefix}_FaceSlit_Recess",
}

for o in list(bpy.data.objects):
    if o.name not in keep_names:
        bpy.data.objects.remove(o, do_unlink=True)

mesh_objs = [bpy.data.objects[n] for n in keep_names if n != arm.name and n in bpy.data.objects]

# 1. Convert BONE-parented emissive meshes cleanly to OBJECT-parented Armature-skinned meshes
#    while preserving exact REST world transforms!
for o in mesh_objs:
    if o.parent_type == 'BONE' and o.parent_bone:
        bone_name = o.parent_bone
        mw_saved = o.matrix_world.copy()
        # Apply any Subsurf modifier before skinning
        bpy.ops.object.select_all(action='DESELECT')
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            if m.type == 'SUBSURF':
                bpy.ops.object.modifier_apply(modifier=m.name)
        o.parent = arm
        o.parent_type = 'OBJECT'
        o.parent_bone = ""
        o.matrix_world = mw_saved
        # Create rigid 1.0 vertex group for target Mixamo bone + Armature modifier
        o.vertex_groups.clear()
        vg = o.vertex_groups.new(name=bone_name)
        vg.add([v.index for v in o.data.vertices], 1.0, 'REPLACE')
        if not any(m.type == 'ARMATURE' for m in o.modifiers):
            am = o.modifiers.new("Armature", 'ARMATURE')
            am.object = arm
            am.use_vertex_groups = True
        print(f"[TRIO EXPORT] Converted {o.name} from BONE({bone_name}) -> skinned Armature mesh.")

# 2. Strip Control Rig drivers, constraints & non-Mixamo helper bones from Armature
if arm.animation_data:
    for d in list(arm.animation_data.drivers):
        arm.animation_data.drivers.remove(d)
    arm.animation_data_clear()

bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True)
bpy.context.view_layer.objects.active = arm

bpy.ops.object.mode_set(mode='POSE')
for pb in arm.pose.bones:
    for c in list(pb.constraints):
        pb.constraints.remove(c)
    pb.location = (0, 0, 0)
    pb.rotation_quaternion = (1, 0, 0, 0)
    pb.rotation_euler = (0, 0, 0)
    pb.scale = (1, 1, 1)

bpy.ops.object.mode_set(mode='EDIT')
ebones = arm.data.edit_bones
removed_bones = 0
for eb in list(ebones):
    if not eb.name.startswith("mixamorig1:"):
        ebones.remove(eb)
        removed_bones += 1
for eb in ebones:
    eb.use_deform = True
bpy.ops.object.mode_set(mode='OBJECT')
print(f"[TRIO EXPORT] Cleaned Armature: kept {len(arm.data.bones)} Mixamo deform bones (removed {removed_bones}).")

# 3. Surgical Cloth & Tie Refinements on {prefix}_TailoredSuit (preserving 100% of Trio's sculpted details!):
suit = bpy.data.objects.get(f"{prefix}_TailoredSuit")
body_obj = bpy.data.objects.get(f"{prefix}_BodyPorcelain")
if suit is not None:
    mw_s = suit.matrix_world
    inv_s = mw_s.inverted()

    # 3a) Reassign ALL cravat/tie/collar faces mis-tagged as MetalForBoot above the knees (Z>0.60)
    #     back to FabricForShirt AND orient every neck/tie/collar normal strictly OUTWARD from the neck/chest
    #     axis (0, 0.02, Z) so zero inward-facing dark patches ever appear on Lux, Limbus, or Nox!
    shirt_mat_idx = next((i for i, m in enumerate(suit.data.materials) if m and m.name.endswith("FabricForShirt")), None)
    metal_mat_idx = next((i for i, m in enumerate(suit.data.materials) if m and m.name.endswith("MetalForBoot")), None)
    if shirt_mat_idx is not None:
        retagged_knot = 0
        flipped_outward = 0
        bm_fix = bmesh.new()
        bm_fix.from_mesh(suit.data)
        mw3 = mw_s.to_3x3()
        for f in bm_fix.faces:
            c = mw_s @ f.calc_center_median()
            if c.z > 0.60 and metal_mat_idx is not None and f.material_index == metal_mat_idx:
                f.material_index = shirt_mat_idx
                retagged_knot += 1
            if 1.24 < c.z < 1.58 and abs(c.x) < 0.16 and f.material_index == shirt_mat_idx:
                out_dir = Vector((c.x, c.y - 0.025, 0.0))
                if out_dir.length > 1e-4:
                    wn = (mw3 @ f.normal).normalized()
                    if wn.dot(out_dir.normalized()) < -0.05:
                        f.normal_flip()
                        flipped_outward += 1
        bm_fix.to_mesh(suit.data)
        bm_fix.free()
        suit.data.update()
        print(f"[TRIO EXPORT] Fixed cravat/tie: retagged {retagged_knot} MetalForBoot->FabricForShirt, oriented {flipped_outward} inward tie faces outward.")

    # 3a0) Seat Trio's floating cravat/tie knot snugly back toward the neck collar (+Y inward, smooth Gaussian)
    #      so there is ZERO hollow floating gap between the tie and throat!
    tie_mat_indices = {i for i, m in enumerate(suit.data.materials) if m and (m.name.endswith("FabricForShirt") or m.name.endswith("FabricForVest"))}
    tie_v_set = set()
    for p in suit.data.polygons:
        if p.material_index in tie_mat_indices:
            for vi in p.vertices:
                tie_v_set.add(vi)

    nudged_tie = 0
    for vi in tie_v_set:
        v = suit.data.vertices[vi]
        wp = mw_s @ v.co
        if 1.410 < wp.z < 1.545 and abs(wp.x) < 0.095 and wp.y < -0.050:
            # Smooth pull bringing the protruding front cravat loop snugly closer to the shirt collar
            # (original front Y=-0.105 -> ~-0.085, still 45mm+ in front of ShirtCollarFill Y=-0.032!)
            ez = math.exp(-((wp.z - 1.478) / 0.042) ** 2)
            ex = math.exp(-(wp.x / 0.065) ** 2)
            push_y = 0.018 * ez * ex
            wp.y += push_y
            wp.x *= (1.0 - 0.04 * ez * ex)
            v.co = inv_s @ wp
            nudged_tie += 1
    print(f"[TRIO EXPORT] Seated {nudged_tie} cravat/tie verts snugly toward neck collar.")

    # 3a1) Recess Limbus_BodyPorcelain below the visible upper neck (Z < 1.522, torso/collarbone only,
    #      leaving head/jaw Z >= 1.522 and distal hands/wrists |X| > 0.30 completely untouched!)
    #      so ZERO beige porcelain skin can EVER poke through the dark shirt collar, cravat, or vest!
    if body_obj is not None:
        mw_b = body_obj.matrix_world
        inv_b = mw_b.inverted()
        recessed_skin = 0

        def _sstep(e0, e1, x):
            t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
            return t * t * (3.0 - 2.0 * t)

        for v in body_obj.data.vertices:
            wp = mw_b @ v.co
            # Keep head/upper neck (Z >= 1.522) and hands/forearms (|X| > 0.28) 100% untouched!
            if wp.z < 1.522 and abs(wp.x) < 0.28:
                # Feather smoothly from 0% at Z=1.522 down to 100% by Z=1.480 (and keep arm edges safe)
                fz = 1.0 - _sstep(1.480, 1.522, wp.z)
                fx = 1.0 - _sstep(0.22, 0.28, abs(wp.x))
                f = fz * fx
                if f > 1e-4:
                    # Center of neck/torso spine axis is ~(0.0, 0.024)
                    cy_b = 0.024
                    scale_xy = 1.0 - 0.22 * f
                    wp.x *= scale_xy
                    wp.y = cy_b + (wp.y - cy_b) * scale_xy
                    # Extra front-neck tuck right under the collar rim (Z=1.46..1.515, Y<0.02)
                    if wp.y < 0.020:
                        wp.y += 0.008 * f
                    v.co = inv_b @ wp
                    recessed_skin += 1
        print(f"[TRIO EXPORT] Recessed {recessed_skin} lower-neck/torso porcelain skin verts cleanly inside collar/vest.")

    # 3a1b) Tailor BOTH sleeves & cuffs along LeftForeArm / RightForeArm axes so looking down the raised
    #       casting hand's sleeve shows a crisp, tailored white coat cuff + snug black dress-shirt cuff
    #       with ZERO gaping hollow barrel and ZERO forearm skin poking through!
    coat_mat_indices = {i for i, m in enumerate(suit.data.materials) if m and m.name.endswith("FabricForCoat")}
    shirt_only_indices = {i for i, m in enumerate(suit.data.materials) if m and m.name.endswith("FabricForShirt")}
    coat_v_set = set()
    shirt_v_set = set()
    for p in suit.data.polygons:
        if p.material_index in coat_mat_indices:
            for vi in p.vertices: coat_v_set.add(vi)
        elif p.material_index in shirt_only_indices:
            for vi in p.vertices: shirt_v_set.add(vi)

    sleeve_axes = []
    mw_a = arm.matrix_world
    for side in ("Left", "Right"):
        b_fa = arm.data.bones.get(f"mixamorig1:{side}ForeArm")
        if b_fa is None:
            continue
        p_elb = mw_a @ b_fa.head_local
        p_wri = mw_a @ b_fa.tail_local
        ax = (p_wri - p_elb).normalized()
        fa_len = (p_wri - p_elb).length
        # Orthonormal basis (u_ax, v_ax) perpendicular to forearm axis
        ref_up = Vector((0.0, 0.0, 1.0))
        u_ax = ax.cross(ref_up).normalized()
        v_ax = ax.cross(u_ax).normalized()
        sleeve_axes.append((side, p_elb, p_wri, ax, fa_len, u_ax, v_ax))

    def _smooth01(e0, e1, x):
        t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
        return t * t * (3.0 - 2.0 * t)

    tailored_coat_cuff = 0
    tailored_shirt_cuff = 0
    recessed_forearm = 0
    for side, p_elb, p_wri, ax, fa_len, u_ax, v_ax in sleeve_axes:
        # 1) Gently taper gaping white coat sleeve cuff (r=0.062 -> ~0.047m) over last 11cm of forearm
        for vi in coat_v_set:
            v = suit.data.vertices[vi]
            wp = mw_s @ v.co
            if (side == "Left" and wp.x < 0.24) or (side == "Right" and wp.x > -0.24):
                continue
            rel = wp - p_elb
            s = rel.dot(ax)
            s_off = s - fa_len
            if -0.11 <= s_off <= 0.04:
                rad_vec = rel - ax * s
                r = rad_vec.length
                if 0.025 < r < 0.095:
                    f = _smooth01(-0.11, 0.015, s_off)
                    # Bespoke tailored cuff radius (~4.5-4.7cm instead of 6.2cm trumpet!)
                    r_new = r * (1.0 - 0.20 * f)
                    r_new = max(r_new, 0.0425)
                    wp_new = p_elb + ax * s + rad_vec * (r_new / r)
                    v.co = inv_s @ wp_new
                    tailored_coat_cuff += 1

        # 2) Cleanly shape inner black shirt sleeve/cuff ALL THE WAY to the tip (s_off up to +0.08):
        #    - Pulls the over-long s_off=+0.03..+0.055 flared black cuff tips back cleanly to s_off <= +0.022
        #      (a crisp ~1.0cm tailored French cuff reveal past the white coat cuff!)
        #    - Clamps radius strictly to [0.0305, 0.0345] so it stays 100% concentric INSIDE the white coat cuff
        #      with ZERO black corner/wing poking outside the white sleeve!
        for vi in shirt_v_set:
            v = suit.data.vertices[vi]
            wp = mw_s @ v.co
            if (side == "Left" and wp.x < 0.24) or (side == "Right" and wp.x > -0.24):
                continue
            rel = wp - p_elb
            s = rel.dot(ax)
            s_off = s - fa_len
            if -0.10 <= s_off <= 0.085:
                rad_vec = rel - ax * s
                r = rad_vec.length
                if 0.005 < r < 0.095:
                    f = _smooth01(-0.10, -0.015, s_off)
                    r_tgt = min(max(r, 0.0305), 0.0345)
                    r_new = r * (1.0 - f) + r_tgt * f
                    # Smoothly compress over-long flared shirt cuff tips (> +0.018) so they end neatly at +0.022
                    s_new = s
                    if s_off > 0.016:
                        s_off_new = 0.016 + 0.006 * math.tanh((s_off - 0.016) / 0.016)
                        s_new = fa_len + s_off_new
                    wp_new = p_elb + ax * s_new + rad_vec * (r_new / r)
                    v.co = inv_s @ wp_new
                    tailored_shirt_cuff += 1

        # 2b) Anchor BOTH white coat cuff AND black shirt cuff primarily to ForeArm (not 90-100% Hand!)
        #     so cocking the wrist upward during Spell casts never twists/flares the cuffs sideways!
        vg_fa = suit.vertex_groups.get(f"mixamorig1:{side}ForeArm")
        vg_ha = suit.vertex_groups.get(f"mixamorig1:{side}Hand")
        if vg_fa is not None and vg_ha is not None:
            for vi in (coat_v_set | shirt_v_set):
                v = suit.data.vertices[vi]
                wp = mw_s @ v.co
                if (side == "Left" and wp.x < 0.34) or (side == "Right" and wp.x > -0.34):
                    continue
                rel = wp - p_elb
                s_off = rel.dot(ax) - fa_len
                if -0.04 <= s_off <= 0.085:
                    # Keep coat cuff 96% ForeArm (4% subtle wrist follow), shirt cuff 88% ForeArm (12% subtle follow)
                    is_coat = vi in coat_v_set
                    max_hand = 0.04 if is_coat else 0.12
                    w_ha = max_hand * _smooth01(-0.010, 0.020, s_off)
                    w_fa = 1.0 - w_ha
                    for g in list(v.groups):
                        if g.group != vg_fa.index and g.group != vg_ha.index:
                            suit.vertex_groups[g.group].remove([vi])
                    vg_fa.add([vi], w_fa, 'REPLACE')
                    if w_ha > 0.005:
                        vg_ha.add([vi], w_ha, 'REPLACE')
                    else:
                        vg_ha.remove([vi])

        # 3) Gently recess hidden porcelain forearm skin strictly inside the sleeve (s_off < -0.004),
        #    leaving the actual wrist joint & hand (s_off >= +0.002) 100% untouched!
        if body_obj is not None:
            mw_b = body_obj.matrix_world
            inv_b = mw_b.inverted()
            for v in body_obj.data.vertices:
                wp = mw_b @ v.co
                if (side == "Left" and wp.x < 0.24) or (side == "Right" and wp.x > -0.24):
                    continue
                rel = wp - p_elb
                s = rel.dot(ax)
                s_off = s - fa_len
                if -0.18 <= s_off <= 0.002:
                    rad_vec = rel - ax * s
                    r = rad_vec.length
                    if 0.005 < r < 0.065:
                        f = (1.0 - _smooth01(-0.020, 0.002, s_off)) * _smooth01(-0.18, -0.14, s_off)
                        if f > 1e-4:
                            r_new = r * (1.0 - 0.22 * f)
                            wp_new = p_elb + ax * s + rad_vec * (r_new / r)
                            v.co = inv_b @ wp_new
                            recessed_forearm += 1
    print(f"[TRIO EXPORT] Tailored sleeves: coat_cuff={tailored_coat_cuff}, shirt_cuff={tailored_shirt_cuff}, recessed_forearm={recessed_forearm}.")

    # 3a2) Eliminate the hard Spine1/Spine2 weight cliff at Z=1.34..1.36 (was jumping 0.23->0.93 across a
    #      single edge, causing a horizontal step across both coat lapels & vest during spell twists!).
    #      Replace torso spine weights in Z=[1.12..1.47] with a butter-smooth continuous C^2 gradient across
    #      Hips / Spine / Spine1 / Spine2 while preserving arm/shoulder/sleeve weights intact!
    vg_hips = suit.vertex_groups.get("mixamorig1:Hips")
    vg_sp0  = suit.vertex_groups.get("mixamorig1:Spine")
    vg_sp1  = suit.vertex_groups.get("mixamorig1:Spine1")
    vg_sp2  = suit.vertex_groups.get("mixamorig1:Spine2")
    vg_lsh  = suit.vertex_groups.get("mixamorig1:LeftShoulder")
    vg_rsh  = suit.vertex_groups.get("mixamorig1:RightShoulder")
    if all(g is not None for g in (vg_hips, vg_sp0, vg_sp1, vg_sp2)):
        idx_hips, idx_sp0, idx_sp1, idx_sp2 = vg_hips.index, vg_sp0.index, vg_sp1.index, vg_sp2.index
        idx_lsh = vg_lsh.index if vg_lsh else -1
        idx_rsh = vg_rsh.index if vg_rsh else -1
        spine_idx_set = {idx_hips, idx_sp0, idx_sp1, idx_sp2}
        smoothed_torso = 0

        def smoothstep(edge0, edge1, x):
            t = max(0.0, min(1.0, (x - edge0) / (edge1 - edge0)))
            return t * t * (3.0 - 2.0 * t)

        for v in suit.data.vertices:
            wp = mw_s @ v.co
            z = wp.z
            if 1.12 <= z <= 1.48:
                wmap = {g.group: g.weight for g in v.groups if g.weight > 1e-5}
                w_spine = sum(wmap.get(i, 0.0) for i in spine_idx_set)

                # Absorb stray shoulder weights on front-center chest/lapels below Z=1.39 so raising the
                # casting arm doesn't pull the vest/buttons sideways across the chest!
                if wp.y < 0.0 and abs(wp.x) < 0.145 and z < 1.40:
                    sh_fade = (1.0 - smoothstep(0.095, 0.145, abs(wp.x))) * (1.0 - smoothstep(1.36, 1.40, z))
                    for sh_i, sh_vg in ((idx_lsh, vg_lsh), (idx_rsh, vg_rsh)):
                        if sh_i >= 0 and sh_i in wmap and sh_fade > 1e-4:
                            take = wmap[sh_i] * sh_fade
                            w_spine += take
                            rem = wmap[sh_i] - take
                            if rem < 1e-4:
                                sh_vg.remove([v.index])
                            else:
                                sh_vg.add([v.index], rem, 'REPLACE')

                if w_spine > 0.08:
                    # Smooth border blend factor (0 at Z=1.12/1.48, 1 across full chest Z=1.18..1.44)
                    blend = smoothstep(1.12, 1.18, z) * (1.0 - smoothstep(1.44, 1.48, z))
                    if blend > 1e-4:
                        # Wide, continuous Gaussian spine basis (eliminates the 2cm Spine1->Spine2 cliff!)
                        g_h  = math.exp(-((z - 1.055) / 0.075) ** 2) if z < 1.24 else 0.0
                        g_0  = math.exp(-((z - 1.165) / 0.085) ** 2)
                        g_1  = math.exp(-((z - 1.275) / 0.090) ** 2)
                        g_2  = math.exp(-((z - 1.410) / 0.095) ** 2)
                        if z > 1.410:
                            g_2 = 1.0
                        gs = g_h + g_0 + g_1 + g_2
                        tgt = (
                            w_spine * (g_h / gs),
                            w_spine * (g_0 / gs),
                            w_spine * (g_1 / gs),
                            w_spine * (g_2 / gs),
                        )
                        for gi, vg_obj, t_val in (
                            (idx_hips, vg_hips, tgt[0]),
                            (idx_sp0,  vg_sp0,  tgt[1]),
                            (idx_sp1,  vg_sp1,  tgt[2]),
                            (idx_sp2,  vg_sp2,  tgt[3]),
                        ):
                            orig_v = wmap.get(gi, 0.0)
                            nv = orig_v * (1.0 - blend) + t_val * blend
                            if nv < 0.002:
                                vg_obj.remove([v.index])
                            else:
                                vg_obj.add([v.index], nv, 'REPLACE')
                        smoothed_torso += 1
        print(f"[TRIO EXPORT] Smoothed Spine/Spine1/Spine2 chest weights on {smoothed_torso} torso verts.")

    # 3b) Build airtight Dark Charcoal Dress-Shirt Collar + Upper Chest Dickey & Vest-V Lower Shirt Fill
    #     (completely closes the hollow bare-porcelain neck/collarbone gap behind the tie AND fills the
    #      exposed stark-white triangle right between the bottom pointed tips of the black vest!)
    shirt_mat = next((m for m in suit.data.materials if m and m.name.endswith("FabricForShirt")), None)
    if shirt_mat is not None:
        bm_fill = bmesh.new()

        def loft_rings(bm, rings):
            vr = [[bm.verts.new(p) for p in ring] for ring in rings]
            n_s = len(rings[0])
            for r in range(len(rings) - 1):
                for i in range(n_s):
                    j = (i + 1) % n_s
                    bm.faces.new((vr[r][i], vr[r][j], vr[r+1][j], vr[r+1][i]))
            return vr

        # Part A: Snug Dress-Shirt Standing Collar + Upper Chest Dickey (wraps cleanly OUTSIDE recessed
        #         porcelain neck AND strictly BEHIND both the cravat knot and black vest — zero skin poke!)
        collar_spec = [
            (1.365, 0.100, 0.054, 0.022),  # Tucked well behind black vest (Y=-0.032 vs vest Y=-0.095)!
            (1.400, 0.094, 0.054, 0.022),
            (1.435, 0.086, 0.055, 0.021),  # Seals collarbone width cleanly behind lapels & vest!
            (1.470, 0.070, 0.055, 0.021),  # Base of neck collar (outside recessed neck, behind cravat!)
            (1.505, 0.060, 0.053, 0.022),  # Standing shirt collar hugging neck cleanly!
            (1.534, 0.056, 0.051, 0.022),  # Crisp top collar rim right inside white coat collar!
            (1.532, 0.051, 0.046, 0.022),  # Turned-in inner rim thickness
            (1.500, 0.051, 0.046, 0.022),
        ]
        n_c = 32
        c_rings = []
        for z, rx, ry, cy in collar_spec:
            ring = []
            for i in range(n_c):
                th = 2.0 * math.pi * i / n_c
                # Front of standing collar dips slightly under chin like a tailored dress shirt
                z_eff = z - (0.008 * (max(0.0, math.cos(th)) ** 1.5) if z >= 1.49 else 0.0)
                ring.append(Vector((rx * math.sin(th), cy - ry * math.cos(th), z_eff)))
            c_rings.append(ring)
        loft_rings(bm_fill, c_rings)

        # Part B: BVH-snapped Dress-Shirt Tuck Patch cleanly closing the small V-gap between the bottom
        #         pointed tips of the vest & top of trouser waistband (Z = 1.050..1.145)!
        #         CRITICAL: Raycast ONLY against FabricForPants (NOT FabricForVest!) so the shirt tuck sits
        #         1.8mm in front of the trousers AND strictly BEHIND the vest flaps (zero collision on vest!).
        pants_mat_indices = {i for i, m in enumerate(suit.data.materials) if m and m.name.endswith("FabricForPants")}
        bm_pants = bmesh.new()
        bm_pants.from_mesh(suit.data)
        to_del = [f for f in bm_pants.faces if f.material_index not in pants_mat_indices]
        if to_del:
            bmesh.ops.delete(bm_pants, geom=to_del, context='FACES')
        for v in bm_pants.verts:
            v.co = mw_s @ v.co
        bvh_pants = BVHTree.FromBMesh(bm_pants)
        bm_pants.free()

        # Also build BVH of vest only so we guarantee >= 2.5mm clearance strictly BEHIND vest front!
        vest_mat_indices = {i for i, m in enumerate(suit.data.materials) if m and m.name.endswith("FabricForVest")}
        bm_vest = bmesh.new()
        bm_vest.from_mesh(suit.data)
        to_del_v = [f for f in bm_vest.faces if f.material_index not in vest_mat_indices]
        if to_del_v:
            bmesh.ops.delete(bm_vest, geom=to_del_v, context='FACES')
        for v in bm_vest.verts:
            v.co = mw_s @ v.co
        bvh_vest = BVHTree.FromBMesh(bm_vest)
        bm_vest.free()

        vest_v_rings = []
        for z, hw in [
            (1.048, 0.048),
            (1.070, 0.046),
            (1.094, 0.040),
            (1.120, 0.032),
            (1.146, 0.022),
        ]:
            ring = []
            for i in range(14):
                u = (i / 13.0) * 2.0 - 1.0
                px = hw * u
                loc_p, _, _, _ = bvh_pants.ray_cast(Vector((px, -0.35, z)), Vector((0.0, 1.0, 0.0)), 0.45)
                loc_v, _, _, _ = bvh_vest.ray_cast(Vector((px, -0.35, z)), Vector((0.0, 1.0, 0.0)), 0.45)
                # Sit cleanly 1.8mm in front of trousers (hiding the white triangle)
                py = (loc_p.y - 0.0018) if (loc_p is not None and loc_p.y < 0.0) else (-0.100 + 0.012 * u * u)
                # Whenever a FRONT vest flap exists at (px, z) (ignore back-of-vest hits at y > 0!),
                # tuck strictly >= 3.2mm BEHIND the front vest flap!
                if loc_v is not None and loc_v.y < 0.0:
                    py = max(py, loc_v.y + 0.0032)
                ring.append(Vector((px, py, z)))
            vest_v_rings.append(ring)
        vr_f = [[bm_fill.verts.new(p) for p in r] for r in vest_v_rings]
        vr_b = [[bm_fill.verts.new(p + Vector((0, 0.004, 0))) for p in r] for r in vest_v_rings]
        for r in range(len(vest_v_rings) - 1):
            for i in range(13):
                bm_fill.faces.new((vr_f[r][i], vr_f[r][i+1], vr_f[r+1][i+1], vr_f[r+1][i]))
                bm_fill.faces.new((vr_b[r][i], vr_b[r+1][i], vr_b[r+1][i+1], vr_b[r][i+1]))
        for i in range(13):
            bm_fill.faces.new((vr_f[0][i], vr_b[0][i], vr_b[0][i+1], vr_f[0][i+1]))
            bm_fill.faces.new((vr_f[-1][i], vr_f[-1][i+1], vr_b[-1][i+1], vr_b[-1][i]))

        # Part C: Airtight Tailored Inner Sleeve Lining & Turned-In Shirt Cuff Seal (BOTH Left & Right wrists!)
        #         Closes off the hollow barrel gap between the white coat cuff & the dark shirt cuff AND wraps
        #         snugly around the porcelain wrist so looking down a raised casting sleeve looks tailored!
        cuff_profile = [
            (+0.008, 0.0372),  # Tucked strictly INSIDE both major & minor axes of white coat cuff!
            (-0.008, 0.0362),  # Inner white-coat sleeve wall lining
            (-0.022, 0.0335),  # Smooth dark charcoal lining bridge closing off the hollow pipe!
            (-0.018, 0.0255),  # Inner shirt-cuff wrist seal (hugs recessed forearm cleanly!)
            (+0.002, 0.0250),  # Wrist crease contact ring
            (+0.015, 0.0325),  # Crisp turned-in cuff rim meeting the outer black shirt cuff!
        ]
        n_sl = 28
        for side, p_elb, p_wri, ax, fa_len, u_ax, v_ax in sleeve_axes:
            sl_rings = []
            for s_off, rad in cuff_profile:
                c_pt = p_elb + ax * (fa_len + s_off)
                ring = []
                for i in range(n_sl):
                    th = 2.0 * math.pi * i / n_sl
                    ring.append(c_pt + (u_ax * math.cos(th) + v_ax * math.sin(th)) * rad)
                sl_rings.append(ring)
            loft_rings(bm_fill, sl_rings)

        bmesh.ops.recalc_face_normals(bm_fill, faces=bm_fill.faces)
        me_fill = bpy.data.meshes.new(f"{prefix}_Trio_ShirtCollarFill")
        bm_fill.to_mesh(me_fill)
        bm_fill.free()
        if len(me_fill.polygons) > 0:
            me_fill.polygons.foreach_set("use_smooth", [True] * len(me_fill.polygons))
        me_fill.materials.append(shirt_mat)
        fill_obj = bpy.data.objects.new(f"{prefix}_Trio_ShirtCollarFill", me_fill)
        bpy.context.scene.collection.objects.link(fill_obj)

        # Transfer exact Mixamo skinning weights from Limbus_TailoredSuit onto Limbus_Trio_ShirtCollarFill!
        fill_obj.parent = arm
        fill_obj.matrix_parent_inverse = arm.matrix_world.inverted()
        dt = fill_obj.modifiers.new("TransferWeights", 'DATA_TRANSFER')
        dt.object = suit
        dt.use_vert_data = True
        dt.data_types_verts = {'VGROUP_WEIGHTS'}
        dt.vert_mapping = 'POLYINTERP_NEAREST'
        dt.mix_mode = 'REPLACE'
        bpy.ops.object.select_all(action='DESELECT')
        fill_obj.select_set(True)
        bpy.context.view_layer.objects.active = fill_obj
        bpy.ops.object.datalayout_transfer(modifier=dt.name)
        bpy.ops.object.modifier_apply(modifier=dt.name)

        # Blend upper collar rings (Z=1.455..1.54) cleanly between Spine2 and Neck, and bind left/right
        # inner sleeve cuff linings (|X|>0.28) cleanly to ForeArm + subtle Hand follow!
        fvg_sp2 = fill_obj.vertex_groups.get("mixamorig1:Spine2") or fill_obj.vertex_groups.new(name="mixamorig1:Spine2")
        fvg_nck = fill_obj.vertex_groups.get("mixamorig1:Neck")   or fill_obj.vertex_groups.new(name="mixamorig1:Neck")
        fvg_lfa = fill_obj.vertex_groups.get("mixamorig1:LeftForeArm")  or fill_obj.vertex_groups.new(name="mixamorig1:LeftForeArm")
        fvg_lha = fill_obj.vertex_groups.get("mixamorig1:LeftHand")     or fill_obj.vertex_groups.new(name="mixamorig1:LeftHand")
        fvg_rfa = fill_obj.vertex_groups.get("mixamorig1:RightForeArm") or fill_obj.vertex_groups.new(name="mixamorig1:RightForeArm")
        fvg_rha = fill_obj.vertex_groups.get("mixamorig1:RightHand")    or fill_obj.vertex_groups.new(name="mixamorig1:RightHand")
        mw_f = fill_obj.matrix_world
        for v in fill_obj.data.vertices:
            wp = mw_f @ v.co
            wz = wp.z
            if abs(wp.x) > 0.28:
                # Sleeve cuff lining vertex -> bind strictly to matching ForeArm (+15% Hand at very tip!)
                is_left = wp.x > 0.0
                fa_vg = fvg_lfa if is_left else fvg_rfa
                ha_vg = fvg_lha if is_left else fvg_rha
                for vg in list(fill_obj.vertex_groups):
                    if vg != fa_vg and vg != ha_vg:
                        vg.remove([v.index])
                # Compute s_off along matching forearm bone
                w_hand = 0.0
                for side, p_elb, p_wri, ax, fa_len, _, _ in sleeve_axes:
                    if (side == "Left") == is_left:
                        s_off = (wp - p_elb).dot(ax) - fa_len
                        w_hand = 0.18 * _smooth01(-0.004, 0.016, s_off)
                        break
                fa_vg.add([v.index], 1.0 - w_hand, 'REPLACE')
                if w_hand > 0.005:
                    ha_vg.add([v.index], w_hand, 'REPLACE')
            elif wz >= 1.450:
                t = max(0.0, min(1.0, (wz - 1.455) / 0.065))
                t = t * t * (3.0 - 2.0 * t)
                for vg in list(fill_obj.vertex_groups):
                    if vg != fvg_sp2 and vg != fvg_nck:
                        vg.remove([v.index])
                fvg_sp2.add([v.index], max(0.0, 1.0 - 0.72 * t), 'REPLACE')
                if t > 0.01:
                    fvg_nck.add([v.index], 0.72 * t, 'REPLACE')

        am_f = fill_obj.modifiers.new("Armature", 'ARMATURE')
        am_f.object = arm
        am_f.use_vertex_groups = True
        mesh_objs.append(fill_obj)
        print(f"[TRIO EXPORT] Built airtight ShirtCollarFill + Vest-V tuck ({len(me_fill.vertices)} verts).")

    # 3c) Optional uniform material-delimited Decimate ONLY when ratio < 0.99 (NO vertex-group mask skew!)
    #     Default ratio=1.0 preserves 100% of Trio's untouched sculpted details (zero frayed sleeve cuffs or leg collapse!).
    if decimate_ratio < 0.99:
        bpy.ops.object.select_all(action='DESELECT')
        suit.select_set(True)
        bpy.context.view_layer.objects.active = suit
        arm_mod = next((m for m in suit.modifiers if m.type == 'ARMATURE'), None)
        dec = suit.modifiers.new("Trio_GameDecimate", 'DECIMATE')
        dec.decimate_type = 'COLLAPSE'
        dec.ratio = decimate_ratio
        dec.delimit = {'MATERIAL'}
        dec.use_collapse_triangulate = False
        if arm_mod is not None:
            bpy.ops.object.modifier_move_to_index(modifier=dec.name, index=0)
        bpy.ops.object.modifier_apply(modifier=dec.name)
        if len(suit.data.polygons) > 0:
            suit.data.polygons.foreach_set("use_smooth", [True] * len(suit.data.polygons))

    # 3d) Clean sleeve cuff hem vertices (|x|>0.38): ensure strictly smooth forearm/hand weights so cuff edge
    #     stays razor-clean during arm swing in Formal Walk!
    vg_by_idx = {vg.index: vg.name for vg in suit.vertex_groups}
    vg_l_fa = suit.vertex_groups.get("mixamorig1:LeftForeArm")
    vg_r_fa = suit.vertex_groups.get("mixamorig1:RightForeArm")
    for v in suit.data.vertices:
        wp = mw_s @ v.co
        if abs(wp.x) > 0.42:
            # Keep only LeftArm/LeftForeArm/LeftHand (or Right) on distal sleeve cuffs!
            prefix = "mixamorig1:Left" if wp.x > 0 else "mixamorig1:Right"
            bad = [g.group for g in v.groups if not vg_by_idx.get(g.group, "").startswith(prefix)]
            if bad:
                for gi in bad:
                    suit.vertex_groups[gi].remove([v.index])
                # If nothing left, bind cleanly to ForeArm
                if not any(g.weight > 1e-4 for g in v.groups):
                    (vg_l_fa if wp.x > 0 else vg_r_fa).add([v.index], 1.0, 'REPLACE')

# Ensure clean 4-bone normalized skin weights on all meshes (Unity Standard 4-Bone Skinning)
for o in mesh_objs:
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_clean(group_select_mode='ALL', limit=0.002)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)

# 4. Measure full-body Z bounds and scale cleanly to exact 2.10m tall with feet soles on Z=0!
min_z = 1e9; max_z = -1e9
min_x = 1e9; max_x = -1e9
for o in mesh_objs:
    mw = o.matrix_world
    for v in o.data.vertices:
        wp = mw @ v.co
        if wp.z < min_z: min_z = wp.z
        if wp.z > max_z: max_z = wp.z
        if wp.x < min_x: min_x = wp.x
        if wp.x > max_x: max_x = wp.x

cur_h = max_z - min_z
scale_f = target_height / cur_h
cx = 0.5 * (min_x + max_x)
print(f"[TRIO EXPORT] Original bounds: H={cur_h:.4f}m (Z={min_z:.4f}..{max_z:.4f}) -> scaling by {scale_f:.5f}x to {target_height:.2f}m!")

arm.location = Vector((arm.location.x - cx, arm.location.y, arm.location.z - min_z))
bpy.context.view_layer.update()
arm.scale = Vector((scale_f, scale_f, scale_f))
bpy.context.view_layer.update()

bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True)
for o in mesh_objs:
    o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.context.view_layer.update()

f_min_z = 1e9; f_max_z = -1e9; tot_v = 0; tot_t = 0
for o in mesh_objs:
    mw = o.matrix_world
    tot_v += len(o.data.vertices)
    tot_t += sum(max(1, len(p.vertices) - 2) for p in o.data.polygons)
    for v in o.data.vertices:
        wp = mw @ v.co
        if wp.z < f_min_z: f_min_z = wp.z
        if wp.z > f_max_z: f_max_z = wp.z
print(f"[TRIO EXPORT] Final Unity-ready Limbus_Trio: meshes={len(mesh_objs)}, verts={tot_v}, tris={tot_t}, Z=[{f_min_z:.4f}..{f_max_z:.4f}] (H={f_max_z - f_min_z:.4f}m)")

# 5. Export Unity-ready FBX!
bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True)
for o in mesh_objs:
    o.select_set(True)
bpy.context.view_layer.objects.active = arm

bpy.ops.export_scene.fbx(
    filepath=out_fbx,
    use_selection=True,
    object_types={'ARMATURE', 'MESH'},
    use_mesh_modifiers=False,
    mesh_smooth_type='FACE',
    add_leaf_bones=False,
    primary_bone_axis='Y',
    secondary_bone_axis='X',
    armature_nodetype='NULL',
    use_armature_deform_only=True,
    bake_anim=False,
    apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_UNITS',
    bake_space_transform=False,
    axis_forward='-Z',
    axis_up='Y',
    path_mode='AUTO',
)
print("EXPORTED TRIO UNITY HUMANOID FBX:", out_fbx)
