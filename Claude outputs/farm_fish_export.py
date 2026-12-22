import bpy, json, os
# GROUP: 'fish' 또는 'crops' (실행 전에 GROUP 변수를 지정)
ROOT = r'C:\Unity_Project\NCAI\VoxelMagicSchool\Claude outputs'
CFG = {
 'fish':  dict(data='fish_quads.json',  pal='fish_palette.json',  N=72, png='fish_palette.png',        mat='M_Fishing_Items'),
 'crops': dict(data='crops_quads.json', pal='crops_palette.json', N=40, png='farm_crops_palette.png',   mat='M_Farm_Crops'),
}
cfg = CFG[GROUP]
OUT = ROOT + '\\export\\' + GROUP
os.makedirs(OUT, exist_ok=True)
# 이전 실행의 잔여 데이터 정리
for im in list(bpy.data.images):
    if im.name.startswith(('fish_palette','farm_crops_palette')): bpy.data.images.remove(im)
for m in list(bpy.data.materials):
    if m.name.startswith(('M_Fishing_Items','M_Farm_Crops')): bpy.data.materials.remove(m)
data = json.load(open(ROOT + '\\' + cfg['data']))
pal = json.load(open(ROOT + '\\' + cfg['pal']))
N = cfg['N']
png = OUT + '\\' + cfg['png']
img = bpy.data.images.new(cfg['png'][:-4], N*8, 8, alpha=True)
row = []
for n in range(1, N+1):
    h = pal.get(str(n), '#FF00FF')
    col = [int(h[i:i+2],16)/255.0 for i in (1,3,5)] + [1.0]
    row += col * 8
img.pixels = row * 8
img.filepath_raw = png; img.file_format = 'PNG'; img.save()
img = bpy.data.images.load(png, check_existing=False)
img.colorspace_settings.name = 'sRGB'

def make_mat(name):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree
    for nd in list(nt.nodes): nt.nodes.remove(nd)
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
    bsdf.inputs['Roughness'].default_value = 1.0
    bsdf.inputs['Specular'].default_value = 0.0
    tex = nt.nodes.new('ShaderNodeTexImage'); tex.image = img; tex.interpolation = 'Closest'
    nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    nt.links.new(bsdf.outputs['BSDF'], out.inputs['Surface'])
    return m
mat = make_mat(cfg['mat'])

def build(name, d):
    vs = d['vs']; ox, oy, oz = d['origin']
    verts, faces, uvs = [], [], []
    for ax, s, plane, u, w, du, dw, c in d['quads']:
        def P(a, b):
            p = (plane, a, b) if ax == 0 else ((a, plane, b) if ax == 1 else (a, b, plane))
            return ((p[0]-ox)*vs, (p[1]-oy)*vs, (p[2]-oz)*vs)
        pts = [P(u,w), P(u+du,w), P(u+du,w+dw), P(u,w+dw)]
        e1 = [pts[1][i]-pts[0][i] for i in range(3)]; e2 = [pts[3][i]-pts[0][i] for i in range(3)]
        nrm = [e1[1]*e2[2]-e1[2]*e2[1], e1[2]*e2[0]-e1[0]*e2[2], e1[0]*e2[1]-e1[1]*e2[0]]
        if nrm[ax]*s < 0: pts = [pts[0], pts[3], pts[2], pts[1]]
        i0 = len(verts); verts += pts; faces.append((i0, i0+1, i0+2, i0+3)); uvs.append((c-0.5)/N)
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update()
    uv = me.uv_layers.new(name='UVMap')
    for pi, poly in enumerate(me.polygons):
        for li in poly.loop_indices: uv.data[li].uv = (uvs[pi], 0.5)
        poly.use_smooth = False
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    return ob

report = []; made = []
for name, d in data.items():
    path = OUT + '\\' + name + '.fbx'
    if os.path.exists(path):
        k = 2
        while os.path.exists(OUT + '\\%s_v%d.fbx' % (name, k)): k += 1
        name = '%s_v%d' % (name, k); path = OUT + '\\' + name + '.fbx'
    ob = build(name, d); made.append(ob)
    for o in bpy.context.view_layer.objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'},
        add_leaf_bones=False, path_mode='COPY', embed_textures=True,
        apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF')
    dm = ob.dimensions; bb = [v[:] for v in ob.bound_box]
    report.append('%s tris=%d size(Blender x,y,z)=%.3f x %.3f x %.3f zmin=%.3f' % (name, len(ob.data.polygons)*2, dm.x, dm.y, dm.z, min(b[2] for b in bb)))
for ob in made: bpy.data.objects.remove(ob, do_unlink=True)
print('\n'.join(report))
