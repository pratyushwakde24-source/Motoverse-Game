# ADR-005: Composition Root (`MotoVerse.Bootstrap`), Zero-Alloc `IEventBus` & Deterministic `00_Boot` Sequence

## Status

Proposed

> **Ownership Rule:** Only the user, or `technical-director` on the user's explicit confirmation, may move this ADR to `Accepted`. Pending user final confirmation via `/architecture-decision accept ADR-005`.

## Date

2026-11-12

## Last Verified

2026-11-12

## Decision Makers

Technical Director (CCGS Subagent) — drafted for user review and final confirmation.

## Summary

To eliminate static game-state singletons, `GameObject.Find` scene coupling, and circular `.asmdef` dependencies across 16 runtime assemblies, this ADR establishes **`MotoVerse.Bootstrap`** as the sole Composition Root, a **zero-allocation struct-constrained `IEventBus`** in `MotoVerse.Contracts`, and a **deterministic 4-stage `00_Boot` initialization sequence**.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (`6000.3.x`) |
| **Domain** | Core |
| **Layer** | Foundation |
| **Knowledge Risk** | LOW |
| **References Consulted** | `my-game/docs/engine-reference/unity/current-best-practices.md`, `my-game/docs/engine-reference/unity/deprecated-apis.md`, `my-game/.agents/plugins/ccgs/rules/engine-code.md`, `my-game/.agents/plugins/ccgs/rules/gameplay-code.md`, `E:/MOTO-VERSE/docs/architecture/UNITY_6_TECHNICAL_BLUEPRINT.md`, `E:/MOTO-VERSE/design/gdd/systems-index.md` |
| **Post-Cutoff APIs Used** | None (pure C# 9+ composition, `Addressables` async boot orchestration) |
| **Verification Required** | `EditMode` tests verifying `IEventBus` zero-allocation publish and re-entrant subscribe/unsubscribe safety; `PlayMode` test verifying `00_Boot` deterministic startup and clean `OnDestroy` disposal. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | None (Foundation-level wiring) |
| **Enables** | `ADR-004` (UI MVVM injection), `ADR-006` (SaveService boot load), all `Feature` and `Presentation` assemblies |
| **Blocks** | `Phase 2 Project Scaffolding`, `00_Boot` scene setup |
| **Ordering Note** | Foundation-layer decision; must be accepted before writing cross-module runtime C# code. |

## Context

### Problem Statement
`systems-index.md` identifies three natural circular dependencies (`Physics <-> Input/Assists`, `Physics <-> Weather`, `Physics <-> Garage`), while `gameplay-code.md` forbids static singletons for game state and `UNITY_6_TECHNICAL_BLUEPRINT.md` bans `GameObject.Find` / `FindObjectOfType`. Without an explicit Composition Root, zero-alloc event bus, and boot order, developers tend to fall back to `public static Instance` singletons that break unit testing and create initialization race conditions.

### Current State
No runtime C# scripts exist yet (`Stage: Concept`). `architecture.md` and `UNITY_6_TECHNICAL_BLUEPRINT.md` define the 16-assembly acyclic DAG anchored by `MotoVerse.Contracts` and `MotoVerse.Bootstrap`.

### Constraints
- **No Static Singletons (`gameplay-code.md`):** Game state must be injected via interfaces, never accessed through `MyManager.Instance`.
- **Zero-Alloc Hot Paths (`engine-code.md`):** Event publication during `120 Hz` physics or `60 Hz` gameplay must allocate `0 B` on the managed heap (no boxing of value-type events, no `List` allocations on publish).
- **No `GameObject.Find*` (`UNITY_6_TECHNICAL_BLUEPRINT.md`):** All scene/service wiring must be explicit.
- **Deterministic Cleanup (`engine-code.md`):** RAII / `IDisposable` teardown of `NativeArray`s, `InputActions`, and `Addressables` handles on exit.

### Requirements
1. Single Composition Root (`MotoVerse.Bootstrap`) that instantiates/wires concrete implementations into `MotoVerse.Contracts` interfaces.
2. Struct-constrained `IEventBus` (`Subscribe<T>`, `Unsubscribe<T>`, `Publish<T>(in T evt) where T : struct`) with zero boxing and safe handling if a listener unsubscribes during `Publish`.
3. Explicit 4-stage `00_Boot` sequence guaranteeing `Persistence` and `Input` are ready before `Physics`, `World`, and `UI` activate.

## Decision

Adopt a **Pure C# / Explicit MonoBehaviour Installer Composition Root (`MotoVerse.Bootstrap`)**, a **Zero-Alloc Typed `EventBus`**, and a **4-Stage `00_Boot` Sequence**:

- **Composition Root (`MotoVerse.Bootstrap`):**
  - `MotoVerse.Bootstrap` is the **only** runtime assembly permitted to reference all other `MotoVerse.*` assemblies.
  - `GameBootstrapper` (on the persistent `00_Boot` root `GameObject`, marked `DontDestroyOnLoad`) constructs core C# services (`EventBus`, `SaveService`, `InputService`, `PoolService`, `WorldStreamingService`, `WeatherManager`, `EconomyService`), injects them via constructors or `Initialize(...)` methods into scene/prefab installers, and disposes all `IDisposable` services deterministically in `OnDestroy()`.
- **Zero-Alloc Typed `IEventBus` (`MotoVerse.Contracts` / `MotoVerse.Bootstrap`):**
  - Internally stores a per-type generic static channel class (`Channel<T> where T : struct` — **instance-scoped** via a `Dictionary<Type, IChannel>` owned by the `EventBus` instance, **never** a static global!) holding a pre-sized `Action<T>[]` or `List<Action<T>>` plus a pending-unsubscribe queue.
  - Publishing `in T evt` iterates the active listener list by index without allocating enumerators, closures, or boxing `T`.
- **Deterministic 4-Stage `00_Boot` Sequence:**
  1. **Stage 1 (`Foundation`):** `EventBus` → `PoolService` → `SaveService.LoadAsync()` → `InputService` (apply saved bindings) → `RenderQualityService` (apply saved tier) → `WorldStreamingService`.
  2. **Stage 2 (`Core`):** `AudioMixerService` → `WeatherManager` (register `ISurfaceConditionProvider` into `World`) → `MotorcyclePhysicsController` (with `IAssistModulator` & `BikeArchetypeCatalog`).
  3. **Stage 3 (`World Initial Load`):** Await `00_PersistentWorld` + starting region chunk (or `MainMenu` / `Garage_PitBay`) via Addressables `try/catch`.
  4. **Stage 4 (`Feature` & `Presentation`):** Activate `TrafficDirector`, `GameModeDirector`, `EconomyService`, `GarageService`, `CameraDirector`, `RiderIKController`, `AudioController`, and bind `MotoVerse.UI` ViewModels.

### Architecture Diagram

```text
  00_Boot.unity ──▶ GameBootstrapper (MotoVerse.Bootstrap)
                         │
        ┌────────────────┼────────────────┬────────────────┐
        ▼                ▼                ▼                ▼
  Stage 1:          Stage 2:         Stage 3:         Stage 4:
  Foundation        Core             World Load       Feature & UI
  • EventBus        • WeatherMgr     • Addressables   • Traffic / Missions
  • SaveService     • Physics        • Initial Chunk  • Economy / Garage
  • InputService    • AudioCore                       • Camera / RiderIK / UI
```

### Key Interfaces

```csharp
namespace MotoVerse.Contracts {
    public interface IEventBus {
        void Subscribe<T>(System.Action<T> handler) where T : struct;
        void Unsubscribe<T>(System.Action<T> handler) where T : struct;
        void Publish<T>(in T evt) where T : struct;
    }

    public interface IInitializableAsync {
        System.Threading.Tasks.Task InitializeAsync(System.Threading.CancellationToken ct);
    }
}
```

### Implementation Guidelines
- **Must** inject dependencies through constructors or explicit `Initialize(...)` methods wired in `MotoVerse.Bootstrap`; **must never** introduce `public static T Instance` singletons for game state (`gameplay-code.md`).
- **Must** constrain all `IEventBus` events to `readonly struct` value types and **must never** capture closures/lambdas inside `Update`/`FixedUpdate` when subscribing or publishing.
- **Must** mark `00_Boot` as the sole entry scene in Build Settings; PlayMode tests may construct a lightweight `TestCompositionScope` using the same interfaces without loading `00_Boot`.

## Alternatives Considered

### Alternative 1: Static Singletons (`ServiceLocator.Instance` / `MonoBehaviourSingleton<T>`)
- **Description:** Global static `Instance` properties on managers (`WeatherManager.Instance`, `SaveManager.Instance`).
- **Pros:** Zero boilerplate wiring.
- **Cons:** Explicitly banned by `gameplay-code.md` (*"No static singletons for game state — use dependency injection"*); causes hidden execution-order bugs on `Awake`/`OnEnable` and prevents isolated `EditMode` unit testing.
- **Estimated Effort:** Fast initially, high testability/coupling debt.
- **Rejection Reason:** Violates `gameplay-code.md` and `systems-index.md` dependency discipline.

### Alternative 2: Third-Party DI Container (VContainer / Zenject)
- **Description:** Import an external reflection/IL-emitting DI framework.
- **Pros:** Automatic constructor graph resolution.
- **Cons:** Adds third-party package maintenance/IL2CPP stripping risks on Unity 6.3 LTS for a clean 16-assembly graph that `GameBootstrapper` wires explicitly in ~120 lines of compile-time-checked C#.
- **Estimated Effort:** +3–5 days IL2CPP/link.xml verification overhead.
- **Rejection Reason:** Unnecessary complexity when pure C# manual composition is faster, reflection-free, and 100% IL2CPP-safe.

## Consequences

### Positive
- Compile-time-checked, reflection-free, IL2CPP-safe wiring across all 16 runtime assemblies.
- Deterministic startup order eliminates `Awake()`/`Start()` race conditions.
- Clean `EditMode` / `PlayMode` testability via interface mocks.

### Negative
- Adding a new top-level service requires registering it explicitly in `GameBootstrapper`.

### Neutral
- Requires all cross-module events to be declared as `readonly struct`s in `MotoVerse.Contracts`.

## Risks

- **Re-Entrant Unsubscribe During `Publish<T>`:** A listener unsubscribing itself inside a callback can mutate the list mid-iteration. *Mitigation:* `EventBus` sets an `isPublishing` depth counter and defers removals until iteration completes.
- **Async Boot Hang on Missing Addressable Key:** An unhandled exception in Stage 3 could stall the loading screen. *Mitigation:* Wrap Stage 3 in `try/catch` (`breaking-changes.md` Unity 6.2+ Addressables rule) with explicit error logging and fallback to `MainMenu`.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| `systems-index.md` (Circular Dependencies) | Break `Physics <-> Input`, `Physics <-> Weather`, `Physics <-> Garage` cycles | `MotoVerse.Contracts` + `MotoVerse.Bootstrap` composition root. |
| `engine-code.md` & `gameplay-code.md` | Zero hot-path GC, no static singletons, deterministic RAII cleanup | Instance-scoped zero-alloc `EventBus` + `GameBootstrapper.OnDestroy()` disposal. |

## Performance Implications
- **CPU:** `< 0.01 ms` per `Publish<T>` (direct indexed delegate invocation); boot wiring `< 5 ms`.
- **Memory:** **0 B** heap allocation per `Publish<T>`; pre-allocated listener capacities.
- **Load Time:** Deterministic staged async boot keeps main thread responsive.

## Migration Plan
Greenfield project: create `MotoVerse.Contracts` (`IEventBus`, DTOs) and `MotoVerse.Bootstrap` (`GameBootstrapper`) as the first C# files in Phase 2 before any Feature/Presentation scripts.

**Rollback plan:** None needed; pure C# composition can be refactored locally inside `MotoVerse.Bootstrap` without touching any other assembly.

## Validation Criteria
1. `EditMode` unit test (`EventBusTests`) verifies **0 B** GC allocation across 10,000 `Publish<T>` calls and safe re-entrant `Unsubscribe` during `Publish`.
2. `PlayMode` test (`BootSequenceTests`) verifies all 4 stages complete in order and all `IDisposable` services clean up on teardown.

## Related
- [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md)
- [adr-004-ui-toolkit-mvvm-architecture.md](file:///E:/MOTO-VERSE/docs/architecture/adr-004-ui-toolkit-mvvm-architecture.md)
- [adr-006-json-persistence-and-save-schema.md](file:///E:/MOTO-VERSE/docs/architecture/adr-006-json-persistence-and-save-schema.md)
