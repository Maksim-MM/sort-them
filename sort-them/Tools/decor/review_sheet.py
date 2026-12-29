import sys, os
from PIL import Image, ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); D=os.path.join(H,'out','review'); out=sys.argv[1]; N=sys.argv[2].split(','); S=320; C=2
im=Image.new('RGB',(S*3*C,(S+2)*((len(N)+C-1)//C))); d=ImageDraw.Draw(im)
for i,n in enumerate(N):
    for k in range(3): im.paste(Image.open(os.path.join(D,'%s_%d.jpg'%(n,k))).resize((S,S)),((i%C*3+k)*S,i//C*(S+2)))
    d.text((i%C*3*S+6,i//C*(S+2)+4),n,fill=(255,255,0))
im.save(out,quality=88)
