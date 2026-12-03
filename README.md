# Nowhere Left To Bleed

> **Ultimate AI Game Hackathon Submission**  
> A gritty, stylized 3D tactical slasher & infiltration game built in **Unity (URP / C#)**.

## Overview
**Nowhere Left To Bleed** blends the tight, dense neighborhood scale of *Schedule I* with the claustrophobic tension of classic slasher thrillers. Play through a focused revenge intro or jump straight into **Quick Start**—a deterministic, seed-generated multi-story house where every run forces you to adapt.

### Core Features
* **Seeded Procedural Houses:** Deterministic modular generation (basement, multi-floor rooms, roof access, interconnected air vents) with automatic runtime `NavMeshSurface` baking.
* **Localized Anatomical Combat & Active Ragdolls:** Per-limb hitboxes (`Head`, `Torso`, `Arms`, `Legs`) with physical consequences (limping, disarming, crawling), directional physics impulses, and object-pooled URP blood/wound decals.
* **Emergent Slasher-Movie AI:** Decoupled Utility AI + State Machine. NPCs react dynamically to footsteps and vent noise, barricade doors, attempt to call the police, and suffer contagious morale/panic drops when witnessing brutal trauma.
* **Tactical Traversal & Focused Arsenal:** Fluid vaulting, ledge mantling, stealth vent crawling, and a tight, high-impact weapon set (Kitchen Knife, Crowbar/Hatchet, Pistol).
* **Judge Debug Overlay (`F3`) & Gore Toggle:** Live on-screen telemetry (current Seed, NPC states, Morale/Pain bars, per-limb HP) plus a `Brutal / Standard` gore setting in the pause menu.

## Controls
* `WASD` — Move | `Shift` — Sprint | `Ctrl` — Crouch / Enter Vents
* `Space` — Jump / Vault / Mantle
* `LMB` / `RMB` — Light / Heavy Attack | `1–3` — Switch Weapons
* `E` — Interact / Break Barricade | `Esc` — Pause & Gore Toggle
* `F3` — Toggle Judge Debug Overlay

## Getting Started (How to Run)
### Playable Build
1. Download the latest release for Windows/Linux from the [Releases](#) page.
2. Extract the archive and run `NowhereLeftToBleed.exe` (no external API keys or internet connection required).

### Run from Source (Unity)
1. Clone the repository:
   ```bash
   git clone [https://github.com/](https://github.com/)<your-username>/nowhere-left-to-bleed.git
