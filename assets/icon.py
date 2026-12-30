from PIL import Image, ImageDraw
def art(n, square):
    k=4; N=n*k; im=Image.new("RGBA",(N,N),(0,0,0,0)); d=ImageDraw.Draw(im); u=N/100
    d.rounded_rectangle([0,0,N-1,N-1],0 if square else 20*u,fill=(35,38,42,255))
    for x,y,c,e in [(15,14,(250,248,241),(168,162,145)),(53,14,(250,248,241),(168,162,145)),(15,52,(250,248,241),(168,162,145)),(53,52,(212,71,27),(138,42,12))]:
        d.rounded_rectangle([x*u,(y+5)*u,(x+32)*u,(y+34)*u],7*u,fill=e); d.rounded_rectangle([x*u,y*u,(x+32)*u,(y+29)*u],7*u,fill=c)
    d.polygon([(64*u,58*u),(64*u,75*u),(77*u,66.5*u)],fill=(255,255,255))
    return im.resize((n,n),Image.LANCZOS)
art(180,True).convert("RGB").save("icon.png")
import io,struct
def frame(n):
    im=art(n,False)
    if n==256:
        b=io.BytesIO(); im.save(b,"PNG"); return b.getvalue()
    f=im.transpose(Image.FLIP_TOP_BOTTOM); r,g,bl,a=f.split(); row=(n+31)//32*4
    mask=b"".join(bytes(sum((a.getpixel((x*8+k,y))==0)<<(7-k) for k in range(8) if x*8+k<n) for x in range(row)) for y in range(n))
    px=Image.merge("RGBA",(bl,g,r,a)).tobytes()
    return struct.pack("<IiiHHIIiiII",40,n,n*2,1,32,0,len(px)+len(mask),0,0,0,0)+px+mask
s=[16,20,24,32,40,48,64,128,256]; fr=[frame(n) for n in s]; at=6+16*len(s); out=struct.pack("<3H",0,1,len(s))
for n,d in zip(s,fr): out+=struct.pack("<4B2H2I",n%256,n%256,0,0,1,32,len(d),at); at+=len(d)
open("app.ico","wb").write(out+b"".join(fr))
