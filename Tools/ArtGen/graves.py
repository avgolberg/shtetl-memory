"""Close-ups of the stones with their Hebrew name below, and the 'compare' pictures (Semen's note above the name)."""
import os
from PIL import Image, ImageDraw
N="Assets/Resources/Story/Names/"; G="Assets/Sprites/Items/Graves/"; O="Assets/Sprites/Story/Graves/"; os.makedirs(O,exist_ok=True)
STONES=dict(deer=7,hands=8,squirrel=5,stork=4,bird=1,bear=12,lion=6,candles=2,pitcher=3)
note=Image.open("Assets/Resources/Story/Evidence/name_note.png").convert("RGB").crop((90,70,550,400))
for key,n in STONES.items():
    strip=Image.open(N+key+".png").convert("RGBA")
    im=Image.open(G+f"grave ({n}).png").convert("RGBA"); im=im.crop(im.getbbox()); im=im.resize((int(im.width*790/im.height),790),Image.LANCZOS)
    c=Image.new("RGBA",(1100,800),"#b9b290"); c.paste(im,((1100-im.width)//2,8),im); s=strip.resize((560,120),Image.LANCZOS); c.paste(s,(270,668),s); c.convert("RGB").save(O+key+".png")
    c=Image.new("RGB",(900,620),"#c9b892"); nn=note.resize((500,359),Image.LANCZOS); c.paste(nn,(200,20)); s=strip.resize((840,180),Image.LANCZOS); c.paste(s,(30,420),s); c.save(O+key+"_compare.png")
