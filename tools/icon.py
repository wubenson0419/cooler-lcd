# 從 icon.svg 畫出 app.ico：每個大小都用向量各畫一次，不是拿大圖縮小
import io
from PIL import Image
from playwright.sync_api import sync_playwright
svg=open('icon.svg',encoding='utf8').read(); S=[16,20,24,28,32,40,48,56,64,80,96,128,256]; out=[]
with sync_playwright() as pw:
    b=pw.chromium.launch(executable_path='/opt/pw-browsers/chromium-1243/chrome-linux64/chrome'); g=b.new_page()
    for n in S:
        g.set_viewport_size({'width':n,'height':n}); g.set_content('<style>html,body{margin:0;background:transparent}svg{display:block}</style>'+svg.replace('width="256" height="256"',f'width="{n}" height="{n}"'))
        out.append(Image.open(io.BytesIO(g.screenshot(omit_background=True))).convert('RGBA'))
    b.close()
# 自己寫 ico：32 位元點陣圖後面一定要接遮罩，少了有些地方會讀不了
import struct
head=struct.pack('<HHH',0,1,len(S)); off=6+16*len(S); body=b''
for n,im in zip(S,out):
    row=(n+31)//32*4; alpha=im.getchannel('A').load(); mask=bytearray(row*n)
    for y in range(n):
        for x in range(n):
            if alpha[x,n-1-y]==0: mask[y*row+x//8]|=0x80>>(x%8)
    dib=struct.pack('<IiiHHIIiiII',40,n,n*2,1,32,0,n*n*4+row*n,0,0,0,0)+im.transpose(Image.FLIP_TOP_BOTTOM).tobytes('raw','BGRA')+bytes(mask)
    head+=struct.pack('<BBBBHHII',n%256,n%256,0,0,1,32,len(dib),off); off+=len(dib); body+=dib
open('app.ico','wb').write(head+body)
