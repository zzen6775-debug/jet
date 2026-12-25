# Compose orthographic Workbench renders (from make_minimaps_blender.py) into
# opaque, tinted minimap textures used by Assets/Flight/Minimap.cs.
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance
from pathlib import Path
src=Path(r"D:\jet\ArtSource\NewMaps\minimap_work")
out=Path(r"D:\jet\Assets\Flight\Resources\Maps")
out.mkdir(parents=True,exist_ok=True)
W,H=660,1140
for name in ["archipelago","mountain","city"]:
    raw=Image.open(src/f"minimap_{name}.png").convert("RGBA")
    rgb=ImageEnhance.Brightness(raw.convert("RGB")).enhance(1.08)
    rgb=ImageEnhance.Contrast(rgb).enhance(1.04)
    im=rgb.convert("RGBA");im.putalpha(raw.getchannel("A"))
    top=(9,30,48);bot=(10,53,76)
    sea=Image.new("RGB",(W,H));px=sea.load()
    for y in range(H):
        t=y/(H-1)
        c=tuple(int(top[k]+(bot[k]-top[k])*t) for k in range(3))
        for x in range(W):px[x,y]=c
    sea=sea.convert("RGBA")
    grid=Image.new("RGBA",(W,H),(0,0,0,0));gd=ImageDraw.Draw(grid)
    for i in range(1,10):
        xx=round(W*i/10);yy=round(H*i/10)
        gd.line([(xx,0),(xx,H)],fill=(160,220,240,14),width=1)
        gd.line([(0,yy),(W,yy)],fill=(160,220,240,14),width=1)
    sea=Image.alpha_composite(sea,grid)
    alpha=im.getchannel("A")
    halo=alpha.filter(ImageFilter.MaxFilter(21)).filter(ImageFilter.GaussianBlur(8))
    glow=Image.new("RGBA",(W,H),(70,170,200,0));glow.putalpha(halo.point(lambda v:int(v*.16)))
    sea=Image.alpha_composite(sea,glow)
    Image.alpha_composite(sea,im).convert("RGB").save(out/f"minimap_{name}.png",optimize=True)
    print("wrote minimap_%s.png"%name)
# self marker: gold paper-plane arrow, pointing up
S=160
arrow=Image.new("RGBA",(S,S),(0,0,0,0));d=ImageDraw.Draw(arrow)
poly=[(80,12),(146,146),(80,113),(14,146)]
d.polygon(poly,fill=(255,205,91,255))
d.line(poly+[poly[0]],fill=(8,23,42,255),width=15,joint="curve")
d.line([(80,30),(80,96)],fill=(255,244,207,150),width=5)
arrow.resize((40,40),Image.Resampling.LANCZOS).save(out/"minimap_self.png")
print("wrote minimap_self.png")