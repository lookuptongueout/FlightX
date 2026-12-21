from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
p=Path(__file__).resolve().parents[1]
N=1024
im=Image.new('RGB',(N,N),(7,18,35));d=ImageDraw.Draw(im)
for y in range(N):
 t=y/N;d.line((0,y,N,y),fill=(int(8+9*t),int(21+15*t),int(40+18*t)))
d.rounded_rectangle((45,45,979,979),radius=164,outline=(63,97,122),width=7)
# stylized original swept-wing independent graphic, legible at small KSL menu size
d.polygon([(512,115),(559,311),(815,491),(815,545),(624,503),(669,644),(575,612),(512,694),(449,612),(355,644),(400,503),(209,545),(209,491),(465,311)],fill=(188,209,222))
d.polygon([(512,115),(512,694),(449,612),(355,644),(400,503),(209,545),(209,491),(465,311)],fill=(228,241,247))
d.polygon([(512,178),(530,326),(512,390),(494,326)],fill=(32,111,143))
d.line((219,678,409,678),fill=(41,200,219),width=10);d.line((615,678,805,678),fill=(41,200,219),width=10)
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf',129)
d.text((512,825),'FLIGHTX',font=font,anchor='mm',fill=(236,245,249),stroke_width=0)
font2=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf',49)
im.resize((512,512),Image.Resampling.LANCZOS).save(p/'Source/Assets/Logo.png')
