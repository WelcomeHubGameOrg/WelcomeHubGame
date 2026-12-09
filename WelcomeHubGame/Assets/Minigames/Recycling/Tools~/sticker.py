"""Turn white-background photos into die-cut 'sticker' PNGs (white border, transparent outside)."""
import sys, os, glob
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

CANVAS = 256      # output size (original 200 px photo is centred, unscaled)
THRESH = 14       # how far from white a pixel must be to count as the object
BORDER = 7        # sticker border in px

def make(src, dst):
    im = Image.open(src).convert("RGBA")
    bg = Image.new("RGBA", im.size, (255, 255, 255, 255))
    im = Image.alpha_composite(bg, im).convert("RGB")
    w, h = im.size
    canvas = Image.new("RGB", (CANVAS, CANVAS), (255, 255, 255))
    ox, oy = (CANVAS - w) // 2, (CANVAS - h) // 2
    canvas.paste(im, (ox, oy))
    a = np.asarray(canvas).astype(np.int16)
    diff = 255 - a.min(axis=2)
    near_white = diff < THRESH
    # background = near-white pixels connected to the canvas edge
    lab, _ = ndi.label(near_white)
    edge = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    fg = ~np.isin(lab, edge[edge != 0])
    fg = ndi.binary_opening(fg, iterations=1)
    lab, n = ndi.label(fg)
    if n > 1:  # drop specks
        sizes = ndi.sum(fg, lab, range(1, n + 1))
        keep = [i + 1 for i, s in enumerate(sizes) if s >= max(40, 0.01 * sizes.max())]
        fg = np.isin(lab, keep)
    fg = ndi.binary_fill_holes(fg)
    yy, xx = np.ogrid[-BORDER:BORDER + 1, -BORDER:BORDER + 1]
    disk = xx * xx + yy * yy <= BORDER * BORDER
    big = ndi.binary_dilation(fg, structure=disk)
    big = ndi.binary_fill_holes(big)
    soft = ndi.gaussian_filter(big.astype(np.float32), 1.6)
    alpha = np.clip((soft - 0.5) * 4.0 + 0.5, 0, 1)
    out = np.dstack([a.astype(np.uint8), (alpha * 255).astype(np.uint8)])
    ys, xs = np.where(alpha > 0.02)   # crop to the sticker so it fills its slot in the game
    m = 2
    y0, y1 = max(ys.min() - m, 0), min(ys.max() + m + 1, CANVAS)
    x0, x1 = max(xs.min() - m, 0), min(xs.max() + m + 1, CANVAS)
    Image.fromarray(out[y0:y1, x0:x1], "RGBA").save(dst, optimize=True)
    return big.mean(), bool(big[0].any() or big[-1].any() or big[:, 0].any() or big[:, -1].any())

if __name__ == "__main__":
    src_dir, dst_dir = sys.argv[1], sys.argv[2]
    os.makedirs(dst_dir, exist_ok=True)
    for p in sorted(glob.glob(os.path.join(src_dir, "*.png"))):
        cover, touches = make(p, os.path.join(dst_dir, os.path.basename(p)))
        print(f"{os.path.basename(p):28s} cover={cover:.2f} touchesEdge={touches}")
