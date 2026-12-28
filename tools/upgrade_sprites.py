import os
import random
import numpy as np
from PIL import Image, ImageDraw

ROOT = r"c:\Users\Tysci\OneDrive\Documents\GOOGLE AI APPS\Gravebound"
ART_DIR = r"C:\Users\Tysci\.gemini\antigravity\brain\bff3316a-003e-47a7-8d5c-25343830412b"

SHEET_ITEMS = os.path.join(ART_DIR, "sheet_items_1798409169783.jpg")
SHEET_WORLD = os.path.join(ART_DIR, "sheet_world_npcs_1798409202987.jpg")
SHEET_ENEMIES = os.path.join(ART_DIR, "sheet_enemies_1798409166900.jpg")

def ensure(path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    return path

def key_out_magenta(im_rgba):
    """Remove pure #FF00FF JPEG-compressed background cleanly with anti-fringe despill."""
    arr = np.array(im_rgba, dtype=np.float32)
    r, g, b = arr[..., 0], arr[..., 1], arr[..., 2]

    # Magenta score: high R & B, low G
    magenta_strength = np.minimum(r, b) - g
    # Clear background definitively
    is_bg = (r > 165) & (b > 165) & (g < 120) & (magenta_strength > 75)
    # Soft edge band for JPEG chroma bleed
    is_fringe = (~is_bg) & (r > 110) & (b > 110) & (g < 135) & (magenta_strength > 42)

    alpha = np.where(is_bg, 0.0, 255.0)
    # Despill faint magenta fringe pixels by pulling R/B down toward neutral luminance
    arr[..., 0] = np.where(is_fringe, np.minimum(r, g + 25), r)
    arr[..., 2] = np.where(is_fringe, np.minimum(b, g + 25), b)
    arr[..., 3] = np.where(is_fringe, np.clip(255.0 - (magenta_strength - 42.0) * 4.5, 0, 255), alpha)

    return Image.fromarray(arr.astype(np.uint8), mode="RGBA")

def trim_and_fit(im, target_w, target_h, pad=1, align_bottom=False, fill_square=False):
    bbox = im.getbbox()
    if bbox:
        im = im.crop(bbox)
    if fill_square:
        return im.resize((target_w, target_h), Image.Resampling.LANCZOS)

    avail_w = max(1, target_w - pad * 2)
    avail_h = max(1, target_h - pad * 2)
    scale = min(avail_w / im.width, avail_h / im.height)
    nw = max(1, int(round(im.width * scale)))
    nh = max(1, int(round(im.height * scale)))
    resized = im.resize((nw, nh), Image.Resampling.LANCZOS)

    # Crisp alpha threshold for clean Terraria pixel-art silhouettes (no blurry edge haze)
    arr = np.array(resized)
    arr[..., 3] = np.where(arr[..., 3] >= 110, 255, 0)
    resized = Image.fromarray(arr, mode="RGBA")

    out = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    ox = (target_w - nw) // 2
    oy = (target_h - pad - nh) if align_bottom else (target_h - nh) // 2
    out.paste(resized, (ox, oy), resized)
    return out

def slice_cell(sheet, cols, rows, col, row, margin_frac=0.0):
    w, h = sheet.size
    cw, ch = w / cols, h / rows
    mx, my = cw * margin_frac, ch * margin_frac
    box = (int(col * cw + mx), int(row * ch + my), int((col + 1) * cw - mx), int((row + 1) * ch - my))
    return key_out_magenta(sheet.crop(box))

def save_multitile_3x3(spr, out_path):
    # Fit nicely onto 48x48, then slice into 3x3 grid of 16x16 with 2px gutters -> 52x52
    art = trim_and_fit(spr, 48, 48, pad=0, align_bottom=True)
    out = Image.new("RGBA", (52, 52), (0, 0, 0, 0))
    for cy in range(3):
        for cx in range(3):
            out.paste(art.crop((cx * 16, cy * 16, (cx + 1) * 16, (cy + 1) * 16)), (cx * 18, cy * 18))
    out.save(ensure(out_path))

def save_multitile_2x2(spr, out_path):
    art = trim_and_fit(spr, 32, 32, pad=0, align_bottom=True)
    out = Image.new("RGBA", (34, 34), (0, 0, 0, 0))
    for cy in range(2):
        for cx in range(2):
            out.paste(art.crop((cx * 16, cy * 16, (cx + 1) * 16, (cy + 1) * 16)), (cx * 18, cy * 18))
    out.save(ensure(out_path))

def save_npc_frames(spr, fw, fh, frame_count, out_path, mode="bob"):
    base = trim_and_fit(spr, fw, fh, pad=1, align_bottom=(mode != "float"))
    sheet = Image.new("RGBA", (fw, fh * frame_count), (0, 0, 0, 0))
    for f in range(frame_count):
        if mode == "bob":
            dy = -1 if f in (1, 3) else 0
        elif mode == "stride":
            dy = -2 if f == 1 else (0 if f in (0, 2) else -1)
        else:  # float
            dy = -2 if f == 1 else (2 if f == 3 else 0)
        sheet.paste(base, (0, f * fh + dy), base)
    sheet.save(ensure(out_path))

# --- 1. Slice & export high-detail items/buffs/tiles/NPCs ---
si = Image.open(SHEET_ITEMS).convert("RGBA")
item_map = [
    (0, 0, "Content/Items/SoulTetherBell.png", 32, 32, False),
    (1, 0, "Content/Items/LazarusIncense.png", 32, 32, False),
    (2, 0, "Content/Items/HellScrip.png", 26, 26, False),
    (3, 0, "Content/Items/BrimstoneChunk.png", 28, 28, False),
    (0, 1, "Content/Items/VaultLockpick.png", 32, 32, False),
    (1, 1, "Content/Items/BrimstoneInfusion.png", 30, 32, False),
    (2, 1, "Content/Items/ReviveTempleAltarItem.png", 32, 32, False),
    (3, 1, "Content/Items/BlackChapelAltarItem.png", 32, 32, False),
    (0, 2, "Content/Items/Armor/PrisonRagsHood.png", 28, 28, False),
    (1, 2, "Content/Items/Armor/PrisonRagsShirt.png", 30, 28, False),
    (2, 2, "Content/Items/Armor/PrisonRagsPants.png", 26, 28, False),
    (3, 2, "Content/Buffs/SpiritsHum.png", 32, 32, True),
]
for col, row, rel, tw, th, is_badge in item_map:
    cell = slice_cell(si, 4, 3, col, row)
    trim_and_fit(cell, tw, th, pad=(0 if is_badge else 1), fill_square=is_badge).save(ensure(os.path.join(ROOT, rel)))

sw = Image.open(SHEET_WORLD).convert("RGBA")
# Row 0
res_badge = slice_cell(sw, 3, 2, 0, 0)
trim_and_fit(res_badge, 32, 32, pad=0, fill_square=True).save(ensure(os.path.join(ROOT, "Content/Buffs/ResurrectionWeakness.png")))
vault_spr = slice_cell(sw, 3, 2, 1, 0)
save_multitile_2x2(vault_spr, os.path.join(ROOT, "Content/Tiles/ConfiscationVaultChest.png"))
revive_spr = slice_cell(sw, 3, 2, 2, 0)
save_multitile_3x3(revive_spr, os.path.join(ROOT, "Content/Tiles/ReviveTempleAltar.png"))

# Row 1
chapel_spr = slice_cell(sw, 3, 2, 0, 1)
save_multitile_3x3(chapel_spr, os.path.join(ROOT, "Content/Tiles/BlackChapelAltar.png"))
dw_spr = slice_cell(sw, 3, 2, 1, 1)
save_npc_frames(dw_spr, 40, 56, 4, os.path.join(ROOT, "Content/NPCs/DemonWardenNPC.png"), mode="bob")
# Crop Demon Warden head icon cleanly
dw_trim = dw_spr.crop(dw_spr.getbbox())
dw_head = dw_trim.crop((int(dw_trim.width * 0.2), 0, int(dw_trim.width * 0.8), int(dw_trim.height * 0.36)))
trim_and_fit(dw_head, 26, 26, pad=1).save(ensure(os.path.join(ROOT, "Content/NPCs/DemonWardenNPC_Head.png")))

boss_spr = slice_cell(sw, 3, 2, 2, 1)
save_npc_frames(boss_spr, 72, 96, 4, os.path.join(ROOT, "Content/NPCs/WardenOfThePit.png"), mode="stride")
boss_trim = boss_spr.crop(boss_spr.getbbox())
boss_head = boss_trim.crop((int(boss_trim.width * 0.2), 0, int(boss_trim.width * 0.8), int(boss_trim.height * 0.32)))
trim_and_fit(boss_head, 36, 36, pad=1).save(ensure(os.path.join(ROOT, "Content/NPCs/WardenOfThePit_Head_Boss.png")))

se = Image.open(SHEET_ENEMIES).convert("RGBA")
imp_spr = slice_cell(se, 2, 1, 0, 0)
save_npc_frames(imp_spr, 40, 48, 4, os.path.join(ROOT, "Content/NPCs/IronImpGuard.png"), mode="stride")
wraith_spr = slice_cell(se, 2, 1, 1, 0)
save_npc_frames(wraith_spr, 32, 48, 4, os.path.join(ROOT, "Content/NPCs/RitualWraith.png"), mode="float")

# --- 2. Rich shaded Brimstone Ore tile sheet (288x270, 16x15 grid of 16x16 with 2px gutters) ---
def make_rich_brimstone_ore():
    random.seed(42)
    im = Image.new("RGBA", (288, 270), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    rock_pal = [
        (22, 14, 16, 255),
        (42, 24, 24, 255),
        (68, 34, 30, 255),
        (98, 48, 38, 255),
    ]
    lava_dark = (182, 46, 12, 255)
    lava_mid = (242, 108, 22, 255)
    lava_hot = (255, 212, 78, 255)

    for r in range(15):
        for c in range(16):
            ox, oy = c * 18, r * 18
            # Textured multi-tone volcanic rock block
            for py in range(16):
                for px in range(16):
                    edge = (px == 0 or py == 0 or px == 15 or py == 15)
                    if edge:
                        col = rock_pal[0]
                    elif px == 1 or py == 1:
                        col = rock_pal[3] if (px + py) % 3 != 0 else rock_pal[2]
                    elif px >= 13 or py >= 13:
                        col = rock_pal[1]
                    else:
                        n = (px * 7 + py * 13 + r * 31 + c * 17) % 11
                        col = rock_pal[2] if n < 6 else (rock_pal[3] if n < 9 else rock_pal[1])
                    d.point((ox + px, oy + py), fill=col)

            # Organic glowing magma fissure veins per cell
            vx = ox + 3 + ((c * 5 + r * 3) % 5)
            vy = oy + 3 + ((r * 7 + c * 2) % 4)
            pts = [(vx, vy), (vx + 4, vy + 3), (vx + 8, vy + 2), (vx + 10, vy + 7)]
            for i in range(len(pts) - 1):
                x0, y0 = min(ox + 13, max(ox + 2, pts[i][0])), min(oy + 13, max(oy + 2, pts[i][1]))
                x1, y1 = min(ox + 13, max(ox + 2, pts[i + 1][0])), min(oy + 13, max(oy + 2, pts[i + 1][1]))
                d.line([(x0, y0), (x1, y1)], fill=lava_dark, width=3)
                d.line([(x0, y0), (x1, y1)], fill=lava_mid, width=1)
                d.point(((x0 + x1) // 2, (y0 + y1) // 2), fill=lava_hot)
    im.save(ensure(os.path.join(ROOT, "Content/Tiles/BrimstoneOre.png")))

make_rich_brimstone_ore()

# --- 3. Exact Terraria 1.4.4 fitting Burlap Prison Rags equipped armor sheets ---
# Palette rich-sampled to match the upgraded burlap hood/tunic/pants art
OUTLINE   = (38, 26, 18, 255)
B_DARK    = (86, 60, 38, 255)
B_MID     = (136, 98, 60, 255)
B_LIGHT   = (178, 134, 84, 255)
B_PATCH   = (114, 82, 52, 255)
VOID_FACE = (26, 18, 16, 210)
ROPE      = (166, 130, 82, 255)
IRON_D    = (48, 54, 64, 255)
IRON_M    = (88, 98, 114, 255)
IRON_L    = (142, 154, 170, 255)

# Head sheet: 40x1120 (20 frames of 40x56), exact Terraria head position & walk bob
def make_fitted_hood():
    sheet = Image.new("RGBA", (40, 1120), (0, 0, 0, 0))
    d = ImageDraw.Draw(sheet)
    for f in range(20):
        oy = f * 56
        bob = -2 if f in (7, 8, 9, 14, 15, 16) else 0
        # Outer burlap executioner cowl matching player head bounds (x: 10..30, y: 10..31)
        d.polygon([
            (10, oy + 29 + bob),
            (11, oy + 16 + bob),
            (15, oy + 10 + bob),
            (24, oy + 10 + bob),
            (29, oy + 16 + bob),
            (30, oy + 27 + bob),
            (26, oy + 31 + bob),
            (13, oy + 31 + bob),
        ], fill=B_MID, outline=OUTLINE)
        # Shaded crown highlight & stitching
        d.line([(13, oy + 15 + bob), (17, oy + 11 + bob), (23, oy + 11 + bob)], fill=B_LIGHT)
        d.point((15, oy + 14 + bob), fill=OUTLINE)
        d.point((17, oy + 13 + bob), fill=OUTLINE)
        d.point((22, oy + 14 + bob), fill=B_DARK)
        # Hood trailing tail behind head (facing right -> left side)
        d.polygon([(11, oy + 14 + bob), (6, oy + 19 + bob), (10, oy + 22 + bob)], fill=B_DARK, outline=OUTLINE)
        # Shadowed hood face opening leaving subtle silhouette for eyes
        d.polygon([
            (19, oy + 16 + bob), (28, oy + 16 + bob),
            (29, oy + 25 + bob), (20, oy + 26 + bob), (18, oy + 21 + bob)
        ], fill=VOID_FACE, outline=B_DARK)
        # Frayed rope neck wrap
        d.line([(12, oy + 29 + bob), (27, oy + 29 + bob)], fill=ROPE, width=2)
        d.line([(13, oy + 31 + bob), (26, oy + 31 + bob)], fill=B_DARK)
    sheet.save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsHood_Head.png")))

# Body composite sheet (Terraria 1.4.4): 360x224 (9 cols x 4 rows of 40x56)
# Covers torso (row 0..1 cols 0..1, row 3 cols 0..1) + front arm frames + back arm frames
# so the tunic renders seamlessly on every idle, walk, jump, fall, swim, and swing pose!
def make_fitted_tunic():
    sheet = Image.new("RGBA", (360, 224), (0, 0, 0, 0))
    d = ImageDraw.Draw(sheet)

    def draw_torso(ox, oy, bob=0):
        # Fits exact Terraria torso bounds x:13..27, y:29..43
        d.rectangle([ox + 13, oy + 28 + bob, ox + 26, oy + 42 + bob], fill=B_MID, outline=OUTLINE)
        # Top shoulder shading & collar V-neck
        d.line([(ox + 14, oy + 29 + bob), (ox + 25, oy + 29 + bob)], fill=B_LIGHT)
        d.polygon([(ox + 18, oy + 28 + bob), (ox + 22, oy + 28 + bob), (ox + 20, oy + 33 + bob)], fill=B_DARK)
        # Stitched burlap patch
        d.rectangle([ox + 15, oy + 33 + bob, ox + 18, oy + 36 + bob], fill=B_PATCH, outline=B_DARK)
        # Diagonal iron prisoner chain across chest
        d.line([(ox + 14, oy + 30 + bob), (ox + 25, oy + 38 + bob)], fill=IRON_D, width=2)
        d.point((ox + 16, oy + 32 + bob), fill=IRON_L)
        d.point((ox + 20, oy + 35 + bob), fill=IRON_L)
        d.point((ox + 24, oy + 37 + bob), fill=IRON_M)
        # Rope belt & buckle
        d.line([(ox + 13, oy + 39 + bob), (ox + 26, oy + 39 + bob)], fill=ROPE, width=2)
        d.rectangle([ox + 19, oy + 38 + bob, ox + 21, oy + 40 + bob], fill=IRON_M, outline=IRON_D)
        # Frayed tunic skirt overhang
        for fx in range(13, 27, 2):
            d.point((ox + fx, oy + 43 + bob), fill=B_DARK)

    def draw_sleeve(ox, oy, x0, y0, w, h):
        d.rectangle([ox + x0, oy + y0, ox + x0 + w, oy + y0 + h], fill=B_MID, outline=OUTLINE)
        d.line([(ox + x0 + 1, oy + y0 + 1), (ox + x0 + w - 1, oy + y0 + 1)], fill=B_LIGHT)
        # Iron wrist shackle cuff
        d.line([(ox + x0, oy + y0 + h - 2), (ox + x0 + w, oy + y0 + h - 2)], fill=IRON_M)

    # Row 0: Standing torso (0,0), Shoulder/upper body (1,0), Front arms (2..8, 0)
    draw_torso(0, 0, bob=0)
    draw_torso(40, 0, bob=0)
    for col in range(2, 9):
        ox = col * 40
        draw_sleeve(ox, 0, 14, 29, 7, 10)
    # Row 1: Alternate torso (0,1), bob torso (1,1), Back arms / swing frames (2..8, 1)
    draw_torso(0, 56, bob=0)
    draw_torso(40, 56, bob=-1)
    for col in range(2, 9):
        ox = col * 40
        draw_sleeve(ox, 56, 14, 29, 7, 9)
    # Row 2: Front arm raised/lowered composites
    for col in range(0, 9):
        ox = col * 40
        draw_sleeve(ox, 112, 13, 28, 7, 10)
    # Row 3: Back arm composites
    for col in range(0, 9):
        ox = col * 40
        draw_sleeve(ox, 168, 15, 29, 7, 10)

    sheet.save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsShirt_Body.png")))

# Legs sheet: 40x1120 (20 frames of 40x56), exact Terraria stride cycle matching player silhouette
def make_fitted_pants():
    sheet = Image.new("RGBA", (40, 1120), (0, 0, 0, 0))
    d = ImageDraw.Draw(sheet)

    # Exact rough stride offsets (left_dx, right_dx, hip_bob) across Terraria's 20 player frames
    strides = [
        (0, 0, 0),   # 0 idle
        (0, 0, 0),   # 1..4 arms/sit
        (0, 0, 0),
        (0, 0, 0),
        (2, 2, -1),  # 4 sitting
        (-2, 3, -2), # 5 jump/fall
    ]
    walk_cycle = [-3, -2, -1, 0, 1, 2, 3, 2, 1, 0, -1, -2, -3, -2]
    for i, s in enumerate(walk_cycle):
        hb = -2 if i in (1, 2, 3, 8, 9, 10) else 0
        strides.append((s, -s, hb))

    for f in range(20):
        oy = f * 56
        ldx, rdx, hb = strides[f]
        # Waistband fitting cleanly under tunic (y: 41..44)
        d.rectangle([13, oy + 41 + hb, 26, oy + 44 + hb], fill=B_DARK, outline=OUTLINE)
        # Left trouser leg
        lx0 = max(9, min(20, 13 + ldx))
        d.rectangle([lx0, oy + 44 + hb, lx0 + 5, oy + 53 + hb], fill=B_MID, outline=OUTLINE)
        d.line([(lx0 + 1, oy + 45 + hb), (lx0 + 1, oy + 51 + hb)], fill=B_LIGHT)
        # Right trouser leg with knee patch + dark iron ankle shackle
        rx0 = max(18, min(29, 20 + rdx))
        d.rectangle([rx0, oy + 44 + hb, rx0 + 5, oy + 53 + hb], fill=B_MID, outline=OUTLINE)
        d.rectangle([rx0 + 1, oy + 47 + hb, rx0 + 3, oy + 49 + hb], fill=B_PATCH)
        d.line([(rx0, oy + 51 + hb), (rx0 + 5, oy + 51 + hb)], fill=IRON_M, width=2)
        d.point((rx0 + 5, oy + 51 + hb), fill=IRON_L)
        # Foot silhouette dark wrap
        d.line([(lx0, oy + 53 + hb), (lx0 + 5, oy + 53 + hb)], fill=OUTLINE)
        d.line([(rx0, oy + 53 + hb), (rx0 + 5, oy + 53 + hb)], fill=OUTLINE)

    sheet.save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsPants_Legs.png")))

make_fitted_hood()
make_fitted_tunic()
make_fitted_pants()

print("All Gravebound sprites upgraded to shaded Terraria-style pixel art & fitted armor sheets.")
