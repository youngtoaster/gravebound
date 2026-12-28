import os
import numpy as np
from PIL import Image

ROOT = r"c:\Users\Tysci\OneDrive\Documents\GOOGLE AI APPS\Gravebound\Assets\Cutscene"
ART = r"C:\Users\Tysci\.gemini\antigravity\brain\bff3316a-003e-47a7-8d5c-25343830412b"
os.makedirs(ROOT, exist_ok=True)

def key_out_magenta(im_rgba):
    arr = np.array(im_rgba, dtype=np.float32)
    r, g, b = arr[..., 0], arr[..., 1], arr[..., 2]
    ms = np.minimum(r, b) - g
    is_bg = (r > 165) & (b > 165) & (g < 120) & (ms > 72)
    is_fringe = (~is_bg) & (r > 105) & (b > 105) & (g < 135) & (ms > 38)
    alpha = np.where(is_bg, 0.0, 255.0)
    arr[..., 0] = np.where(is_fringe, np.minimum(r, g + 20), r)
    arr[..., 2] = np.where(is_fringe, np.minimum(b, g + 20), b)
    arr[..., 3] = np.where(is_fringe, np.clip(255.0 - (ms - 38.0) * 4.5, 0, 255), alpha)
    return Image.fromarray(arr.astype(np.uint8), mode="RGBA")

def trim_fit(im, tw, th, keep_left=False):
    bb = im.getbbox()
    if bb:
        im = im.crop(bb)
    sc = min(tw / im.width, th / im.height)
    nw, nh = max(1, int(round(im.width * sc))), max(1, int(round(im.height * sc)))
    rz = im.resize((nw, nh), Image.Resampling.LANCZOS)
    arr = np.array(rz)
    arr[..., 3] = np.where(arr[..., 3] >= 100, 255, 0)
    rz = Image.fromarray(arr, mode="RGBA")
    out = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    ox = 0 if keep_left else (tw - nw) // 2
    oy = (th - nh) // 2
    out.paste(rz, (ox, oy), rz)
    return out

# 1. Hellfire Portal Vortex (340x430)
portal = key_out_magenta(Image.open(os.path.join(ART, "portal_vortex_1798411174247.jpg")).convert("RGBA"))
trim_fit(portal, 340, 430).save(os.path.join(ROOT, "HellPortal.png"))

# 2. Demon Hands (Left = Open Talons, Right = Clenched Grabbing Fist)
arms = Image.open(os.path.join(ART, "demon_arms_1798411174070.jpg")).convert("RGBA")
w, h = arms.size
open_hand = key_out_magenta(arms.crop((0, 0, int(w * 0.50), h)))
grab_hand = key_out_magenta(arms.crop((int(w * 0.52), 0, w, h)))

# Crop open & grab cleanly keeping left-wrist anchor intact
open_fit = trim_fit(open_hand, 260, 150, keep_left=True)
grab_fit = trim_fit(grab_hand, 260, 150, keep_left=True)
open_fit.save(os.path.join(ROOT, "DemonHandOpen.png"))
grab_fit.save(os.path.join(ROOT, "DemonHandGrab.png"))

# 3. Seamless Muscular Forearm Segment (from open_hand left side, before shackle)
oh_bb = open_hand.getbbox()
oh_trim = open_hand.crop(oh_bb)
# Forearm portion is the leftmost 26% of width, middle 56% of height
seg = oh_trim.crop((0, int(oh_trim.height * 0.24), int(oh_trim.width * 0.26), int(oh_trim.height * 0.72)))
seg_fit = seg.resize((110, 68), Image.Resampling.LANCZOS)
sarr = np.array(seg_fit)
sarr[..., 3] = np.where(sarr[..., 3] >= 100, 255, 0)
Image.fromarray(sarr, mode="RGBA").save(os.path.join(ROOT, "DemonArmSegment.png"))

print("Saved HellPortal.png, DemonHandOpen.png, DemonHandGrab.png, DemonArmSegment.png")
