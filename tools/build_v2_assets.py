import os
import math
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
    arr = np.array(im_rgba, dtype=np.float32)
    r, g, b = arr[..., 0], arr[..., 1], arr[..., 2]
    ms = np.minimum(r, b) - g
    is_bg = (r > 165) & (b > 165) & (g < 120) & (ms > 75)
    is_fringe = (~is_bg) & (r > 110) & (b > 110) & (g < 135) & (ms > 42)
    alpha = np.where(is_bg, 0.0, 255.0)
    arr[..., 0] = np.where(is_fringe, np.minimum(r, g + 22), r)
    arr[..., 2] = np.where(is_fringe, np.minimum(b, g + 22), b)
    arr[..., 3] = np.where(is_fringe, np.clip(255.0 - (ms - 42.0) * 4.5, 0, 255), alpha)
    return Image.fromarray(arr.astype(np.uint8), mode="RGBA")

def trim_and_fit(im, tw, th, pad=1, align_bottom=False, fill_square=False):
    bbox = im.getbbox()
    if bbox:
        im = im.crop(bbox)
    if fill_square:
        return im.resize((tw, th), Image.Resampling.LANCZOS)
    aw, ah = max(1, tw - pad * 2), max(1, th - pad * 2)
    sc = min(aw / im.width, ah / im.height)
    nw, nh = max(1, int(round(im.width * sc))), max(1, int(round(im.height * sc)))
    rz = im.resize((nw, nh), Image.Resampling.LANCZOS)
    arr = np.array(rz)
    arr[..., 3] = np.where(arr[..., 3] >= 110, 255, 0)
    rz = Image.fromarray(arr, mode="RGBA")
    out = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    ox = (tw - nw) // 2
    oy = (th - pad - nh) if align_bottom else (th - nh) // 2
    out.paste(rz, (ox, oy), rz)
    return out

def slice_cell(sheet, cols, rows, col, row):
    w, h = sheet.size
    cw, ch = w / cols, h / rows
    return key_out_magenta(sheet.crop((int(col * cw), int(row * ch), int((col + 1) * cw), int((row + 1) * ch))))

def pulse_brightness(im, factor, tint_rgb=None, tint_amt=0.0):
    arr = np.array(im, dtype=np.float32)
    mask = arr[..., 3] > 0
    for ch in range(3):
        c = arr[..., ch] * factor
        if tint_rgb is not None and tint_amt > 0:
            c = c * (1.0 - tint_amt) + tint_rgb[ch] * tint_amt
        arr[..., ch] = np.where(mask, np.clip(c, 0, 255), arr[..., ch])
    return Image.fromarray(arr.astype(np.uint8), mode="RGBA")

def make_animated_item_strip(base_im, tw, th, frames, out_path, mode="shimmer"):
    base = trim_and_fit(base_im, tw, th, pad=1)
    strip = Image.new("RGBA", (tw, th * frames), (0, 0, 0, 0))
    for f in range(frames):
        phase = f / float(frames) * math.tau
        if mode == "soul":
            fr = pulse_brightness(base, 1.0 + 0.14 * math.sin(phase), (120, 225, 255), 0.12 * (math.sin(phase) * 0.5 + 0.5))
            dy = -1 if f in (1, 2) else 0
            strip.paste(fr, (0, f * th + dy), fr)
            # Subtle rising soul spark pixels
            d = ImageDraw.Draw(strip)
            sx = tw // 2 + int(math.sin(phase) * 5)
            sy = f * th + 3 + (frames - 1 - f) * 2
            if 0 <= sx < tw and f * th <= sy < (f + 1) * th:
                d.point((sx, sy), fill=(195, 248, 255, 230))
        elif mode == "ember":
            fr = pulse_brightness(base, 1.0 + 0.16 * math.sin(phase), (255, 160, 60), 0.14 * (math.sin(phase) * 0.5 + 0.5))
            strip.paste(fr, (0, f * th), fr)
            d = ImageDraw.Draw(strip)
            # Tiny bubbling magma sparks
            bx = tw // 2 - 4 + (f * 3) % 9
            by = f * th + max(2, th // 2 - f * 2)
            d.point((bx, by), fill=(255, 225, 110, 240))
        else:  # shimmer / coin glint
            fr = pulse_brightness(base, 1.0 + 0.12 * math.sin(phase))
            strip.paste(fr, (0, f * th), fr)
            if f == 1:
                d = ImageDraw.Draw(strip)
                d.line([(tw // 2 - 3, f * th + 5), (tw // 2 + 3, f * th + 5)], fill=(255, 250, 215, 200))
                d.line([(tw // 2, f * th + 2), (tw // 2, f * th + 8)], fill=(255, 250, 215, 200))
    strip.save(ensure(out_path))

def articulate_npc_frames(base_im, fw, fh, frame_count, out_path, kind="walk"):
    """
    Build expressive 6-frame vertical NPC/enemy animation sheets from our high-detail artwork:
    - Real horizontal leg stride shifts & torso squash/bob
    - Breathing / cloak sway / weapon raise on lunge frames
    - Glowing eyes / furnace core pulse
    """
    base = trim_and_fit(base_im, fw, fh, pad=2, align_bottom=(kind != "float"))
    sheet = Image.new("RGBA", (fw, fh * frame_count), (0, 0, 0, 0))
    arr_base = np.array(base)

    split_y = int(fh * 0.68)  # Upper body vs lower legs/tail split line

    for f in range(frame_count):
        phase = f / float(frame_count) * math.tau
        frame = Image.new("RGBA", (fw, fh), (0, 0, 0, 0))

        if kind == "boss":
            # Heavy stomping gait + slight lean on attack frame 5 + molten chest pulse
            bob = -2 if f in (1, 4) else (1 if f == 5 else 0)
            tilt_dx = 2 if f == 5 else (1 if f in (1, 2) else 0)
            leg_dx = -2 if f == 1 else (2 if f == 3 else (-1 if f == 4 else (1 if f == 2 else 0)))
            upper = Image.fromarray(arr_base[:split_y, :, :], mode="RGBA")
            lower = Image.fromarray(arr_base[split_y:, :, :], mode="RGBA")
            # Pulse molten orange pixels brighter on frames 2 & 5
            if f in (2, 5):
                uarr = np.array(upper, dtype=np.float32)
                hot = (uarr[..., 3] > 0) & (uarr[..., 0] > 180) & (uarr[..., 1] > 80) & (uarr[..., 2] < 110)
                uarr[..., 0] = np.where(hot, np.clip(uarr[..., 0] * 1.18, 0, 255), uarr[..., 0])
                uarr[..., 1] = np.where(hot, np.clip(uarr[..., 1] * 1.25, 0, 255), uarr[..., 1])
                upper = Image.fromarray(uarr.astype(np.uint8), mode="RGBA")
            frame.paste(lower, (leg_dx, split_y), lower)
            frame.paste(upper, (tilt_dx, bob), upper)

        elif kind == "walk":
            bob = -2 if f in (1, 4) else 0
            upper_dx = 1 if f in (2, 5) else 0
            leg_dx = -2 if f == 1 else (2 if f == 4 else (1 if f == 2 else (-1 if f == 5 else 0)))
            upper = Image.fromarray(arr_base[:split_y, :, :], mode="RGBA")
            lower = Image.fromarray(arr_base[split_y:, :, :], mode="RGBA")
            frame.paste(lower, (leg_dx, split_y), lower)
            frame.paste(upper, (upper_dx, bob), upper)

        elif kind == "idle_warden":
            # Subtle hooded breathing, shifting brass keys & glowing amber eyes
            bob = -1 if f in (2, 3) else 0
            cloak_dx = 1 if f in (1, 2) else (-1 if f == 4 else 0)
            upper = Image.fromarray(arr_base[:split_y, :, :], mode="RGBA")
            lower = Image.fromarray(arr_base[split_y:, :, :], mode="RGBA")
            if f in (2, 3):
                uarr = np.array(upper, dtype=np.float32)
                eye = (uarr[..., 3] > 0) & (uarr[..., 0] > 210) & (uarr[..., 1] > 140) & (uarr[..., 2] < 90)
                uarr[..., 1] = np.where(eye, np.clip(uarr[..., 1] * 1.22, 0, 255), uarr[..., 1])
                upper = Image.fromarray(uarr.astype(np.uint8), mode="RGBA")
            frame.paste(lower, (cloak_dx, split_y), lower)
            frame.paste(upper, (0, bob), upper)

        else:  # float (Ritual Wraith)
            bob = int(round(math.sin(phase) * 3))
            tail_dx = int(round(math.cos(phase) * 2))
            upper = Image.fromarray(arr_base[:split_y, :, :], mode="RGBA")
            lower = Image.fromarray(arr_base[split_y:, :, :], mode="RGBA")
            u_pulse = pulse_brightness(upper, 1.0 + 0.1 * math.sin(phase), (120, 230, 255), 0.12 * (math.sin(phase) * 0.5 + 0.5))
            frame.paste(lower, (tail_dx, max(0, min(fh - (fh - split_y), split_y + bob))), lower)
            frame.paste(u_pulse, (0, bob), u_pulse)

        sheet.paste(frame, (0, f * fh), frame)
    sheet.save(ensure(out_path))

def make_animated_altar_3x3(base_im, frames, out_path, glow_rgb):
    """Animated 3x3 altar strip (frames stacked vertically, each frame 52x52)."""
    art = trim_and_fit(base_im, 48, 48, pad=0, align_bottom=True)
    # 52 wide x (52*frames) tall? Wait: tModLoader uses CoordinateHeights + AnimationFrameHeight for animated tiles!
    # Standard vertical tile animation frame height = 54 (3 rows * 18px) or keep single crisp frame + DrawEffects?
    # Using exact 54px frame pitch (52x54) matches `AnimationFrameHeight = 54` seamlessly!
    strip = Image.new("RGBA", (52, 54 * frames), (0, 0, 0, 0))
    for f in range(frames):
        phase = f / float(frames) * math.tau
        lit = pulse_brightness(art, 1.0 + 0.16 * math.sin(phase), glow_rgb, 0.14 * (math.sin(phase) * 0.5 + 0.5))
        oy = f * 54
        for cy in range(3):
            for cx in range(3):
                strip.paste(lit.crop((cx * 16, cy * 16, (cx + 1) * 16, (cy + 1) * 16)), (cx * 18, oy + cy * 18))
    strip.save(ensure(out_path))

# --- Slice sheets & build animated items, altars, NPCs ---
si = Image.open(SHEET_ITEMS).convert("RGBA")
make_animated_item_strip(slice_cell(si, 4, 3, 0, 0), 32, 32, 4, os.path.join(ROOT, "Content/Items/SoulTetherBell.png"), "soul")
make_animated_item_strip(slice_cell(si, 4, 3, 1, 0), 32, 32, 4, os.path.join(ROOT, "Content/Items/LazarusIncense.png"), "soul")
make_animated_item_strip(slice_cell(si, 4, 3, 2, 0), 26, 26, 4, os.path.join(ROOT, "Content/Items/HellScrip.png"), "shimmer")
make_animated_item_strip(slice_cell(si, 4, 3, 3, 0), 28, 28, 4, os.path.join(ROOT, "Content/Items/BrimstoneChunk.png"), "ember")
make_animated_item_strip(slice_cell(si, 4, 3, 0, 1), 32, 32, 4, os.path.join(ROOT, "Content/Items/VaultLockpick.png"), "shimmer")
make_animated_item_strip(slice_cell(si, 4, 3, 1, 1), 30, 32, 4, os.path.join(ROOT, "Content/Items/BrimstoneInfusion.png"), "ember")
trim_and_fit(slice_cell(si, 4, 3, 2, 1), 32, 32, pad=1).save(ensure(os.path.join(ROOT, "Content/Items/ReviveTempleAltarItem.png")))
trim_and_fit(slice_cell(si, 4, 3, 3, 1), 32, 32, pad=1).save(ensure(os.path.join(ROOT, "Content/Items/BlackChapelAltarItem.png")))
trim_and_fit(slice_cell(si, 4, 3, 0, 2), 28, 28, pad=1).save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsHood.png")))
trim_and_fit(slice_cell(si, 4, 3, 1, 2), 30, 28, pad=1).save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsShirt.png")))
trim_and_fit(slice_cell(si, 4, 3, 2, 2), 26, 28, pad=1).save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsPants.png")))
trim_and_fit(slice_cell(si, 4, 3, 3, 2), 32, 32, pad=0, fill_square=True).save(ensure(os.path.join(ROOT, "Content/Buffs/SpiritsHum.png")))

sw = Image.open(SHEET_WORLD).convert("RGBA")
trim_and_fit(slice_cell(sw, 3, 2, 0, 0), 32, 32, pad=0, fill_square=True).save(ensure(os.path.join(ROOT, "Content/Buffs/ResurrectionWeakness.png")))
make_animated_altar_3x3(slice_cell(sw, 3, 2, 2, 0), 4, os.path.join(ROOT, "Content/Tiles/ReviveTempleAltar.png"), (110, 215, 255))
make_animated_altar_3x3(slice_cell(sw, 3, 2, 0, 1), 4, os.path.join(ROOT, "Content/Tiles/BlackChapelAltar.png"), (255, 118, 36))

# Vault Chest (static 34x34 2x2)
vault_art = trim_and_fit(slice_cell(sw, 3, 2, 1, 0), 32, 32, pad=0, align_bottom=True)
vault_out = Image.new("RGBA", (34, 34), (0, 0, 0, 0))
for cy in range(2):
    for cx in range(2):
        vault_out.paste(vault_art.crop((cx * 16, cy * 16, (cx + 1) * 16, (cy + 1) * 16)), (cx * 18, cy * 18))
vault_out.save(ensure(os.path.join(ROOT, "Content/Tiles/ConfiscationVaultChest.png")))

# 6-frame articulated NPCs
dw_base = slice_cell(sw, 3, 2, 1, 1)
articulate_npc_frames(dw_base, 40, 56, 6, os.path.join(ROOT, "Content/NPCs/DemonWardenNPC.png"), kind="idle_warden")
boss_base = slice_cell(sw, 3, 2, 2, 1)
articulate_npc_frames(boss_base, 72, 96, 6, os.path.join(ROOT, "Content/NPCs/WardenOfThePit.png"), kind="boss")

se = Image.open(SHEET_ENEMIES).convert("RGBA")
articulate_npc_frames(slice_cell(se, 2, 1, 0, 0), 40, 48, 6, os.path.join(ROOT, "Content/NPCs/IronImpGuard.png"), kind="walk")
articulate_npc_frames(slice_cell(se, 2, 1, 1, 0), 32, 48, 6, os.path.join(ROOT, "Content/NPCs/RitualWraith.png"), kind="float")

# --- UPGRADED Tattered Convict Outfit (High-Contrast Woven Burlap, Chains, Bandages, Boots & Glowing Eyes) ---
OUTLINE = (28, 18, 14, 255)
B_DEEP  = (72, 48, 30, 255)
B_DARK  = (98, 68, 42, 255)
B_MID   = (146, 108, 68, 255)
B_HI    = (194, 150, 98, 255)
PATCH   = (84, 58, 38, 255)
ROPE_D  = (118, 86, 48, 255)
ROPE_L  = (192, 154, 96, 255)
IRON_D  = (40, 46, 56, 255)
IRON_M  = (88, 100, 118, 255)
IRON_L  = (166, 180, 200, 255)
LEATHER = (54, 34, 24, 255)
VOID_F  = (18, 12, 14, 235)
EYE_GLOW= (130, 220, 255, 220)
WRAP    = (176, 148, 108, 255)

def make_upgraded_hood():
    sheet = Image.new("RGBA", (40, 1120), (0, 0, 0, 0))
    d = ImageDraw.Draw(sheet)
    for f in range(20):
        oy = f * 56
        bob = -2 if f in (7, 8, 9, 14, 15, 16) else 0
        # Draped tattered executioner cowl with layered woven silhouette
        d.polygon([
            (9, oy + 31 + bob), (9, oy + 20 + bob), (12, oy + 12 + bob),
            (18, oy + 9 + bob), (25, oy + 10 + bob), (30, oy + 16 + bob),
            (31, oy + 26 + bob), (28, oy + 31 + bob), (18, oy + 33 + bob)
        ], fill=B_MID, outline=OUTLINE)
        # Rear pointed hood tail
        d.polygon([(12, oy + 12 + bob), (5, oy + 18 + bob), (8, oy + 21 + bob), (11, oy + 22 + bob)],
                  fill=B_DARK, outline=OUTLINE)
        # Top woven highlight ridges + stitched seam
        d.line([(13, oy + 13 + bob), (19, oy + 10 + bob), (25, oy + 12 + bob)], fill=B_HI)
        d.line([(14, oy + 17 + bob), (17, oy + 16 + bob)], fill=B_HI)
        for sx, sy in [(14, 15), (16, 14), (18, 13), (20, 13), (12, 22)]:
            d.point((sx, oy + sy + bob), fill=OUTLINE)
        # Shadowed hood fold line
        d.line([(12, oy + 27 + bob), (27, oy + 27 + bob)], fill=B_DEEP)
        # Deep shadowed face opening with faint peeking spectral/convict glint
        d.polygon([
            (19, oy + 15 + bob), (29, oy + 15 + bob),
            (30, oy + 24 + bob), (21, oy + 26 + bob), (18, oy + 21 + bob)
        ], fill=VOID_F, outline=B_DEEP)
        d.rectangle([23, oy + 19 + bob, 24, oy + 20 + bob], fill=(235, 195, 135, 175))
        d.rectangle([27, oy + 19 + bob, 28, oy + 20 + bob], fill=(235, 195, 135, 175))
        # Braided hemp rope collar + rusted iron D-ring clasp
        d.line([(11, oy + 29 + bob), (28, oy + 29 + bob)], fill=ROPE_D, width=3)
        d.line([(12, oy + 28 + bob), (27, oy + 28 + bob)], fill=ROPE_L)
        d.rectangle([18, oy + 28 + bob, 21, oy + 31 + bob], fill=IRON_M, outline=IRON_D)
        d.point((19, oy + 29 + bob), fill=IRON_L)
    sheet.save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsHood_Head.png")))

def make_upgraded_tunic():
    # Terraria 1.4.4 full composite 360x224 sheet (9 cols x 4 rows of 40x56)
    sheet = Image.new("RGBA", (360, 224), (0, 0, 0, 0))
    d = ImageDraw.Draw(sheet)

    def draw_torso(ox, oy, bob=0):
        # Rich convict sackcloth tunic with frayed skirt, iron shoulder plate, cross-chest chain & buckle
        d.rectangle([ox + 12, oy + 28 + bob, ox + 27, oy + 42 + bob], fill=B_MID, outline=OUTLINE)
        # Shoulder highlight & leather trim
        d.line([(ox + 13, oy + 29 + bob), (ox + 26, oy + 29 + bob)], fill=B_HI)
        # Small riveted rusted iron left-shoulder pauldron
        d.rectangle([ox + 12, oy + 28 + bob, ox + 16, oy + 32 + bob], fill=IRON_M, outline=IRON_D)
        d.point((ox + 13, oy + 29 + bob), fill=IRON_L)
        # V-neck lacing
        d.polygon([(ox + 18, oy + 28 + bob), (ox + 22, oy + 28 + bob), (ox + 20, oy + 34 + bob)], fill=B_DEEP)
        d.line([(ox + 19, oy + 30 + bob), (ox + 21, oy + 30 + bob)], fill=ROPE_L)
        # Woven fabric shading & patched panel
        d.rectangle([ox + 14, oy + 33 + bob, ox + 18, oy + 37 + bob], fill=PATCH, outline=B_DEEP)
        d.point((ox + 14, oy + 35 + bob), fill=ROPE_L)
        d.point((ox + 18, oy + 34 + bob), fill=ROPE_L)
        # Heavy diagonal prisoner chain slung across chest
        chain_pts = [(14, 30), (16, 32), (18, 34), (20, 35), (22, 36), (24, 37), (26, 38)]
        for i, (cx, cy) in enumerate(chain_pts):
            d.rectangle([ox + cx - 1, oy + cy + bob - 1, ox + cx + 1, oy + cy + bob + 1],
                        fill=IRON_L if i % 2 == 0 else IRON_M, outline=IRON_D)
        # Thick rope waist belt + heavy iron buckle
        d.rectangle([ox + 12, oy + 38 + bob, ox + 27, oy + 40 + bob], fill=ROPE_D, outline=OUTLINE)
        d.line([(ox + 13, oy + 38 + bob), (ox + 26, oy + 38 + bob)], fill=ROPE_L)
        d.rectangle([ox + 18, oy + 37 + bob, ox + 22, oy + 41 + bob], fill=IRON_M, outline=IRON_D)
        d.point((ox + 20, oy + 39 + bob), fill=IRON_L)
        # Jagged frayed hem overhang
        for fx in [13, 15, 18, 21, 24, 26]:
            d.line([(ox + fx, oy + 42 + bob), (ox + fx, oy + 44 + bob)], fill=B_DARK)

    def draw_sleeve(ox, oy, x0, y0, w, h):
        d.rectangle([ox + x0, oy + y0, ox + x0 + w, oy + y0 + h], fill=B_MID, outline=OUTLINE)
        d.line([(ox + x0 + 1, oy + y0 + 1), (ox + x0 + w - 1, oy + y0 + 1)], fill=B_HI)
        # Cloth bandage forearm wraps
        d.line([(ox + x0 + 1, oy + y0 + h - 4), (ox + x0 + w - 1, oy + y0 + h - 4)], fill=WRAP)
        # Rusted iron wrist shackle
        d.rectangle([ox + x0, oy + y0 + h - 2, ox + x0 + w, oy + y0 + h], fill=IRON_M, outline=IRON_D)
        d.point((ox + x0 + w - 1, oy + y0 + h - 1), fill=IRON_L)

    draw_torso(0, 0, 0)
    draw_torso(40, 0, 0)
    for col in range(2, 9):
        draw_sleeve(col * 40, 0, 14, 29, 7, 10)
    draw_torso(0, 56, 0)
    draw_torso(40, 56, -1)
    for col in range(2, 9):
        draw_sleeve(col * 40, 56, 14, 29, 7, 9)
    for col in range(0, 9):
        draw_sleeve(col * 40, 112, 13, 28, 7, 10)
    for col in range(0, 9):
        draw_sleeve(col * 40, 168, 15, 29, 7, 10)
    sheet.save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsShirt_Body.png")))

def make_upgraded_pants():
    sheet = Image.new("RGBA", (40, 1120), (0, 0, 0, 0))
    d = ImageDraw.Draw(sheet)
    strides = [(0, 0, 0), (0, 0, 0), (0, 0, 0), (0, 0, 0), (2, 2, -1), (-2, 3, -2)]
    walk = [-3, -2, -1, 0, 1, 2, 3, 2, 1, 0, -1, -2, -3, -2]
    for i, s in enumerate(walk):
        strides.append((s, -s, -2 if i in (1, 2, 3, 8, 9, 10) else 0))

    for f in range(20):
        oy = f * 56
        ldx, rdx, hb = strides[f]
        # Belted upper waist fitting tightly underneath tunic hem
        d.rectangle([12, oy + 41 + hb, 27, oy + 44 + hb], fill=B_DARK, outline=OUTLINE)
        lx0 = max(9, min(20, 13 + ldx))
        rx0 = max(18, min(29, 20 + rdx))
        # Left leg + stitched cuff + dark leather boot
        d.rectangle([lx0, oy + 44 + hb, lx0 + 5, oy + 51 + hb], fill=B_MID, outline=OUTLINE)
        d.line([(lx0 + 1, oy + 45 + hb), (lx0 + 1, oy + 49 + hb)], fill=B_HI)
        d.rectangle([lx0, oy + 51 + hb, lx0 + 6, oy + 53 + hb], fill=LEATHER, outline=OUTLINE)
        # Right leg + knee patch + thick iron ankle shackle + dangling link + boot
        d.rectangle([rx0, oy + 44 + hb, rx0 + 5, oy + 51 + hb], fill=B_MID, outline=OUTLINE)
        d.rectangle([rx0 + 1, oy + 46 + hb, rx0 + 3, oy + 48 + hb], fill=PATCH, outline=B_DEEP)
        d.rectangle([rx0, oy + 49 + hb, rx0 + 5, oy + 51 + hb], fill=IRON_M, outline=IRON_D)
        d.point((rx0 + 4, oy + 50 + hb), fill=IRON_L)
        d.point((rx0 + 6, oy + 51 + hb), fill=IRON_M)  # trailing shackle link
        d.rectangle([rx0, oy + 51 + hb, rx0 + 6, oy + 53 + hb], fill=LEATHER, outline=OUTLINE)
    sheet.save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsPants_Legs.png")))

make_upgraded_hood()
make_upgraded_tunic()
make_upgraded_pants()

print("All Gravebound v2.0.0 animated items, 6-frame NPCs, animated altars, and upgraded convict outfit generated!")
