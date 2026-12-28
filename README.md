<p align="center">
  <img src="icon_workshop.png" alt="Gravebound Logo" width="220" />
</p>

<h1 align="center">Gravebound</h1>
<p align="center">
  <strong>by FatGoats</strong> — Multiplayer-first Terraria tModLoader 1.4.4+ death, spirit-anchor, revival quest, and Hell Prison Break overhaul.
</p>

[**Download Gravebound.tmod**](https://github.com/youngtoaster/gravebound/releases/latest/download/Gravebound.tmod) · [All releases](https://github.com/youngtoaster/gravebound/releases)

## 3.3.0 update

The three cinematics run on gameplay ticks. Only the affected players see the full-screen scene. Each client shows up to eight actors, always including its own character. Larger groups still transfer together. Banishment and revival items spend a charge after the server accepts a target.

All 15 items have new icons. The 12 non-armor items, four NPCs, two altars and vault use six-frame sheets. The NPC portraits, armor, ore, buff icons and Ghost Lantern have also been refreshed.

Use the same version on the server and every client. The mod packet format changed. Back up characters and worlds before testing a migration, especially with items still in the vault. Older saves use outstanding vault entries to identify prisoners on the first load.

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

### 3. Anchor Decision Popup (`Save Them` / `Send to Hell`)
- When a ghost anchors to a living player, a **`SOUL TETHERED`** popup appears (right-click any ghost anytime to reopen it):
  - **`Save Them`:** Launches the **`BRING THEM BACK!`** quest with an auto-sized live recipe checklist, pointing first to the closest **Work Bench** to craft the **Altar Temple Compass**, then guiding you to the world's distant **Revival Temple**!
  - **`Send to Hell`:** Prompts you to craft a one-time-use banishment spellbook (**Pentagram Seal** or **Portal of Damnation**) to send the ghost into **The Ashen Gaol**.

### 4. Auto-Generated Distant Revival Temple & Sky-Ascension Cutscene
- On first world load, a **`34×18` Gothic Revival Temple** spawns far from spawn (`42%–85%` toward the world edge).
- Complete the 10-second tithe ritual at the animated **Revive Temple Altar** (or use **Soul Tether Bell** / **Lazarus Incense**) to trigger the full-screen **Celestial Wings Resurrection Cutscene** (ghost floats skyward → blinding flash restores human body → gently descends to land).

### 5. Total Server Wipe — **The Ashen Gaol Citadel** (`220×72`, v4)
- When all online players fall (`2+` connected), a full-screen **Hellfire Portal Demon-Hands Drag Cutscene** drags every ghost into **The Ashen Gaol** (multiple arms from one portal when multiple ghosts fall!), confiscates gear safely into the world-persisted `ConfiscationVault`, equips fitted **Burlap Prison Rags**, and wakes everyone up in **Cell Block A**.
- Dying inside prison respawns you inside **Cell Block A** — never back to ghost mode or the surface.
- Guards and the **Warden of the Pit** stay **passive until you attempt to escape** (attack a guard, unlock the vault, breach the cathedral, or light The Black Chapel).
- **7 Connected City Districts:** Cell Block A, Brimstone Quarry & Foundry (regenerating `BrimstoneOre`, Hellforge, Anvil, Minecart Tracks), Ashen Market Plaza (Demon Warden merchant selling **Ashen Cleaver**, **Volcano**, **Healing Potions**, **Vault Lockpick**, pickaxes, revival items and rags), Guard Barracks, Undercroft Sewers (hidden contraband stash), Gilded Confiscation Vault Keep, and **The Black Chapel Cathedral**.
- **Two escape routes** (Upper City or Undercroft Sewers) leading to **The Black Chapel Altar**.
- **Hellbat Balance:** Vanilla Hellbat max HP is halved across all difficulties.

---

## Crafting Recipes (Available Anywhere Once You Have Materials)

| Item | Recipe | Effect |
| --- | --- | --- |
| **Altar Temple Compass** | `3 Iron/Lead Bars + 1 Fallen Star` | Points to closest Revival Temple Altar |
| **Pentagram Seal** | `6 Stone + 4 Torches + 1 Fallen Star` | One-time spell: pentagram beam banishes ghost to Hell |
| **Portal of Damnation** | `6 Stone + 4 Ash + 2 Fallen Stars` *(or `4 Obsidian + 2 Fallen Stars`)* | One-time spell: demon portal drags ghost to Hell |
| **Soul Tether Bell** | `4 Iron/Lead + 2 Gold/Platinum + 2 Fallen Stars` | Revives 1 nearest ghost at 35% HP |
| **Lazarus Incense** | `2 Soul Tether Bells + Life Crystal + Mana Crystal + 5 Hellstone Bars` | Revives up to 3 ghosts at 50% HP |
| **Revive Temple Altar** | `20 Stone + 4 Torches + 3 Fallen Stars` | Placeable 10s revival ritual shrine |
| **Vault Lockpick** | `3 Iron/Lead Bars` | Unlocks the Confiscation Vault |
| **Hell-Scrip** | `3 Brimstone Chunks` | Prison currency accepted by Demon Warden |
| **Brimstone Infusion** | `4 Brimstone Chunks + Bottled Water` | Heals 100 HP & grants Wrath |

---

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

## Admin & Testing Commands

| Command | Description |
| --- | --- |
| `/gb_status` | Show online, living, ghost, prison, and vault counts |
| `/gb_reviveall` | Revive all ghosts across the server |
| `/gb_sendprison` | Turn online player(s) into ghosts, play the portal drag cutscene, and send to The Ashen Gaol |
| `/gb_clearprison` | Free all prisoners, restore vaults, and return to spawn |
| `/gb_rebuildprison` | Rebuild The Ashen Gaol as the `220×72` v4 Hell Citadel |
| `/gb_rebuildtemple` | Generate a fresh random distant Revival Temple |
| `/gb_templeinfo` | Print direction & distance to the Revival Temple |
| `/gb_spawnwarden` | Spawn the Warden of the Pit mini-boss |
| `/gb_ghost` | Toggle Wandering Spirit mode |
| `/gb_joinprison` | Voluntarily descend into The Ashen Gaol |
| `/gb_givemats` | Spawn materials for Altar Temple Compass (`3 Iron Bars + 1 Fallen Star`) |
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


### Multiplayer playtest checklist

Use copies of a character and world. Some testing commands change terrain, inventory and every connected player.

1. Preview all three scenes at 100% and 150% UI scale, resize during a grab, and exit a preview mid-flight. Check the character, wings, and hand stay aligned.
2. With at least three clients, banish two ghosts in quick succession. Only the victims should see full-screen scenes. Check that each reaches a loaded cell and control returns after the eyelids open.
3. Disconnect a victim during the grab. Another character joining the same slot must keep their inventory. Rejoin a prisoner with gear in the vault, complete the chapel with an ally offline and check their items on return.
4. Check the bell at 35% health and incense at 50% for up to three spirits. Race two casters for the last spirit and verify the unsuccessful cast spends nothing.
5. Try mixed bars in the compass, bell and lockpick. Check the map marker near all four screen edges and compare the ritual price against the server setting. Reload the world and compare temple coordinates.
6. Record armor, dyes, pet, mount and grappling hook before a wipe. Compare all of them after vault recovery and after chapel escape. Check the shop, both paths to the chapel and ore regrowth.
