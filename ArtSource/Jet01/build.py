import bpy, math, os
from mathutils import Vector
from pathlib import Path
out=Path(__file__).parent
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
colors={'Snow':'dae4df','Steel':'8198ab','Shadow':'415976','Ink':'192c43','Blue':'14667e','Glass':'19afc7','Sky':'87e6ec','Fire':'ff5526','Gold':'ffb336','Hot':'ffdc80','Red':'ed3533','Green':'23dfad'}
mats={}
for key,h in colors.items():
    m=bpy.data.materials.new(key); m.use_nodes=True
    c=[(int(h[i:i+2],16)/255)**2.2 for i in (0,2,4)]+[1]
    m.diffuse_color=c
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=c;bs.inputs['Roughness'].default_value=.54
    if key in ('Hot','Green','Red'):
        bs.inputs['Emission Color'].default_value=c;bs.inputs['Emission Strength'].default_value=1.3
    mats[key]=m
cells={}
def box(part,x,X,y,Y,z,Z,col):
    for a in range(x,X):
        for b in range(y,Y):
            for c in range(z,Z): cells[a,b,c]=(part,col)
def pair(part,x,X,y,Y,z,Z,col):
    box(part+'.R',x,X,y,Y,z,Z,col);box(part+'.L',-X,-x,y,Y,z,Z,col)
# forward is -Y, 20 cm per cell
for y in range(-37,29):
    w=next(v for t,v in [(-34,1),(-31,2),(-26,3),(-18,4),(-12,5),(19,6),(25,5),(30,4)] if y<t)
    h=min(w,4) if y<17 else (3 if y<24 else 2)
    for z in range(-h,h):
        r=w-int(h>=3 and z in (-h,h-1))
        col='Ink' if y<-30 else 'Fire' if y==-30 else 'Shadow' if z<-2 else 'Steel' if z<0 else 'Snow'
        if z==0 and -28<=y<19: col='Blue'
        box('Fuselage',-r,r,y,y+1,z,z+1,col)
for y,w,h in [(-24,1,5),(-23,2,6),(-21,3,7),(-19,3,8),(-14,3,7),(-11,2,6),(-9,2,5)]:
    end={-24:-23,-23:-21,-21:-19,-19:-14,-14:-11,-11:-9,-9:-7}[y]
    box('Cockpit',-w,w,y,end,4,h,'Ink')
    if y!=-24:
        box('Cockpit',-w,w,y,end,5,h,'Blue')
        box('Cockpit',1-w,w-1,y,end,h-1,h,'Glass')
        box('Cockpit',1-w,2-w,y,end,h-1,h,'Sky')
box('Cockpit',-3,3,-16,-15,5,8,'Ink')
box('Spine',-2,2,-7,17,4,5,'Steel')
box('Spine',-1,1,-7,16,4,5,'Blue')
for x in range(6,29):
    a=-10+int((x-6)*1.04); b=12+(x-6)//3
    for y in range(a,b):
        col='Steel' if y<a+1 or y>=b-2 else 'Snow'
        if x in (20,21):col='Blue'
        if x in (23,24) or x>=27:col='Fire'
        pair('Wing',x,x+1,y,y+1,-1,1 if x<18 else 0,col)
    if x<15:pair('Wing',x,x+1,a+1,b-2,1,2 if x<11 else 1,'Steel')
for x in range(4,16):
    a=17+x//2;b=28+x//5
    pair('Stabilizer',x,x+1,a,b,0,1,'Fire' if x>=14 else 'Steel' if x>=12 or x==4 else 'Snow')
for z in range(3,18):
    a=5+int((z-3)*1.15);b=27+(z-3)//5
    w=2 if z<7 else 1
    box('Fin',-w,w,a,b,z,z+1,'Fire' if z>=15 else 'Blue' if z>=8 else 'Steel')
    box('Fin',-w,w,b-2,b,z,z+1,'Ink')
for z in range(9,14):
    a=19+abs(11-z);box('Fin',-1,1,a,a+2,z,z+1,'Snow')
for y in range(-13,28):
    for z in range(-4,4):
        d=int(z in (-4,3))+int(z in (-4,-3,2,3))
        r=9-d-int(y>20)-int(y>24)
        pair('Engine',max(1,d),r,y,y+1,z,z+1,'Shadow' if y>=24 or z<-2 else 'Steel' if z<0 or z==3 else 'Snow')
pair('Intake',5,8,-14,-12,-2,3,'Ink')
pair('Intake',8,9,-14,-9,-2,3,'Fire')
pair('Engine',8,9,-8,10,0,1,'Blue')
for y in (10,12,14,16):pair('Engine',3,6,y,y+1,3,4,'Shadow')
for y in (27,28,29,30):
    for x in range(0,8):
        for z in range(-4,4):
            r=math.hypot(x-3.5,z+.5)
            if r<4:pair('Nozzle',x,x+1,y,y+1,z,z+1,('Ink' if y in (27,30) else 'Shadow') if r>2.8 else 'Hot' if r<1.8 else 'Fire')
for x in (17,):
    pair('Pylon',x,x+1,2,10,-3,-1,'Shadow')
    pair('Missile',x-1,x+1,-5,13,-5,-3,'Snow')
    pair('Missile',x-1,x+1,-6,-4,-5,-3,'Ink')
    pair('Missile',x-1,x+1,-3,-2,-5,-3,'Gold')
    pair('Missile',x-2,x+2,10,13,-5,-4,'Steel')
    pair('Missile',x-1,x,10,13,-6,-3,'Steel')
box('Light.R',28,29,14,16,-1,0,'Green');box('Light.L',-29,-28,14,16,-1,0,'Red')
# Merge adjacent coplanar faces, keep each component editable
from collections import defaultdict
planes=defaultdict(set)
for p,(part,col) in cells.items():
    for i in range(3):
        for sign in (-1,1):
            q=list(p);q[i]+=sign
            if cells.get(tuple(q),(None,))[0]==part:continue
            planes[part,col,i,sign,p[i]+int(sign>0)].add((p[(i+1)%3],p[(i+2)%3]))
parts=defaultdict(list)
for (part,col,i,sign,d),points in planes.items():
    while points:
        x,y=min(points);X=x+1;Y=y+1
        while (X,y) in points:X+=1
        while all((a,Y) in points for a in range(x,X)):Y+=1
        points.difference_update((a,b) for a in range(x,X) for b in range(y,Y))
        face=[]
        for a,b in [(x,y),(X,y),(X,Y),(x,Y)]:
            v=[d,a,b];face.append(tuple(.2*f for f in (v[-i:]+v[:-i])))
        parts[part].append((col,face[::sign]))
for part,fs in parts.items():
    mesh=bpy.data.meshes.new(part);ids={};keys=list(dict.fromkeys(c for c,f in fs))
    faces=[[ids.setdefault(pt,len(ids)) for pt in f] for c,f in fs]
    mesh.from_pydata(list(ids),[],faces)
    for k in keys:mesh.materials.append(mats[k])
    for poly,(c,f) in zip(mesh.polygons,fs):poly.material_index=keys.index(c)
    mesh.update();o=bpy.data.objects.new(part,mesh);s.collection.objects.link(o)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.origin_set(type='ORIGIN_GEOMETRY',center='BOUNDS')
bpy.ops.export_scene.fbx(filepath=str(out/'Jet01.fbx'),object_types={'MESH'},bake_space_transform=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False)
bpy.ops.object.select_all(action='DESELECT')
s.world=bpy.data.worlds.new('Studio');s.world.color=(.19,.26,.38)
s.render.engine='CYCLES';s.cycles.samples=5;s.cycles.use_denoising=True
s.render.resolution_x=1100;s.render.resolution_y=720;s.render.resolution_percentage=100
s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
def point(obj,pos):
    obj.location=pos;obj.rotation_euler=(Vector((0,0,.45))-obj.location).to_track_quat('-Z','Y').to_euler()
for pos,energy,size in [((-6,-6,14),2800,8),((4,9,9),1700,6),((9,-8,4),900,6)]:
    bpy.ops.object.light_add(type='AREA');o=bpy.context.object;point(o,pos);o.data.energy=energy;o.data.shape='DISK';o.data.size=size
bpy.ops.object.camera_add();s.camera=bpy.context.object;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=17.8
point(s.camera,(11,-15,10))
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.overlay.show_overlays=False;area.spaces.active.shading.color_type='MATERIAL'
        area.spaces.active.region_3d.view_distance=19
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Jet01.blend'))
for name,pos in [('front',(11,-15,10)),('rear',(-5,18,7))]:
    point(s.camera,pos);s.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
