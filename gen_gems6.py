# -*- coding: utf-8 -*-
"""生成立体感更强、六色更分明的新珠子 gem6_*.png。
去掉原 gem5 的灰色高光点 -> 改白色高光；球面径向光照 + 边缘内发光 + 符号浮雕。
"""
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import os

OUT = os.path.join(os.path.dirname(__file__), 'Assets', 'OrbPuzzle', 'HistoryArt')
S = 512            # 超采样分辨率（更高清）
C = S / 2.0
R = S * 0.465      # 球半径

# 六色：火烈红 水宝蓝 木翠绿 金亮黄 土蓝紫 心浅樱粉（粉刻意做浅，同烈红拉开，唔会混淆）
COLORS = {
    'fire':  (255, 46, 36),
    'water': (16, 112, 255),
    'wood':  (18, 205, 78),
    'light': (255, 190, 12),
    'dark':  (128, 46, 226),
    'heart': (255, 162, 200),
}

def make_sphere(col):
    base = np.array(col, dtype=np.float32)
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    dx, dy = xx - C, yy - C
    dist = np.sqrt(dx*dx + dy*dy)
    nz = np.sqrt(np.clip(1.0 - (dist/R)**2, 0, 1))   # 半球法线 Z

    # 光源在左上
    lx, ly, lz = -0.42, -0.52, 0.74
    nx = dx / R; ny = dy / R
    diff = np.clip(nx*lx + ny*ly + nz*lz, 0, 1)

    # 球面亮度：环境 + 漫反射 + 顶部提亮，边缘压暗做体积感
    lum = 0.52 + 0.62*diff + 0.10*nz
    edge = np.clip((R - dist) / (R*0.22), 0, 1)      # 边缘暗角
    lum *= (0.72 + 0.28*edge)

    rgb = np.clip(base[None,None,:] * lum[:,:,None], 0, 255)

    # 白色镜面高光（柔和高光斑，位于左上）——替代原来的灰点
    hx, hy = C - R*0.34, C - R*0.42
    hs = R*0.30
    spec = np.exp(-(((xx-hx)**2 + (yy-hy)**2) / (2*hs*hs))) * nz
    spec = np.clip(spec, 0, 1) * 0.92
    rgb = rgb*(1-spec[:,:,None]) + 255*spec[:,:,None]

    # 底部环境反光（微弱提亮下缘，增加玻璃/宝石感）
    by, bs = C + R*0.70, R*0.5
    bounce = np.exp(-(((yy-by)**2)/(2*bs*bs))) * np.clip(1-dist/R,0,1) * 0.20
    rgb = rgb + base[None,None,:]*bounce[:,:,None]

    alpha = np.clip((R - dist) / 2.0, 0, 1) * 255
    out = np.dstack([np.clip(rgb,0,255), alpha]).astype(np.uint8)
    return Image.fromarray(out, 'RGBA')

def symbol_draw(kind, col):
    """返回 (亮色, 暗色) 用于浮雕符号：符号用高对比的奶白面 + 深棕描边，泛光后仍清楚。"""
    if kind == 'heart':
        # 心形珠底色已做浅樱粉，奶白符号会冇对比；改用深玫红亮面 + 更深描边，清楚又衬色。
        return (224, 72, 132), (112, 24, 64)
    light = (255, 250, 235)
    dark  = (70, 30, 26)
    return light, dark

def draw_symbol(im, kind, col):
    d = ImageDraw.Draw(im)
    light, dark = symbol_draw(kind, col)
    cx = cy = C
    s = S
    # 浮雕：先画深色底（下偏移），再画亮色面，再补一道白色高光边
    def poly_shape(draw, fill, off=(0,0), scale=1.0):
        ox, oy = off
        k = scale
        def P(pts): return [(cx+(x-cx)*k+ox, cy+(y-cy)*k+oy) for x,y in pts]
        if kind == 'fire':   # 火焰水滴
            draw.polygon(P([(cx,cy-118),(cx+52,cy-30),(cx+60,cy+55),(cx+30,cy+100),
                            (cx-30,cy+100),(cx-60,cy+55),(cx-52,cy-30)]), fill=fill)
        elif kind == 'water':  # 水滴
            draw.polygon(P([(cx,cy-120),(cx+64,cy+10),(cx+52,cy+70),(cx,cy+108),
                            (cx-52,cy+70),(cx-64,cy+10)]), fill=fill)
        elif kind == 'wood':   # 叶片
            draw.polygon(P([(cx,cy-120),(cx+58,cy-10),(cx,cy+118),(cx-58,cy-10)]), fill=fill)
        elif kind == 'light':  # 太阳圆盘 + 光芒
            import math
            rr = 70
            draw.ellipse([cx-rr+ox,cy-rr+oy,cx+rr+ox,cy+rr+oy], fill=fill)
            for a in range(0,360,45):
                ang=math.radians(a)
                x1,y1=cx+math.cos(ang)*(rr+12),cy+math.sin(ang)*(rr+12)
                x2,y2=cx+math.cos(ang)*(rr+40),cy+math.sin(ang)*(rr+40)
                draw.line([(x1+ox,y1+oy),(x2+ox,y2+oy)], fill=fill, width=int(14*k))
        elif kind == 'dark':   # 山峰（三角）：与火焰明显不同
            draw.polygon(P([(cx,cy-112),(cx+88,cy+92),(cx-88,cy+92)]), fill=fill)
        elif kind == 'heart':  # 心形
            pts=[]
            for a in np.linspace(0, 2*np.pi, 120):
                x = 16*np.sin(a)**3
                y = 13*np.cos(a)-5*np.cos(2*a)-2*np.cos(3*a)-np.cos(4*a)
                pts.append((cx + x*5.2, cy - y*5.2 + 14))
            draw.polygon(pts, fill=fill)
    poly_shape(d, dark, off=(0,3), scale=1.16)   # 放大的深色描边（环绕）
    poly_shape(d, light, off=(0,0), scale=1.0)   # 奶白亮面
    # 顶部内高光，增加浮雕厚度
    poly_shape(d, (255,255,255,150), off=(-2,-3), scale=0.82)

def main():
    for name, col in COLORS.items():
        im = make_sphere(col)
        # 符号画在单独层再合成，避免破坏球面渐变
        sym = Image.new('RGBA', (S,S), (0,0,0,0))
        draw_symbol(sym, name, col)
        im = Image.alpha_composite(im, sym)
        # 缩到 320，LANCZOS 更锐利清晰
        im = im.resize((320,320), Image.LANCZOS)
        path = os.path.join(OUT, 'gem6_%s.png' % name)
        im.save(path)
        print('saved', path, os.path.getsize(path))

if __name__ == '__main__':
    main()
