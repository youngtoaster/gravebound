<p align="center">
  <img src="icon_workshop.png" alt="Gravebound Logo" width="220" />
</p>

<h1 align="center">Gravebound</h1>
<p align="center">
  <strong>by FatGoats</strong> — Multiplayer-first Terraria tModLoader 1.4.4+ death, spirit-anchor, revival quest, and Hell Prison Break overhaul.
</p>

<p align="center">
  <a href="https://github.com/youngtoaster/gravebound/releases/latest"><strong>Download Latest Release (.tmod & One-Click Installer)</strong></a>
</p>

---

## Features

### 1. Solo Safety
- When only **1 player** is connected, normal vanilla Terraria death and respawn apply so solo players are never soft-locked.

### 2. Multiplayer Wandering Spirit System
- Dynamic active player tracking (never uses Terraria teams or parties).
- Fallen players become translucent ash-blue **Wandering Spirits**, tethered within **15 blocks** (configurable) of their living anchor with a glowing spectral chain.
- Subsequent fallen players automatically teleport to the last ghost's position so spirits group naturally; each ghost can independently switch anchors via the floating **Spirit Anchor HUD**.
- Smooth inertial phasing through solid tiles/objects with full multiplayer velocity extrapolation (zero teleport lag).
- Ghosts cannot open inventories, chests, NPCs, or use/pick up items. Living players are completely unaffected.
- Press **Right-Click** or **`G`** as a ghost to drop a glowing **Ghost Lantern** beacon visible to living allies.
- Staying within `200px` of your anchor grants the **Spirit's Hum** regen buff.

### 3. Anchor Decision Popup (`Save Them` / `Send to Hell`)
- When a ghost anchors to a living player, a **`SOUL TETHERED`** popup appears (right-click any ghost anytime to reopen it):
  - **`Save Them`:** Launches the **`BRING THEM BACK!`** quest with an auto-sized live recipe checklist, pointing first to the closest **Work Bench** to craft the **Altar Temple Compass**, then guiding you straight to the world's distant **Revival Temple**!
  - **`Send to Hell`:** Prompts you to craft a one-time-use banishment spellbook (**Pentagram Seal** or **Portal of Damnation**) to send the ghost into **The Ashen Gaol**.

### 4. Auto-Generated Distant Revival Temple & Sky-Ascension Cutscene
- On first world load, a **`34×18` Gothic Revival Temple** spawns far from spawn (`42%–85%` toward the world edge).
- Complete the 10-second tithe ritual at the animated **Revive Temple Altar** (or use **Soul Tether Bell** / **Lazarus Incense**) to trigger the full-screen **Celestial Wings Resurrection Cutscene** (ghost floats skyward → blinding flash restores human body → gently descends to land).

### 5. Total Server Wipe — **The Ashen Gaol Citadel** (`220×72`, v4)
- When all online players fall (`2+` connected), a full-screen **Hellfire Portal Demon-Hands Drag Cutscene** drags every ghost into **The Ashen Gaol** (multiple arms from one portal when multiple ghosts fall!), confiscates gear safely into the world-persisted `ConfiscationVault`, equips fitted **Burlap Prison Rags**, and wakes everyone up in **Cell Block A**.
- Dying inside prison respawns you inside **Cell Block A** — never back to ghost mode or the surface.
- Guards and the **Warden of the Pit** stay **passive until you attempt to escape** (attack a guard, unlock the vault, breach the cathedral, or light The Black Chapel).
- **7 Connected City Districts:** Cell Block A, Brimstone Quarry & Foundry (regenerating `BrimstoneOre`, Hellforge, Anvil, Minecart Tracks), Ashen Market Plaza (Demon Warden merchant selling **Ashen Cleaver**, **Volcano**, **Healing Potions**, **Vault Lockpick**, Campfire, Heart Lantern), Guard Barracks, Undercroft Sewers (hidden contraband stash), Gilded Confiscation Vault Keep, and **The Black Chapel Cathedral**.
- **Two verified escape routes** (Upper City or Undercroft Sewers) leading to **The Black Chapel Altar**.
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

## Installation

### Option A: One-Click Windows Installer (Recommended)
1. Download **`Gravebound-Setup-v3.2.1.exe`** from [Releases](https://github.com/youngtoaster/gravebound/releases/latest).
2. Double-click it, click **Install Gravebound** (auto-detects your `tModLoader\Mods` folder and enables the mod in `enabled.json`).
3. Launch **tModLoader**.

### Option B: Manual `.tmod`
1. Download **`Gravebound.tmod`** from [Releases](https://github.com/youngtoaster/gravebound/releases/latest).
2. Drop it into `Documents\My Games\Terraria\tModLoader\Mods\` (or OneDrive equivalent).
3. Enable **Gravebound** in-game under **Workshop → Manage Mods**.

---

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

## Building from Source
Requires **.NET 8.0 SDK** and **Terraria + tModLoader** (Steam).

```powershell
dotnet build Gravebound.csproj -c Release
```
