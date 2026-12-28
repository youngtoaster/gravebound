"""Run with Python 3 and Pillow. Read-only checks for the actual mod package inputs."""
from pathlib import Path
import re
from PIL import Image

root = Path(__file__).resolve().parents[1]
system = (root / "Common/Systems/GraveboundSystem.cs").read_text()
scene = (root / "Common/Systems/PortalCutsceneSystem.cs").read_text()
player = (root / "Common/Players/GraveboundPlayer.cs").read_text()
packets = (root / "Gravebound.cs").read_text()
paths = list(root.glob("*.png")) + list((root / "Content").rglob("*.png")) + list((root / "Assets").rglob("*.png"))
for path in paths:
    with Image.open(path) as texture:
        texture.verify()
for name in re.findall(r'"(\w+)"', scene.split("foreach (string name")[1].split("_art.Add")[0]):
    assert (root / "Assets/Cutscene" / (name + ".png")).is_file(), name
assert (root / "Assets/GhostLantern.png").exists()
assert "public override void PostWorldLoad()" in system and "override void OnWorldLoad()" not in system
assert "SceneTiming.Transfer" in system and "_transferKeys[i]" in system
assert "foreach (var v in list) cs.Send(v.whoAmI)" in system
assert "Player.tileRangeX =" not in player and "Player.tileRangeY =" not in player
assert "mp.isGhost =" not in scene and "mp.CinematicGhost = null" in scene
assert "anchorIdx = reader.ReadInt16()" in packets and system.count("(short)mp.anchorWhoAmI") == 2
assert "lastGhostWho = reader.ReadInt16()" in packets and system.count("(short)LastGhostPlayerWhoAmI") == 2
assert 'tag["prisoners"]' in system and 'GetList<string>("prisoners")' in system
for i, inventory in enumerate(["inventory", "armor", "dye", "miscEquips", "miscDyes"]):
    assert re.search(rf"SlotType = {i},.*?Item = p\.{inventory}\[i\]\.Clone\(\)", system)
    assert f"case {i}:" in player and f"Sync(p.{inventory}," in player
frames = sheets = items = 0
for path in sorted((root / "Content").rglob("*.cs")):
    code = path.read_text()
    if not re.search(r"public class \w+ : (ModItem|SpiritRite|ModNPC|ModBuff|ModTile)\b", code):
        continue
    with Image.open(path.with_suffix(".png")) as image:
        w, h = image.size
        if "Items" in path.parts:
            items += 1
        count = 1
        if "DrawAnimationVertical" in code:
            count = int(re.search(r"DrawAnimationVertical\(\d+, (\d+)\)", code)[1])
        if "npcFrameCount" in code:
            count = int(re.search(r"npcFrameCount\[Type\] = (\d+)", code)[1])
        if "AnimationFrameHeight" in code:
            stride = int(re.search(r"AnimationFrameHeight = (\d+)", code)[1])
            count = int(re.search(r"frame = \(frame \+ 1\) % (\d+)", code)[1])
            assert h == stride * count, path
        assert h % count == 0, path
        fh = h // count
        sprites = []
        for i in range(count):
            sprite = image.crop((0, i * fh, w, (i + 1) * fh))
            assert sprite.getbbox() is not None, (path, i)
            if count > 1 and "Tiles" in path.parts:
                alpha = sprite.getchannel("A")
                for x in range(w):
                    for y in range(fh):
                        if x % 18 >= 16 or y % 18 >= 16:
                            assert alpha.getpixel((x, y)) == 0, (path, x, y)
            sprites.append(sprite.tobytes())
        if count > 1:
            assert len(set(sprites)) == count, path
            frames += count
            sheets += 1
for name, size in {"Hood_Head": (40,1120), "Shirt_Body": (360,224), "Pants_Legs": (40,1120)}.items():
    with Image.open(root / f"Content/Items/Armor/PrisonRags{name}.png") as image:
        assert image.size == size
assert items == 15 and sheets == 19
print(f"{len(paths)} textures, {items} item icons, {frames} animation frames across {sheets} sheets passed.")
print("Multiplayer, world load and inventory source checks passed.")

# Every item, including the wearable set, has both a native recipe and a localized name.
book = (root / 'Common/Systems/RecipeBook.cs').read_text()
catalog = [p.stem for p in (root / 'Content/Items').rglob('*.cs') if p.with_suffix('.png').is_file()]
registered = re.findall(r'^            Add<(\w+)>\(\d+,', book, re.M)
assert set(catalog) == set(registered), set(catalog) ^ set(registered)
assert len(registered) == 19
assert 'recipe.Register();' in book and 'recipe.AddRecipeGroup(RecipeGroupID.IronBar' in book
assert 'AddTile(' not in book
names = (root / 'Localization/en-US_Mods.Gravebound.hjson').read_text()
for name in catalog:
    assert len(re.findall(r'\b'+name+r':\s*\{\s*DisplayName:',names))==1, name
assert 'Tooltip: ""' not in names and 'Mods: {' not in names
admin = (root / 'Common/Systems/AdminTools.cs').read_text()
commands = (root / 'Common/Commands/GraveboundCommands.cs').read_text()
assert 'QuickSpawnItem' not in commands and 'CommandType.Console' in commands
assert 'if (!Allowed(id))' in admin and 'NetMessage.DoesPlayerSlotCountAsAHost(id)' in admin
assert 'AdminTools.Execute(whoAmI,' in packets and 'RequestLeaveGhost' not in packets
assert 'KeyRegistered = AdminSession = VaultWaiting = false;' in player
assert 'bp.Write(PrisonLayoutVersion)' in system and 'packet.Write(PrisonLayoutVersion)' in system
assert 'packet.Write(HasVault(mp))' in system and 'pp.Write(HasVault(mp))' in system
print(f"{len(registered)} recipes for all {len(catalog)} items, localization, admin routing and sync checks passed.")
