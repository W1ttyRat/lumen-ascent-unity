# Puts pictures side by side, half size, to compare looks at a glance: sheet.py out.png a.png b.png ...
import sys; from PIL import Image
im=[Image.open(p).convert('RGB') for p in sys.argv[2:]]; w,h=960,540; n=2 if len(im)>1 else 1; s=Image.new('RGB',(w*n,h*((len(im)+n-1)//n)))
for i,x in enumerate(im): s.paste(x.resize((w,h)),(i%n*w,i//n*h))
s.save(sys.argv[1])
