"""Dialogue portraits: the character kit's own preview art on a soft background of the character's place."""
import os
from PIL import Image, ImageDraw, ImageFilter
from collections import deque
R="Assets/Sprites/Characters Assets/EasyChara Paid/Casual Collection/"; O="Assets/Sprites/Story/Portraits/"
os.makedirs(O, exist_ok=True)
W="Assets/Sprites/Story/World/"; H="Assets/Sprites/Interiors/House of Culture/Art/"
def cut(sheet, box):
    im=Image.open(R+sheet).convert("RGB").crop(box); w,h=im.size
    m=Image.new("RGB",(w+2,h+2),(255,255,255)); m.paste(im,(1,1)); ImageDraw.floodfill(m,(0,0),(255,0,255),thresh=36)
    a=Image.new("L",im.size,255); pm=m.load(); pa=a.load()
    for y in range(h):
        for x in range(w):
            if pm[x+1,y+1]==(255,0,255): pa[x,y]=0
    a=a.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(.7)); im=im.convert("RGBA"); im.putalpha(a); return im.crop(a.getbbox())
def make(name, sheet, box, bg, bbox, frac=.8):
    c=cut(sheet, box); H_=1070; k=H_*1.28/c.height; c=c.resize((int(c.width*k),int(c.height*k)),Image.LANCZOS)
    if c.width>980: k=980/c.width; c=c.resize((980,int(c.height*k)),Image.LANCZOS)
    b=Image.open(bg).convert("RGB").crop(bbox).resize((1024,1070)).filter(ImageFilter.GaussianBlur(10))
    b.paste(c,((1024-c.width)//2,70),c); b.resize((512,535),Image.LANCZOS).save(O+name+".png")
G="GrownUp/GrownUp - Preview.png"; E_="Elder/Elder - Preview.png"
s=2491/900  # preview scale used when reading the sheet
def gb(x0,y0,x1,y1): return tuple(int(v*s) for v in (x0,y0,x1,y1))
make("semen",E_,(500,540,1330,1760),W+"cemetery_gate.png",(40,150,740,560)) if False else None
jobs=[("oksana",G,gb(630,42,712,156),H+"C2_hall_west.png",(300,860,1300,1500)),
 ("pavlo",G,gb(35,42,118,156),"Assets/Sprites/Story/World/college_facade.png",(300,820,900,1200)),
 ("professor",G,gb(28,212,126,336),W+"college_interior.png",(380,300,1100,1100)),
 ("zina",G,gb(480,212,564,336),W+"stall_antiques.png",(60,170,700,560)),
 ("nadiia",E_,(1880,540,2720,1760),W+"library_interior.png",(460,400,1300,1300))]
for j in jobs: make(*j)
c=cut(E_,(540,540,1300,1760)); b=Image.new("RGB",(1024,1070),"#b9c4b4"); d=ImageDraw.Draw(b); d.rectangle((0,760,1024,1070),fill="#7b7a62"); d.ellipse((620,240,1000,900),fill="#8f8a7c"); d.rectangle((620,570,1000,900),fill="#8f8a7c"); d.ellipse((-200,-80,330,500),fill="#4b7a2c")
b=b.filter(ImageFilter.GaussianBlur(9)); k=1070*1.28/c.height; c=c.resize((int(c.width*k),int(c.height*k)),Image.LANCZOS); b.paste(c,((1024-c.width)//2,70),c); b.resize((512,535),Image.LANCZOS).save(O+"semen.png")
