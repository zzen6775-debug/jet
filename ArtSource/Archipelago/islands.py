import bpy, math, random, json, os
from pathlib import Path
from math import sin,cos
out=Path(__file__).parent
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
random.seed(168)
palette='13283a 35495A 789399 DAE6DC FFF8DF FBB421 F15B2D 157E97 315573 8BE9EA 176846 368950 589B57 7CB565 4C3428 D8B674 F4DA95 249693 3279BE C84038 0B454B 557E44 98B96B 617C79 674F46 8ABE71 183A55 608B99'.split()
mats=[]
for h in palette:
    m=bpy.data.materials.new(h);m.use_nodes=True
    c=[(int(h[i:i+2],16)/255)**2.2 for i in (0,2,4)]+[1]
    m.diffuse_color=c;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=c;bs.inputs['Roughness'].default_value=.84;mats.append(m)
models={};placements=[];v=[];f=[];colors=[]
def B(x,y,z,w,h,d,c):
    i=len(v)
    for a,b,g in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]:
        v.append((-(x+a*w*.5),-(z+g*d*.5),y+b*h*.5))
    for face in [(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]:
        f.append([i+n for n in face]);colors.append(c)
def save(name):
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(v,[],f);mesh.update()
    slots=list(dict.fromkeys(colors))
    for n in slots:mesh.materials.append(mats[n])
    for p,c in zip(mesh.polygons,colors):p.material_index=slots.index(c)
    obj=bpy.data.objects.new(name,mesh);scene.collection.objects.link(obj);models[name]=obj
    v.clear();f.clear();colors.clear()
def place(name,x,y,z,s=1):
    placements.append(dict(name=name,x=x,y=y,z=z,s=s))
# Flight suit. Joints use local origins.
B(0,1.02,0,.54,.71,.37,7);B(0,.78,0,.58,.13,.4,0)
B(0,1,-.225,.46,.58,.17,1);B(0,1.08,-.33,.38,.26,.06,8)
for i in [-1,1]:
    B(.17*i,1.08,.195,.08,.52,.052,5);B(.17*i,1.17,-.318,.055,.35,.045,5)
    B(.14*i,.96,.24,.2,.17,.1,20);B(.15*i,.77,-.23,.11,.08,.08,2)
B(0,1.38,0,.5,.13,.4,0);B(0,1.63,0,.57,.48,.54,4);B(0,1.9,0,.45,.08,.42,4)
B(0,1.64,-.275,.095,.46,.02,6);B(0,1.89,0,.095,.12,.44,6)
B(0,1.68,.23,.59,.22,.18,0);B(0,1.71,.326,.5,.08,.025,7);B(-.16,1.72,.343,.11,.04,.02,9)
B(0,1.52,.31,.25,.17,.13,1);B(0,1.5,.395,.13,.07,.04,2)
for i in [-1,1]:
    B(.307*i,1.62,0,.09,.25,.21,1);B(.36*i,1.62,0,.03,.13,.13,6)
save('Aviator')
B(0,-.265,0,.255,.55,.31,7);B(0,-.4,.15,.24,.16,.09,1);B(0,-.58,.04,.28,.2,.39,0);B(0,-.66,.04,.29,.07,.41,1);save('Boot')
B(0,-.23,0,.214,.46,.3,7);B(0,-.11,0,.23,.09,.31,6);B(0,-.46,0,.218,.068,.29,5);B(0,-.54,0,.23,.14,.25,0);save('Arm')
B(0,0,0,.13,.14,.32,6);B(0,-.09,-.12,.095,.22,.09,0);B(0,.03,.255,.07,.08,.21,2);B(0,.03,.37,.085,.1,.07,0);save('Nozzle')
# Station - opening faces -X. Distinct striped fascia and fuel-drop sign
B(1,.075,0,12,.15,13,1);B(1,.17,0,11,.05,12,2)
for z in [-5,5]:
    B(3,2.9,z,.6,5.6,.6,1);B(3,1,z,.9,2,.9,5)
    for x in [-3,1]:
        B(x,.68,z,.32,1.2,.32,5);B(x,.9,z,.33,.18,.33,0)
for y,h,c,w in [(5.65,.24,0,13),(5.89,.24,4,13.2),(6.35,.69,5,13.2),(6.79,.2,6,13.2)]:
    B(1,y,0,w,h,14,c)
for z in [-3,3]:B(0,5.49,z,6,.1,.5,4)
B(0,1.52,0,1.55,2.8,2.25,5);B(0,.4,0,1.8,.45,2.5,0)
B(-.81,1.98,0,.14,1.03,1.96,0);B(-.9,2.22,0,.07,.2,1.58,9)
for n in range(6):B(-.909,1.8,n*.25-.64,.06,.31,.144,17 if n<4 else 4)
B(-.86,1.1,0,.21,.55,.42,6);B(-.99,1.2,0,.1,.36,.19,0)
B(5,8.6,0,1,4,1,1);B(5,11,0,1.1,5,5,5);B(4.39,11,0,.22,4.4,4.4,0)
for j,d in enumerate([1.35,2.3,2.3,1.6,.85,.4]):B(4.23,9.69+j*.56,0,.14,.56,d,5)
for z in [-3,3]:
    B(11,2.4,z,6,4.8,5.4,4);B(11,4.96,z,4.8,.58,4.4,5)
    for x in [9,13]:B(x,2.45,z,.46,4.94,5.55,5)
    B(11,5.43,z,1.7,.4,1.7,1)
save('Pump')
# Ordnance depot, east entrance
B(-10,3.5,0,20,7,26,1)
for n in range(4):B(-10,7.4+n*.7,0,21,.8,27-n*5,8)
B(.1,2.6,0,.3,5.2,11,0)
for j in range(8):B(.28,.35+j*.6,0,.16,.49,10.8,2)
for z in [-6,6]:
    B(.5,3,z,1,6,1,6)
    for j in range(5):B(.55,.6+j*1.15,z,1.08,.35,1.08,0)
B(.67,6.7,0,.6,3.1,9,6)
for z in [-2,0,2]:
    B(1.02,6.55,z,.19,1.5,.84,4);B(1.03,7.45,z,.21,.36,.5,5)
for z in [-9,9]:
    for x,y in [(1,1),(3.2,1),(1,3)]:
        B(x,y,z,2,1.9,3,21)
        for k in [-.95,.95]:B(x,y,z+k,2.05,1.96,.23,0)
B(1.7,.24,0,3,.06,9,5);save('Depot')
for faction,col in [('Blue',18),('Red',19)]:
    B(-18,6,0,36,12,44,2);B(.15,5.7,0,.45,11.4,38,1)
    for z in range(-17,19,4):B(.43,5.5,z,.24,11,3.78,8)
    for n in range(5):B(-18,12+n*1.24,0,38,1.4,47-n*6,col)
    B(.9,12,0,1.2,1,38,4);save('Hangar'+faction)
    B(0,15,0,11,30,11,3)
    for j in [0,9,18]:B(0,j+3,0,11.3,4,11.3,col)
    for y,h,w,c in [(29,2,18,1),(32,4,16,7),(35,2,20,col),(37,2,12,3),(43,11,1,0),(48,1.5,2,6)]:B(0,y,0,w,h,w,c)
    B(5,46,0,10,5,.6,col);B(5,46,0,4,1.6,.68,4);save('Tower'+faction)
for k in range(3):
    B(0,3,0,1.5,6,1.5,14)
    for j,(y,w) in enumerate([ (5,8),(7,10),(10,7),(12,4)] if k==0 else [(5,7),(8,5),(11,3),(13,1.6)]):
        B(0,y,0,w,3,w,[10,11,11,12][j] if k!=2 else [20,10,10,11][j])
    if k==0:B(3,9,2,5,4,5,12)
    save('Tree'+str(k))
# Coordinate marker to check FBX handedness
B(3,2,5,.2,.2,.2,0);save('Axis')

# Block-cut coastlines and low grasslands
land=[];forest=[]
def island(x,z,kind,id,side):
    W,L,R,D=[(580,1000,0,0),(720,1560,820,44),(1620,3360,1500,60)][kind]
    strips=[];delta=20;rad=W/2
    for n in range(L//delta):
        dz=-L/2+delta*(n+.5);a=dz/(L*.5);q=a*math.pi+id*1.73
        width=rad*max(.1,1-abs(a)**2.55)**.45
        center=rad*(.09*sin(3*q)+.045*sin(q*7))
        left=round((center-width*(.92+.075*sin(q*4)+.041*cos(q*9)))/10)*10
        right=round((center+width*(.92+.09*sin(5*q)+.05*cos(q*11)))/10)*10
        coast=25+10*cos(q*6)
        strips.append((dz,left,right))
        B((right+left)*.5,2.75,dz,right-left,10.5,delta,16)
        margin=min(1,(1-abs(a))*11)
        if margin>.28:
            w=(right-left-coast*2)*margin
            if w>0:B((right+left)*.5,8.01,dz,w,.02,delta,13)
        land.append(dict(x=x+(left+right)/2,z=z+dz,w=right-left,d=delta,id=id))
    save('Land'+str(id));place('Land'+str(id),x,0,z)
    for n,(dz,l,r) in enumerate(strips):
        if abs(dz)>L*.425:continue
        for _ in range(int(W/120)):
            ax=random.uniform(l+65,r-65)
            if abs(ax)<(190 if kind==2 else 110) or random.random()<.45: continue
            B(ax,8.033,dz,random.randint(15,67),.012,19.8,random.choice([22,12,25]))
    save('Meadow'+str(id));place('Meadow'+str(id),x,0,z)
    if kind:
        B(0,8.23,0,D,.46,R,1 if kind==2 else 23)
        for t in (-1,1):
            B(t*(D/2-2),8.5,0,.7,.08,R-8,4 if kind==2 else 15)
            for j in range(-4,5):B(j*4,8.5,t*(R/2-26),2,.08,23,4)
            for j in range(4):B(t*(8+j*2.4),8.5,R/2-83+j*2.5,3,.08,4,4)
            for j in range(-int(R/100),int(R/100)+1):B(t*(D/2+1),8.28,j*49,1.6,.56,2,5)
        for j in range(-int(R/80)+1,int(R/80)):B(0,8.5,j*40,1.2,.08,18,4)
        for j in range(-10,11):B(-40,8.12,j*6,20,.24,5.93,2)
        if kind==2:
            B(-80,8.1,0,94,.2,644,23)
            for t in [-1,1]:
                B(-60,8.22,t*300,82,.12,24,2)
                B(-60,8.295,t*300,82,.03,1.1,5)
        for dz in ([-690,0,690] if kind==2 else [0]):
            B(31,8.07,dz,13,.14,14,1)
            for j in [-1,1]:B(31,8.16,dz+j*6,13,.04,.22,5)
        for end in [-1,1]:
            for j in [-1,1]:
                B(j*12,8.53,end*(R/2-54),5,.06,1.4,4)
                for k in range(8):
                    B(j*(D/2+4),8.42,end*(R/2-20-k*9),1,.9,1,6 if k<3 else 4)
        save('Strip'+str(id));place('Strip'+str(id),x,0,z)
        place('Depot',x-48,8,z)
        for dz in ([-242,-150,126,218] if kind==2 else [110]):
            place('Hangar'+side,x-(99 if kind==2 else 70),8,z+dz,1 if kind==2 else .7)
        place('Tower'+side,x-76,8,z-78,1 if kind==2 else .52)
    else:
        B(0,8.025,0,65,.05,420,22)
        for t in [-1,1]:
            for j in [-1,1]:B(24*t,8.21,j*198,3,.42,4,5)
        save('Clearing'+str(id));place('Clearing'+str(id),x,0,z)
    for dz in ([-690,0,690] if kind==2 else [0]):place('Pump',x+39,8,z+dz)
    count=0
    for group in range([19,43,98][kind]):
        n=random.randrange(5,len(strips)-5);dz,l,r=strips[n]
        ax=random.uniform(l+45,r-45)
        for k in range(random.randint(6,15)):
            tx=round(random.gauss(ax,34));tz=round(random.gauss(dz,39));ind=int((tz+L/2)/delta)
            if ind<4 or ind>=len(strips)-4:continue
            _,l,r=strips[ind]
            if tx<l+52 or tx>r-52:continue
            if abs(tx)<[76,126,174][kind] and abs(tz)<[295,535,900][kind]:continue
            if abs(tx)<47:continue
            key=(round((tx+x)/9),round((tz+z)/9))
            if key in occupied:continue
            occupied.add(key)
            place('Tree'+str(random.randrange(3)),x+tx,8,z+tz,round(random.uniform(.58,1.54),2));count+=1
    print(id,'area',sum((r-l)*20 for a,l,r in strips),'trees',count)
occupied=set()
island(0,0,2,0,'Blue')
island(0,14000,2,1,'Red')
for j in range(4):island([-1190,1190][j%2],4080 if j<2 else 9920,1,2+j,'Blue' if j<2 else 'Red')
for j,x in enumerate([-3300,-1100,1100,3300]):island(x,7000,0,j+6,'')
with open(out/'world.json','w') as o:json.dump(dict(items=placements,ground=land),o)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(out/'Archipelago.fbx'),object_types={'MESH'},bake_space_transform=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False)
# Linked geometry for editing the full map in Blender
for obj in models.values():obj.hide_set(True);obj.hide_render=True
for p in placements:
    obj=models[p['name']].copy();scene.collection.objects.link(obj);obj.hide_set(False);obj.hide_render=False
    obj.location=(-p['x'],-p['z'],p['y']);obj.scale=(p['s'],)*3
for part,x,y,z in [('Aviator',0,0,0),('Arm',-.4,1.31,0),('Arm',.4,1.31,0),('Boot',-.16,.7,0),('Boot',.16,.7,0)]:
    ob=models[part].copy();scene.collection.objects.link(ob);ob.hide_set(False);ob.hide_render=False;ob.location=(-35-x,-z,8+y)
B(0,-1,7000,36000,2,36000,17);save('Sea')
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        a=area.spaces.active;a.clip_end=80000;a.clip_start=.2;a.region_3d.view_distance=16500;a.region_3d.view_location=(0,-7000,0);a.shading.color_type='MATERIAL';a.overlay.show_overlays=False
bpy.ops.object.select_all(action='DESELECT')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Archipelago.blend'))


