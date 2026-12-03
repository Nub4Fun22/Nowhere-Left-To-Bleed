# Nowhere Left To Bleed — Living Architecture Map

> **Repository:** `https://github.com/Nub4Fun22/Nowhere-Left-To-Bleed`  
> **Engine & Stack:** Unity 6 / Unity 2022.3 LTS · URP · C# 9.0 · Unity Input System · Unity PhysX (`ConfigurableJoint`) · `Unity.AI.Navigation` (`NavMeshSurface`)  
> **AI Policy:** 100% local, deterministic Utility AI + FSM (zero live paid APIs). Offline-generated AI TTS/SFX clips routed via event cues.  
> **Living Document Status:** Phase 1 Complete (Core Architecture, EventBus, Contracts, ScriptableObjects) · Phases 2–4 Mapped

---

## 1. Architectural Pillars

1. **Compile-Time Enforced Decoupling (`.asmdef` Boundaries):**
   - `NLTB.Core` has **zero** external package or gameplay-module dependencies.
   - Feature assemblies (`NLTB.WorldGen`, `NLTB.Player`, `NLTB.Anatomy`, `NLTB.AI`, `NLTB.UI`, `NLTB.Audio`) reference **only** `NLTB.Core` (plus engine UPM packages introduced in Phases 2–4).
   - Feature modules **never** directly reference one another, eliminating circular dependencies at compile time.
2. **Zero-Allocation `GameEventBus`:**
   - Every event payload is an immutable `readonly struct` implementing `IGameEvent`.
   - Generic static channels (`GameEventBus.Channel<T>`) dispatch in `O(1)` without dictionary lookups or boxing, isolate subscriber exceptions, defer re-entrant subscriptions/unsubscriptions safely, and auto-reset on Unity `SubsystemRegistration` (safe when Domain Reload is disabled).
3. **Data-Driven Combat & Psychology:**
   - Weapons (`WeaponData`) and NPC archetypes (`NPCProfileData`) are authored as `ScriptableObject` assets with `OnValidate()` invariants so designers tune lethality, limb trauma, morale contagion, and perception without touching C#.
4. **Decoupled Judge Telemetry (`F3`):**
   - `DebugTelemetryRegistry` in `NLTB.Core` bridges `IWorldTelemetrySource`, `INpcTelemetrySource`, and a fixed-capacity `NoiseEmittedEvent` ring buffer so `NLTB.UI` renders live Seed, NPC states, Morale/Pain bars, per-limb HP, and active noise events with zero coupling to `WorldGen`, `AI`, or `Anatomy`.

---

## 2. System & Event-Flow Architecture

```mermaid
flowchart TB
    subgraph CORE["NLTB.Core (Zero Feature Dependencies)"]
        BUS["GameEventBus\n(Zero-Alloc Generic Channels)"]
        SET["GameSettings\n(GoreLevel, F3, Input/Audio Prefs)"]
        TEL["DebugTelemetryRegistry\n(Seed, NPC Snapshots, Noise Ring Buffer)"]
        DATA["ScriptableObject Data\nWeaponData · NPCProfileData"]
        IFACE["Interfaces & Contracts\nILimbHitbox · IAnatomicalEntity · IDamageable\nIBarricadeable · IVentNode · IUtilitySabotageable"]
    end

    subgraph WORLD["NLTB.WorldGen (Phase 4)"]
        SEED["SeedManager & HouseGenerator\n(RoomModules + VentNetwork)"]
        NAV["Runtime NavMeshSurface Baker"]
        UTIL["Doors / Barricades / Power & Phone Utilities"]
    end

    subgraph PLAYER["NLTB.Player (Phases 2 & 4)"]
        FPC["FPS Controller & Stamina"]
        PARKOUR["Tactical Traversal\n(Vault / Mantle / Vent Crawl)"]
        WEP["Weapon Controller\n(Knife, Crowbar/Hatchet, Pistol)"]
        FEEL["Hitstop & Directional Camera Shake"]
    end

    subgraph ANATOMY["NLTB.Anatomy (Phase 2)"]
        HITBOX["LimbHitbox x6\n(Head, Torso, L/R Arm, L/R Leg)"]
        RAG["ActiveRagdollController\n(ConfigurableJoint Impulses & Limp/Crawl/Disarm)"]
        GORE["Pooled URP Decal Projector\n(Wounds, Splatters, Bleed Trails)"]
    end

    subgraph AI["NLTB.AI (Phase 3)"]
        PERC["Perception System\n(Vision Cones + Footstep/Gun/Vent Hearing)"]
        UTILAI["Utility AI + Slasher FSM\n(Investigate, Barricade, CallPolice, Fight, Flee)"]
        MORALE["Contagious Morale & Pain Engine"]
    end

    subgraph UI["NLTB.UI (Phases 3 & 4)"]
        F3["F3 Judge Debug Overlay"]
        HUD["HUD, Pause Menu & Gore Toggle"]
        MENU["Quick Start Seed & Objective Menu"]
    end

    subgraph AUDIO["NLTB.Audio (Phases 2 & 3)"]
        SFX["Event-Driven Impact & Foley Audio"]
        TTS["Offline AI TTS Voice Bark Player"]
    end

    %% WorldGen -> Core
    SEED -->|"LevelGenerationStartedEvent\nLevelGeneratedEvent"| BUS
    NAV -->|"NavMeshRebakedEvent"| BUS
    UTIL -->|"BarricadeStateChangedEvent\nUtilitySabotagedEvent"| BUS
    SEED -.->|"IWorldTelemetrySource"| TEL

    %% Player -> Core
    WEP -->|"ILimbHitbox / IBarricadeable"| IFACE
    WEP -->|"PlayerAttackPerformedEvent\nWeaponImpactEvent\nHitstopRequestedEvent\nCameraShakeRequestedEvent"| BUS
    PARKOUR -->|"PlayerTraversalStateChangedEvent\nNoiseEmittedEvent (VentCrawl)"| BUS
    FPC -->|"PlayerStaminaChangedEvent\nNoiseEmittedEvent (Footsteps)"| BUS
    BUS -->|"HitstopRequestedEvent\nCameraShakeRequestedEvent"| FEEL

    %% Anatomy <-> Core
    HITBOX -->|"LimbDamagedEvent\nLimbCrippledEvent\nEntityDisarmedEvent\nEntityIncapacitatedEvent"| BUS
    HITBOX -->|"RagdollImpulseEvent\nBleedTickEvent"| BUS
    BUS -->|"LimbDamagedEvent\nBleedTickEvent\nGoreLevelChangedEvent"| GORE
    BUS -->|"RagdollImpulseEvent"| RAG

    %% AI <-> Core
    BUS -->|"NoiseEmittedEvent\nUtilitySabotagedEvent"| PERC
    BUS -->|"LimbDamagedEvent (Brutal)\nLimbCrippledEvent\nEntityIncapacitatedEvent"| MORALE
    PERC --> UTILAI
    MORALE --> UTILAI
    UTILAI -->|"NpcStateChangedEvent\nNpcMoraleChangedEvent\nPoliceCallStateChangedEvent\nVoiceBarkRequestedEvent"| BUS
    UTILAI -.->|"INpcTelemetrySource"| TEL

    %% UI <-> Core
    TEL -->|"Zero-Alloc Snapshots"| F3
    SET <-->|"GoreLevelChangedEvent\nDebugOverlayToggledEvent"| HUD
    BUS -->|"ObjectiveUpdatedEvent\nPoliceCallStateChangedEvent\nPlayerWeaponEquippedEvent"| HUD

    %% Audio <- Core
    BUS -->|"WeaponImpactEvent\nBarricadeStateChangedEvent"| SFX
    BUS -->|"VoiceBarkRequestedEvent"| TTS
```

---

## 3. Emergent Slasher-Movie AI State Machine

```mermaid
stateDiagram-v2
    [*] --> IdleRoutine

    IdleRoutine --> InvestigateNoise : Hear footsteps or vent crawl
    IdleRoutine --> AlertSearch : Glance player or hear gunshot

    InvestigateNoise --> IdleRoutine : Search timer expires
    InvestigateNoise --> AlertSearch : Confirm threat or repeated vent noise

    AlertSearch --> BarricadeRoom : High SelfPreservation and door nearby
    AlertSearch --> CallPolice : Phone utility active and safe distance
    AlertSearch --> FightBack : Armed and Morale >= FightBackMin
    AlertSearch --> PanicFlee : Morale < PanicThreshold

    BarricadeRoom --> CallPolice : Door barricaded
    BarricadeRoom --> PanicFlee : Barricade breached or player exits vent

    CallPolice --> PanicFlee : Interrupted by player or phone/power cut
    CallPolice --> [*] : Police timer completes - Run Defeat

    FightBack --> PanicFlee : Disarmed or Morale collapse
    PanicFlee --> HideOrBeg : Cornered and Morale < HideOrBegThreshold

    IdleRoutine --> WoundedCrawl : Both legs crippled or kneeling shock
    AlertSearch --> WoundedCrawl : Leg trauma
    FightBack --> WoundedCrawl : Leg trauma
    PanicFlee --> WoundedCrawl : Leg trauma
    HideOrBeg --> WoundedCrawl : Leg trauma

    WoundedCrawl --> Incapacitated : Lethal Head/Torso trauma, Pain shock, or Bleed-out
    FightBack --> Incapacitated : Lethal trauma
    PanicFlee --> Incapacitated : Lethal trauma
    CallPolice --> Incapacitated : Lethal trauma
    BarricadeRoom --> Incapacitated : Lethal trauma
    HideOrBeg --> Incapacitated : Lethal trauma
```

---

## 4. Module & Folder Structure

| Assembly / Folder | Phase | References | Responsibilities |
| :--- | :---: | :--- | :--- |
| `Assets/Scripts/Core/` (`NLTB.Core`) | **1** | *(None — pure UnityEngine)* | `GameEventBus`, `GameSettings`, `DebugTelemetryRegistry`, Enums, `IGameEvent` structs, Interfaces, `WeaponData`, `NPCProfileData` |
| `Assets/Scripts/Anatomy/` (`NLTB.Anatomy`) | **2** | `NLTB.Core`, URP *(Phase 2)* | `LimbHitbox`, `AnatomicalHealthController`, `ActiveRagdollController`, `BloodDecalPooler` (`URP Decal Projector`) |
| `Assets/Scripts/Player/` (`NLTB.Player`) | **2, 4** | `NLTB.Core`, InputSystem *(Phase 2)* | `FirstPersonController`, `WeaponController`, `HitstopController`, `CameraShakeController`, `TacticalTraversalController` (Vault/Mantle/Vent) |
| `Assets/Scripts/Audio/` (`NLTB.Audio`) | **2, 3** | `NLTB.Core` | `CombatAudioController`, `VoiceBarkAudioController` (offline AI TTS clips) |
| `Assets/Scripts/AI/` (`NLTB.AI`) | **3** | `NLTB.Core`, AI.Navigation *(Phase 3)* | `NpcPerceptionSensor`, `NpcMoraleController`, `NpcUtilityBrain`, `NpcStateMachine`, `NpcBarricadeAction`, `NpcPoliceCallAction` |
| `Assets/Scripts/UI/` (`NLTB.UI`) | **3, 4** | `NLTB.Core`, InputSystem *(Phase 3)* | `JudgeDebugOverlay` (`F3`), `GameplayHudController`, `PauseSettingsMenu` (Gore Toggle), `QuickStartMenuController` |
| `Assets/Scripts/WorldGen/` (`NLTB.WorldGen`) | **4** | `NLTB.Core`, AI.Navigation *(Phase 4)* | `SeedManager`, `HouseGenerator`, `RoomModule`, `VentNetwork`, `BarricadeableDoor`, `UtilitySabotagePoint`, `RuntimeNavMeshBaker` |

### Core Files Implemented in Phase 1
- **Bus & Settings:** `Assets/Scripts/Core/GameEventBus.cs`, `Assets/Scripts/Core/GameSettings.cs`
- **Telemetry Hub:** `Assets/Scripts/Core/Telemetry/DebugTelemetryRegistry.cs`
- **ScriptableObjects:** `Assets/Scripts/Core/Data/WeaponData.cs`, `Assets/Scripts/Core/Data/NPCProfileData.cs`
- **Enums:** `Assets/Scripts/Core/Enums/{AnatomyEnums,WeaponEnums,AIEnums,GameplayEnums}.cs`
- **Interfaces:** `Assets/Scripts/Core/Interfaces/{ICombatInterfaces,IInteractionInterfaces,ITelemetryInterfaces}.cs`
- **Event Contracts:** `Assets/Scripts/Core/Events/{IGameEvent,AnatomyEvents,PlayerEvents,AIEvents,WorldGenEvents,GameplayEvents}.cs`

---

## 5. `GameEventBus` Event Catalog

| Event Struct | Source File | Primary Publisher(s) | Primary Subscriber(s) |
| :--- | :--- | :--- | :--- |
| `LimbDamagedEvent` | `Core/Events/AnatomyEvents.cs` | `Anatomy` | `Anatomy` (DecalPooler), `AI` (Contagion), `Audio`, `UI` |
| `LimbCrippledEvent` | `Core/Events/AnatomyEvents.cs` | `Anatomy` | `AI` (Mobility/Morale), `Audio`, `UI` |
| `EntityDisarmedEvent` | `Core/Events/AnatomyEvents.cs` | `Anatomy` | `AI` (Drop FightBack), `Audio` |
| `EntityIncapacitatedEvent` | `Core/Events/AnatomyEvents.cs` | `Anatomy` | `AI` (AllyDowned Contagion), `WorldGen`/RunManager (Objectives), `Audio`, `UI` |
| `RagdollImpulseEvent` | `Core/Events/AnatomyEvents.cs` | `Anatomy` | `Anatomy` (`ActiveRagdollController`) |
| `BleedTickEvent` | `Core/Events/AnatomyEvents.cs` | `Anatomy` | `Anatomy` (`BloodDecalPooler`) |
| `PlayerWeaponEquippedEvent` | `Core/Events/PlayerEvents.cs` | `Player` | `UI` (HUD), `Audio` |
| `PlayerAttackPerformedEvent` | `Core/Events/PlayerEvents.cs` | `Player` | `Audio`, `UI` (Ammo/Crosshair) |
| `WeaponImpactEvent` | `Core/Events/PlayerEvents.cs` | `Player` | `Audio`, `Anatomy` (VFX/Decal) |
| `PlayerStaminaChangedEvent` | `Core/Events/PlayerEvents.cs` | `Player` | `UI` (HUD) |
| `PlayerTraversalStateChangedEvent` | `Core/Events/PlayerEvents.cs` | `Player` | `Audio`, `UI` |
| `PlayerHealthChangedEvent` | `Core/Events/PlayerEvents.cs` | `Player` | `UI` (HUD), `Audio` |
| `HitstopRequestedEvent` | `Core/Events/PlayerEvents.cs` | `Player` / `Anatomy` | `Player` (`HitstopController`) |
| `CameraShakeRequestedEvent` | `Core/Events/PlayerEvents.cs` | `Player` / `Anatomy` | `Player` (`CameraShakeController`) |
| `NoiseEmittedEvent` | `Core/Events/AIEvents.cs` | `Player`, `AI`, `WorldGen` | `AI` (Perception), `Core` (`DebugTelemetryRegistry`), `Audio` |
| `NpcStateChangedEvent` | `Core/Events/AIEvents.cs` | `AI` | `Audio`, `UI` |
| `NpcMoraleChangedEvent` | `Core/Events/AIEvents.cs` | `AI` | `UI`, `Audio` |
| `NpcAlertedEvent` | `Core/Events/AIEvents.cs` | `AI` | `Audio`, `UI` |
| `PoliceCallStateChangedEvent` | `Core/Events/AIEvents.cs` | `AI` | `UI` (Urgent Alert), `Audio`, RunManager |
| `VoiceBarkRequestedEvent` | `Core/Events/AIEvents.cs` | `AI`, `Anatomy` | `Audio` (Offline TTS Player) |
| `LevelGenerationStartedEvent` | `Core/Events/WorldGenEvents.cs` | `WorldGen` | `UI` (Loading), `AI` (Reset) |
| `LevelGeneratedEvent` | `Core/Events/WorldGenEvents.cs` | `WorldGen` | `Player` (Spawn), `UI`, `Audio` |
| `NavMeshRebakedEvent` | `Core/Events/WorldGenEvents.cs` | `WorldGen` | `AI` (Enable `NavMeshAgent`) |
| `BarricadeStateChangedEvent` | `Core/Events/WorldGenEvents.cs` | `WorldGen` / `AI` | `Audio`, `AI`, `UI` |
| `UtilitySabotagedEvent` | `Core/Events/WorldGenEvents.cs` | `WorldGen` | `AI` (Interrupt `CallPolice` / Darken Vision), `Audio`, `UI` |
| `RunStateChangedEvent` | `Core/Events/GameplayEvents.cs` | RunManager / `UI` | All Modules (Pause/Resume/End) |
| `ObjectiveUpdatedEvent` | `Core/Events/GameplayEvents.cs` | RunManager | `UI` (HUD), `Audio` |
| `GoreLevelChangedEvent` | `Core/Events/GameplayEvents.cs` | `Core` (`GameSettings`) | `Anatomy` (`BloodDecalPooler`), `UI` |
| `DebugOverlayToggledEvent` | `Core/Events/GameplayEvents.cs` | `Core` (`GameSettings`) | `UI` (`JudgeDebugOverlay`) |

---

## 6. Debugging Cheat Sheet

| Observed Symptom | Most Likely Cause | Exact Scripts / Contracts to Inspect |
| :--- | :--- | :--- |
| **Compile error: circular reference or missing type between gameplay folders** | A script in `Player`, `AI`, `Anatomy`, `WorldGen`, `UI`, or `Audio` tried to directly import another feature assembly. | Check the module's `.asmdef` under `Assets/Scripts/<Module>/`. Move shared contracts to `Assets/Scripts/Core/Interfaces/` or communicate via `GameEventBus.cs`. |
| **Events stop firing or double-fire after restarting Play Mode (Fast Enter Play Mode)** | Static subscriber leak or missing `Unsubscribe` in `OnDisable()`. | Check `GameEventBus.cs` (`ResetOnSubsystemRegistration`) and verify every `OnEnable` subscription has a matching `Unsubscribe` in `OnDisable`. |
| **Weapon swing passes through NPC without damaging specific limbs** | Collider lacks `ILimbHitbox` implementation, layer mask excludes limb hitboxes, or `Range`/`HitRadius` is too small. | Inspect `Assets/Scripts/Core/Interfaces/ICombatInterfaces.cs` (`ILimbHitbox`), `WeaponData.cs` (`LightAttack` / `HeavyAttack`), and Phase 2 `LimbHitbox` + `WeaponController`. |
| **Leg trauma does not trigger limping/crawling, or arm trauma does not disarm** | `CrippledThresholdNormalized` too low, or AI/Ragdoll not subscribing to `LimbCrippledEvent` / `EntityDisarmedEvent`. | Inspect `NPCProfileData.cs` (`LimbHealthProfile`), `AnatomyEvents.cs`, and Phase 2/3 `AnatomicalHealthController` + `NpcLocomotion`. |
| **Blood decals stop spawning or cause frame drops below 60 FPS** | `GoreLevel` set to `Standard` (reduced decals), URP Decal Renderer Feature disabled on URP Asset, or pool exhausted without recycling oldest decal. | Inspect `GameSettings.cs` (`GoreLevel`), `LimbDamagedEvent` / `BleedTickEvent`, and Phase 2 `BloodDecalPooler`. |
| **NPC ignores player crawling through air vents** | Player vent traversal not publishing `NoiseEmittedEvent` with `IsInsideVent = true`, or `VentNoiseSensitivityMultiplier` set too low. | Inspect `AIEvents.cs` (`NoiseEmittedEvent`), `NPCProfileData.cs` (`NpcPerceptionProfile`), and Phase 3 `NpcPerceptionSensor`. |
| **Witnessing brutal trauma or ally death does not cause nearby NPCs to panic** | `IsBrutalTrauma` not exceeding `brutalTraumaDamageThreshold`, or `ContagionWitnessRadius` / LOS check blocking morale drop. | Inspect `NPCProfileData.cs` (`brutalTraumaDamageThreshold`, `NpcPsychologyProfile`) and `AnatomyEvents.cs` (`LimbDamagedEvent`, `EntityIncapacitatedEvent`). |
| **NPC finishes calling police even after phone line/power is cut** | `UtilitySabotagedEvent` not published with `UtilityType.PhoneLine` / `PowerBox`, or `CallPolice` state not subscribed to `UtilitySabotagedEvent`. | Inspect `WorldGenEvents.cs` (`UtilitySabotagedEvent`), `IInteractionInterfaces.cs` (`IUtilitySabotageable`), and Phase 3 `NpcPoliceCallAction`. |
| **Barricaded door ignores Crowbar/Hatchet hits** | `WeaponData.canBreakBarricades` is `false` or hit raycast didn't resolve `IBarricadeable`. | Inspect `WeaponData.cs` (`CanBreakBarricades`, `GetBarricadeDamage`) and `IInteractionInterfaces.cs` (`IBarricadeable`). |
| **F3 Judge Debug Overlay shows empty NPC list, missing Seed, or no Noise pings** | NPC/WorldGen didn't register with `DebugTelemetryRegistry` in `OnEnable`, or `DebugTelemetryRegistry.EnsureSubscribed()` wasn't active. | Inspect `Assets/Scripts/Core/Telemetry/DebugTelemetryRegistry.cs`, `ITelemetryInterfaces.cs`, and `GameSettings.cs` (`ToggleDebugOverlay`). |
| **NPCs freeze or fail to pathfind after seeded house generation** | `NavMeshAgent` enabled before `NavMeshRebakedEvent`, or generated `RoomModule` doorways lack NavMesh connectivity. | Inspect `WorldGenEvents.cs` (`NavMeshRebakedEvent`) and Phase 4 `HouseGenerator` + `RuntimeNavMeshBaker`. |
| **Same Seed produces different house layouts across runs** | `UnityEngine.Random` used instead of isolated `System.Random` streams per generation stage. | Inspect Phase 4 `SeedManager` and `HouseGenerator` (ensure deterministic isolated PRNG streams). |

---

## 7. Unity Project Setup Checklist (Required UPM Packages for Phases 2–4)

- **Universal RP (`com.unity.render-pipelines.universal`)** — URP rendering + **Decal Renderer Feature** enabled on the active URP Renderer asset (required for pooled `URP Decal Projector` wounds & blood splatters).
- **Input System (`com.unity.inputsystem`)** — New Input System for responsive FPS movement, input-buffered combat, tactical parkour, and `F3` overlay toggle.
- **AI Navigation (`com.unity.ai.navigation`)** — Runtime `NavMeshSurface` baking after procedural house generation.
