"""
All of the Lights — Blender 5.3 Essential Act 4 Architectural Kit & Abyss Generator
Builds 10 crisp, beveled, UV-mapped, multi-material architectural assets directly in Blender,
saves BlenderSource/Act4_Essentials.blend, exports clean OBJs to Assets/_Project/Models/Act4/,
and renders a studio preview contact sheet to Screenshots/blender_act4_preview.png.
"""

import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT_DIR = os.path.join(REPO_ROOT, "Assets", "_Project", "Models", "Act4")
BLEND_PATH = os.path.join(REPO_ROOT, "BlenderSource", "Act4_Essentials.blend")
SHOT_PATH = os.path.join(REPO_ROOT, "Screenshots", "blender_act4_preview.png")
os.makedirs(OUT_DIR, exist_ok=True)
os.makedirs(os.path.dirname(SHOT_PATH), exist_ok=True)


# ---------------------------------------------------------------------------
# Material Palette (exact match to Unity ArtPalette & Act4FloorBuilder!)
# ---------------------------------------------------------------------------
MAT_SPECS = {
    "Mat_Concrete":       ((0.76, 0.78, 0.77, 1.0), 0.0, 0.88, None),
    "Mat_ConcreteDark":   ((0.28, 0.30, 0.32, 1.0), 0.0, 0.86, None),
    "Mat_ConcreteWarm":   ((0.82, 0.76, 0.67, 1.0), 0.0, 0.85, None),
    "Mat_Steel":          ((0.36, 0.41, 0.46, 1.0), 0.72, 0.48, None),
    "Mat_Brass":          ((0.76, 0.59, 0.28, 1.0), 0.82, 0.38, None),
    "Mat_Rust":           ((0.40, 0.23, 0.16, 1.0), 0.30, 0.84, None),
    "Mat_Dark":           ((0.05, 0.06, 0.08, 1.0), 0.0, 0.92, None),
    "Mat_CraneYellow":    ((0.86, 0.64, 0.12, 1.0), 0.30, 0.58, None),
    "Mat_DomeGlass":      ((0.68, 0.84, 0.94, 0.35), 0.0, 0.15, None),
    "Mat_BeaconRed":      ((1.0, 0.16, 0.14, 1.0), 0.0, 0.3, (1.0, 0.18, 0.14, 1.0)),
    "Mat_BeaconAmber":    ((1.0, 0.68, 0.16, 1.0), 0.0, 0.3, (1.0, 0.68, 0.16, 1.0)),
    "Mat_Moss":           ((0.28, 0.42, 0.20, 1.0), 0.0, 0.92, None),
    "Mat_MossDark":       ((0.16, 0.25, 0.12, 1.0), 0.0, 0.95, None),
    "Mat_FixtureHousing": ((0.20, 0.23, 0.27, 1.0), 0.60, 0.55, None),
    "Mat_FixtureLens":    ((0.96, 0.97, 0.99, 1.0), 0.0, 0.25, (1.0, 0.98, 0.92, 1.0)),
    "Mat_Hazard":         ((0.88, 0.66, 0.10, 1.0), 0.0, 0.72, None),
}

MATS = {}


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS.clear()
    for name, (rgba, metallic, rough, emis) in MAT_SPECS.items():
        m = bpy.data.materials.new(name=name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = rough
        if emis is not None:
            bsdf.inputs["Emission Color"].default_value = emis
            bsdf.inputs["Emission Strength"].default_value = 3.0
        if rgba[3] < 0.99:
            m.blend_method = 'BLEND' if hasattr(m, 'blend_method') else 'HASHED'
        MATS[name] = m


# ---------------------------------------------------------------------------
# Fast BMesh Helpers with Auto Box-UV & Clean Material Slot Assignment
# ---------------------------------------------------------------------------
class MeshBuilder:
    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.uv_layer = self.bm.loops.layers.uv.new("UVMap")
        self.mat_order = []
        self.mat_idx = {}

    def get_mat_index(self, mat_name):
        if mat_name not in self.mat_idx:
            self.mat_idx[mat_name] = len(self.mat_order)
            self.mat_order.append(mat_name)
        return self.mat_idx[mat_name]

    def _tag_faces(self, faces, mat_name, uv_scale=0.35):
        mi = self.get_mat_index(mat_name)
        for f in faces:
            f.material_index = mi
            f.normal_update()
            n = f.normal
            ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
            for loop in f.loops:
                co = loop.vert.co
                if az >= ax and az >= ay:
                    loop[self.uv_layer].uv = (co.x * uv_scale, co.y * uv_scale)
                elif ax >= ay:
                    loop[self.uv_layer].uv = (co.y * uv_scale, co.z * uv_scale)
                else:
                    loop[self.uv_layer].uv = (co.x * uv_scale, co.z * uv_scale)

    def add_box(self, center, size, mat_name, rot=None, bevel=0.0, uv_scale=0.35):
        bm_tmp = bmesh.new()
        bmesh.ops.create_cube(bm_tmp, size=1.0)
        bmesh.ops.scale(bm_tmp, vec=Vector(size), verts=bm_tmp.verts)
        if bevel > 0.0:
            bmesh.ops.bevel(bm_tmp, geom=list(bm_tmp.edges), offset=bevel, segments=1, affect='EDGES', clamp_overlap=True)
        xf = Matrix.Translation(Vector(center))
        if rot is not None:
            xf = xf @ rot.to_matrix().to_4x4()
        bmesh.ops.transform(bm_tmp, matrix=xf, verts=bm_tmp.verts)
        return self._merge(bm_tmp, mat_name, uv_scale)

    def add_cyl(self, center, r_bot, r_top, depth, segs, mat_name, rot=None, cap_ends=True, uv_scale=0.35):
        bm_tmp = bmesh.new()
        bmesh.ops.create_cone(
            bm_tmp,
            cap_ends=cap_ends,
            cap_tris=False,
            segments=segs,
            radius1=r_bot,
            radius2=r_top,
            depth=depth,
        )
        xf = Matrix.Translation(Vector(center))
        if rot is not None:
            xf = xf @ rot.to_matrix().to_4x4()
        bmesh.ops.transform(bm_tmp, matrix=xf, verts=bm_tmp.verts)
        return self._merge(bm_tmp, mat_name, uv_scale)

    def add_beam(self, a, b, thickness, mat_name, segs=4, uv_scale=0.5):
        va, vb = Vector(a), Vector(b)
        d = vb - va
        length = d.length
        if length < 1e-4:
            return
        mid = (va + vb) * 0.5
        q = Vector((0, 0, 1)).rotation_difference(d.normalized())
        if segs == 4:
            self.add_box(mid, (thickness, thickness, length), mat_name, rot=q, uv_scale=uv_scale)
        else:
            self.add_cyl(mid, thickness * 0.5, thickness * 0.5, length, segs, mat_name, rot=q, uv_scale=uv_scale)

    def add_ring(self, center, r_outer, r_inner, height, segs, mat_name, rot=None, uv_scale=0.35):
        bm_tmp = bmesh.new()
        half = height * 0.5
        verts_ob, verts_ot, verts_ib, verts_it = [], [], [], []
        for i in range(segs):
            a = (i / segs) * math.pi * 2.0
            ca, sa = math.cos(a), math.sin(a)
            verts_ob.append(bm_tmp.verts.new((ca * r_outer, sa * r_outer, -half)))
            verts_ot.append(bm_tmp.verts.new((ca * r_outer, sa * r_outer,  half)))
            verts_ib.append(bm_tmp.verts.new((ca * r_inner, sa * r_inner, -half)))
            verts_it.append(bm_tmp.verts.new((ca * r_inner, sa * r_inner,  half)))
        for i in range(segs):
            ni = (i + 1) % segs
            bm_tmp.faces.new((verts_ob[i], verts_ob[ni], verts_ot[ni], verts_ot[i]))
            bm_tmp.faces.new((verts_it[i], verts_it[ni], verts_ib[ni], verts_ib[i]))
            bm_tmp.faces.new((verts_ot[i], verts_ot[ni], verts_it[ni], verts_it[i]))
            bm_tmp.faces.new((verts_ib[i], verts_ib[ni], verts_ob[ni], verts_ob[i]))
        xf = Matrix.Translation(Vector(center))
        if rot is not None:
            xf = xf @ rot.to_matrix().to_4x4()
        bmesh.ops.transform(bm_tmp, matrix=xf, verts=bm_tmp.verts)
        return self._merge(bm_tmp, mat_name, uv_scale)

    def add_ribbon(self, pts, widths, thick, mat_name):
        """Creates a curved solid leaf/vine ribbon strip along 3D spline points."""
        bm_tmp = bmesh.new()
        rings = []
        for i, p in enumerate(pts):
            pv = Vector(p)
            if i < len(pts) - 1:
                tang = (Vector(pts[i + 1]) - pv).normalized()
            else:
                tang = (pv - Vector(pts[i - 1])).normalized()
            side = tang.cross(Vector((0, 1, 0)))
            if side.length < 0.05:
                side = tang.cross(Vector((1, 0, 0)))
            side.normalize()
            nrm = side.cross(tang).normalized()
            hw = widths[i] * 0.5
            ht = thick * 0.5
            rings.append([
                bm_tmp.verts.new(pv - side * hw - nrm * ht),
                bm_tmp.verts.new(pv + side * hw - nrm * ht),
                bm_tmp.verts.new(pv + side * hw + nrm * ht),
                bm_tmp.verts.new(pv - side * hw + nrm * ht),
            ])
        for i in range(len(rings) - 1):
            r0, r1 = rings[i], rings[i + 1]
            for k in range(4):
                nk = (k + 1) % 4
                bm_tmp.faces.new((r0[k], r0[nk], r1[nk], r1[k]))
        bm_tmp.faces.new(list(reversed(rings[0])))
        bm_tmp.faces.new(rings[-1])
        return self._merge(bm_tmp, mat_name, 0.45)

    def _merge(self, bm_tmp, mat_name, uv_scale):
        bmesh.ops.recalc_face_normals(bm_tmp, faces=bm_tmp.faces)
        vmap = {}
        for v in bm_tmp.verts:
            vmap[v] = self.bm.verts.new(v.co)
        new_faces = []
        for f in bm_tmp.faces:
            try:
                nf = self.bm.faces.new([vmap[v] for v in f.verts])
                new_faces.append(nf)
            except ValueError:
                pass
        self._tag_faces(new_faces, mat_name, uv_scale)
        bm_tmp.free()

    def build_object(self):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(obj)
        for mname in self.mat_order:
            obj.data.materials.append(MATS[mname])
        return obj


def export_obj(obj, filename):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    out_path = os.path.join(OUT_DIR, filename)
    bpy.ops.wm.obj_export(
        filepath=out_path,
        export_selected_objects=True,
        export_materials=True,
        export_normals=True,
        export_uv=True,
        forward_axis='NEGATIVE_Z',
        up_axis='Y',
    )
    print(f"[EXPORT] {filename}: verts={len(obj.data.vertices)}, polys={len(obj.data.polygons)}, mats={len(obj.data.materials)}")


# ---------------------------------------------------------------------------
# 1. ACT 4 HERO: DERELICT BRASS OBSERVATORY TELESCOPE (Floor 15)
# ---------------------------------------------------------------------------
def build_telescope():
    mb = MeshBuilder("Act4_Telescope")
    # Stepped octagonal concrete pier (height 3.2m)
    mb.add_cyl((0, 0, 0.25), 2.75, 2.65, 0.50, 8, "Mat_ConcreteDark")
    mb.add_cyl((0, 0, 1.55), 2.35, 2.15, 2.10, 8, "Mat_Concrete")
    mb.add_ring((0, 0, 2.68), 2.38, 1.90, 0.24, 16, "Mat_Brass")
    mb.add_cyl((0, 0, 3.00), 1.95, 1.85, 0.44, 16, "Mat_ConcreteDark")
    # Azimuth steel turntable & riveted collar
    mb.add_cyl((0, 0, 3.40), 1.72, 1.72, 0.36, 20, "Mat_Steel")
    mb.add_ring((0, 0, 3.55), 1.82, 1.48, 0.14, 20, "Mat_Brass")
    # Twin sculpted yoke fork arms cradling the optical tube
    for sy in (-1.52, 1.52):
        mb.add_box((0, sy, 4.75), (1.35, 0.52, 2.45), "Mat_Steel", bevel=0.06)
        mb.add_beam((0.45, sy * 0.88, 3.55), (0.0, sy, 5.55), 0.28, "Mat_Rust")
        mb.add_beam((-0.45, sy * 0.88, 3.55), (0.0, sy, 5.55), 0.28, "Mat_Rust")
        # Trunnion bearing caps
        q_y = Euler((math.pi * 0.5, 0, 0))
        mb.add_cyl((0, sy + (0.28 if sy > 0 else -0.28), 5.65), 0.54, 0.50, 0.32, 16, "Mat_Brass", rot=q_y)
        mb.add_cyl((0, sy + (0.46 if sy > 0 else -0.46), 5.65), 0.26, 0.26, 0.18, 12, "Mat_Dark", rot=q_y)

    # Tilted optical barrel (pointing East-Up at 28 deg elevation above horizon!)
    q_tube = Euler((0.0, math.radians(28.0), 0.0)).to_quaternion()
    pivot = Vector((0.0, 0.0, 5.65))
    up_dir = q_tube @ Vector((0, 0, 1))
    fwd_dir = q_tube @ Vector((1, 0, 0))
    side_dir = q_tube @ Vector((0, 1, 0))

    # Main cylinder tube + stepped upper dew shield
    mb.add_cyl(pivot + up_dir * 2.1, 1.18, 1.12, 11.4, 24, "Mat_Steel", rot=q_tube)
    mb.add_cyl(pivot + up_dir * 8.4, 1.24, 1.32, 2.2, 24, "Mat_Steel", rot=q_tube)
    mb.add_ring(pivot + up_dir * 9.35, 1.40, 1.10, 0.38, 24, "Mat_Brass", rot=q_tube)
    # Recessed dark concave objective lens
    mb.add_cyl(pivot + up_dir * 8.75, 1.06, 1.06, 0.25, 20, "Mat_Dark", rot=q_tube)
    # Riveted brass tension rings along tube
    for d_off in (-3.2, -0.5, 2.8, 5.6, 7.2):
        mb.add_ring(pivot + up_dir * d_off, 1.26, 1.10, 0.36, 24, "Mat_Brass", rot=q_tube)
        mb.add_ring(pivot + up_dir * (d_off + 0.28), 1.20, 1.12, 0.12, 24, "Mat_Rust", rot=q_tube)
    # Heavy rear mirror cell & brass eyepiece + counterweight
    mb.add_cyl(pivot - up_dir * 4.3, 1.28, 1.20, 1.6, 20, "Mat_ConcreteDark", rot=q_tube)
    mb.add_cyl(pivot - up_dir * 5.6, 0.72, 0.56, 1.2, 16, "Mat_Rust", rot=q_tube)
    mb.add_cyl(pivot - up_dir * 6.5, 0.34, 0.28, 0.9, 14, "Mat_Brass", rot=q_tube)
    # Side finder scope on twin mounting struts
    f_off = fwd_dir * 1.54 + side_dir * 0.25
    mb.add_cyl(pivot + up_dir * 1.6 + f_off, 0.22, 0.22, 5.6, 14, "Mat_Brass", rot=q_tube)
    mb.add_cyl(pivot + up_dir * 4.45 + f_off, 0.26, 0.28, 0.48, 14, "Mat_Steel", rot=q_tube)
    mb.add_beam(pivot + up_dir * 0.2 + fwd_dir * 1.12, pivot + up_dir * 0.2 + f_off, 0.14, "Mat_Steel")
    mb.add_beam(pivot + up_dir * 3.0 + fwd_dir * 1.12, pivot + up_dir * 3.0 + f_off, 0.14, "Mat_Steel")
    # Handwheel adjustment ring
    mb.add_ring(pivot - up_dir * 2.2 + side_dir * 1.38, 0.58, 0.48, 0.08, 16, "Mat_Brass", rot=Euler((math.pi * 0.5, 0, 0)))

    return mb.build_object()


# ---------------------------------------------------------------------------
# 2. ACT 4 HERO: HYDROELECTRIC TURBINE GENERATOR (Floor 17)
# ---------------------------------------------------------------------------
def build_turbine():
    mb = MeshBuilder("Act4_TurbineGenerator")
    # Hazard apron border + beveled concrete plinth
    mb.add_box((0, 0, 0.03), (7.3, 6.7, 0.06), "Mat_Hazard", bevel=0.01)
    mb.add_box((0, 0, 0.68), (6.4, 5.8, 1.30), "Mat_ConcreteDark", bevel=0.08)
    # Steel skid mounting rails & anchor gussets
    for sy in (-1.45, 1.45):
        mb.add_box((0, sy, 1.44), (5.6, 0.44, 0.24), "Mat_Steel", bevel=0.02)
        for sx in (-2.0, 0.0, 2.0):
            mb.add_box((sx, sy, 1.74), (0.58, 0.52, 0.42), "Mat_ConcreteDark", bevel=0.03)

    # Horizontal ribbed stator drum (along X axis)
    q_x = Euler((0, math.pi * 0.5, 0))
    z_hub = 3.25
    mb.add_cyl((0, 0, z_hub), 1.92, 1.92, 5.4, 24, "Mat_Steel", rot=q_x)
    # 8 circumferential cooling fin ribs
    for k in range(8):
        x = -2.1 + k * 0.60
        mb.add_ring((x, 0, z_hub), 2.12, 1.88, 0.14, 24, "Mat_Rust" if k % 3 == 0 else "Mat_ConcreteDark", rot=q_x)
    # Heavy bolted end flanges + hex bolt bosses
    for sx in (-2.68, 2.68):
        mb.add_cyl((sx, 0, z_hub), 2.24, 2.24, 0.34, 24, "Mat_ConcreteDark", rot=q_x)
        for bi in range(12):
            ang = (bi / 12.0) * math.pi * 2.0
            by = math.cos(ang) * 2.02
            bz = z_hub + math.sin(ang) * 2.02
            mb.add_cyl((sx + (0.20 if sx > 0 else -0.20), by, bz), 0.075, 0.075, 0.12, 6, "Mat_Brass", rot=q_x)
    # Rotor hubs & tapered brass nose cone
    mb.add_cyl((-3.02, 0, z_hub), 1.24, 1.10, 0.42, 20, "Mat_Dark", rot=q_x)
    mb.add_cyl((-3.38, 0, z_hub), 0.62, 0.38, 0.42, 16, "Mat_Brass", rot=q_x)
    mb.add_cyl((3.02, 0, z_hub), 1.24, 1.18, 0.42, 20, "Mat_Dark", rot=q_x)
    # Vertical steel intake/exhaust standpipe flange (rising cleanly up to overhead header)
    mb.add_cyl((0.0, 0.0, 5.45), 0.62, 0.56, 1.1, 18, "Mat_Steel")
    mb.add_ring((0.0, 0.0, 5.15), 0.78, 0.50, 0.18, 18, "Mat_Brass")
    mb.add_cyl((0.0, 0.0, 10.6), 0.48, 0.48, 9.6, 16, "Mat_Steel")
    # Side operator control cabinet + pressure gauge bezels + amber indicator + valve wheel!
    mb.add_box((-1.95, -2.35, 2.02), (1.30, 0.62, 1.52), "Mat_FixtureHousing", bevel=0.04)
    mb.add_box((-1.95, -2.68, 2.48), (0.88, 0.06, 0.16), "Mat_BeaconAmber")
    q_y = Euler((math.pi * 0.5, 0, 0))
    for gx in (-2.28, -1.62):
        mb.add_cyl((gx, -2.68, 2.12), 0.17, 0.17, 0.07, 14, "Mat_Brass", rot=q_y)
        mb.add_cyl((gx, -2.72, 2.12), 0.13, 0.13, 0.04, 14, "Mat_Dark", rot=q_y)
    # Red handwheel valve on side manifold
    mb.add_cyl((1.35, -2.28, 2.65), 0.12, 0.12, 0.52, 12, "Mat_Steel", rot=q_y)
    mb.add_ring((1.35, -2.56, 2.65), 0.40, 0.33, 0.06, 16, "Mat_BeaconRed", rot=q_y)
    for si in range(4):
        ang = si * math.pi * 0.25
        a = Vector((1.35 + math.cos(ang) * 0.36, -2.56, 2.65 + math.sin(ang) * 0.36))
        b = Vector((1.35 - math.cos(ang) * 0.36, -2.56, 2.65 - math.sin(ang) * 0.36))
        mb.add_beam(a, b, 0.04, "Mat_BeaconRed")
    # Amber top beacon cage
    mb.add_cyl((2.65, 0.0, 5.20), 0.18, 0.16, 0.34, 12, "Mat_BeaconAmber")
    return mb.build_object()


# ---------------------------------------------------------------------------
# 3. ACT 4 HERO: OPEN LATTICE CONSTRUCTION TOWER CRANE (Floor 16)
# ---------------------------------------------------------------------------
def build_tower_crane():
    mb = MeshBuilder("Act4_TowerCrane")
    hw = 0.95
    bay = 3.2
    mast_bays = 13  # 41.6m tall lattice mast from z=0 upward!
    for i in range(mast_bays):
        z0 = i * bay
        z1 = (i + 1) * bay
        corners0 = [(-hw, -hw, z0), (hw, -hw, z0), (hw, hw, z0), (-hw, hw, z0)]
        corners1 = [(-hw, -hw, z1), (hw, -hw, z1), (hw, hw, z1), (-hw, hw, z1)]
        for c in range(4):
            nc = (c + 1) % 4
            mb.add_beam(corners0[c], corners1[c], 0.16, "Mat_CraneYellow")
            mb.add_beam(corners1[c], corners1[nc], 0.10, "Mat_CraneYellow")
            # Alternating X-brace diagonal
            if (i + c) % 2 == 0:
                mb.add_beam(corners0[c], corners1[nc], 0.08, "Mat_CraneYellow")
            else:
                mb.add_beam(corners0[nc], corners1[c], 0.08, "Mat_CraneYellow")

    z_top = mast_bays * bay
    # Slewing turret collar & glass operator cab
    mb.add_cyl((0, 0, z_top + 0.55), 1.38, 1.38, 1.1, 12, "Mat_Steel")
    mb.add_box((1.35, -1.65, z_top + 1.65), (2.1, 1.6, 2.2), "Mat_CraneYellow", bevel=0.05)
    mb.add_box((2.40, -1.65, z_top + 1.75), (0.08, 1.3, 1.6), "Mat_DomeGlass")
    # Apex A-frame tower above jib
    apex = (0.0, 0.0, z_top + 8.6)
    for cx, cy in ((-hw, -hw), (hw, -hw), (hw, hw), (-hw, hw)):
        mb.add_beam((cx, cy, z_top + 1.1), apex, 0.16, "Mat_CraneYellow")
    mb.add_cyl((0, 0, z_top + 9.1), 0.30, 0.24, 0.65, 10, "Mat_BeaconRed")

    # Open triangular lattice horizontal JIB extending +36m along X!
    z_jib = z_top + 1.7
    jib_bay = 3.0
    jib_bays = 12
    for i in range(jib_bays):
        x0, x1 = i * jib_bay, (i + 1) * jib_bay
        bl0, br0, tp0 = (x0, -0.85, z_jib), (x0, 0.85, z_jib), (x0, 0.0, z_jib + 1.55)
        bl1, br1, tp1 = (x1, -0.85, z_jib), (x1, 0.85, z_jib), (x1, 0.0, z_jib + 1.55)
        mb.add_beam(bl0, bl1, 0.13, "Mat_CraneYellow")
        mb.add_beam(br0, br1, 0.13, "Mat_CraneYellow")
        mb.add_beam(tp0, tp1, 0.13, "Mat_CraneYellow")
        mb.add_beam(bl1, br1, 0.08, "Mat_CraneYellow")
        mb.add_beam(bl1, tp1, 0.08, "Mat_CraneYellow")
        mb.add_beam(br1, tp1, 0.08, "Mat_CraneYellow")
        mb.add_beam(bl0, tp1, 0.07, "Mat_CraneYellow")
        mb.add_beam(br0, tp1, 0.07, "Mat_CraneYellow")
    # Counter-jib (-12m along -X) + stacked concrete counterweight slabs
    mb.add_beam((0, -0.85, z_jib), (-12.5, -0.85, z_jib), 0.16, "Mat_CraneYellow")
    mb.add_beam((0,  0.85, z_jib), (-12.5,  0.85, z_jib), 0.16, "Mat_CraneYellow")
    mb.add_box((-6.25, 0.0, z_jib - 0.15), (12.5, 1.85, 0.14), "Mat_Steel")
    for k in range(3):
        mb.add_box((-9.8 - k * 1.1, 0.0, z_jib + 1.1), (0.85, 2.2, 2.6), "Mat_ConcreteDark", bevel=0.05)
    # Tension stay cables from apex to jib & counter-jib
    mb.add_beam(apex, (24.0, 0.0, z_jib + 1.55), 0.07, "Mat_Steel")
    mb.add_beam(apex, (-11.5, 0.0, z_jib + 0.5), 0.08, "Mat_Steel")
    # Hanging trolley, dual hoist cables & yellow hook block
    tx = 22.0
    mb.add_box((tx, 0.0, z_jib - 0.25), (1.8, 1.7, 0.45), "Mat_Steel")
    mb.add_beam((tx, -0.35, z_jib - 0.45), (tx, -0.35, z_jib - 13.5), 0.05, "Mat_Dark")
    mb.add_beam((tx,  0.35, z_jib - 0.45), (tx,  0.35, z_jib - 13.5), 0.05, "Mat_Dark")
    mb.add_box((tx, 0.0, z_jib - 13.9), (1.1, 0.8, 1.1), "Mat_Hazard", bevel=0.06)
    mb.add_cyl((tx, 0.0, z_jib - 14.8), 0.14, 0.10, 0.9, 10, "Mat_Steel")
    mb.add_cyl((jib_bays * jib_bay, 0.0, z_jib + 1.85), 0.24, 0.20, 0.50, 10, "Mat_BeaconRed")
    return mb.build_object()


# ---------------------------------------------------------------------------
# 4. ACT 4 HERO: ELEVATOR WINCH MACHINE (Floor 19)
# ---------------------------------------------------------------------------
def build_winch_machine():
    mb = MeshBuilder("Act4_WinchMachine")
    # Concrete equipment pad + heavy steel I-beam skid frame
    mb.add_box((0, 0, 0.25), (5.8, 5.2, 0.50), "Mat_ConcreteDark", bevel=0.05)
    mb.add_box((0, 0, 0.65), (5.0, 4.4, 0.30), "Mat_Steel", bevel=0.03)
    # Protective corner frame posts
    for cx in (-2.2, 2.2):
        for cy in (-1.9, 1.9):
            mb.add_box((cx, cy, 1.85), (0.28, 0.28, 2.15), "Mat_Steel", bevel=0.02)
    mb.add_box((0, 0, 3.00), (4.8, 4.2, 0.24), "Mat_ConcreteDark", bevel=0.04)
    # Twin grooved steel cable drums on top deck!
    q_x = Euler((0, math.pi * 0.5, 0))
    for dx in (-1.25, 1.25):
        mb.add_cyl((dx, 0.0, 3.95), 0.88, 0.88, 0.72, 24, "Mat_Rust", rot=q_x)
        for off in (-0.34, 0.34):
            mb.add_ring((dx + off, 0.0, 3.95), 1.06, 0.72, 0.12, 24, "Mat_Steel", rot=q_x)
        for gi in range(5):
            mb.add_ring((dx - 0.22 + gi * 0.11, 0.0, 3.95), 0.91, 0.85, 0.04, 24, "Mat_Dark", rot=q_x)
        mb.add_box((dx, 0.0, 3.35), (1.05, 0.42, 0.52), "Mat_Steel")
    # Ribbed central drive motor & cast gearbox
    mb.add_cyl((0.0, 0.0, 3.95), 0.54, 0.54, 1.45, 20, "Mat_Steel", rot=q_x)
    for fi in range(6):
        mb.add_ring((-0.55 + fi * 0.22, 0.0, 3.95), 0.62, 0.52, 0.06, 20, "Mat_FixtureHousing", rot=q_x)
    mb.add_box((0.0, 0.95, 3.65), (0.95, 0.72, 0.92), "Mat_FixtureHousing", bevel=0.04)
    # Snapped frayed upward steel cables shooting into dusk sky
    mb.add_beam((-1.25, 0.2, 4.8), (-1.05, -0.4, 14.5), 0.06, "Mat_Steel", segs=8)
    mb.add_beam((1.25, -0.1, 4.8), (1.55, 0.5, 11.8), 0.06, "Mat_Rust", segs=8)
    # Red rooftop warning beacon atop front beam
    mb.add_cyl((0.0, -1.9, 3.35), 0.18, 0.16, 0.36, 12, "Mat_BeaconRed")
    return mb.build_object()


# ---------------------------------------------------------------------------
# 5. ACT 4 HERO: STAVED ROOFTOP WATER TOWER (Floor 19)
# ---------------------------------------------------------------------------
def build_water_tower():
    mb = MeshBuilder("Act4_WaterTower")
    # 4 splayed tapered steel lattice legs + 2 cross-braced tiers!
    leg_bot = [(-2.6, -2.6, 0.0), (2.6, -2.6, 0.0), (2.6, 2.6, 0.0), (-2.6, 2.6, 0.0)]
    leg_mid = [(-2.3, -2.3, 3.1), (2.3, -2.3, 3.1), (2.3, 2.3, 3.1), (-2.3, 2.3, 3.1)]
    leg_top = [(-2.0, -2.0, 6.2), (2.0, -2.0, 6.2), (2.0, 2.0, 6.2), (-2.0, 2.0, 6.2)]
    for i in range(4):
        ni = (i + 1) % 4
        mb.add_box((leg_bot[i][0], leg_bot[i][1], 0.15), (0.65, 0.65, 0.30), "Mat_ConcreteDark")
        mb.add_beam(leg_bot[i], leg_mid[i], 0.24, "Mat_Steel")
        mb.add_beam(leg_mid[i], leg_top[i], 0.22, "Mat_Steel")
        mb.add_beam(leg_mid[i], leg_mid[ni], 0.14, "Mat_Steel")
        mb.add_beam(leg_top[i], leg_top[ni], 0.16, "Mat_Steel")
        mb.add_beam(leg_bot[i], leg_mid[ni], 0.09, "Mat_Rust")
        mb.add_beam(leg_bot[ni], leg_mid[i], 0.09, "Mat_Rust")
        mb.add_beam(leg_mid[i], leg_top[ni], 0.09, "Mat_Rust")
        mb.add_beam(leg_mid[ni], leg_top[i], 0.09, "Mat_Rust")

    # Circular steel catwalk ring + safety guardrail
    mb.add_ring((0, 0, 6.32), 3.38, 2.35, 0.18, 20, "Mat_ConcreteDark")
    mb.add_ring((0, 0, 7.28), 3.32, 3.24, 0.06, 20, "Mat_Steel")
    mb.add_ring((0, 0, 6.82), 3.32, 3.24, 0.05, 20, "Mat_Steel")
    for p in range(12):
        a = (p / 12.0) * math.pi * 2.0
        px, py = math.cos(a) * 3.28, math.sin(a) * 3.28
        mb.add_beam((px, py, 6.4), (px, py, 7.3), 0.06, "Mat_Steel")
    # Ribbed banded cylindrical tank + 5 steel tension hoops
    mb.add_cyl((0, 0, 8.65), 2.75, 2.75, 4.6, 24, "Mat_Rust")
    for hi in range(5):
        hz = 6.75 + hi * 0.96
        mb.add_ring((0, 0, hz), 2.86, 2.72, 0.12, 24, "Mat_Steel")
    # Conical overhanging roof + vent finial + aircraft beacon
    mb.add_cyl((0, 0, 11.75), 3.18, 0.25, 1.75, 24, "Mat_ConcreteDark")
    mb.add_cyl((0, 0, 12.95), 0.22, 0.20, 0.80, 12, "Mat_Steel")
    mb.add_cyl((0, 0, 13.50), 0.18, 0.14, 0.36, 12, "Mat_BeaconRed")
    # Vertical maintenance ladder along front edge
    for lx in (-0.28, 0.28):
        mb.add_beam((lx, -3.28, 0.0), (lx, -3.28, 10.6), 0.06, "Mat_Steel")
    for ri in range(20):
        rz = 0.5 + ri * 0.52
        mb.add_beam((-0.28, -3.28, rz), (0.28, -3.28, rz), 0.04, "Mat_Steel")
    return mb.build_object()


# ---------------------------------------------------------------------------
# 6. ACT 4 SHARED: ARCHITECTURAL COBRA-HEAD STREETLAMP (F14/15/16/19)
# ---------------------------------------------------------------------------
def build_cobra_lamp():
    mb = MeshBuilder("Act4_CobraStreetLamp")
    # Concrete plinth + octagonal anchor flange & gussets
    mb.add_cyl((0, 0, 0.14), 0.28, 0.26, 0.28, 8, "Mat_ConcreteDark")
    mb.add_cyl((0, 0, 0.31), 0.21, 0.21, 0.06, 8, "Mat_Steel")
    for ai in range(4):
        ang = ai * math.pi * 0.5 + math.pi * 0.25
        gx, gy = math.cos(ang) * 0.14, math.sin(ang) * 0.14
        mb.add_beam((gx, gy, 0.32), (gx * 0.45, gy * 0.45, 0.72), 0.04, "Mat_Steel")
    # Gently tapered octagonal galvanized pole
    mb.add_cyl((0, 0, 2.55), 0.088, 0.062, 4.5, 10, "Mat_Steel")
    # Curved gooseneck cantilever arm leaning forward (Blender -Y -> Unity +Z!)
    pts = [
        (0.0, 0.0, 4.72),
        (0.0, -0.06, 5.02),
        (0.0, -0.26, 5.26),
        (0.0, -0.58, 5.38),
        (0.0, -0.88, 5.40),
    ]
    for i in range(len(pts) - 1):
        mb.add_beam(pts[i], pts[i + 1], 0.085, "Mat_Steel", segs=10)
    # Sculpted aerodynamic cobra-head LED housing + bright recessed lens
    mb.add_box((0.0, -1.16, 5.40), (0.42, 0.78, 0.12), "Mat_FixtureHousing", bevel=0.03)
    mb.add_box((0.0, -1.18, 5.32), (0.30, 0.60, 0.04), "Mat_FixtureLens")
    return mb.build_object()


# ---------------------------------------------------------------------------
# 7. ACT 4 DETAIL: ORGANIC DRAPED VINE CURTAIN (F14 & F15)
# ---------------------------------------------------------------------------
def build_vine_curtain():
    mb = MeshBuilder("Act4_VineCurtain")
    strands = [
        (-1.10, 0.04, 4.4, 0.28, 0.0),
        (-0.62, -0.05, 5.6, 0.34, 1.1),
        (-0.18, 0.06, 3.8, 0.26, 2.0),
        (0.24, -0.04, 5.1, 0.32, 0.6),
        (0.68, 0.05, 4.2, 0.28, 1.8),
        (1.08, -0.03, 3.5, 0.24, 2.6),
    ]
    for idx, (sx, sy, length, w, phase) in enumerate(strands):
        pts, widths = [], []
        segs = 9
        for s in range(segs):
            u = s / (segs - 1)
            px = sx + math.sin(u * 4.2 + phase) * 0.16
            py = sy + math.cos(u * 3.1 + phase) * 0.12
            pz = -u * length
            pts.append((px, py, pz))
            widths.append(w * (1.0 - 0.52 * u) * (0.85 + 0.30 * math.sin(u * 7.5 + phase)))
        mb.add_ribbon(pts, widths, 0.045, "Mat_Moss" if idx % 2 == 0 else "Mat_MossDark")
    return mb.build_object()


# ---------------------------------------------------------------------------
# 8. ACT 4 DETAIL: SCULPTED LIMESTONE CONCOURSE BENCH (F18)
# ---------------------------------------------------------------------------
def build_concourse_bench():
    mb = MeshBuilder("Act4_ConcourseBench")
    # Recessed dark steel plinth feet
    for sx in (-1.25, 1.25):
        mb.add_box((sx, 0.0, 0.18), (0.28, 0.58, 0.36), "Mat_Steel", bevel=0.02)
    mb.add_box((0.0, 0.0, 0.22), (2.7, 0.16, 0.18), "Mat_Dark")
    # Chamfered floating travertine slab seat
    mb.add_box((0.0, 0.0, 0.48), (3.6, 0.88, 0.22), "Mat_ConcreteWarm", bevel=0.045)
    # Brushed brass center accent rail & end caps
    mb.add_box((0.0, 0.0, 0.60), (0.08, 0.78, 0.04), "Mat_Brass")
    for sx in (-1.78, 1.78):
        mb.add_box((sx, 0.0, 0.48), (0.05, 0.82, 0.14), "Mat_Brass")
    return mb.build_object()


# ---------------------------------------------------------------------------
# 9. ACT 4 "LOOK DOWN" ABYSS: OBSERVATORY SUBTERRANEAN WELL (Floor 15 Pit)
# ---------------------------------------------------------------------------
def build_abyss_well():
    mb = MeshBuilder("Act4_AbyssWell")
    # Deep octagonal descending shaft (z = -0.2 .. -58m) so looking down the telescope pit shows bottomless rings!
    rings = 10
    depth_step = 5.6
    r_outer = 7.45
    r_inner = 6.75
    for i in range(rings):
        z = -1.2 - i * depth_step
        mb.add_ring((0, 0, z), r_outer, r_inner - 0.18, 0.85, 8, "Mat_ConcreteDark")
        # Thin outer cylinder enclosure wall so no sky leaks through sides
        mb.add_ring((0, 0, z - depth_step * 0.5), r_outer + 0.15, r_outer - 0.05, depth_step, 8, "Mat_Dark")
        # Glowing brass/amber guide slits every second ring fading down into the void!
        if i % 2 == 1 and i < 8:
            mb.add_ring((0, 0, z + 0.48), r_inner + 0.05, r_inner - 0.06, 0.12, 8, "Mat_BeaconAmber")
        elif i % 2 == 0:
            mb.add_ring((0, 0, z + 0.46), r_inner + 0.10, r_inner - 0.02, 0.14, 8, "Mat_Brass")
    # 8 continuous vertical structural ribs plunging into darkness
    for s in range(8):
        a = (s * 45.0 + 22.5) * math.pi / 180.0
        rx, ry = math.cos(a) * (r_inner + 0.05), math.sin(a) * (r_inner + 0.05)
        mb.add_beam((rx, ry, -0.5), (rx, ry, -58.0), 0.34, "Mat_Steel")
    # Deep black floor plug at -58m
    mb.add_cyl((0, 0, -58.0), r_outer + 0.5, r_outer + 0.5, 0.4, 8, "Mat_Dark")
    return mb.build_object()


# ---------------------------------------------------------------------------
# 10. ACT 4 "LOOK DOWN" ABYSS: MEGASTRUCTURE SUB-FOUNDATION (F14/F16/F19)
# ---------------------------------------------------------------------------
def build_abyss_foundation():
    mb = MeshBuilder("Act4_AbyssFoundation")
    # Monumental descending brutalist pier/wall section (width 24m, depth 6m, descends z = 0 .. -64m!)
    w, d = 24.0, 5.2
    levels = 8
    lh = 8.0
    for i in range(levels):
        zc = -lh * 0.5 - i * lh
        # Recessed shadow core
        mb.add_box((0.0, 0.0, zc), (w - 0.8, d - 0.8, lh), "Mat_Dark")
        # Projecting horizontal concrete floor cornice slab
        mb.add_box((0.0, 0.0, -i * lh - 0.45), (w + 0.4, d + 0.5, 0.90), "Mat_ConcreteDark")
        # Repeating slit maintenance windows / recessed warning strips!
        for wx in (-9.0, -4.5, 0.0, 4.5, 9.0):
            if (i + int(abs(wx))) % 2 == 0 and i < 6:
                mb.add_box((wx, -d * 0.5 + 0.25, zc), (1.8, 0.14, 0.36), "Mat_BeaconAmber" if i % 3 == 0 else "Mat_FixtureLens")
        # Deep diagonal X-brace steel mega-trusses across face
        mb.add_beam((-w * 0.48, -d * 0.5 - 0.18, -i * lh), (0.0, -d * 0.5 - 0.18, -(i + 1) * lh), 0.32, "Mat_Steel")
        mb.add_beam((0.0, -d * 0.5 - 0.18, -i * lh), (-w * 0.48, -d * 0.5 - 0.18, -(i + 1) * lh), 0.32, "Mat_Steel")
        mb.add_beam((0.0, -d * 0.5 - 0.18, -i * lh), (w * 0.48, -d * 0.5 - 0.18, -(i + 1) * lh), 0.32, "Mat_Steel")
        mb.add_beam((w * 0.48, -d * 0.5 - 0.18, -i * lh), (0.0, -d * 0.5 - 0.18, -(i + 1) * lh), 0.32, "Mat_Steel")
        # Distant aviation red strobes on side piers
        if i in (2, 5):
            mb.add_box((-w * 0.50, -d * 0.5 - 0.35, -i * lh - 0.5), (0.45, 0.45, 0.45), "Mat_BeaconRed")
            mb.add_box(( w * 0.50, -d * 0.5 - 0.35, -i * lh - 0.5), (0.45, 0.45, 0.45), "Mat_BeaconRed")
    # Vertical outer pilasters
    for px in (-w * 0.49, 0.0, w * 0.49):
        mb.add_box((px, -d * 0.5 - 0.10, -levels * lh * 0.5), (0.85, 0.85, levels * lh), "Mat_ConcreteDark")
    return mb.build_object()


def render_contact_sheet(objs):
    """Arrange hero models neatly in a clean sunlit line & render a quick inspection PNG."""
    offsets = {
        "Act4_Telescope":        (-18.0, 0.0, 0.0),
        "Act4_TurbineGenerator": (-6.0,  0.0, 0.0),
        "Act4_WinchMachine":     ( 4.0,  0.0, 0.0),
        "Act4_WaterTower":       (14.0,  0.0, 0.0),
        "Act4_CobraStreetLamp":  (22.0,  0.0, 0.0),
        "Act4_ConcourseBench":   (26.5,  0.0, 0.0),
        "Act4_VineCurtain":      (31.0,  0.0, 6.0),
        "Act4_TowerCrane":       (42.0,  8.0, -10.0),
        "Act4_AbyssWell":        (-10.0, 26.0, 2.0),
        "Act4_AbyssFoundation":  (18.0,  32.0, 8.0),
    }
    for o in objs:
        if o.name in offsets:
            o.location = Vector(offsets[o.name])

    # Studio ground plane + sun light + overview camera
    bpy.ops.mesh.primitive_plane_add(size=140, location=(8, 6, 0))
    ground = bpy.context.active_object
    ground.data.materials.append(MATS["Mat_Concrete"])

    sun_data = bpy.data.lights.new(name="Sun", type='SUN')
    sun_data.energy = 3.2
    sun = bpy.data.objects.new("Sun", sun_data)
    sun.rotation_euler = Euler((math.radians(48), math.radians(20), math.radians(32)))
    bpy.context.collection.objects.link(sun)

    world = bpy.data.worlds.new("PreviewWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.48, 0.62, 0.78, 1.0)
    bg.inputs[1].default_value = 0.85
    bpy.context.scene.world = world

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.lens = 28
    cam_data.clip_end = 500
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    cam.location = Vector((6.0, -34.0, 14.5))
    direction = Vector((6.0, 4.0, 4.5)) - cam.location
    cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.collection.objects.link(cam)
    bpy.context.scene.camera = cam

    bpy.context.scene.render.engine = 'BLENDER_EEVEE'
    bpy.context.scene.render.resolution_x = 1280
    bpy.context.scene.render.resolution_y = 720
    bpy.context.scene.render.filepath = SHOT_PATH
    bpy.ops.render.render(write_still=True)


def build_rotunda_ring_floor():
    """Single spotless non-overlapping hollow 16-sided ring floor (r=7.15..26.2m, top at z=0) for F15 Observatory."""
    mb = MeshBuilder("Act4_RotundaRingFloor")
    segs = 16
    r_in = 7.15
    r_out = 26.25
    h_thick = 0.24
    z_top = 0.0
    z_bot = -h_thick
    uv_scale = 0.22
    v_it, v_ot, v_ib, v_ob = [], [], [], []
    for i in range(segs):
        a = (i / segs) * math.pi * 2.0
        ca, sa = math.cos(a), math.sin(a)
        v_it.append(mb.bm.verts.new((ca * r_in,  sa * r_in,  z_top)))
        v_ot.append(mb.bm.verts.new((ca * r_out, sa * r_out, z_top)))
        v_ib.append(mb.bm.verts.new((ca * r_in,  sa * r_in,  z_bot)))
        v_ob.append(mb.bm.verts.new((ca * r_out, sa * r_out, z_bot)))
    new_faces = []
    for i in range(segs):
        ni = (i + 1) % segs
        new_faces.append(mb.bm.faces.new((v_it[i], v_ot[i], v_ot[ni], v_it[ni]))) # Top +Z
        new_faces.append(mb.bm.faces.new((v_ob[i], v_ib[i], v_ib[ni], v_ob[ni]))) # Bottom -Z
        new_faces.append(mb.bm.faces.new((v_ib[i], v_it[i], v_it[ni], v_ib[ni]))) # Inner pit wall
        new_faces.append(mb.bm.faces.new((v_ot[i], v_ob[i], v_ob[ni], v_ot[ni]))) # Outer rim
    mb._tag_faces(new_faces, "Mat_Concrete", uv_scale)
    return mb.build_object()


def main():
    reset_scene()
    builders = [
        (build_telescope,          "Act4_Telescope.obj"),
        (build_turbine,            "Act4_TurbineGenerator.obj"),
        (build_tower_crane,        "Act4_TowerCrane.obj"),
        (build_winch_machine,      "Act4_WinchMachine.obj"),
        (build_water_tower,        "Act4_WaterTower.obj"),
        (build_cobra_lamp,         "Act4_CobraStreetLamp.obj"),
        (build_vine_curtain,       "Act4_VineCurtain.obj"),
        (build_concourse_bench,    "Act4_ConcourseBench.obj"),
        (build_abyss_well,         "Act4_AbyssWell.obj"),
        (build_abyss_foundation,   "Act4_AbyssFoundation.obj"),
        (build_rotunda_ring_floor, "Act4_RotundaRingFloor.obj"),
    ]
    objs = []
    for fn, fname in builders:
        obj = fn()
        export_obj(obj, fname)
        objs.append(obj)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    render_contact_sheet(objs)
    print(f"[DONE] Saved {BLEND_PATH} & rendered {SHOT_PATH}")


if __name__ == "__main__":
    main()
