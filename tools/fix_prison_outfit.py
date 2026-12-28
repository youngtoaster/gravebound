import os
from PIL import Image, ImageDraw

ROOT = r"c:\Users\Tysci\OneDrive\Documents\GOOGLE AI APPS\Gravebound\Content\Items\Armor"
DIAG = r"C:\Users\Tysci\.gemini\antigravity\brain\bff3316a-003e-47a7-8d5c-25343830412b\scratch\armor_diag_v2.png"

# Crisp Terraria-native shaded burlap & rusted iron palette
OUT    = (32, 22, 16, 255)
B_DEEP = (76, 52, 34, 255)
B_DARK = (104, 72, 46, 255)
B_MID  = (146, 106, 68, 255)
B_HI   = (186, 142, 92, 255)
PATCH  = (90, 62, 40, 255)
ROPE_D = (118, 86, 48, 255)
ROPE_L = (192, 154, 96, 255)
IRON_D = (42, 48, 58, 255)
IRON_M = (92, 104, 122, 255)
IRON_L = (168, 182, 204, 255)
BOOT_D = (36, 24, 18, 255)
BOOT_M = (66, 44, 32, 255)
VOID   = (20, 14, 14, 240)

# =========================================================================
# 1. PrisonRagsHood_Head.png (40x1120, 20 frames of 40x56)
#    Fits Terraria's exact native head hitbox (x: 12..27, y: 12..28)!
# =========================================================================
def build_hood():
    sheet = Image.new("RGBA", (40, 1120), (0, 0, 0, 0))
    d = ImageDraw.Draw(sheet)
    for f in range(20):
        oy = f * 56
        bob = -2 if f in (7, 8, 9, 14, 15, 16) else 0
        # Sleek snug hood silhouette matching vanilla head dimensions (NOT oversized!)
        d.polygon([
            (12, oy + 27 + bob),
            (12, oy + 17 + bob),
            (15, oy + 12 + bob),
            (23, oy + 12 + bob),
            (27, oy + 16 + bob),
            (28, oy + 25 + bob),
            (25, oy + 28 + bob),
            (14, oy + 28 + bob),
        ], fill=B_MID, outline=OUT)
        # Small pointed trailing hood tail behind head
        d.polygon([(12, oy + 15 + bob), (9, oy + 19 + bob), (12, oy + 21 + bob)],
                  fill=B_DARK, outline=OUT)
        # Top burlap weave highlight & subtle stitch dots
        d.line([(15, oy + 13 + bob), (22, oy + 13 + bob)], fill=B_HI)
        d.line([(13, oy + 17 + bob), (13, oy + 24 + bob)], fill=B_DARK)
        d.point((16, oy + 15 + bob), fill=B_DEEP)
        d.point((19, oy + 14 + bob), fill=B_DEEP)
        # Recessed dark face opening with clean subtle eyes
        d.rectangle([20, oy + 17 + bob, 26, oy + 24 + bob], fill=VOID, outline=B_DEEP)
        d.point((22, oy + 20 + bob), fill=(242, 212, 168, 220))
        d.point((25, oy + 20 + bob), fill=(242, 212, 168, 220))
        # Snug hemp neck rope right at collar line (y=27..28)
        d.line([(13, oy + 27 + bob), (26, oy + 27 + bob)], fill=ROPE_L)
        d.line([(13, oy + 28 + bob), (26, oy + 28 + bob)], fill=ROPE_D)
        d.rectangle([18, oy + 27 + bob, 20, oy + 29 + bob], fill=IRON_M, outline=IRON_D)
    sheet.save(os.path.join(ROOT, "PrisonRagsHood_Head.png"))

# =========================================================================
# 2. PrisonRagsShirt_Body.png (360x224 — EXACT Terraria 1.4.4 9x4 composite!)
#    Torso strictly fits x: 14..26, y: 28..41.
#    Arms strictly fit vanilla sleeve bounds (no floating chunky boxes!).
# =========================================================================
def build_shirt():
    sheet = Image.new("RGBA", (360, 224), (0, 0, 0, 0))
    d = ImageDraw.Draw(sheet)

    def draw_torso(ox, oy, bob=0):
        # Exact Terraria torso ribcage (x: 14..25, y: 28..40)
        d.rectangle([ox + 14, oy + 28 + bob, ox + 25, oy + 40 + bob], fill=B_MID, outline=OUT)
        d.line([(ox + 15, oy + 29 + bob), (ox + 24, oy + 29 + bob)], fill=B_HI)
        # Small subtle V-neck collar opening
        d.rectangle([ox + 19, oy + 28 + bob, ox + 21, oy + 31 + bob], fill=B_DEEP)
        # Tiny burlap patch on left chest
        d.rectangle([ox + 15, oy + 32 + bob, ox + 17, oy + 34 + bob], fill=PATCH)
        # Crisp single-pixel diagonal prisoner chain across chest
        for cx, cy, hi in [(15, 30, True), (17, 32, False), (19, 34, True), (21, 35, False), (23, 36, True)]:
            d.rectangle([ox + cx, oy + cy + bob, ox + cx + 1, oy + cy + 1 + bob], fill=IRON_L if hi else IRON_M)
        # Rope belt + tiny iron buckle sitting snugly at waist (y: 38..40)
        d.line([(ox + 14, oy + 38 + bob), (ox + 25, oy + 38 + bob)], fill=ROPE_L)
        d.line([(ox + 14, oy + 39 + bob), (ox + 25, oy + 39 + bob)], fill=ROPE_D)
        d.rectangle([ox + 19, oy + 38 + bob, ox + 21, oy + 40 + bob], fill=IRON_M, outline=IRON_D)
        # Subtle frayed tunic skirt hem
        for fx in [14, 17, 20, 23, 25]:
            d.point((ox + fx, oy + 41 + bob), fill=B_DARK)

    def draw_sleeve(ox, oy, x0=15, y0=29, w=4, h=7):
        # Compact Terraria-native short ragged sleeve + iron cuff (leaving skin hand visible!)
        d.rectangle([ox + x0, oy + y0, ox + x0 + w, oy + y0 + h], fill=B_MID, outline=OUT)
        d.line([(ox + x0 + 1, oy + y0 + 1), (ox + x0 + w - 1, oy + y0 + 1)], fill=B_HI)
        d.line([(ox + x0, oy + y0 + h - 1), (ox + x0 + w, oy + y0 + h - 1)], fill=IRON_M)

    def draw_shoulder(ox, oy, x0=14, y0=28):
        d.rectangle([ox + x0, oy + y0, ox + x0 + 5, oy + y0 + 4], fill=B_MID, outline=OUT)
        d.line([(ox + x0 + 1, oy + y0 + 1), (ox + x0 + 4, oy + y0 + 1)], fill=B_HI)

    # Row 0: Torso frames (col 0,1) + Front Arm poses (col 2..5) + Shoulder (col 6) + alt arms (7,8)
    draw_torso(0, 0, 0)
    draw_torso(40, 0, 0)
    for c in [2, 3, 4, 5, 7, 8]:
        draw_sleeve(c * 40, 0, 15, 29, 4, 6)
    draw_shoulder(6 * 40, 0, 14, 28)

    # Row 1: Secondary Torso (0,1) + Front Arm swing variations (2..5,7,8) + Shoulder (6)
    draw_torso(0, 56, 0)
    draw_torso(40, 56, -1)
    for c in [2, 3, 4, 5, 7, 8]:
        draw_sleeve(c * 40, 56, 15, 29, 4, 6)
    draw_shoulder(6 * 40, 56, 14, 28)

    # Row 2: Torso + composite arm frames (clean minimal sleeves)
    draw_torso(0, 112, 0)
    draw_torso(40, 112, -1)
    for c in range(2, 9):
        draw_sleeve(c * 40, 112, 15, 29, 4, 6)

    # Row 3: Back arm & back shoulder composites
    for c in range(0, 9):
        if c == 6:
            draw_shoulder(c * 40, 168, 15, 28)
        else:
            draw_sleeve(c * 40, 168, 16, 29, 4, 6)

    sheet.save(os.path.join(ROOT, "PrisonRagsShirt_Body.png"))

# =========================================================================
# 3. PrisonRagsPants_Legs.png (40x1120, 20 frames of 40x56)
#    Continuous solid burlap hip/pelvis band + seamless overlapping legs
#    so ZERO bare skin crotch gap EVER appears during walking or jumping!
# =========================================================================
def build_legs():
    sheet = Image.new("RGBA", (40, 1120), (0, 0, 0, 0))
    d = ImageDraw.Draw(sheet)

    strides = [
        (0, 0),    # 0 idle
        (0, 0),    # 1..3
        (0, 0),
        (0, 0),
        (1, 2),    # 4 sit
        (-1, 2),   # 5 jump/fall
    ]
    walk = [-2, -2, -1, 0, 1, 2, 2, 1, 0, -1, -2, -2, -1, 0]
    for s in walk:
        strides.append((s, -s))

    for f in range(20):
        oy = f * 56
        ldx, rdx = strides[f]
        # Solid continuous burlap pelvis / waistband overlapping torso hem (feet planted cleanly on y=53!)
        d.rectangle([14, oy + 40, 25, oy + 45], fill=B_DARK, outline=OUT)
        d.line([(15, oy + 41), (24, oy + 41)], fill=B_MID)

        # Left leg (slightly tucked behind right during cross)
        lx0 = max(12, min(18, 14 + ldx))
        d.rectangle([lx0, oy + 44, lx0 + 5, oy + 51], fill=B_DARK, outline=OUT)
        d.line([(lx0 + 1, oy + 45), (lx0 + 1, oy + 50)], fill=B_MID)
        # Left leather convict boot firmly planted on ground row y=51..53
        d.rectangle([lx0, oy + 51, lx0 + 6, oy + 53], fill=BOOT_M, outline=BOOT_D)

        # Right/front leg with knee patch + thin iron ankle shackle + boot
        rx0 = max(17, min(22, 19 + rdx))
        d.rectangle([rx0, oy + 44, rx0 + 5, oy + 51], fill=B_MID, outline=OUT)
        d.line([(rx0 + 1, oy + 45), (rx0 + 1, oy + 49)], fill=B_HI)
        d.rectangle([rx0 + 2, oy + 46, rx0 + 3, oy + 48], fill=PATCH)
        # Rusted iron ankle shackle
        d.line([(rx0, oy + 50), (rx0 + 5, oy + 50)], fill=IRON_M)
        d.point((rx0 + 5, oy + 50), fill=IRON_L)
        # Right leather convict boot firmly planted on ground row y=51..53
        d.rectangle([rx0, oy + 51, rx0 + 6, oy + 53], fill=BOOT_M, outline=BOOT_D)

    sheet.save(os.path.join(ROOT, "PrisonRagsPants_Legs.png"))

build_hood()
build_shirt()
build_legs()

# Diagnostic side-by-side preview against real Terraria player anatomy
head = Image.open(os.path.join(ROOT, "PrisonRagsHood_Head.png")).convert("RGBA")
body = Image.open(os.path.join(ROOT, "PrisonRagsShirt_Body.png")).convert("RGBA")
legs = Image.open(os.path.join(ROOT, "PrisonRagsPants_Legs.png")).convert("RGBA")

canvas = Image.new("RGBA", (860, 270), (18, 22, 32, 255))
cd = ImageDraw.Draw(canvas)
for idx, f in enumerate([0, 5, 7, 11, 14]):
    comp = Image.new("RGBA", (40, 56), (0, 0, 0, 0))
    sd = ImageDraw.Draw(comp)
    bob = -2 if f in (7, 8, 9, 14, 15, 16) else 0
    # Terraria player skin silhouette underneath
    sd.rectangle([14, 14+bob, 25, 27+bob], fill=(235, 190, 155, 255))
    sd.rectangle([14, 28, 25, 41], fill=(220, 174, 142, 255))
    sd.rectangle([14, 41, 25, 52], fill=(205, 162, 130, 255))
    comp = Image.alpha_composite(comp, legs.crop((0, f*56, 40, (f+1)*56)))
    comp = Image.alpha_composite(comp, body.crop((0, 0, 40, 56)))
    comp = Image.alpha_composite(comp, head.crop((0, f*56, 40, (f+1)*56)))
    big = comp.resize((160, 224), Image.Resampling.NEAREST)
    ox = 20 + idx * 165
    cd.rectangle([ox, 20, ox+160, 244], fill=(38, 44, 58, 255))
    canvas.paste(big, (ox, 20), big)

canvas.save(DIAG)
print("Generated fitted v3.2.1 Prison Rags sheets + armor_diag_v2.png")
