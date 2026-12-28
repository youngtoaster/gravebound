import os
from PIL import Image, ImageDraw

SRC_ICON = r"C:\Users\Tysci\.gemini\antigravity\brain\bff3316a-003e-47a7-8d5c-25343830412b\.user_uploaded\media_1798406142794_f29df7f9.jpg"
ROOT = r"c:\Users\Tysci\OneDrive\Documents\GOOGLE AI APPS\Gravebound"

def ensure(path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    return path

# 1. Process mod icons from uploaded image
img = Image.open(SRC_ICON).convert("RGBA")
img.resize((80, 80), Image.Resampling.LANCZOS).save(ensure(os.path.join(ROOT, "icon.png")))
img.resize((30, 30), Image.Resampling.LANCZOS).save(ensure(os.path.join(ROOT, "icon_small.png")))
img.resize((512, 512), Image.Resampling.LANCZOS).save(ensure(os.path.join(ROOT, "icon_workshop.png")))

def px(draw, x, y, color, s=2):
    draw.rectangle([x*s, y*s, x*s+s-1, y*s+s-1], fill=color)

# Palette matching Gravebound artwork
IRON_DARK = (38, 44, 56, 255)
IRON_MID = (76, 86, 102, 255)
IRON_LIGHT = (128, 142, 162, 255)
STONE_DARK = (34, 38, 46, 255)
STONE_MID = (64, 70, 82, 255)
STONE_LIGHT = (102, 110, 124, 255)
SOUL_DARK = (35, 110, 155, 255)
SOUL_MID = (90, 185, 232, 255)
SOUL_LIGHT = (180, 238, 255, 255)
GOLD_DARK = (128, 88, 28, 255)
GOLD_MID = (212, 168, 75, 255)
GOLD_LIGHT = (255, 226, 140, 255)
EMBER_DARK = (120, 30, 16, 255)
EMBER_MID = (224, 88, 24, 255)
EMBER_LIGHT = (255, 190, 68, 255)
BURLAP_DARK = (92, 70, 44, 255)
BURLAP_MID = (138, 108, 70, 255)
BURLAP_LIGHT = (176, 144, 98, 255)
OBSIDIAN = (24, 18, 28, 255)
HELL_STONE = (58, 30, 34, 255)
HELL_HIGH = (96, 48, 52, 255)

# 2. Buff icons (32x32)
def make_spirits_hum():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([1, 1, 30, 30], radius=4, fill=(18, 28, 40, 255), outline=SOUL_DARK, width=2)
    # Ghostly wisp core + aura rings
    d.ellipse([7, 6, 24, 23], outline=SOUL_MID, width=2)
    d.ellipse([11, 10, 20, 19], fill=SOUL_MID)
    d.ellipse([13, 12, 18, 17], fill=SOUL_LIGHT)
    d.polygon([(11, 20), (13, 27), (16, 23), (19, 27), (20, 20)], fill=SOUL_MID)
    im.save(ensure(os.path.join(ROOT, "Content/Buffs/SpiritsHum.png")))

def make_res_weakness():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([1, 1, 30, 30], radius=4, fill=(36, 18, 22, 255), outline=(140, 48, 56, 255), width=2)
    # Cracked hourglass / broken skull tint
    d.ellipse([8, 6, 23, 20], fill=(165, 160, 170, 255), outline=(70, 62, 74, 255))
    d.rectangle([11, 19, 20, 25], fill=(150, 145, 155, 255), outline=(70, 62, 74, 255))
    d.rectangle([11, 12, 14, 15], fill=(24, 14, 18, 255))
    d.rectangle([17, 12, 20, 15], fill=(24, 14, 18, 255))
    d.line([(16, 6), (14, 11), (17, 16), (15, 24)], fill=(210, 56, 64, 255), width=2)
    im.save(ensure(os.path.join(ROOT, "Content/Buffs/ResurrectionWeakness.png")))

make_spirits_hum()
make_res_weakness()

# 3. Item icons (32x32)
def make_soul_tether_bell():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Handle & cross ring
    d.ellipse([12, 2, 19, 9], outline=GOLD_LIGHT, width=2)
    # Bell body
    d.polygon([(11, 9), (20, 9), (25, 22), (6, 22)], fill=GOLD_MID, outline=GOLD_DARK)
    d.rectangle([5, 22, 26, 25], fill=GOLD_LIGHT, outline=GOLD_DARK)
    # Spectral soul core glow
    d.ellipse([13, 14, 18, 19], fill=SOUL_MID)
    d.ellipse([14, 15, 17, 18], fill=SOUL_LIGHT)
    # Clapper
    d.ellipse([13, 25, 18, 29], fill=SOUL_MID, outline=IRON_DARK)
    im.save(ensure(os.path.join(ROOT, "Content/Items/SoulTetherBell.png")))

def make_lazarus_incense():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Golden censer chains
    d.line([(16, 2), (9, 14)], fill=GOLD_LIGHT, width=1)
    d.line([(16, 2), (23, 14)], fill=GOLD_LIGHT, width=1)
    d.line([(16, 2), (16, 14)], fill=GOLD_MID, width=1)
    # Rising smoke wisps
    d.ellipse([12, 5, 17, 11], fill=(175, 230, 255, 170))
    d.ellipse([15, 2, 21, 8], fill=(255, 236, 170, 170))
    # Censer bowl
    d.ellipse([7, 13, 24, 26], fill=GOLD_MID, outline=GOLD_DARK, width=2)
    d.ellipse([9, 15, 22, 20], fill=SOUL_MID)
    d.rectangle([11, 25, 20, 29], fill=GOLD_DARK, outline=IRON_DARK)
    im.save(ensure(os.path.join(ROOT, "Content/Items/LazarusIncense.png")))

def make_hell_scrip():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Angular iron-and-ember coin
    d.polygon([(16, 3), (27, 9), (27, 23), (16, 29), (5, 23), (5, 9)], fill=IRON_MID, outline=IRON_DARK)
    d.polygon([(16, 6), (24, 11), (24, 21), (16, 26), (8, 21), (8, 11)], fill=EMBER_DARK, outline=GOLD_MID)
    d.polygon([(16, 10), (20, 16), (16, 22), (12, 16)], fill=EMBER_MID)
    d.rectangle([15, 13, 17, 18], fill=EMBER_LIGHT)
    im.save(ensure(os.path.join(ROOT, "Content/Items/HellScrip.png")))

def make_brimstone_chunk():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([(8, 12), (16, 4), (26, 10), (27, 21), (18, 28), (6, 24)], fill=HELL_STONE, outline=OBSIDIAN)
    d.polygon([(10, 13), (16, 7), (22, 12), (20, 18), (11, 19)], fill=HELL_HIGH)
    d.line([(10, 20), (16, 16), (23, 19)], fill=EMBER_MID, width=2)
    d.line([(16, 16), (17, 10)], fill=EMBER_LIGHT, width=2)
    im.save(ensure(os.path.join(ROOT, "Content/Items/BrimstoneChunk.png")))

def make_vault_lockpick():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Handle
    d.line([(6, 26), (16, 16)], fill=IRON_DARK, width=6)
    d.line([(6, 26), (16, 16)], fill=GOLD_MID, width=2)
    # Pick shaft & hooked tip
    d.line([(16, 16), (24, 8)], fill=IRON_LIGHT, width=2)
    d.line([(24, 8), (27, 11)], fill=SOUL_LIGHT, width=2)
    d.line([(22, 10), (24, 13)], fill=IRON_LIGHT, width=2)
    im.save(ensure(os.path.join(ROOT, "Content/Items/VaultLockpick.png")))

def make_brimstone_infusion():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Vial neck & cork
    d.rectangle([13, 3, 18, 7], fill=BURLAP_MID, outline=BURLAP_DARK)
    d.rectangle([12, 7, 19, 11], fill=IRON_LIGHT, outline=IRON_DARK)
    # Flask body
    d.polygon([(12, 11), (19, 11), (26, 24), (22, 28), (9, 28), (5, 24)], fill=(42, 22, 24, 230), outline=IRON_LIGHT)
    d.polygon([(9, 19), (22, 19), (24, 24), (21, 27), (10, 27), (7, 24)], fill=EMBER_MID)
    d.rectangle([12, 20, 17, 23], fill=EMBER_LIGHT)
    im.save(ensure(os.path.join(ROOT, "Content/Items/BrimstoneInfusion.png")))

def make_altar_item(path, accent_dark, accent_mid, accent_light, body_dark, body_mid, body_light):
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Base plinth
    d.rectangle([3, 23, 28, 29], fill=body_dark, outline=(12, 14, 18, 255))
    d.rectangle([5, 19, 26, 23], fill=body_mid, outline=body_dark)
    # Central tombstone slab
    d.polygon([(9, 19), (9, 9), (16, 4), (22, 9), (22, 19)], fill=body_mid, outline=body_dark)
    d.polygon([(11, 18), (11, 10), (16, 6), (20, 10), (20, 18)], fill=body_light)
    # Runes & glowing core
    d.rectangle([14, 9, 17, 16], fill=accent_mid)
    d.rectangle([15, 10, 16, 15], fill=accent_light)
    # Side candles
    d.rectangle([6, 14, 8, 19], fill=BURLAP_LIGHT)
    d.rectangle([6, 12, 8, 14], fill=accent_light)
    d.rectangle([23, 14, 25, 19], fill=BURLAP_LIGHT)
    d.rectangle([23, 12, 25, 14], fill=accent_light)
    im.save(ensure(path))

make_soul_tether_bell()
make_lazarus_incense()
make_hell_scrip()
make_brimstone_chunk()
make_vault_lockpick()
make_brimstone_infusion()
make_altar_item(os.path.join(ROOT, "Content/Items/ReviveTempleAltarItem.png"), SOUL_DARK, SOUL_MID, SOUL_LIGHT, STONE_DARK, STONE_MID, STONE_LIGHT)
make_altar_item(os.path.join(ROOT, "Content/Items/BlackChapelAltarItem.png"), EMBER_DARK, EMBER_MID, EMBER_LIGHT, OBSIDIAN, HELL_STONE, HELL_HIGH)

# 4. Prison Rags armor items & equipped sheets
def make_rags_hood():
    im = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([(4, 19), (6, 6), (12, 3), (18, 6), (20, 19)], fill=BURLAP_MID, outline=BURLAP_DARK)
    d.rectangle([7, 10, 16, 17], fill=(24, 18, 16, 255))
    d.line([(6, 6), (18, 19)], fill=BURLAP_LIGHT, width=1)
    im.save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsHood.png")))
    # _Head.png: 40x1120 (20 frames of 40x56)
    sheet = Image.new("RGBA", (40, 1120), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sheet)
    for f in range(20):
        oy = f * 56
        bob = -2 if f in (7, 8, 9, 14, 15, 16) else 0
        sd.polygon([(11, oy+28+bob), (12, oy+13+bob), (20, oy+10+bob), (28, oy+13+bob), (29, oy+28+bob)], fill=BURLAP_MID, outline=BURLAP_DARK)
        sd.rectangle([17, oy+17+bob, 28, oy+25+bob], fill=(28, 22, 18, 220))
        sd.line([(12, oy+13+bob), (20, oy+10+bob)], fill=BURLAP_LIGHT)
    sheet.save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsHood_Head.png")))

def make_rags_shirt():
    im = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([(3, 6), (20, 6), (22, 12), (18, 13), (18, 21), (5, 21), (5, 13), (1, 12)], fill=BURLAP_MID, outline=BURLAP_DARK)
    d.line([(6, 17), (17, 17)], fill=IRON_MID, width=2)
    d.rectangle([10, 16, 13, 18], fill=IRON_LIGHT)
    im.save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsShirt.png")))
    # _Body.png: 1.4.4 composite sheet 360x224 (9x4 frames of 40x56)
    sheet = Image.new("RGBA", (360, 224), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sheet)
    # Draw torso on standard standing/walking cells (row 0 cols 0..1, row 1 cols 0..1)
    for row in range(4):
        for col in range(9):
            ox, oy = col * 40, row * 56
            if row < 2 and col < 3:
                sd.rectangle([ox+13, oy+28, ox+26, oy+41], fill=BURLAP_MID, outline=BURLAP_DARK)
                sd.rectangle([ox+13, oy+36, ox+26, oy+38], fill=IRON_DARK)
                sd.line([(ox+14, oy+29), (ox+25, oy+29)], fill=BURLAP_LIGHT)
    sheet.save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsShirt_Body.png")))

def make_rags_pants():
    im = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([6, 4, 17, 9], fill=BURLAP_DARK)
    d.rectangle([6, 9, 10, 20], fill=BURLAP_MID, outline=BURLAP_DARK)
    d.rectangle([13, 9, 17, 20], fill=BURLAP_MID, outline=BURLAP_DARK)
    d.line([(6, 19), (10, 19)], fill=IRON_DARK, width=2)
    im.save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsPants.png")))
    # _Legs.png: 40x1120 (20 frames of 40x56)
    sheet = Image.new("RGBA", (40, 1120), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sheet)
    for f in range(20):
        oy = f * 56
        stride = (f % 4) - 1 if f >= 6 else 0
        sd.rectangle([13, oy+40, 26, oy+44], fill=BURLAP_DARK)
        sd.rectangle([13+stride, oy+44, 18+stride, oy+53], fill=BURLAP_MID, outline=BURLAP_DARK)
        sd.rectangle([21-stride, oy+44, 26-stride, oy+53], fill=BURLAP_MID, outline=BURLAP_DARK)
    sheet.save(ensure(os.path.join(ROOT, "Content/Items/Armor/PrisonRagsPants_Legs.png")))

make_rags_hood()
make_rags_shirt()
make_rags_pants()

# 5. Tile sprites
def make_altar_tile(path, body_dark, body_mid, body_light, glow_dark, glow_mid, glow_light):
    # 3x3 multitile: 52x52 (3*16 + 2*2 padding)
    im = Image.new("RGBA", (52, 52), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    def blit_cell(cx, cy, src_crop):
        im.paste(src_crop, (cx*18, cy*18))
    # Draw cohesive 48x48 altar art first, then slice into 3x3 with 2px gutters
    art = Image.new("RGBA", (48, 48), (0, 0, 0, 0))
    ad = ImageDraw.Draw(art)
    # Plinth base
    ad.rectangle([2, 38, 45, 47], fill=body_dark, outline=(12, 12, 16, 255))
    ad.rectangle([4, 32, 43, 39], fill=body_mid, outline=body_dark)
    ad.line([(5, 33), (42, 33)], fill=body_light)
    # Side iron pillars & candles
    ad.rectangle([5, 22, 11, 32], fill=body_dark)
    ad.rectangle([7, 16, 9, 22], fill=BURLAP_LIGHT)
    ad.ellipse([6, 11, 10, 16], fill=glow_mid)
    ad.rectangle([7, 13, 9, 15], fill=glow_light)
    ad.rectangle([36, 22, 42, 32], fill=body_dark)
    ad.rectangle([38, 16, 40, 22], fill=BURLAP_LIGHT)
    ad.ellipse([37, 11, 41, 16], fill=glow_mid)
    ad.rectangle([38, 13, 40, 15], fill=glow_light)
    # Central tombstone monument with chains
    ad.polygon([(14, 32), (14, 10), (24, 2), (34, 10), (34, 32)], fill=body_mid, outline=body_dark)
    ad.polygon([(17, 30), (17, 12), (24, 6), (31, 12), (31, 30)], fill=body_light)
    # Glowing rune glyph
    ad.line([(24, 10), (24, 26)], fill=glow_mid, width=2)
    ad.line([(19, 16), (29, 16)], fill=glow_mid, width=2)
    ad.line([(20, 22), (28, 22)], fill=glow_dark, width=2)
    ad.ellipse([22, 14, 26, 18], fill=glow_light)
    # Iron chain cross
    ad.line([(14, 18), (34, 28)], fill=IRON_DARK, width=2)
    ad.line([(34, 18), (14, 28)], fill=IRON_DARK, width=2)
    ad.line([(14, 18), (34, 28)], fill=IRON_LIGHT, width=1)
    for cy in range(3):
        for cx in range(3):
            crop = art.crop((cx*16, cy*16, (cx+1)*16, (cy+1)*16))
            blit_cell(cx, cy, crop)
    im.save(ensure(path))

make_altar_tile(os.path.join(ROOT, "Content/Tiles/ReviveTempleAltar.png"), STONE_DARK, STONE_MID, STONE_LIGHT, SOUL_DARK, SOUL_MID, SOUL_LIGHT)
make_altar_tile(os.path.join(ROOT, "Content/Tiles/BlackChapelAltar.png"), OBSIDIAN, HELL_STONE, HELL_HIGH, EMBER_DARK, EMBER_MID, EMBER_LIGHT)

def make_vault_chest():
    # 2x2 multitile: 34x34
    art = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    ad = ImageDraw.Draw(art)
    ad.rounded_rectangle([2, 6, 29, 30], radius=3, fill=IRON_DARK, outline=(10, 12, 16, 255))
    ad.rectangle([4, 8, 27, 28], fill=IRON_MID, outline=IRON_DARK)
    ad.rectangle([4, 16, 27, 19], fill=GOLD_DARK)
    ad.rectangle([12, 13, 19, 22], fill=GOLD_MID, outline=GOLD_DARK)
    ad.rectangle([14, 16, 17, 19], fill=SOUL_LIGHT)
    ad.line([(4, 9), (27, 9)], fill=IRON_LIGHT)
    # Corner rivets
    for rx, ry in [(5, 10), (26, 10), (5, 26), (26, 26)]:
        ad.point((rx, ry), fill=IRON_LIGHT)
    im = Image.new("RGBA", (34, 34), (0, 0, 0, 0))
    for cy in range(2):
        for cx in range(2):
            im.paste(art.crop((cx*16, cy*16, (cx+1)*16, (cy+1)*16)), (cx*18, cy*18))
    im.save(ensure(os.path.join(ROOT, "Content/Tiles/ConfiscationVaultChest.png")))

make_vault_chest()

def make_brimstone_ore():
    # Standard Terraria tile sheet: 16 cols x 15 rows -> 288x270
    im = Image.new("RGBA", (288, 270), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for r in range(15):
        for c in range(16):
            ox, oy = c * 18, r * 18
            d.rectangle([ox, oy, ox+15, oy+15], fill=HELL_STONE, outline=OBSIDIAN)
            d.rectangle([ox+2, oy+2, ox+13, oy+13], fill=HELL_HIGH)
            # Glowing ember veins
            if (r + c) % 2 == 0:
                d.line([(ox+3, oy+11), (ox+8, oy+7), (ox+13, oy+10)], fill=EMBER_MID, width=2)
                d.point((ox+8, oy+7), fill=EMBER_LIGHT)
            else:
                d.line([(ox+4, oy+4), (ox+9, oy+9), (ox+12, oy+13)], fill=EMBER_MID, width=2)
                d.point((ox+9, oy+9), fill=EMBER_LIGHT)
    im.save(ensure(os.path.join(ROOT, "Content/Tiles/BrimstoneOre.png")))

make_brimstone_ore()

# 6. NPC sprites
def make_demon_warden():
    # 4 frames of 40x56 = 40x224
    im = Image.new("RGBA", (40, 224), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for f in range(4):
        oy = f * 56
        bob = -1 if f in (1, 3) else 0
        # Horns
        d.polygon([(12, oy+12+bob), (8, oy+2+bob), (15, oy+8+bob)], fill=IRON_LIGHT)
        d.polygon([(27, oy+12+bob), (31, oy+2+bob), (24, oy+8+bob)], fill=IRON_LIGHT)
        # Head
        d.ellipse([12, oy+8+bob, 27, oy+22+bob], fill=(120, 42, 46, 255), outline=OBSIDIAN)
        d.rectangle([15, oy+14+bob, 18, oy+16+bob], fill=EMBER_LIGHT)
        d.rectangle([22, oy+14+bob, 25, oy+16+bob], fill=EMBER_LIGHT)
        # Cloak & iron chains
        d.polygon([(8, oy+52), (12, oy+22+bob), (27, oy+22+bob), (32, oy+52)], fill=(34, 24, 32, 255), outline=OBSIDIAN)
        d.line([(12, oy+26+bob), (28, oy+40)], fill=GOLD_MID, width=2)
        d.line([(28, oy+26+bob), (12, oy+40)], fill=IRON_LIGHT, width=2)
    im.save(ensure(os.path.join(ROOT, "Content/NPCs/DemonWardenNPC.png")))
    # Head icon 26x26
    h = Image.new("RGBA", (26, 26), (0, 0, 0, 0))
    hd = ImageDraw.Draw(h)
    hd.polygon([(5, 10), (2, 2), (9, 7)], fill=IRON_LIGHT)
    hd.polygon([(20, 10), (23, 2), (16, 7)], fill=IRON_LIGHT)
    hd.ellipse([5, 6, 20, 21], fill=(120, 42, 46, 255), outline=OBSIDIAN)
    hd.rectangle([8, 12, 11, 14], fill=EMBER_LIGHT)
    hd.rectangle([14, 12, 17, 14], fill=EMBER_LIGHT)
    h.save(ensure(os.path.join(ROOT, "Content/NPCs/DemonWardenNPC_Head.png")))

def make_iron_imp_guard():
    # 4 frames of 40x48 = 40x192
    im = Image.new("RGBA", (40, 192), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for f in range(4):
        oy = f * 48
        step = -2 if f == 1 else (2 if f == 3 else 0)
        # Iron helm
        d.rectangle([12, oy+6, 27, oy+19], fill=IRON_MID, outline=IRON_DARK)
        d.rectangle([15, oy+12, 24, oy+15], fill=EMBER_LIGHT)
        # Body armor
        d.rectangle([11, oy+19, 28, oy+36], fill=IRON_DARK, outline=OBSIDIAN)
        d.rectangle([14, oy+22, 25, oy+30], fill=HELL_HIGH)
        # Spear
        d.line([(32, oy+4+step), (32, oy+44)], fill=IRON_LIGHT, width=2)
        d.polygon([(32, oy+2+step), (28, oy+10+step), (36, oy+10+step)], fill=EMBER_MID)
        # Legs
        d.rectangle([13+step, oy+36, 18+step, oy+46], fill=IRON_MID)
        d.rectangle([21-step, oy+36, 26-step, oy+46], fill=IRON_MID)
    im.save(ensure(os.path.join(ROOT, "Content/NPCs/IronImpGuard.png")))

def make_warden_of_the_pit():
    # 4 frames of 72x96 = 72x384
    im = Image.new("RGBA", (72, 384), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for f in range(4):
        oy = f * 96
        bob = -2 if f in (1, 3) else 0
        # Massive iron horns & pauldrons
        d.polygon([(18, oy+24+bob), (6, oy+4+bob), (24, oy+16+bob)], fill=IRON_LIGHT, outline=OBSIDIAN)
        d.polygon([(53, oy+24+bob), (65, oy+4+bob), (47, oy+16+bob)], fill=IRON_LIGHT, outline=OBSIDIAN)
        d.ellipse([6, oy+26+bob, 28, oy+48+bob], fill=IRON_DARK, outline=IRON_LIGHT)
        d.ellipse([43, oy+26+bob, 65, oy+48+bob], fill=IRON_DARK, outline=IRON_LIGHT)
        # Iron cage torso with blazing ember furnace core
        d.rectangle([18, oy+28+bob, 53, oy+74+bob], fill=IRON_MID, outline=OBSIDIAN, width=2)
        d.ellipse([26, oy+42+bob, 45, oy+62+bob], fill=EMBER_DARK)
        d.ellipse([29, oy+45+bob, 42, oy+59+bob], fill=EMBER_MID)
        d.ellipse([32, oy+48+bob, 39, oy+56+bob], fill=EMBER_LIGHT)
        # Head visor
        d.rectangle([24, oy+12+bob, 47, oy+30+bob], fill=IRON_DARK, outline=IRON_LIGHT)
        d.rectangle([28, oy+19+bob, 43, oy+24+bob], fill=EMBER_LIGHT)
        # Iron greaves
        d.rectangle([20, oy+74, 33, oy+93], fill=IRON_DARK, outline=IRON_LIGHT)
        d.rectangle([38, oy+74, 51, oy+93], fill=IRON_DARK, outline=IRON_LIGHT)
    im.save(ensure(os.path.join(ROOT, "Content/NPCs/WardenOfThePit.png")))
    # Boss head 36x36
    bh = Image.new("RGBA", (36, 36), (0, 0, 0, 0))
    bd = ImageDraw.Draw(bh)
    bd.polygon([(8, 12), (2, 2), (12, 8)], fill=IRON_LIGHT)
    bd.polygon([(27, 12), (33, 2), (23, 8)], fill=IRON_LIGHT)
    bd.rectangle([8, 8, 27, 29], fill=IRON_DARK, outline=IRON_LIGHT, width=2)
    bd.rectangle([12, 16, 23, 21], fill=EMBER_LIGHT)
    bh.save(ensure(os.path.join(ROOT, "Content/NPCs/WardenOfThePit_Head_Boss.png")))

def make_ritual_wraith():
    # 4 frames of 32x48 = 32x192
    im = Image.new("RGBA", (32, 192), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for f in range(4):
        oy = f * 48
        wave = 2 if f in (1, 3) else -2
        d.polygon([(16, oy+6), (26, oy+18), (24, oy+38), (19, oy+34+wave), (16, oy+44), (12, oy+34-wave), (7, oy+38), (6, oy+18)],
                  fill=(55, 118, 160, 210), outline=SOUL_DARK)
        d.ellipse([10, oy+12, 21, oy+23], fill=(24, 42, 60, 230))
        d.rectangle([12, oy+16, 14, oy+18], fill=SOUL_LIGHT)
        d.rectangle([17, oy+16, 19, oy+18], fill=SOUL_LIGHT)
    im.save(ensure(os.path.join(ROOT, "Content/NPCs/RitualWraith.png")))

make_demon_warden()
make_iron_imp_guard()
make_warden_of_the_pit()
make_ritual_wraith()

print("All Gravebound assets generated successfully.")
