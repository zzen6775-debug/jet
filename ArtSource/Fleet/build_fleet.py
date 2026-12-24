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
import sys
n=int(sys.argv[-1])
name='Jet0'+str(n)
out=out/name
out.mkdir(exist_ok=True)
bpy.context.preferences.filepaths.save_version=0
# Local coordinates in .2 m cells, nose along -Y.
N,L,span,e,r,tip=[(39,30,26,0,5,'Gold'),(42,35,34,6,4,'Fire'),(46,40,43,8,5,'Gold'),(48,37,38,7,4,'Glass')][n-2]
dark=n==5
body='Shadow' if dark else 'Steel' if n==4 else 'Snow'
panel='Ink' if dark else 'Steel' if n!=4 else 'Snow'
for y in range(-N,L-2):
    w=min(5,1+(y+N)//4)
    if y>=-18:w=5
    if y>17:w=max(2,5-(y-17)//4)
    h=min(w,4)
    for z in range(-h,h):
        a=w-int(h>=3 and z in [-h,h-1])
        c='Ink' if y<-N+8 else tip if y==-N+8 else 'Shadow' if z<-2 else panel if z<0 else body
        if z==0 and -N+9<y<-10:c='Blue'
        if dark and z==3:c='Steel'
        box('Fuselage',-a,a,y,y+1,z,z+1,c)
# Raised faceted bubble canopy with frame
for y in range(-N+15,-8):
    t=(y+N-15)/(N-24)
    w=min(3,1+int(5*math.sin(t*math.pi)))
    h=5+round(3*math.sin(t*math.pi))
    box('Cockpit',-w,w,y,y+1,3,h,'Ink')
    if y not in (-16,-N+15,-9):
        box('Cockpit',-w,w,y,y+1,5,h,'Blue')
        box('Cockpit',1-w,w,y,y+1,h-1,h,'Glass')
        if w>1:box('Cockpit',1-w,2-w,y,y+1,h-1,h,'Sky')
box('Spine',-2,2,-9,L-8,3,5,panel)
box('Spine',-1,1,-9,L-11,4,5,'Blue')
if n==2:
    # Single tailpipe, bifurcated inlets
    pair('Intake',5,7,-11,6,-2,2,'Blue')
    pair('Intake',5,7,-12,-10,-2,2,'Ink')
    pair('Lip',7,8,-12,-6,-2,2,tip)
    for y in range(0,L-2):
        for z in range(-4,5):
            a=5-int(abs(z)>2)-int(abs(z)>3)
            box('Engine',-a,a,y,y+1,z,z+1,'Shadow' if y>L-8 else body if z>0 else panel)
else:
    for y in range(-14,L-2):
        for z in range(-r,r):
            width=r-int(abs(z+.5)>=r-1.5)-int(abs(z+.5)>=r-.5)
            c='Shadow' if y>L-8 or z<-2 else panel if z<0 or z==r-1 else body
            pair('Engine',max(1,e-width),e+width,y,y+1,z,z+1,c)
    pair('Duct',4,e+1,-13,21,-2,2,body)
    pair('Intake',e-r+1,e+r-1,-16,-14,-2,3,'Ink')
    pair('Lip',e+r-1,e+r,-16,-10,-2,3,tip)
    for y in range(-6,11,3):pair('Vents',e-1,e+2,y,y+1,r,r+1,'Ink')
    for y in [12,15,18]:pair('Vents',e-2,e+2,y,y+1,r-1,r,'Shadow')
    pair('Cowling',e+r-1,e+r,-9,22,0,1,'Blue')
for y in range(L-3,L+1):
    for x in range(0,e+r):
        for z in range(-r,r):
            d=math.hypot(x+.5-e,z+.5)
            if d<r:
                c=('Ink' if y in (L-3,L) else 'Shadow') if d>r-1.25 else 'Hot' if d<r-2.3 else 'Fire'
                if n==2:box('Nozzle',x,x+1,y,y+1,z,z+1,c);box('Nozzle',-x-1,-x,y,y+1,z,z+1,c)
                else:pair('Nozzle',x,x+1,y,y+1,z,z+1,c)
# Delta / clipped swept wing / wide high wing / cranked arrow
def chord(x):
    if n==2:return (-14+int(1.48*(x-5)),23)
    if n==3:return (-12+int(.95*(x-8)),15+(x-8)//4)
    if n==4:return (-10+int(.54*(x-10)),19+(x-10)//6)
    return (-14+int(1.28*(x-8)) if x<21 else 2+int(.68*(x-21)),27-abs(x-21)//2)
for x in range(max(5,e+r-1),span):
    a,b=chord(x)
    for y in range(a,b):
        c=panel if y==a or y>=b-2 else body
        if n==2 and (y==a+2 or x>=span-3):c='Blue'
        if n==3 and (span-9<=x<span-6 or y==b-3):c='Blue'
        if n==4 and (x//3==10 or y<=a+1):c='Blue'
        if n==5 and (y==a+2 or x==span-6 or y==b-4):c='Steel'
        if x>=span-2 or x==span-5 or (n==5 and y==a+1):c=tip
        if y>=b-2 and (x%8==0):c='Ink'
        pair('Wing',x,x+1,y,y+1,-1,2 if x<e+r+4 else 1 if x<24 else 0,c)
    if n>=3 and x<e+r+7:
        pair('Strake',x,x+1,a-2,a+6,1,2,body)
if n!=2:
    for x in range(e,span//2+3):
        a=L-13+(x-e)//2;b=L-1+(x-e)//4
        pair('Tailplane',x,x+1,a,b,0,1,tip if x>=span//2+1 else body)
        pair('Elevator',x,x+1,b-2,b,0,1,'Blue')
for z in range(3,19 if n!=5 else 16):
    a=L-25+int((z-3)*1.04);b=L-2+(z-3)//6
    c=tip if z>= (13 if n==5 else 16) else 'Blue' if z>=7 else panel
    if n==2:
        box('Fin',-1,1,a,b,z,z+1,c);box('Rudder',-1,1,b-2,b,z,z+1,'Shadow')
        if 8<=z<=14:box('Chevron',-1,1,b-6-abs(11-z),b-4-abs(11-z),z,z+1,'Snow')
    else:
        p=e+((z-3)//2 if n==5 else (z-3)//6 if n==3 else 0)
        pair('Fin',p-1,p+1,a,b,z,z+1,c)
        pair('Rudder',p-1,p+1,b-2,b,z,z+1,'Ink')
        if 8<=z<=12:pair('Chevron',p-1,p+1,b-7-abs(10-z),b-5-abs(10-z),z,z+1,'Snow')
if n==4:
    for x in [17,31]:
        pair('TankMount',x-1,x+1,4,13,-3,0,'Shadow')
        for y in range(-5,22):
            w=1 if y<-3 or y>19 else 2 if y<0 or y>17 else 3
            pair('Tank',x-w,x+w,y,y+1,-4-w,-4+w,tip if y in [1,17] else panel)
    pair('Radome',11,14,-13,8,0,3,'Shadow')
if n==5:
    for x in range(5,19):
        a=-22+(x-5)//2
        pair('Canard',x,x+1,a,-10,1,2,tip if x>=17 else 'Steel')
        pair('CanardEdge',x,x+1,a,a+1,1,2,'Blue')
    for x in range(2,6):
        pair('Dorsal',x,x+1,3+x,25-x,3,5,'Ink')
        pair('Dorsal',x,x+1,4+x,17-x,5,6,panel)
    box('Probe',-1,1,-N-3,-N+3,-1,1,tip)
if n>=3:
    pair('Rail',span-1,span+1,chord(span-1)[0]-3,chord(span-1)[1]+2,-1,1,'Ink')
    pair('Rail',span-1,span+1,chord(span-1)[0]-4,chord(span-1)[0]-2,-1,1,tip)
    for x in [e+r+3,span-7]:pair('Hardpoint',x,x+1,7,15,-3,-1,'Shadow')
x=[15,19,24,23][n-2]
pair('Pylon',x,x+1,5,12,-3,-1,'Shadow')
pair('Missile',x-1,x+1,-4,14,-5,-3,'Snow')
pair('Missile',x-1,x+1,-6,-4,-5,-3,'Ink')
pair('Missile',x-1,x+1,-3,-2,-5,-3,'Gold')
pair('Missile',x-2,x+2,11,14,-5,-4,'Steel')
pair('Missile',x-1,x,11,14,-6,-3,'Steel')
for sign,col in [(1,'Green'),(-1,'Red')]:
    a=chord(span-1)[0]+1
    x=span-1 if sign>0 else -span
    box('Light'+col,x,x+1,a,a+2,0,1,col)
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
bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),object_types={'MESH'},bake_space_transform=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False)
bpy.ops.object.select_all(action='DESELECT')
s.world=bpy.data.worlds.new('Studio');s.world.color=(.19,.26,.38)
s.render.engine='CYCLES';s.cycles.samples=6;s.cycles.use_denoising=True
s.render.resolution_x=900;s.render.resolution_y=600;s.render.resolution_percentage=100
s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
def point(obj,pos):
    obj.location=pos;obj.rotation_euler=(Vector((0,0,.45))-obj.location).to_track_quat('-Z','Y').to_euler()
for pos,energy,size in [((-6,-6,14),2800,8),((4,9,9),1700,6),((9,-8,4),900,6)]:
    bpy.ops.object.light_add(type='AREA');o=bpy.context.object;point(o,pos);o.data.energy=energy;o.data.shape='DISK';o.data.size=size
bpy.ops.object.camera_add();s.camera=bpy.context.object;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=[17.5,20,24,23][n-2]
point(s.camera,(11,-15,10))
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.overlay.show_overlays=False;area.spaces.active.shading.color_type='MATERIAL'
        area.spaces.active.region_3d.view_distance=19
s.render.film_transparent=True
bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')))
for name,pos in [('front',(11,-15,10)),('rear',(-5,18,7))]:
    point(s.camera,pos);s.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)

