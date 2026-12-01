# -*- coding: utf-8 -*-
"""武将立绘高清立体增强 v2：LANCZOS 放大 2x + 非锐化蒙版 + 局部对比 + 边缘光。
稳定可控，不依赖 GPU 超分。输入用 _hero_orig_backup 的原始暗图，重新做亮度/对比/锐化。
"""
import numpy as np
from PIL import Image, ImageEnhance, ImageFilter, ImageOps
import os, glob

SRC = os.path.join(os.path.dirname(__file__), '_hero_orig_backup')
OUT = os.path.join(os.path.dirname(__file__), 'Assets', 'OrbPuzzle', 'SanguoArt')
SCALE = 2

def enhance(path):
    im = Image.open(path).convert('RGBA')
    w, h = im.size
    alpha = im.getchannel('A')
    rgb = im.convert('RGB')

    # 1) 高质量放大 2x
    rgb = rgb.resize((w*SCALE, h*SCALE), Image.LANCZOS)
    alpha = alpha.resize((w*SCALE, h*SCALE), Image.LANCZOS)

    arr = np.asarray(rgb).astype(np.float32)

    # 2) 暗部提亮（gamma <1），保留高光
    gamma = 0.62
    arr = 255.0 * np.power(arr/255.0, gamma)

    # 3) 局部对比增强（unsharp 模拟 CLAHE：原图 - 模糊 得到细节，按比例叠加）
    blur = np.asarray(rgb.filter(ImageFilter.GaussianBlur(6)).resize((w*SCALE,h*SCALE), Image.LANCZOS)).astype(np.float32)
    blur = 255.0*np.power(blur/255.0, gamma)
    detail = arr - blur
    arr = arr + detail*0.85                      # 细节增强
    arr = np.clip(arr, 0, 255)

    out = Image.fromarray(arr.astype(np.uint8), 'RGB')

    # 4) 非锐化蒙版（锐化轮廓，细节更清晰）
    out = out.filter(ImageFilter.UnsharpMask(radius=1.6, percent=140, threshold=3))

    # 5) 色彩微调：对比 + 饱和，让颜色更鲜亮立体
    out = ImageEnhance.Contrast(out).enhance(1.12)
    out = ImageEnhance.Color(out).enhance(1.18)

    # 6) 暖金边缘光：用 alpha 膨胀减去原 alpha 得到轮廓，叠加暖色描边
    a_arr = np.asarray(alpha).astype(np.float32)/255.0
    # 用 max filter 近似膨胀
    a_img = alpha
    dil = a_img.filter(ImageFilter.MaxFilter(5))
    d_arr = np.asarray(dil).astype(np.float32)/255.0
    rim = np.clip(d_arr - a_arr, 0, 1)[:, :, None]
    gold = np.array([255, 205, 120], dtype=np.float32)[None,None,:]
    base = np.asarray(out).astype(np.float32)
    base = base*(1-rim*0.75) + gold*rim*0.75
    out = Image.fromarray(np.clip(base,0,255).astype(np.uint8), 'RGB')

    result = out.convert('RGBA')
    result.putalpha(alpha)
    return result

def main():
    files = sorted(glob.glob(os.path.join(SRC, 'fb_*.png')))
    for f in files:
        name = os.path.basename(f)
        res = enhance(f)
        # 直接覆盖游戏实际加载的 fb_*.png
        res.save(os.path.join(OUT, name))
        # 同步 fb2_ 副本
        res.save(os.path.join(OUT, 'fb2_' + name))
    print('enhanced', len(files), 'heroes -> fb_*.png at', OUT)

if __name__ == '__main__':
    main()
