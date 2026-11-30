# ADR-006: JSON Persistence, `snake_case` Wire Schema & Atomic Save Strategy

## Status

Proposed

> **Ownership Rule:** Only the user, or `technical-director` on the user's explicit confirmation, may move this ADR to `Accepted`. Pending user final confirmation via `/architecture-decision accept ADR-006`.

## Date

2026-11-12

## Last Verified

2026-11-12

## Decision Makers

Technical Director (CCGS Subagent) — drafted for user review and final confirmation.

## Summary

*MOTO VERSE* is an offline-first single-player title requiring reliable persistence for player credits, unlocked bikes, 3D Garage parts/liveries, riding-aid presets, lap records, input overrides, and graphics settings. This ADR adopts **UTF-8 `snake_case` JSON** with private wire-format DTOs (per `data-files.md`), **atomic `.tmp` -> `.bak` swap writes**, schema versioning with forward-migration hooks, and automatic corruption fallback.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (`6000.3.x`) |
| **Domain** | Core |
| **Layer** | Foundation |
| **Knowledge Risk** | LOW |
| **References Consulted** | `my-game/docs/engine-reference/unity/current-best-practices.md`, `my-game/.agents/plugins/ccgs/rules/data-files.md`, `my-game/.agents/plugins/ccgs/rules/engine-code.md`, `E:/MOTO-VERSE/design/gdd/systems-index.md`, `E:/MOTO-VERSE/design/gdd/game-concept.md` |
| **Post-Cutoff APIs Used** | None (standard .NET `System.IO`, `UnityEngine.JsonUtility` / `System.Text.Json` or private wire DTOs) |
| **Verification Required** | `EditMode` NUnit tests verifying `snake_case` JSON round-trip, atomic temp-swap survival when `.tmp` is truncated, `.bak` fallback on corrupted primary save, and v1→v2 schema migration. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | `ADR-005` (`MotoVerse.Contracts` & `MotoVerse.Bootstrap` boot sequence) |
| **Enables** | `Save Persistence` GDD, `Economy & Progression` Epic, `3D Garage` Epic, `Settings` persistence |
| **Blocks** | `Phase 6/7 Progression & Garage Persistence` |
| **Ordering Note** | Foundation-layer decision; `ISaveRepository` lives in `MotoVerse.Contracts` and `SaveService` in `MotoVerse.Persistence`. |

## Context

### Problem Statement
If a power loss, crash, or Alt+F4 occurs mid-write after a race or garage purchase, naive `File.WriteAllText(savePath, json)` corrupts the player's save file permanently. Additionally, `data-files.md` strictly requires `snake_case` keys in JSON files, whereas Unity `JsonUtility` binds by exact C# field name (`camelCase` in domain code).

### Current State
No persistence code exists yet (`Stage: Concept`). `systems-index.md` (#8) scopes Save Persistence at Foundation layer for Vertical Slice / Alpha.

### Constraints
- **Data File Rules (`data-files.md`):** Valid UTF-8 JSON; `snake_case` keys inside JSON; documented schema; sensible defaults for optional fields; versioned schema; **budget a private nested wire-format DTO** (so domain C# stays `camelCase`/`PascalCase` while JSON stays `snake_case`).
- **Frame Budget (`engine-code.md`, `ui-code.md`):** Disk I/O must never block the main game thread during riding; saves trigger only on Garage exit, Event completion, or Settings apply, with file I/O offloaded to a background `Task`.
- **Single-Player Offline (`game-concept.md`):** Stored locally under `Application.persistentDataPath/saves/`.

### Requirements
1. **Atomic Write + Backup:** Write to `profile_v1.json.tmp`, flush to disk, rotate existing `profile_v1.json` → `profile_v1.json.bak`, and atomically move/replace `.tmp` → `profile_v1.json`.
2. **Corruption Fallback:** Validate JSON parse + `schema_version` + structural sanity; if primary is corrupt, automatically recover from `.bak`, or initialize a clean default profile (preserving the corrupt file as `.corrupt` for diagnostics).
3. **`snake_case` Wire DTO Boundary (`data-files.md`):** Private `[Serializable]` wire structs inside `MotoVerse.Persistence` map cleanly to/from `MotoVerse.Contracts.PlayerSaveData`.

## Decision

Adopt **Versioned UTF-8 `snake_case` JSON with Private Wire-Format DTOs and Atomic `.tmp` / `.bak` Swap** inside `MotoVerse.Persistence`:

- **File Location & Schema:** `Application.persistentDataPath/saves/profile_v1.json` with top-level `"schema_version": 1`, `"credits"`, `"reputation_xp"`, `"selected_bike_id"`, `"owned_bikes"`, `"equipped_parts"`, `"assist_preset"`, `"best_lap_times_ms"`, `"quality_tier"`, and `"input_overrides_json"`.
- **Wire-Format DTO Boundary (`data-files.md`):** `SaveService` converts `PlayerSaveData` (domain type in `MotoVerse.Contracts`) to/from private `[Serializable]` `SaveFileWireDto` classes whose fields use exact `snake_case` names for `JsonUtility.ToJson` / `FromJson` (zero external JSON NuGet dependencies required, 100% IL2CPP-safe).
- **Atomic Async Save Pipeline:**
  1. Snapshot immutable `PlayerSaveData` on the main thread (never mutate during async I/O).
  2. Serialize to UTF-8 JSON and write to `profile_v1.json.tmp` on a background thread (`Task.Run` with serialized `SemaphoreSlim(1, 1)` write lock so concurrent saves cannot race).
  3. Rotate `profile_v1.json` → `profile_v1.json.bak` and `File.Replace` / `File.Move` `.tmp` → `profile_v1.json`.
- **Corruption Recovery & Schema Migration:** On load, try primary `profile_v1.json`; on parse failure or missing required keys, fall back to `profile_v1.json.bak`; if both fail, archive `.corrupt` and return a fresh default `PlayerSaveData` without crashing boot. Sequential `IMigrationStep`s (`1 -> 2`, etc.) upgrade older `schema_version` files before returning to domain code.

### Architecture Diagram

```text
  [Main Thread: Garage Exit / Race Finish / Settings]
        │ Snapshot immutable PlayerSaveData
        ▼
  SaveService (SemaphoreSlim(1,1) -> Background Task)
        │ 1. Map domain -> private snake_case SaveFileWireDto
        │ 2. JsonUtility.ToJson -> write profile_v1.json.tmp
        │ 3. Rotate profile_v1.json -> profile_v1.json.bak
        │ 4. Atomic move profile_v1.json.tmp -> profile_v1.json
```

### Key Interfaces

```csharp
namespace MotoVerse.Contracts {
    public interface ISaveRepository {
        System.Threading.Tasks.Task<PlayerSaveData> LoadAsync(System.Threading.CancellationToken ct);
        System.Threading.Tasks.Task SaveAsync(PlayerSaveData snapshot, System.Threading.CancellationToken ct);
    }
}
```

### Implementation Guidelines
- **Must** keep all JSON keys in `snake_case` via private wire-format DTOs (`data-files.md`); **must never** switch JSON keys to `camelCase` or `PascalCase`.
- **Must never** call `ISaveRepository.SaveAsync` inside `Update()`, `FixedUpdate()`, or `LateUpdate()`.
- **Must** guard `JsonUtility.FromJson` against `null` / malformed JSON and apply sensible defaults for any missing optional fields (`data-files.md`).
- **Must** store `schema_version` in every save file and increment it on any breaking schema change.

## Alternatives Considered

### Alternative 1: BinaryFormatter / Custom Binary Blob
- **Description:** Serialize C# objects directly to binary bytes.
- **Pros:** Compact file size, slightly faster parse.
- **Cons:** `BinaryFormatter` is deprecated/insecure in .NET; opaque binary files are hard to inspect/debug during QA and break easily when fields are reordered; violates `data-files.md` JSON standards.
- **Estimated Effort:** Similar, higher debugging/migration pain.
- **Rejection Reason:** Opaque, brittle across schema evolutions, and fails `data-files.md` JSON standards.

### Alternative 2: `PlayerPrefs` for Progression & Garage Data
- **Description:** Store credits, unlocked bikes, and lap times in Unity `PlayerPrefs` (Windows Registry).
- **Pros:** Built-in one-liner API.
- **Cons:** Unsuitable for structured nested bike/livery/lap dictionaries, no atomic backup/recovery, hard to back up or inspect save files, and Registry size limits.
- **Estimated Effort:** Low initially, unmaintainable by Alpha.
- **Rejection Reason:** Inadequate for structured progression, garage loadouts, and atomic corruption protection.

## Consequences

### Positive
- Human-readable, QA-inspectable `snake_case` JSON saves with zero third-party JSON library dependencies.
- Atomic `.tmp`/`.bak` swap protects players from save corruption on crashes or power loss.
- Background `Task` serialization keeps main thread frame times flat.

### Negative
- Requires maintaining a thin private `SaveFileWireDto` mapping layer inside `MotoVerse.Persistence` whenever new persisted fields are added (`data-files.md`).

### Neutral
- Plaintext JSON is user-editable on PC; acceptable for offline single-player v1 (`game-concept.md`).

## Risks

- **Concurrent `SaveAsync` Calls Racing on `.tmp`:** Two rapid triggers (e.g., race finish + settings change) could collide. *Mitigation:* Gate all writes behind a `SemaphoreSlim(1, 1)` queue and always snapshot the latest `PlayerSaveData` before entering the lock.
- **`JsonUtility` Dictionary Limitation:** `UnityEngine.JsonUtility` does not serialize `Dictionary<string, T>` directly. *Mitigation:* Represent maps as `List<KeyValuePairDto>` inside the private `SaveFileWireDto` and convert to `Dictionary` in the mapper.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| `systems-index.md` (#8) | Versioned profile, garage parts, currency, records, and settings with atomic write protection | `profile_v1.json` + `.tmp`/`.bak` atomic swap + `schema_version`. |
| `data-files.md` | Valid JSON, `snake_case` keys via private wire DTO, documented schema, defaults | Private `SaveFileWireDto` mapper in `MotoVerse.Persistence`. |

## Performance Implications
- **CPU:** `< 0.5 ms` main-thread snapshot; serialization & disk flush run asynchronously off the main thread.
- **Memory:** Negligible (< 64 KB transient string during save/load).
- **Load Time:** `< 10 ms` at `00_Boot` Stage 1.

## Migration Plan
Greenfield project: implement `ISaveRepository` in `MotoVerse.Contracts` and `SaveService` + `EditMode` round-trip/corruption tests in `MotoVerse.Tests.EditMode` before Vertical Slice progression/garage features.

**Rollback plan:** Swap `JsonUtility` wire serializer internally for `System.Text.Json` with `SnakeCaseLower` naming policy if nested complexity grows, keeping `ISaveRepository` and JSON file schema unchanged.

## Validation Criteria
1. `EditMode` NUnit tests (`SaveServiceTests`) pass: `snake_case` key verification, round-trip fidelity, `.bak` recovery when primary JSON is corrupted, and `schema_version` migration.
2. Zero main-thread frame spikes `> 1.0 ms` when triggering `SaveAsync` during `PlayMode` soak tests.

## Related
- [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md)
- [adr-005-composition-root-event-bus-boot.md](file:///E:/MOTO-VERSE/docs/architecture/adr-005-composition-root-event-bus-boot.md)
- [systems-index.md](file:///E:/MOTO-VERSE/design/gdd/systems-index.md)
