import bpy, json, math, os, sys
from mathutils import Matrix
OUT=r"D:\jet\ArtSource\NewMaps\minimap_work"
ARCH=r"D:\jet\Assets\Islands\Archipelago.fbx"
MINX,MAXX=-2750.0,2750.0
MINZ,MAXZ=2250.0,11750.0
W,H=660,1140

def build(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    imported={}
    def imp(path):
        before=set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=path)
        for o in set(bpy.data.objects)-before:
            base=o.name.split('.')[0]
            imported.setdefault(base,o)
    imp(ARCH)
    fbx=ARCH
    if name!='Archipelago':
        fbx=r"D:\jet\Assets\Islands\%s.fbx"%name
        imp(fbx)
    jpath=r"D:\jet\Assets\Islands\%s.json"%("world" if name=="Archipelago" else name)
    with open(jpath,'r',encoding='utf-8') as f: data=json.load(f)
    items=data["items"]
    placed=0;missing=set()
    for it in items:
        nm=it["name"]
        if nm in ("StripBlue","StripRed"): key="Strip2"
        elif nm in ("Depot","Pump") or nm.startswith("Hangar") or nm.startswith("Tower") or nm.startswith("Tree"):
            key=nm
        else:
            key=nm
        tpl=imported.get(key) or imported.get(key.rstrip('0123456789'))
        if not tpl:
            missing.add(nm);continue
        new=tpl.copy(); new.data=tpl.data; scene.collection.objects.link(new)
        new.parent=None
        new.matrix_world=Matrix.Translation((-it["x"],-it["z"],it.get("y",0.0))) @ tpl.matrix_world
        new.scale=tpl.scale*float(it.get("s",1.0))
        new.hide_render=False;new.hide_viewport=False
        if name=="Archipelago":
            if nm.startswith("Land") or nm.startswith("Meadow") or nm.startswith("Clearing") or nm.startswith("Tree"):
                S=Matrix.Translation((0.0,-7000.0,0.0)) @ Matrix.Diagonal((0.5,0.5,1.0,1.0)) @ Matrix.Translation((0.0,7000.0,0.0))
                new.matrix_world=S @ new.matrix_world
            elif nm=="Depot" or nm.startswith("Hangar") or nm.startswith("Tower") or nm=="Pump" or nm.startswith("Strip"):
                oldanchors=[(-3300,7000),(-1100,7000),(1100,7000),(3300,7000),(-1190,4080),(1190,4080),(-1190,9920),(1190,9920),(0,0),(0,14000)]
                old=(it["x"],it["z"])
                anchor=min(oldanchors,key=lambda a:(old[0]-a[0])**2+(old[1]-a[1])**2)
                nx=anchor[0]*0.5+(old[0]-anchor[0])
                nz=7000.0+(anchor[1]-7000.0)*0.5+(old[1]-anchor[1])
                new.matrix_world=Matrix.Translation((-nx,-nz,it.get("y",0.0))) @ tpl.matrix_world
                new.scale=tpl.scale*float(it.get("s",1.0))
        placed+=1
    for o in set(imported.values()):
        o.hide_render=True;o.hide_viewport=True
    print("MINIMAP",name,"placed",placed,"items",len(items),"missing",sorted(missing)[:12])
    # setup world
    world=bpy.data.worlds.new("MiniWorld");scene.world=world;world.use_nodes=False;world.color=(0.008,0.035,0.065)
    scene.render.film_transparent=True
    scene.render.engine='BLENDER_WORKBENCH'
    sh=scene.display.shading
    sh.light='STUDIO';sh.color_type='MATERIAL';sh.show_shadows=False;sh.show_cavity=True;sh.show_specular_highlight=True
    sh.show_object_outline=False;sh.show_xray=False
    scene.display.render_aa='8'
    try: scene.view_settings.view_transform='Standard';scene.view_settings.look='None';scene.view_settings.exposure=0;scene.view_settings.gamma=1
    except Exception as e: print("viewerr",e)
    # camera
    camdata=bpy.data.cameras.new("MiniCam");camdata.type='ORTHO';camdata.ortho_scale=MAXZ-MINZ;camdata.sensor_fit='VERTICAL';camdata.clip_start=1.0;camdata.clip_end=20000.0
    camo=bpy.data.objects.new("MiniCam",camdata);scene.collection.objects.link(camo);scene.camera=camo
    camo.location=(0.0,-7000.0,3000.0);camo.rotation_euler=(0.0,0.0,math.pi)
    scene.render.resolution_x=W;scene.render.resolution_y=H;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA';scene.render.image_settings.color_depth='8'
    os.makedirs(OUT,exist_ok=True)
    scene.render.filepath=os.path.join(OUT,"minimap_%s.png"%name.lower())
    bpy.ops.render.render(write_still=True)
    print("MINIMAP_WROTE",scene.render.filepath)

for n in ["Archipelago","Mountain","City"]:
    build(n)