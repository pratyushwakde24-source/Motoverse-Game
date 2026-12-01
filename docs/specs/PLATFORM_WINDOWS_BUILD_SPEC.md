# MOTO-VERSE — Windows (Win64) Build & CI Specification

**Owner:** Agent E — Cross-Platform Architecture Lead  
**Engine:** Unity 6.3 LTS (`URP 17.3`, `CCGS 1.3.0`)  
**Implementation:** [`Assets/MotoVerse/Scripts/Editor/PlatformBuildPipeline.cs`](../../Assets/MotoVerse/Scripts/Editor/PlatformBuildPipeline.cs)

---

## 1. Build Profiles & Scripting Backends

MOTO-VERSE targets **Windows 64-bit (`BuildTarget.StandaloneWindows64`)** with two primary build profiles:

| Profile | Scripting Backend | C++ / IL2CPP Config | Managed Stripping | Engine Code Stripping | Use Case |
|---|---|---|---|---|---|
| **Development (Mono)** | `ScriptingImplementation.Mono2x` | N/A | `ManagedStrippingLevel.Minimal` | `false` | Rapid local iteration, Script Debugging, Profiler attach |
| **Release (IL2CPP)** | `ScriptingImplementation.IL2CPP` | `Il2CppCompilerConfiguration.Release` (or `Master` for Gold) | `ManagedStrippingLevel.Medium` | `true` | QA milestone builds, performance benchmarking, shipping |

### Non-Mutating ProjectSettings Policy
`PlatformBuildPipeline` **must never permanently mutate** `ProjectSettings/ProjectSettings.asset` or `ProjectSettings/EditorBuildSettings.asset`.
- Before applying profile-specific settings (`SetScriptingBackend`, `SetManagedStrippingLevel`, `SetIl2CppCompilerConfiguration`, `stripEngineCode`), the pipeline snapshots the previous values on `NamedBuildTarget.Standalone`.
- All snapshots are restored in a `try { ... } finally { ... }` block immediately after `BuildPipeline.BuildPlayer(options)` completes or fails.

---

## 2. Output Paths & Drive `C:` Protection

All build outputs, symbol files, and headless build logs **must target Drive `E:`** (`E:\MOTO-VERSE\Builds\`) to protect Drive `C:` from disk exhaustion during IL2CPP C++ compilation and artifact retention.

| Target / Profile | Output Directory | Executable / Artifact | Log File |
|---|---|---|---|
| Win64 Development (Mono) | `E:\MOTO-VERSE\Builds\Win64\Dev\` | `MotoVerse_Dev.exe` | `E:\MOTO-VERSE\Builds\Logs\Win64_Dev.log` |
| Win64 Release (IL2CPP) | `E:\MOTO-VERSE\Builds\Win64\Release\` | `MotoVerse.exe` | `E:\MOTO-VERSE\Builds\Logs\Win64_Release.log` |
| Android Prototype (APK) | `E:\MOTO-VERSE\Builds\Android\Prototype\` | `MotoVerse_Proto.apk` | `E:\MOTO-VERSE\Builds\Logs\Android_Proto.log` |
| iOS Xcode Project | `E:\MOTO-VERSE\Builds\iOS\XcodeProject\` | Xcode project folder | `E:\MOTO-VERSE\Builds\Logs\iOS_Xcode.log` |

> [!IMPORTANT]
> Local `Library/Bee` and IL2CPP intermediate caches remain inside the workspace, while final player binaries and `.pdb` / `BackUpThisFolder_ButDontShipItWithYourGame` folders are emitted strictly to `E:\MOTO-VERSE\Builds\`.

---

## 3. Canonical Scene List

The build pipeline resolves scenes in deterministic order from `Assets/MotoVerse/Scenes/`:

1. `Assets/MotoVerse/Scenes/TestTrack_Greybox.unity` *(Active greybox test track)*
2. `Assets/MotoVerse/Scenes/City_Greybox.unity` *(Urban traffic & wet-asphalt vertical slice)*
3. `Assets/MotoVerse/Scenes/Mountain_Greybox.unity` *(Elevation & sweeping cornering testbed)*
4. `Assets/MotoVerse/Scenes/RacingCircuit_Greybox.unity` *(High-speed lap & kerb telemetry circuit)*

### Missing Scene Handling
- During greybox/pre-production phases, scenes not yet committed on disk are skipped with a `Debug.LogWarning` so `TestTrack_Greybox.unity` builds cleanly without failing local dev loops.
- If **zero** canonical scenes exist on disk, `PlatformBuildPipeline` aborts before invoking `BuildPipeline.BuildPlayer` and exits with code `1` in batchmode.

---

## 4. Stripping & BuildOptions Policy

- **Development (Mono):**
  - `BuildOptions.Development | BuildOptions.AllowDebugging`
  - `ManagedStrippingLevel.Minimal` preserves reflection/test symbols and keeps incremental Mono build times low.
- **Release (IL2CPP):**
  - `BuildOptions.None` (or `BuildOptions.CompressWithLz4HC` for distribution)
  - `ManagedStrippingLevel.Medium` + `PlayerSettings.stripEngineCode = true` reduces binary footprint while preserving `UnityEngine.InputSystem` and `UI Toolkit` bindings via `link.xml` if needed.

---

## 5. Headless CLI & Editor Menu Entrypoints

### Unity Editor Menu Items
- `MotoVerse/Build/Windows/Development (Mono)` -> `PlatformBuildPipeline.BuildWindowsDevelopment()`
- `MotoVerse/Build/Windows/Release (IL2CPP)` -> `PlatformBuildPipeline.BuildWindowsRelease()`
- `MotoVerse/Build/Android/Prototype (APK)` -> `PlatformBuildPipeline.BuildAndroidPrototype()`
- `MotoVerse/Build/iOS/Prepare Xcode Project` -> `PlatformBuildPipeline.PrepareIosXcodeProject()`

### Headless Batchmode Commands (Lead TD / CI)

**Windows Development (Mono):**
```powershell
Unity.exe -batchmode -nographics -quit `
  -projectPath "<WORKSPACE_ROOT>" `
  -executeMethod MotoVerse.Editor.PlatformBuildPipeline.BuildWindowsDevelopment `
  -logFile "E:\MOTO-VERSE\Builds\Logs\Win64_Dev.log"
```

**Windows Release (IL2CPP):**
```powershell
Unity.exe -batchmode -nographics -quit `
  -projectPath "<WORKSPACE_ROOT>" `
  -executeMethod MotoVerse.Editor.PlatformBuildPipeline.BuildWindowsRelease `
  -logFile "E:\MOTO-VERSE\Builds\Logs\Win64_Release.log"
```

**Android Prototype (APK):**
```powershell
Unity.exe -batchmode -nographics -quit `
  -projectPath "<WORKSPACE_ROOT>" `
  -executeMethod MotoVerse.Editor.PlatformBuildPipeline.BuildAndroidPrototype `
  -logFile "E:\MOTO-VERSE\Builds\Logs\Android_Proto.log"
```

**iOS Xcode Project Export:**
```powershell
Unity.exe -batchmode -nographics -quit `
  -projectPath "<WORKSPACE_ROOT>" `
  -executeMethod MotoVerse.Editor.PlatformBuildPipeline.PrepareIosXcodeProject `
  -logFile "E:\MOTO-VERSE\Builds\Logs\iOS_Xcode.log"
```

### BuildReport Verification
Every entrypoint inspects `UnityEditor.Build.Reporting.BuildReport`:
- Logs `summary.result`, `summary.totalSize`, `summary.totalTime`, `summary.totalErrors`, and `summary.totalWarnings`.
- In `Application.isBatchMode`, any `BuildResult != BuildResult.Succeeded` calls `EditorApplication.Exit(1)` so CI runners fail fast.
