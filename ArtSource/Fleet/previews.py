import bpy
from pathlib import Path
base=Path(__file__).parent
for i in [1,2,3,4,5]:
    ident='Jet0'+str(i)
    folder=Path('D:/jet/ArtSource') if i==1 else Path('D:/jet/ArtSource/Fleet')
    bpy.ops.wm.open_mainfile(filepath=str(folder/ident/(ident+'.blend')))
    s=bpy.context.scene
    for o in list(s.objects):
        if i<=2 and o.name.startswith(('Missile','Pylon')):o.hide_render=True
        if i==4 and o.name.startswith(('Missile','Pylon')):
            copy=o.copy();s.collection.objects.link(copy)
            copy.location.x+=2.4 if o.location.x>0 else -2.4
            copy.location.y-=.7
    if i>2:
        m=next(o for o in s.objects if o.name.startswith('Missile'))
        c=m.copy();s.collection.objects.link(c);c.location=(0,0,-1.16)
    s.render.film_transparent=True;s.render.resolution_x=840;s.render.resolution_y=560
    s.render.filepath=str(base/(ident+'.png'));bpy.ops.render.render(write_still=True)
