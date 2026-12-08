# 🧬 CELL SHOCK by Jenrick Lim

**CELL SHOCK** is a 3D top-down microscopic arena-brawler built in **Unity 6**. Take control of a reactive White Blood Cell inside a living Petri dish, absorbing pathogens to grow in mass and unleashing bio-electric abilities to knock invading strains off the arena rim.

---

## 🎮 Gameplay Overview

* **Sumo-Style Arena Combat:** Knock 7 distinct pathogen strains off the edge of the wall-less Petri dish while protecting yourself from ring-outs.
* **4 Upgradeable Bio-Abilities:** Spend **ATP** earned mid-run to upgrade your mobility, crowd-control, and ultimate macro-nova skills.
* **Escalating Wave Pressure:** Survive endless waves, special single-strain swarm waves, and **Wave 10+ Carryover Timers** that stack new waves onto surviving enemies if you fall behind.
* **Mitosis Respawn Mechanic:** Falling off the Petri dish triggers a 3-second respawn penalty.

---

## 🕹️ Controls

| Input | Ability / Action | Description |
| :--- | :--- | :--- |
| **`W` `A` `S` `D` / Arrows** | **Move** | Navigate the Petri dish and collide with pathogens. |
| **Mouse Cursor** | **Aim** | Target location for cursor-based skills. |
| **`C`** | **Gulp** | Absorb nearby pathogens to heal/grow larger (up to 2.2x scale). |
| **`Q`** | **Zap** | Blink to cursor position and trigger chain lightning across nearby enemies. |
| **`E`** | **Pop** | Deploy Bio-Mines or activate a Cytokine Vortex (`Left` / `Right Click`). |
| **`X`** | **Cell Shock** | Ultimate full-arena shockwave that blasts swarms and eliminates anything in its way. |
| **`ESC`** | **Pause** | Open the Pause Menu, Settings, or Exit Confirmation modal. |

---

## 🛠️ Technical Features & Architecture

* **Engine:** Unity 6 (Universal Render Pipeline / Standalone PC Build)
* **UI Toolkit HUD & Menus (`ArenaUIToolkitHUD.cs`):** Responsive UXML/USS interface featuring a live animated Main Menu, real-time ATP/Wave/Ultimate HUD, Pause Menu, Exit Confirmation modal, and `PlayerPrefs`-backed Settings (Audio Mixers, Camera FOV, Graphics Quality, Fullscreen).
* **Physics & Raycasting (`WhiteBloodCellController.cs`):** Rigidbody momentum, `Physics.OverlapSphere` AoE detection, ground-plane mouse raycasting for cursor abilities, and coroutine-driven Mitosis respawns.
* **Wave Director (`WaveSpawner.cs`):** Dynamic wave composition across 7 pathogen prefabs, special monotype waves, persistent high-score tracking, and Wave 10+ carryover timers.
* **Procedural Audio & VFX (`AudioManager.cs`, `FallPitAudio.cs`, `VFXManager.cs`):** Runtime DSP-synthesized cellular pops, liquid ring-out splashes, dynamic `LineRenderer` shockwaves/lightning arcs, particle bursts, and camera shake.
