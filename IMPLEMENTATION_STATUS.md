# RBMK-1000 — Implementation Status

Survival-horror demo. Living progress tracker. Updated 2026-06-18.

**Hard constraints (do not violate):** classic `KeyCode` input only (no new Input System) ·
no external packages · no TextMeshPro · fix existing systems before adding new ones ·
the builder must clear the old level before rebuilding (done — never stack duplicates again).

---

## Status by system

Legend: ✅ done · 🟡 working, can improve · 🔧 partial/known gaps · ⬜ not started

| System | % | State | Notes / what's left |
|---|---:|:--:|---|
| Player movement (FPS controller) | 95% | ✅ | Walk/sprint/crouch/jump solid. |
| Crouch + vent entry | 90% | ✅ | Collider snaps so vents are enterable instantly. |
| Player stamina | 90% | ✅ | **New** — sprint/axe drain, regen delay, stimulant infinite mode. |
| Survival HUD (`PlayerHUD`) | 80% | ✅ | **New** — HP/stamina bars, weapon/ammo, status; Canvas or OnGUI. |
| Axe light/heavy attacks | 85% | ✅ | **New** — LMB light, RMB heavy; stamina + scaled noise. |
| Stimulant pill (stamina) | 85% | ✅ | **New** — infinite stamina + speed for 15s; use from grid or P. |
| Locker hiding | 80% | ✅ | **New** — hide/exit, enemies stop chasing while hidden. |
| Motion tracker / radar | 80% | ✅ | **New** (`MotionDetectorUI`) — OnGUI radar, player-relative blips. |
| Grid inventory (Tab/I) | 85% | 🟡 | Works; could add drag-to-reorder, item icons. |
| Pickups + "inventory full" | 90% | ✅ | Capacity check + message in place. |
| Health system + health kits | 85% | ✅ | Pick up + use from grid to heal. |
| Gas room (valves / gas / mask) | 90% | 🟡 | Your idea: add wrenches, more props, a second leak. |
| Gas-mask HUD tint | 70% | 🟡 | **Added this session** (procedural brown vignette). Swap for a PNG mask overlay later. |
| Fuse puzzle (3 fuses → box → door) | 85% | 🟡 | Works; could add a "wrong order" failure state. |
| Keypad door | 95% | ✅ | **Fixed** — destroys door on correct code. |
| Night vision goggles | 85% | 🟡 | Works; battery drain tuned. Could add lens grain. |
| Lighting / dark ambience | 80% | 🟡 | Near-black ambient + point lights. |
| Enemy core (physics movement) | 85% | ✅ | **Fixed** — Rigidbody collision, no more wall-phasing. |
| Regular zombie | 80% | 🟡 | Basic chase/attack. |
| Rusher enemy | 75% | 🟡 | Fast variant. |
| Exploding zombie | 80% | 🟡 | Dormant until you have a pistol; AoE on death. |
| **Blind sound enemy** | 80% | ✅ | **Overhauled this session** — Idle→Investigate→Lock-on lunge, 5 m lock rule, glass detection. |
| Broken-glass noise trap | 80% | ✅ | **Added** — crunches even while crouched. |
| Acid-spitting zombie | 85% | ✅ | **Added** — `AcidZombie` spits `AcidGlob` → `AcidPool` DoT; melee up close. In the final room. |
| Inventory weight / encumbrance | 85% | ✅ | **Added** — `PlayerLoad`: heavier bag = slower run + faster sprint drain. HUD weight bar. |
| Throwable glass bottles | 90% | ✅ | **Added** — `BottleThrower` ([F]) → `ThrownBottle` shatters (BottleBreak noise), lures sound enemies. |
| Global noise system | 85% | ✅ | **Added** — `NoiseEventSystem` + `NoiseType` + `INoiseListener`. All emitters route through it; blind enemies subscribe. |
| Blind enemy tongue/grab/stun | 80% | ✅ | **Added** — `TongueProjectile` + `PlayerGrabHandler` (mash-E) + stun state + hunting escalation. |
| Dark maze section | 80% | ✅ | **Added** — `Level_DarkMaze`: 4 switches, 2 blind zombies, 10 batteries, 6 bottles, 4 lockers, 3 vents, 5 glass floors. |
| Maze switch system | 90% | ✅ | **Added** — `MazeSwitch` + `MazeSwitchManager` → opens `MazeExitDoor` when all 4 on. |
| Glass-shard noise floor | 90% | ✅ | **Added** — `GlassShardFloor` trigger zones (GlassStep, 0.6s cooldown). |
| Vent escape (teleport) | 85% | ✅ | **Added** — `VentEscape` teleports player to a linked exit; enemies can't follow. |
| Spitter gallery section | 80% | ✅ | **Added** — `Level_SpitterGallery`: shotgun + shells, 3 acid spitters, cover, clear-to-exit via `ShooterSectionManager`. |
| Shotgun (pellet spread) | 85% | ✅ | **Upgraded** — 8 pellets, 6° spread, per-pellet damage, 35m noise, breaks barricades. |
| Blind enemy w/ rope-pull (harpoon) | 0% | ⬜ | Spec below. |
| Motion tracker (radar core) | 80% | ✅ | Done via `MotionDetectorUI` (OnGUI). Canvas-sprite version still optional. |
| Barricade-release demo room | 0% | ⬜ | Spec below — shows the tracker off. |
| Maze level (3 hidden switches) | 0% | ⬜ | Spec below. New level past the barricaded vent. |
| Modern health bar / HUD redesign | 55% | 🔧 | Functional HUD done; "modern" sprite skin still needs UI art from you. |
| Security room | 80% | 🟡 | Pistol + exploding zombie here. |
| Final combat room | 70% | 🟡 | Needs pacing/encounter tuning. |
| Vent escape / ending | 70% | 🟡 | End trigger works. |
| Audio / SFX | 10% | 🔧 | Almost none yet. Needs sound files (list below). |
| Save / checkpoint | 0% | ⬜ | Not requested yet. |

---

## Changed this session

- **Crouch/vent fix** — collider snaps to crouch height instantly (was lerping, which
  blocked vent entry for ~0.15 s). Added a headroom check so you can't stand up into a
  ceiling. Vent ceiling raised to the lore-stated 1.3 m for a forgiving gap.
- **Blind enemy overhaul** (`BlindSoundEnemy.cs`) — real 3-state AI. Fixed a latent bug
  where its noise-investigation never ran (Tick was gated behind a 2.5 m range).
  Now: hears noise → investigates → locks on within 5 m → **lunges at ~1.9× speed**.
- **Broken glass** (`GlassShards.cs`) — floor patch that betrays you even while crouching.
- **Gas-mask tint** — warm brown wash + dark vignette while the mask is on.
- **Acid-spitting zombie** (`AcidZombie`/`AcidGlob`/`AcidPool`) — ranged enemy that lobs acid
  globs leaving DoT puddles; bites only at point blank. Placed in the final combat room so its
  cover pillars finally matter.
- **Weight system** (`PlayerLoad`) — sums per-item weight each frame; below a comfort threshold
  no penalty, above it move speed drops and sprint stamina drains faster (both ramp to a cap).
  Reads into `SimpleFPSController` (speed) and `PlayerStamina` (drain); HUD shows a weight bar.
- **Throwable bottles** (`BottleThrower`/`ThrownBottle`) — press **F** to lob a glass bottle; it
  shatters on impact and emits a noise event *at the landing point*, so `BlindSoundEnemy` walks
  off to investigate. The clearest demonstration of the freedom pillar: distract instead of fight.

---

## Roadmap (next features) — specs

### 1. Acid-spitting zombie  `AcidZombie : EnemyBase`
- At mid range, stops and **spits a projectile** (`AcidGlob` prefab: small sphere + Rigidbody).
- On hit: damage the player and spawn an **acid pool** (flat trigger disc) that deals
  damage-over-time for ~5 s, then fades.
- Cooldown between spits; melee if you get close.
- *No new packages — projectile is a primitive sphere.*

### 2. Blind enemy with rope-pull  (extends `BlindSoundEnemy`)
- If locked on and the player gets **far** (e.g. > 8 m), fire a "harpoon" raycast toward
  the player. On hit, **reel the player in** (lerp player toward the enemy over ~0.4 s,
  briefly locking look/move).
- Telegraph with a line-renderer rope + a wind-up delay so it's dodgeable.
- Cooldown so it can't chain-pull.

### 3. Motion tracker  (Alien-Isolation style)  `MotionTracker`
- Toggle with a key (proposed **M**). Handheld radar drawn in OnGUI.
- Shows **blips only for things that MOVED** since the last sweep (stationary = invisible),
  inside a range ring with a sweeping line + a "ping" sound that rises as contacts near.
- Reads enemy positions from `EnemyRegistry`; compares last/most-recent positions to
  decide "moving".

### 4. Barricade-release demo room  (teaches the tracker)
- A sealed room of zombies behind a `BreakableBarricade`. They idle (no blips).
- Break the barricade → they pour out → they light up the tracker as moving blips.
- Placed so you find the tracker just before this room.

### 5. Maze level (past the barricaded vent)  — **new level**
- Labyrinth of corridors + crawl-vents. Goal: flip **3 hidden switches** to open the exit.
- Each switch in a dead-end/vent branch. Blind enemies (incl. the rope-pull variant) patrol.
- A central locked door opens only when all 3 switches are on (reuse fuse-box "all-on" logic).

---

## 🛒 Asset shopping list — what I need you to grab

All free / CC0, all drop-in (PNGs and WAVs only — **no Unity packages, no TMP**).
Put files where noted; tell me the filenames and I'll wire them up.

**Priority A — HUD redesign (blocks the "modern health bar"):**
1. **UI kit (bars, frames, icons)** — Kenney "UI Pack" / "UI Pack RPG Expansion" (kenney.nl, CC0).
   Grab a health-bar fill + frame PNG. → `Assets/Art/UI/`
2. **Gas-mask overlay PNG** — a mask frame with two eye-holes, transparent background
   (search "gas mask overlay png transparent", or itch.io HUD overlays). → `Assets/Art/Overlays/`

**Priority B — atmosphere / the new mechanics:**
3. **Motion-tracker / radar sprite** — Kenney "Sci-Fi RTS" or any radar UI PNG. → `Assets/Art/UI/`
4. **Sound effects (freesound.org, filter CC0):** glass crunch, wet acid splat, monster
   growl/screech, radar ping/blip, heartbeat, metal barricade break. → `Assets/Audio/SFX/`
5. **Ambient drone loop** (low industrial hum). → `Assets/Audio/Ambience/`

**Priority C — visual upgrade (optional, later):**
6. **PSX-style humanoid/monster models** (Sketchfab CC, itch.io low-poly horror packs) to
   replace the capsule enemies. → `Assets/Art/Models/`

> When you add files, just paste the paths/names here or tell me — I'll hook them into the
> HUD, gas mask, tracker, and enemies. Until then everything runs on the procedural
> placeholders I've built so nothing is blocked.

---

## How to run / rebuild
**Tools → Survival Horror Demo → Build Blockout Map** (clears any old build first).
Controls: WASD move · Shift sprint · **C crouch** · E interact · G gas mask · R radio ·
N night vision · 1 axe · 2 pistol · LMB attack · Tab/I inventory.
