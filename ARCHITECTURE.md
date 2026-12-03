# Nowhere Left To Bleed — Living Architecture Map

> **Repository:** `https://github.com/Nub4Fun22/Nowhere-Left-To-Bleed`  
> **Engine & Stack:** Unity 6 (`6000.3.30f1`) · URP `17.3.0` · C# 9.0 · Unity Input System `1.20.2` (`activeInputHandler: 1`) · Unity PhysX (`ConfigurableJoint`) · `Unity.AI.Navigation` `2.0.17` (`NavMeshSurface`)  
> **AI Policy:** 100% local, deterministic Utility AI + FSM (zero live paid APIs). Offline-generated AI TTS/SFX clips routed via event cues.  
> **Living Document Status:** Phase 1 & Phase 2 Complete (Core EventBus, FPS Combat, 3 Weapons, Active Ragdoll Anatomy, Pooled URP Blood Decals & One-Click Sandbox) · Phases 3–4 Mapped

---

## 1. Architectural Pillars

1. **Compile-Time Enforced Decoupling (`.asmdef` Boundaries):**
   - `NLTB.Core` has **zero** external package or gameplay-module dependencies.
   - Runtime feature assemblies (`NLTB.WorldGen`, `NLTB.Player`, `NLTB.Anatomy`, `NLTB.AI`, `NLTB.UI`, `NLTB.Audio`) reference **only** `NLTB.Core` (plus engine UPM packages such as `Unity.InputSystem`, `Unity.RenderPipelines.Universal.Runtime`, or `Unity.AI.Navigation`).
   - Runtime feature modules **never** directly reference one another, eliminating circular dependencies at compile time.
   - `NLTB.Editor` (`Assets/Editor/NLTB.Editor.asmdef`, `includePlatforms: ["Editor"]`) is Editor-only and composes prefabs, ScriptableObjects, and greybox test scenes without leaking dependencies into player builds.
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

    subgraph PLAYER["NLTB.Player (Phase 2 Complete · Parkour Phase 4)"]
        INP["PlayerInputHandler\n(New Input System + Input Buffering)"]
        FPC["PlayerController\n(WASD, Look, Sprint, Crouch, Jump, Stamina)"]
        WEP["WeaponController & CombatSystem\n(Knife, Crowbar, Pistol · SphereCast/RaycastNonAlloc)"]
        FEEL["HitstopController & CameraShakeController\n(Unscaled-Time Freeze & Directional Kick)"]
    end

    subgraph ANATOMY["NLTB.Anatomy (Phase 2 Complete)"]
        HITBOX["LimbHitbox x6 & AnatomicalHealth\n(Head, Torso, L/R Arm, L/R Leg · Disarm/Limp/Crawl/Bleed)"]
        RAG["ActiveRagdollController\n(PhysX ConfigurableJoint SlerpDrives & PD Balance)"]
        GORE["BloodDecalPool\n(Object-Pooled URP DecalProjector · GoreLevel Aware)"]
    end

    subgraph AI["NLTB.AI (Phase 3)"]
        PERC["Perception System\n(Vision Cones + Footstep/Gun/Vent Hearing)"]
        UTILAI["Utility AI + Slasher FSM\n(Investigate, Barricade, CallPolice, Fight, Flee)"]
        MORALE["Contagious Morale & Pain Engine"]
    end

    subgraph WORLD["NLTB.WorldGen (Phase 4)"]
        SEED["SeedManager & HouseGenerator\n(RoomModules + VentNetwork)"]
        NAV["Runtime NavMeshSurface Baker"]
        UTIL["Doors / Barricades / Power & Phone Utilities"]
    end

    subgraph UI["NLTB.UI (Sandbox HUD Phase 2 · Full UI Phases 3-4)"]
        HUD["SandboxCombatHud\n(Crosshair, Weapon/Ammo, Stamina, Trauma Feed, F3/F4)"]
        F3["F3 Judge Debug Overlay (Phase 3)"]
        MENU["Quick Start Seed & Pause/Gore Menu (Phase 4)"]
    end

    subgraph AUDIO["NLTB.Audio (Phases 2 & 3)"]
        SFX["Event-Driven Impact & Foley Audio"]
        TTS["Offline AI TTS Voice Bark Player"]
    end

    subgraph EDITOR["NLTB.Editor (Editor-Only Tooling)"]
        GEN["Phase2SandboxGenerator\n(One-Click Assets, Prefabs, URP Decal Feature & Scene)"]
    end

    %% Player -> Core
    INP --> FPC
    INP --> WEP
    WEP -->|"ILimbHitbox / IBarricadeable / IDamageable"| IFACE
    WEP -->|"PlayerWeaponEquippedEvent · PlayerAttackPerformedEvent\nWeaponImpactEvent · HitstopRequestedEvent · CameraShakeRequestedEvent"| BUS
    FPC -->|"PlayerStaminaChangedEvent · PlayerTraversalStateChangedEvent\nNoiseEmittedEvent (Footsteps / Gunshot / Melee)"| BUS
    BUS -->|"HitstopRequestedEvent · CameraShakeRequestedEvent"| FEEL

    %% Anatomy <-> Core
    HITBOX -->|"LimbDamagedEvent · LimbCrippledEvent\nEntityDisarmedEvent · EntityIncapacitatedEvent"| BUS
    HITBOX -->|"RagdollImpulseEvent · BleedTickEvent"| BUS
    HITBOX -.->|"INpcTelemetrySource"| TEL
    HITBOX --> RAG
    BUS -->|"LimbDamagedEvent · BleedTickEvent · GoreLevelChangedEvent"| GORE

    %% AI <-> Core
    BUS -->|"NoiseEmittedEvent · UtilitySabotagedEvent"| PERC
    BUS -->|"LimbDamagedEvent (Brutal) · LimbCrippledEvent · EntityIncapacitatedEvent"| MORALE
    PERC --> UTILAI
    MORALE --> UTILAI
    UTILAI -->|"NpcStateChangedEvent · NpcMoraleChangedEvent\nPoliceCallStateChangedEvent · VoiceBarkRequestedEvent"| BUS
    UTILAI -.->|"INpcTelemetrySource"| TEL

    %% WorldGen -> Core
    SEED -->|"LevelGenerationStartedEvent · LevelGeneratedEvent"| BUS
    NAV -->|"NavMeshRebakedEvent"| BUS
    UTIL -->|"BarricadeStateChangedEvent · UtilitySabotagedEvent"| BUS
    SEED -.->|"IWorldTelemetrySource"| TEL

    %% UI <-> Core
    TEL -->|"Zero-Alloc Snapshots"| HUD
    TEL -->|"Zero-Alloc Snapshots"| F3
    SET <-->|"GoreLevelChangedEvent · DebugOverlayToggledEvent"| HUD
    BUS -->|"PlayerWeaponEquippedEvent · PlayerStaminaChangedEvent\nLimbDamagedEvent · LimbCrippledEvent · EntityDisarmedEvent"| HUD

    %% Audio <- Core
    BUS -->|"WeaponImpactEvent · BarricadeStateChangedEvent"| SFX
    BUS -->|"VoiceBarkRequestedEvent"| TTS

    %% Editor tooling
    GEN -.->|"Authors Prefabs, Assets & Scene (Editor Only)"| DATA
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

| Assembly / Folder | Phase | References | Implemented / Planned Scripts |
| :--- | :---: | :--- | :--- |
| `Assets/Scripts/Core/` (`NLTB.Core`) | **1 (Done)** | *(None — pure UnityEngine)* | `GameEventBus`, `GameSettings`, `DebugTelemetryRegistry`, Enums, `IGameEvent` structs, Interfaces, `WeaponData`, `NPCProfileData` |
| `Assets/Scripts/Player/` (`NLTB.Player`) | **2 (Done), 4** | `NLTB.Core`, `Unity.InputSystem` | **Phase 2:** `PlayerInputHandler`, `PlayerController`, `WeaponController`, `CombatSystem`, `HitstopController`, `CameraShakeController` · **Phase 4:** `TacticalTraversalController` (Vault/Mantle/Vent) |
| `Assets/Scripts/Anatomy/` (`NLTB.Anatomy`) | **2 (Done)** | `NLTB.Core`, `Unity.RenderPipelines.Universal.Runtime` | **Phase 2:** `LimbHitbox`, `AnatomicalHealth`, `ActiveRagdollController`, `BloodDecalPool` |
| `Assets/Scripts/UI/` (`NLTB.UI`) | **2 (Partial), 3–4** | `NLTB.Core`, `Unity.InputSystem` | **Phase 2:** `SandboxCombatHud` · **Phase 3:** `JudgeDebugOverlay` (`F3`) · **Phase 4:** `PauseSettingsMenu`, `QuickStartMenuController` |
| `Assets/Editor/` (`NLTB.Editor`) | **2 (Done)** | `NLTB.Core`, `NLTB.Player`, `NLTB.Anatomy`, `NLTB.UI`, `Unity.InputSystem`, URP Runtime/Core | **Phase 2:** `Phase2SandboxGenerator` (`Tools/Nowhere Left To Bleed/Generate Phase 2 Combat Sandbox`) |
| `Assets/Scripts/Audio/` (`NLTB.Audio`) | **3** | `NLTB.Core` | `CombatAudioController`, `VoiceBarkAudioController` (offline AI TTS clips) |
| `Assets/Scripts/AI/` (`NLTB.AI`) | **3** | `NLTB.Core`, `Unity.AI.Navigation` *(Phase 3)* | `NpcPerceptionSensor`, `NpcMoraleController`, `NpcUtilityBrain`, `NpcStateMachine`, `NpcBarricadeAction`, `NpcPoliceCallAction` |
| `Assets/Scripts/WorldGen/` (`NLTB.WorldGen`) | **4** | `NLTB.Core`, `Unity.AI.Navigation` *(Phase 4)* | `SeedManager`, `HouseGenerator`, `RoomModule`, `VentNetwork`, `BarricadeableDoor`, `UtilitySabotagePoint`, `RuntimeNavMeshBaker` |

### Implemented Assets & Scripts Inventory
- **Phase 1 (`NLTB.Core`):** `GameEventBus.cs`, `GameSettings.cs`, `Telemetry/DebugTelemetryRegistry.cs`, `Data/WeaponData.cs`, `Data/NPCProfileData.cs`, `Enums/*.cs`, `Interfaces/*.cs`, `Events/*.cs`
- **Input Configuration:** `Assets/Settings/Input/NLTBInputActions.inputactions` (`Player` + `UI` maps, `KeyboardMouse` + `Gamepad` schemes, `activeInputHandler: 1`)
- **Phase 2 (`NLTB.Player`):** `PlayerInputHandler.cs`, `PlayerController.cs`, `WeaponController.cs`, `CombatSystem.cs`, `HitstopController.cs`, `CameraShakeController.cs`
- **Phase 2 (`NLTB.Anatomy`):** `LimbHitbox.cs`, `AnatomicalHealth.cs`, `ActiveRagdollController.cs`, `BloodDecalPool.cs`
- **Phase 2 (`NLTB.UI`):** `SandboxCombatHud.cs`
- **Phase 2 (`NLTB.Editor`):** `Phase2SandboxGenerator.cs`

---

## 5. `GameEventBus` Event Catalog

| Event Struct | Source File | Primary Publisher(s) | Primary Subscriber(s) |
| :--- | :--- | :--- | :--- |
| `LimbDamagedEvent` | `Core/Events/AnatomyEvents.cs` | `AnatomicalHealth` (`Anatomy`) | `BloodDecalPool` (`Anatomy`), `SandboxCombatHud` (`UI`), `AI` (Contagion), `Audio` |
| `LimbCrippledEvent` | `Core/Events/AnatomyEvents.cs` | `AnatomicalHealth` (`Anatomy`) | `SandboxCombatHud` (`UI`), `AI` (Mobility/Morale), `Audio` |
| `EntityDisarmedEvent` | `Core/Events/AnatomyEvents.cs` | `AnatomicalHealth` (`Anatomy`) | `SandboxCombatHud` (`UI`), `AI` (Drop FightBack), `Audio` |
| `EntityIncapacitatedEvent` | `Core/Events/AnatomyEvents.cs` | `AnatomicalHealth` (`Anatomy`) | `SandboxCombatHud` (`UI`), `AI` (AllyDowned Contagion), RunManager, `Audio` |
| `RagdollImpulseEvent` | `Core/Events/AnatomyEvents.cs` | `AnatomicalHealth` (`Anatomy`) | Diagnostics / `Audio` / `VFX` (impulse applied directly to sibling `ActiveRagdollController`) |
| `BleedTickEvent` | `Core/Events/AnatomyEvents.cs` | `AnatomicalHealth` (`Anatomy`) | `BloodDecalPool` (`Anatomy`) |
| `PlayerWeaponEquippedEvent` | `Core/Events/PlayerEvents.cs` | `WeaponController` (`Player`) | `SandboxCombatHud` (`UI`), `Audio` |
| `PlayerAttackPerformedEvent` | `Core/Events/PlayerEvents.cs` | `CombatSystem` (`Player`) | `Audio`, `UI` |
| `WeaponImpactEvent` | `Core/Events/PlayerEvents.cs` | `CombatSystem` (`Player`) | `Audio`, VFX |
| `PlayerStaminaChangedEvent` | `Core/Events/PlayerEvents.cs` | `PlayerController` (`Player`) | `SandboxCombatHud` (`UI`) |
| `PlayerTraversalStateChangedEvent` | `Core/Events/PlayerEvents.cs` | `PlayerController` (`Player`) | `Audio`, `UI` |
| `PlayerHealthChangedEvent` | `Core/Events/PlayerEvents.cs` | `Player` | `UI`, `Audio` |
| `HitstopRequestedEvent` | `Core/Events/PlayerEvents.cs` | `CombatSystem` (`Player`) | `HitstopController` (`Player`) |
| `CameraShakeRequestedEvent` | `Core/Events/PlayerEvents.cs` | `CombatSystem` (`Player`) | `CameraShakeController` (`Player`) |
| `NoiseEmittedEvent` | `Core/Events/AIEvents.cs` | `PlayerController` / `CombatSystem`, `AI`, `WorldGen` | `DebugTelemetryRegistry` (`Core`), `AI` (Perception), `Audio` |
| `NpcStateChangedEvent` | `Core/Events/AIEvents.cs` | `AI` | `Audio`, `UI` |
| `NpcMoraleChangedEvent` | `Core/Events/AIEvents.cs` | `AI` | `UI`, `Audio` |
| `NpcAlertedEvent` | `Core/Events/AIEvents.cs` | `AI` | `Audio`, `UI` |
| `PoliceCallStateChangedEvent` | `Core/Events/AIEvents.cs` | `AI` | `UI` (Urgent Alert), `Audio`, RunManager |
| `VoiceBarkRequestedEvent` | `Core/Events/AIEvents.cs` | `AI`, `Anatomy` | `Audio` (Offline TTS Player) |
| `LevelGenerationStartedEvent` | `Core/Events/WorldGenEvents.cs` | `WorldGen` | `UI`, `AI` |
| `LevelGeneratedEvent` | `Core/Events/WorldGenEvents.cs` | `WorldGen` | `Player`, `UI`, `Audio` |
| `NavMeshRebakedEvent` | `Core/Events/WorldGenEvents.cs` | `WorldGen` | `AI` (Enable `NavMeshAgent`) |
| `BarricadeStateChangedEvent` | `Core/Events/WorldGenEvents.cs` | `WorldGen` / `AI` | `Audio`, `AI`, `UI` |
| `UtilitySabotagedEvent` | `Core/Events/WorldGenEvents.cs` | `WorldGen` | `AI` (Interrupt `CallPolice` / Darken Vision), `Audio`, `UI` |
| `RunStateChangedEvent` | `Core/Events/GameplayEvents.cs` | RunManager / `UI` | `HitstopController` (`Player`), All Modules |
| `ObjectiveUpdatedEvent` | `Core/Events/GameplayEvents.cs` | RunManager | `UI`, `Audio` |
| `GoreLevelChangedEvent` | `Core/Events/GameplayEvents.cs` | `GameSettings` (`Core`) | `BloodDecalPool` (`Anatomy`), `SandboxCombatHud` (`UI`) |
| `DebugOverlayToggledEvent` | `Core/Events/GameplayEvents.cs` | `GameSettings` (`Core`) | `SandboxCombatHud` / `JudgeDebugOverlay` (`UI`) |

---

## 6. Debugging Cheat Sheet

| Observed Symptom | Most Likely Cause | Exact Scripts / Contracts to Inspect |
| :--- | :--- | :--- |
| **Compile error: circular reference or missing type between gameplay folders** | A runtime script in `Player`, `AI`, `Anatomy`, `WorldGen`, `UI`, or `Audio` tried to import another feature assembly directly. | Check the module's `.asmdef` under `Assets/Scripts/<Module>/`. Move shared contracts to `Assets/Scripts/Core/Interfaces/` or communicate via `GameEventBus.cs`. |
| **Legacy Input Manager deprecation banner or unresponsive controls** | `activeInputHandler` is not `1` (New Input System Only), or cursor is unlocked after pressing `Esc`. | Verify `ProjectSettings/ProjectSettings.asset` (`activeInputHandler: 1`), `Assets/Settings/Input/NLTBInputActions.inputactions`, and `Assets/Scripts/Player/PlayerInputHandler.cs` (click Game View to re-lock cursor). |
| **Events stop firing or double-fire after restarting Play Mode (Fast Enter Play Mode)** | Static subscriber leak or missing `Unsubscribe` in `OnDisable()`. | Check `GameEventBus.cs` (`ResetOnSubsystemRegistration`) and `AnatomicalHealth.cs` (`ResetStaticRegistry`). Verify matching `OnEnable`/`OnDisable` subscriptions. |
| **Weapon swing or gunshot passes through dummy without hitting specific limbs** | Collider lacks `LimbHitbox` (`ILimbHitbox`), `hitLayerMask` excludes the dummy's layer, or `Range`/`HitRadius` is too small. | Inspect `Assets/Scripts/Player/CombatSystem.cs` (`TryResolveAnatomicalHit`), `Assets/Scripts/Anatomy/LimbHitbox.cs`, and `WeaponData` assets under `Assets/ScriptableObjects/Weapons/`. |
| **Leg trauma does not make dummy limp/kneel/crawl, or RightArm trauma does not drop held baton** | `CrippledThresholdNormalized` not yet crossed, `heldRightHandItem` unassigned, or `ActiveRagdollController` joint drives not configured. | Inspect `Assets/Scripts/Anatomy/AnatomicalHealth.cs` (`HandleLimbCrippledConsequence`, `RecalculateMobility`, `DisarmHeldItem`) and `Assets/Scripts/Anatomy/ActiveRagdollController.cs` (`SetMobilityPosture`, `SetLimbCrippled`). |
| **Active ragdoll jitters, launches into orbit, or self-collides** | Bone transforms have non-uniform scale (`!= Vector3.one`), self-collisions not ignored, or `ConfigurableJoint` drives exceed stable damping. | Inspect `Assets/Scripts/Anatomy/ActiveRagdollController.cs` (`DisableSelfCollisions`, `ApplyActiveTorsoBalance`) and `Assets/Editor/Phase2SandboxGenerator.cs` (`CreateArticulatedBone`, `ConnectJoint`). |
| **Blood decals do not appear on dummies, walls, or floor** | URP `DecalRendererFeature` missing from `UniversalRendererData`, `BloodDecalPool` missing from scene, or `M_BloodDecal.mat` missing `Base_Map` texture. | Re-run `Tools/Nowhere Left To Bleed/Generate Phase 2 Combat Sandbox` or inspect `Assets/New Universal Render Pipeline Asset_Renderer.asset` and `Assets/Scripts/Anatomy/BloodDecalPool.cs`. |
| **Time remains frozen in slow-motion after an impact** | `HitstopController` disabled mid-hitstop or `RunStateChangedEvent` left `_isGamePaused` true. | Inspect `Assets/Scripts/Player/HitstopController.cs` (`RestoreTimeScale`, `OnDisable`). |
| **Gore Toggle (`F4`) does not reduce active blood decals** | `BloodDecalPool` not subscribed to `GoreLevelChangedEvent` or `standardGoreMaxActive` too high. | Inspect `Assets/Scripts/Core/GameSettings.cs` (`ToggleGoreLevel`) and `Assets/Scripts/Anatomy/BloodDecalPool.cs` (`OnGoreLevelChanged`). |
| **NPC ignores player crawling through air vents (Phase 3+)** | Player vent traversal not publishing `NoiseEmittedEvent` with `IsInsideVent = true`, or `VentNoiseSensitivityMultiplier` too low. | Inspect `AIEvents.cs` (`NoiseEmittedEvent`), `NPCProfileData.cs` (`NpcPerceptionProfile`), and Phase 3 `NpcPerceptionSensor`. |
| **Witnessing brutal trauma or ally death does not drop nearby NPC morale (Phase 3+)** | `IsBrutalTrauma` threshold too high or `ContagionWitnessRadius` / LOS check blocking morale drop. | Inspect `NPCProfileData.cs` (`brutalTraumaDamageThreshold`, `NpcPsychologyProfile`) and `AnatomicalHealth.cs` (`isBrutalTrauma`). |
| **F3 Telemetry shows empty NPC list or no Noise pings** | `AnatomicalHealth` / `WorldGen` didn't register with `DebugTelemetryRegistry` in `OnEnable`, or `DebugTelemetryRegistry.EnsureSubscribed()` wasn't active. | Inspect `Assets/Scripts/Core/Telemetry/DebugTelemetryRegistry.cs`, `Assets/Scripts/Anatomy/AnatomicalHealth.cs`, and `Assets/Scripts/UI/SandboxCombatHud.cs`. |
| **NPCs freeze after seeded house generation (Phase 4)** | `NavMeshAgent` enabled before `NavMeshRebakedEvent`, or generated `RoomModule` doorways lack NavMesh connectivity. | Inspect `WorldGenEvents.cs` (`NavMeshRebakedEvent`) and Phase 4 `HouseGenerator` + `RuntimeNavMeshBaker`. |

---

## 7. Unity Project Setup Verification

- **Unity Version:** `6000.3.30f1` (Unity 6.3)
- **Universal RP (`com.unity.render-pipelines.universal` `17.3.0`)** — Active URP Renderer automatically configured with `DecalRendererFeature` by `Phase2SandboxGenerator`.
- **Input System (`com.unity.inputsystem` `1.20.2`)** — Active Input Handling set exclusively to `Input System Package (New)` (`activeInputHandler: 1`).
- **AI Navigation (`com.unity.ai.navigation` `2.0.17`)** — Installed and ready for Phase 3–4 AI navigation & runtime `NavMeshSurface` baking.
