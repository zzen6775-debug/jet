import bpy, math, random
from pathlib import Path
bpy.ops.wm.read_factory_settings(use_empty=True)
out=Path(__file__).parent
V=[];F=[];C=[];models={};mats={}
def box(x,y,z,w,h,d,c):
    i=len(V)
    for a,b,g in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]:
        V.append((-(x+a*w*.5),-(z+g*d*.5),y+b*h*.5))
    for face in [(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]:
        F.append([i+n for n in face]);C.append(c)
def finish(name):
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(V,[],F);mesh.update()
    slots=list(dict.fromkeys(C))
    for s in slots:
        if s not in mats:
            m=bpy.data.materials.new("V"+s);m.use_nodes=True
            m.diffuse_color=[(int(s[i:i+2],16)/255)**2.2 for i in (0,2,4)]+[1]
            m.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=m.diffuse_color
            mats[s]=m
        mesh.materials.append(mats[s])
    for p,c in zip(mesh.polygons,C):p.material_index=slots.index(c)
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj);models[name]=obj
    V.clear();F.clear();C.clear()
ink,navy,grey,light,snow,teal,mint,orange,gold,red,lemon='102339 243956 48617A 97B3BB FFF1CF 007E8D 44F3D2 FF5829 FFB62C DC294B FFF493'.split()
# Pixel letters face the runway
font={'S':'1111 1000 1111 0001 1111','H':'1001 1001 1111 1001 1001','O':'1111 1001 1001 1001 1111','P':'1111 1001 1111 1000 1000','L':'1000 1000 1000 1000 1111','U':'1001 1001 1001 1001 1111','C':'1111 1000 1000 1000 1111','K':'1001 1010 1100 1010 1001'}
for j,(title,main,accent) in enumerate([('SHOP',teal,mint),('LUCK',red,gold)]):
    box(4,2.65,0,8.8,5.3,15,navy)
    box(2,.1,0,13.5,.2,16,grey)
    for s in [-1,1]:
        box(2,.21,s*7.72,13.5,.035,.18,accent)
        box(4,3,s*7.54,8.6,4.8,.12,main)
        for n in range(7):box(1+n*1.1,2.3,7.65*s,.8,3.2,.14,navy)
        for x in [-3.9,-.7]:
            box(x,2.86,6.95*s,.45,5.65,.47,light)
            box(x,1,6.95*s,.57,1.6,.6,main)
            for y in [1.12,1.6]:box(x,y,6.95*s,.59,.18,.62,accent)
    box(-.49,2.8,0,.29,4.22,12.8,ink)
    for n in range(-4,5):
        z=n*1.32
        box(-.74,3,z,.28,3.8,1.18,navy)
        for k in range(2,5):
            box(-1,k-.3,z,.9,.11,1.25,light)
            for v in (-1,0,1):
                c=[(orange,gold,teal),(red,orange,lemon)][j][(n+k+v)%3]
                box(-1.09,k,z+v*.32,.37,.47-j*.25,.25,c)
                box(-1.29,k,z+v*.32,.05,.085,.25,snow)
    box(-1.04,.94,0,1.38,1.44,12.2,main)
    box(-1.11,1.68,0,1.65,.19,12.7,snow)
    for z in range(-5,6):
        box(-1.77,.88,z,.1,.92,.87,navy)
        box(-1.86,.98,z,.1,.095,.65,accent)
    box(-1.33,1.97,-3,.75,.5,.92,ink);box(-1.73,2,-3,.08,.32,.64,mint)
    for y,w,h,c in [(5.5,14,.45,ink),(5.79,14.3,.17,snow),(6.26,14.2,.8,main),(6.79,14.4,.24,accent),(7,13.8,.2,ink)]:
        box(2,y,0,w,h,16,c)
    for n in range(-8,9):box(-5.14,6.25,n*.9,.18,.64,.76,main if n%2 else snow)
    for s in [-1,1]:
        box(6,7.6,s*4,2.8,1.32,3.5,light)
        for i in range(6):box(4.57,7.2+i*.15,s*4,.1,.09,3,ink)
        box(-2.5,5.24,4*s,2,.13,2,snow)
    box(-2,8.55,0,.8,3.9,13.4,ink)
    for s in [-1,1]:
        box(-2.47,8.55+s*1.77,0,.2,.18,13,main)
        for n in range(-2,3):box(-2.55,8.55+n*.62,s*6,.25,.29,.29,accent)
    for n,ch in enumerate(title):
        for r,row in enumerate(font[ch].split()):
            for k,bit in enumerate(row):
                if bit=='1':box(-2.55,8.58+(.49*(2-r)),(9-n*5-k)*.53,.34,.5,.54,accent)
    finish(title)
# Armory markings, safety posts, ventilation, utility boxes
for s in [-1,1]:
    for y in [1.1,4.9]:
        box(.96,y,5.6*s,.5,.22,.55,gold)
    for z in [7.1,10.1]:
        box(2,.91,z*s,.38,1.53,.38,ink)
        for y in [.87,1.37]:box(2,y,z*s,.42,.22,.42,orange)
    for n in range(10):
        box(6+n*1.15,.26,5.1*s,.7,.05,.7,gold)
    box(10.6,.264,7.4*s,9,.05,.13,snow)
    for z in [6.5,8,9.5,11]:
        box(.5,5.9,z*s,.8,.21,1.1,lemon)
    for x in [4,14]:box(x,.266,0,.25,.04,9.6,snow)
    for n in range(6):box(5+n*1.6,.27,s*(1.4+n*.24),.75,.035,.42,gold)
finish("Apron")
# Retracting tricycle gear with block tread and hydraulic details
for x,z in [(0,3.32),(-1.47,-1.58),(1.47,-1.58)]:
    box(x,-.81,z,.17,1.08,.18,light);box(x,-.82,z,.23,.36,.25,navy)
    box(x,-1,z,.21,.08,.22,gold)
    for s in [-1,1]:
        box(x+s*.13,-1.33,z,.19,.6,.39,ink);box(x+s*.13,-1.33,z,.19,.4,.62,ink)
        box(x+s*.24,-1.33,z,.05,.27,.27,light);box(x+s*.27,-1.33,z,.04,.135,.135,grey)
finish("Undercarriage")
# Flight pack, helmet vent and embroidered wings
box(0,1.62,-.294,.47,.14,.03,navy);box(0,1.62,-.315,.18,.07,.02,orange)
box(0,1.25,-.33,.28,.09,.08,light);box(0,.86,-.346,.33,.095,.057,ink)
for s in [-1,1]:
    box(.132*s,1.615,-.313,.055,.05,.02,snow)
    for n in range(3):box((.05+n*.04)*s,1.055+n*.022,-.372,.047,.082-n*.012,.02,snow)
    box(.221*s,.917,-.267,.086,.2,.18,teal)
box(0,1.03,-.38,.068,.097,.037,gold)
box(-.226,1.32,-.245,.038,.38,.045,navy)
box(-.226,1.509,-.245,.048,.058,.05,orange)
finish('Pack')
# Runway verge lights and markings
for s in [-1,1]:
    for side in [-1,1]:
        for k in range(23):
            z=s*(k*32+16)
            box(side*29,8.56,z,.73,.16,1.1,ink)
            box(side*29,8.68,z,.53,.14,.8,mint if k<18 else orange)
        for k in range(6):
            box(side*(4+k*2.35),8.568,s*(590+k*2.7),2.3,.055,3.1,snow)
        for k in range(3):
            for a in range(4-k):
                box(side*(12+a*1.6),8.566,s*(494-k*74),1,.043,21,snow)
        for k in range(3):
            box(side*22,8.552,s*(110+k*4.5),2.1,.035,2.5,gold)
finish('Threshold')
# Airport service vehicles
for s in [-1,1]:
    for x in [-1.55,1.44]:
        box(x,.63,s*1.02,1,.84,.45,ink);box(x,.64,s*1.26,.47,.49,.05,light)
    box(1,1.89,s*.89,1.42,.68,.11,navy)
    box(1.2,1.96,s*.941,1.02,.39,.06,teal)
    box(-1,1.19,s*1.06,1.98,.22,.09,snow)
    box(2.46,1.09,s*.73,.13,.31,.44,lemon)
box(0,.94,0,4.8,.98,2.13,orange);box(.22,1.46,0,3.9,.32,2.04,gold)
box(1,1.95,0,1.6,.75,1.64,navy);box(1,2.38,0,1.95,.21,2.02,snow)
box(1,2.59,0,.8,.26,.4,orange);box(-1.17,1.87,0,1.7,.55,1.87,grey)
for i in range(6):box(-1.88+i*.26,2.17,0,.15,.09,1.4,ink)
finish('Tug')
# Ground crew wind indicator
box(0,5.5,0,.28,11,.28,light)
for n in range(6):box(0,.5+n*1.8,0,.29,.85,.29,orange)
box(0,11.3,0,.46,.42,.46,gold)
finish("Mast")
for k in range(7):
    h=1.75-k*.155
    box(k*.92+.46,-k*k*.023,0,.93,h,h,orange if k%2==0 else snow)
box(-.03,0,0,.12,1.4,1.4,ink)
finish("Sock")
box(3,2,5,.1,.1,.1,ink);finish('Compass')
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(out/'Coast.fbx'),object_types={'MESH'},bake_space_transform=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False)
for i,(k,obj) in enumerate(models.items()):
    obj.location=(0,i*24,0)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Coast.blend'))
