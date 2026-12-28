<p align="center">
  <img src="icon_workshop.png" alt="Gravebound Logo" width="220" />
</p>

<h1 align="center">Gravebound</h1>
<p align="center">
  <strong>by FatGoats</strong> — Multiplayer-first Terraria tModLoader 1.4.4+ death, spirit-anchor, revival quest, and Hell Prison Break overhaul.
</p>

[**Download Gravebound.tmod**](https://github.com/youngtoaster/gravebound/releases/latest/download/Gravebound.tmod) · [All releases](https://github.com/youngtoaster/gravebound/releases)

## 3.4.0 • The Hollow Crown

- Type `/gb_recipes` or use **Gravebound recipes** in the inventory to see every recipe, including those for which you lack ingredients. Pin one to the HUD to track it.
- Use `/gb_map` for the prison floor plan. Inside the Hollow Crown it shows your position, district and guard alert status.
- Use `/gb_admin` to open the host testing panel. **Travel** lets you visit a location with your equipment. **Testing → Serve sentence** runs actual imprisonment and confiscation.

Update the host and every client together. Version 3.4 changes the multiplayer packets. Back up characters and worlds before testing. An existing prison keeps its original layout until an admin confirms **Testing → Rebuild prison**. That action replaces tiles within the saved 220 × 72 footprint. Stored gear remains in the vault.

## Features

### 1. Solo Safety
- When only **1 player** is connected, normal vanilla Terraria death and respawn apply so solo players are never soft-locked.

### 2. Multiplayer Wandering Spirit System
- Dynamic active player tracking (never uses Terraria teams or parties).
- Fallen players become translucent ash-blue **Wandering Spirits**, tethered within **15 blocks** (configurable) of their living anchor with a glowing spectral chain.
- Subsequent fallen players automatically teleport to the last ghost's position so spirits group naturally; each ghost can independently switch anchors via the floating **Spirit Anchor HUD**.
- Smooth inertial phasing through solid tiles/objects with multiplayer velocity extrapolation.
- Ghosts cannot open inventories, chests, NPCs, or use/pick up items. Living players are completely unaffected.
- Press **Right-Click** or **`G`** as a ghost to drop a glowing **Ghost Lantern** beacon visible to living allies.
- Staying within `200px` of your anchor grants the **Spirit's Hum** regen buff.

### 3. Anchor decisions

Right-click a spirit to choose or change its quest. **Save Them** tracks bars and a fallen star for the hand-crafted compass. Carrying the compass locates the nearest revival altar. Follow the beacon, right-click the altar and stay in the circle. The objective shows the server's silver price and ritual time. An altar, bell or incense also works if there is no generated temple.

**Send to Hell** tracks the Pentagram Seal and also accepts the Portal of Damnation. Use either tome to banish the selected spirit. Tracking stops when that character is rescued, leaves or becomes a prisoner.

### 4. Auto-Generated Distant Revival Temple & Sky-Ascension Cutscene
- On first world load, a **`34×18` Gothic Revival Temple** spawns far from spawn (`42%–85%` toward the world edge).
- Complete the tithe ritual (10 seconds by default) at the animated **Revive Temple Altar** (or use **Soul Tether Bell** / **Lazarus Incense**) to trigger the full-screen **Celestial Wings Resurrection Cutscene** (ghost floats skyward → blinding flash restores human body → gently descends to land).

### 5. The Ashen Gaol • Hollow Crown

A total party wipe imprisons the group and stores each character's equipment in the world vault. You start in the western intake with rags and a pickaxe. The three decks are joined by three shafts with platforms every three blocks. Jump to climb and hold Down to drop through.

| Floor | West | Center west | Center east | East |
| --- | --- | --- | --- | --- |
| Upper | The Hold | Watch Gallery | Hall of Sentences | Treasury and vault |
| Middle | Foundry | Cinder Exchange | Chain Bridge | Choir Loft |
| Lower | Brimstone Quarry | Smugglers' Walk | Warden's Pit | Black Chapel |

- Mine Brimstone and Hell-Scrip in the lower west. Ore regenerates while prisoners are present. The middle market sells gear and potions.
- Use a lockpick at the vault, pay bail (15 Hell-Scrip by default) or defeat the Warden. Recovering equipment before the escape is optional.
- Opening the vault, striking a guard or Warden, or reaching the chapel triggers the alarm. The lower east altar frees the party after a successful ritual. Allies outside may perform a rescue at a placed Black Chapel altar after the Warden falls.

## Crafting recipes

All 19 recipes are crafted by hand. The guide shows what you carry, even before the native crafting list offers the result. **Open crafting** returns to Terraria's inventory. Bars marked Iron/Lead can be mixed.

| Item | Materials |
| --- | --- |
| Altar Temple Compass | 2 Iron/Lead Bars + 1 Fallen Star |
| Revive Temple Altar | 24 Stone Blocks + 6 Torches + 2 Fallen Stars |
| Soul Tether Bell | 3 Iron/Lead Bars + 2 Silver Bars + 1 Fallen Star, or use 2 Tungsten Bars instead of silver |
| Lazarus Incense | 1 Soul Tether Bell + 1 Life Crystal + 3 Fallen Stars |
| Pentagram Seal | 8 Stone Blocks + 3 Torches + 1 Fallen Star |
| Portal of Damnation | 8 Stone Blocks + 3 Ash Blocks + 1 Fallen Star, or 5 Obsidian + 1 Fallen Star |
| 3 Brimstone Chunks | 6 Ash Blocks + 2 Obsidian |
| 2 Hell-Scrip | 4 Brimstone Chunks |
| Vault Lockpick | 2 Iron/Lead Bars + 1 Chain, or 6 Brimstone Chunks + 3 Hell-Scrip |
| Brimstone Infusion | 2 Brimstone Chunks + 1 Bottled Water, or 3 Brimstone Chunks + 1 Hell-Scrip |
| Ashen Cleaver | 8 Brimstone Chunks + 4 Hell-Scrip |
| Black Chapel Altar | 12 Obsidian + 10 Brimstone Chunks + 5 Hell-Scrip |
| Burlap Prison Hood | 1 Brimstone Chunk + 1 Hell-Scrip |
| Burlap Prison Tunic | 3 Brimstone Chunks + 1 Hell-Scrip |
| Burlap Prison Trousers | 2 Brimstone Chunks + 1 Hell-Scrip |

## Build and installation

Extract the archive so the folder containing `build.txt` is named **Gravebound**. Keep that capitalization. If your ZIP tool adds a wrapper directory, use the inner folder.

- **Windows** — Launch the current stable tModLoader once, then close it. Run `Build-Gravebound.bat` to create `dist/Gravebound.tmod` using the installed loader and .NET 8 runtime. Set `TML_DIR` to the game installation directory if Steam detection fails. The optional `Install-Gravebound.bat` also builds the Windows installer with .NET Framework 4.x and opens it.
- **In tModLoader** — Place the Gravebound folder in `ModSources`. Open Workshop → Develop Mods and select Build + Reload. Keep a backup of any previous source folder.
- **Prebuilt package** — Place the newly built `Gravebound.tmod` in your tModLoader Mods directory. Enable it in Workshop → Manage Mods and reload.

## Preview the animations

Use these client-side chat commands in a safe area. A preview displays your own avatar in each slot and leaves the game running. It does not change health, inventory, or location.

| Command | Preview |
| --- | --- |
| `/gb_scene portal 4` | Four hands grab and pull the spirits. Choose any cast size from 1 to 8. |
| `/gb_scene seal` | A rotating seal and a column of light draw the spirit down. |
| `/gb_scene revive 3` | Three spirits ascend, transform and land. |
| `/gb_scene stop` | Close a local preview. This cannot cancel an actual transfer. |

## Admin and testing commands

`/gb_admin` is available in single-player and to the Host & Play host. On a dedicated server, enter `gb_access list` in the **server console**, then `gb_access grant 2` to authorize slot 2 or `gb_access revoke 2` to remove access. Use the slot number shown by the list. Grants expire at disconnect. The server checks access on each action, including older test commands.

**Items & recipes** gives individual items in stacks of 1, 10 or 99, capped at the item's stack limit. **Materials** gives the ingredients for the selected recipe. **Travel** includes the temple, intake, market, quarry, vault, arena, chapel, world spawn and previous location. **Encounters** controls NPCs, alerts, ore, currency and ritual cancellation. **Testing** includes ghost mode, group capture, escape, vault recovery, building and an all-items kit. **Previews** plays the three cinematics with 1–8 actors and offers solo rescue and banishment practice. End practice from that same tab.

Use the menu for confirmations. The original command shortcuts execute immediately. Anyone can use the recipe guide, map, status, temple info, local scene previews and voluntary prison entry.

| Command | Description |
| --- | --- |
| `/gb_status` | Show online, living, ghost, prison, and vault counts |
| `/gb_reviveall` | Revive all ghosts across the server |
| `/gb_sendprison` | Turn online player(s) into ghosts, play the portal drag cutscene, and send to The Ashen Gaol |
| `/gb_clearprison` | Free all prisoners, restore vaults, and return to spawn |
| `/gb_rebuildprison` | Rebuild The Ashen Gaol as the `220×72` Hollow Crown (v5) |
| `/gb_rebuildtemple` | Generate a fresh random distant Revival Temple |
| `/gb_templeinfo` | Print direction & distance to the Revival Temple |
| `/gb_spawnwarden` | Spawn the Warden of the Pit mini-boss |
| `/gb_ghost` | Toggle Wandering Spirit mode |
| `/gb_joinprison` | Voluntarily descend into The Ashen Gaol |
| `/gb_givemats` | Spawn materials for Altar Temple Compass (`2 Iron Bars + 1 Fallen Star`) |
| `/gb_givecompass` | Spawn Altar Temple Compass |
| `/gb_givebookmats` | Spawn materials for both banishment spellbooks |
| `/gb_givebooks` | Spawn both Pentagram Seal & Portal of Damnation |

---

## Publishing releases

Successful builds of the current `main` commit publish `Gravebound.tmod` to [GitHub Releases](https://github.com/youngtoaster/gravebound/releases). The workflow downloads the published asset, compares it with the build and checks the Latest release. Other branches only build and test.

For a new version, update `version` in `build.txt` and optionally add notes in `.github/releases/<version>.md`. When a version tag already points to an earlier commit, a new build gets a suffix such as `-build.42` so the earlier release remains intact.

## Developer checks

With the .NET 8 SDK and tModLoader installed, run the following commands from the Gravebound folder. Supply `-p:TmlDir="/path/to/tModLoader"` for a custom install. The texture check uses Python 3 and Pillow.

```powershell
python tools/validate.py
dotnet run --project tools/SceneTests
dotnet build Gravebound.csproj -c Release
```


The build also boots the compiled mod under tModLoader and counts the enabled recipes. A separate test mod in `tools/GaolTest` generates a disposable world in CI to check the prison and temple. It is excluded from the downloadable package.

### Multiplayer playtest checklist

Use copies of a character and world. Some testing commands change terrain, inventory and every connected player.

1. Try `/gb_admin` as a host and as an unauthorized client. On a dedicated server, grant access, revoke it while the panel is open and verify later requests are denied.
2. Try every recipe using the **Materials** button. Toggle the pin, mix Iron and Lead and change between alternate routes with empty inventory.
3. Visit the prison with a full inventory, go back, then enter as a prisoner. Follow the map to each deck without movement accessories. Open the map at each destination and check your marker.
4. Preview all three scenes at 100% and 150% UI scale, resize during a grab, and exit a preview mid-flight. Check the character, wings, and hand stay aligned.
5. With at least three clients, banish two ghosts in quick succession. Only the victims should see full-screen scenes. Check that each reaches a loaded cell and control returns after the eyelids open.
6. Disconnect a victim during the grab. Another character joining the same slot must keep their inventory. Rejoin a prisoner with gear in the vault, complete the chapel with an ally offline and check their items on return.
7. Check the bell at 35% health and incense at 50% for up to three spirits. Race two casters for the last spirit and verify the unsuccessful cast spends nothing.
8. Try mixed bars in the compass, bell and lockpick. Check the map marker near all four screen edges and compare the ritual price against the server setting. Reload the world and compare temple coordinates.
9. Record armor, dyes, pet, mount and grappling hook before a wipe. Compare all of them after vault recovery and after chapel escape. Check the shop, both paths to the chapel and ore regrowth.
