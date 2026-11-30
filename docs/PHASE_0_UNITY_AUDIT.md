# MOTO VERSE — Phase 0 Unity & Tooling Audit

**Audit Date:** 2026-11-12
**CCGS Engine Reference Checked:** `C:\Users\PRASHANSHA\Downloads\game studio\my-game\docs\engine-reference\unity\VERSION.md` (Pinned: **Unity 6.3 LTS**, `6000.3.x`).

---

## 1. Inspected Software & Engine Inventory

| Tool / Engine | Inspection Result | Version / Path Found | Status |
| :--- | :--- | :--- | :--- |
| **Unity Hub** | Not found on `C:\`, `D:\`, `E:\`, AppData, or Windows Registry. | None | **MISSING (Required)** |
| **Unity Editor (Unity 6 LTS)** | Not found on `C:\`, `D:\`, `E:\`, or Windows Registry. | None | **MISSING (Required)** |
| **Unity Modules (Win64 IL2CPP/Mono, Docs)** | Cannot inspect until Unity 6 Editor is installed. | None | **BLOCKED on Unity install** |
| **Git** | Installed | `git version 2.54.0.windows.1` (`C:\Program Files\Git\cmd\git.exe`) | **READY** |
| **Node.js** | Installed (required for CCGS `ccgs-config.mjs` / `ccgs-runtime.mjs`) | `C:\Program Files\nodejs\node.exe` | **READY** |
| **.NET** | `.NET Core 3.1.10` runtime found; **No .NET SDKs installed** (`dotnet --list-sdks` empty). | `C:\Program Files\dotnet\dotnet.exe` | **NEEDS .NET 8 SDK / VS 2022** (or Unity bundled Mono/Roslyn + IDE) |
| **Visual Studio / Rider / VS Code** | `code` (VS Code) not on PATH; `Visual Studio` not found in Uninstall registry. | None detected | **RECOMMENDED** (VS 2022 Community or VS Code + C# Dev Kit) |
| **Blender** | Not found on PATH, Program Files, or Registry. | None | **MISSING (Recommended for custom 3D bike/prop modelling)** |
| **Autodesk 3ds Max / Revit / SketchUp / Lumion** | Installed | `Autodesk 3ds Max 2018`, `Revit 2024`, `SketchUp`, `Lumion 12.0` | **AVAILABLE** (FBX export capable for architecture/props; Blender 4.x still recommended for modern glTF/FBX motorcycle & rig workflows) |
| **winget** | Installed | `v1.29.290` | **READY** (Can assist installing Unity Hub / Blender / VS Code upon approval) |

---

## 2. Unity Version Target & CCGS Alignment

Per `my-game\docs\engine-reference\unity\VERSION.md`:
- **Recommended Engine Pin:** **Unity 6.3 LTS** (`6000.3.x`, e.g., `6000.3.26f1` or latest `6000.3.xf1` LTS available in Unity Hub, supported until Dec 2027).
- **Required Unity Modules:**
  - `Windows Build Support (IL2CPP)` (and/or Mono for rapid test builds)
  - `Documentation` (offline reference)
  - Visual Studio / IDE C# integration
- **Required Unity Packages (via Package Manager in Phase 2):**
  - `com.unity.render-pipelines.universal` (URP — or `high-definition` if HDRP is explicitly chosen in ADR-001)
  - `com.unity.inputsystem` (Input System v1.11+ — legacy `Input` class deprecated)
  - `com.unity.cinemachine` (Cinemachine v3.0+ — `CinemachineCamera`, note breaking API changes from 2.x)
  - `com.unity.splines` (Modular road/spline networks & traffic paths)
  - `com.unity.animation.rigging` (Rider hand-to-handlebar, foot-to-peg, spine lean IK)
  - `com.unity.addressables` (Open-world chunk streaming, bike/garage asset loading — never `Resources.Load`)
  - `com.unity.shadergraph` & `com.unity.visualeffectgraph` (Wet roads, clearcoat paint, rain/exhaust/tire-smoke VFX)
  - `com.unity.timeline` (Garage/race intro & cinematic sequences)
  - `com.unity.test-framework` (Mandatory for CLI `-runTests` EditMode/PlayMode verification)
  - `com.unity.probuilder` (Phase 2 test-track greyboxing)
  - `com.unity.burst` & `com.unity.mathematics` (High-performance traffic simulation & physics math)

---

## 3. Why a Unity Project Cannot Be Hand-Fabricated Without the Editor

Per CCGS skill `setup-engine/references/7.5-scaffold.md`:
> *"A Unity project and an `.uproject` are editor-generated and span many files, several of them binary or machine-specific. This repo cannot source their correct contents, and a hand-written scaffold would be the exact failure Section 7's sourcing rule forbids — something that looks finished and is quietly wrong."*

Therefore, before **Phase 2 (First Playable Unity Prototype)** can execute, **Unity Hub and Unity 6.3 LTS must be installed** (recommended onto **`E:\Unity\`** due to `C:` having only `10.29 GB` free) and the base 3D (URP) project generated via Unity Hub / Unity Editor CLI.

---

## 4. Technical Feasibility Verdict

| Area | Feasibility | Condition / Mitigation |
| :--- | :---: | :--- |
| **Hardware Compute (CPU/RAM/GPU)** | **HIGH** | i7-12700H + 16 GB RAM + RTX 4060 Laptop (8 GB VRAM) easily supports AAA-style URP 3D motorcycle game at 1080p. |
| **Disk Storage (`C:` vs `E:`)** | **BLOCKED on `C:`** / **HIGH on `E:`** | `C:` has only **10.29 GB free**. Must install Unity Editor on `E:\Unity` and store Unity `Library/` / caches / builds on `E:` (or move project root to `E:` / free >=40 GB on `C:`). |
| **Engine Availability** | **BLOCKED UNTIL INSTALLED** | Unity Hub & Unity 6.3 LTS are not installed yet. Must install before Phase 2. |
| **3D Asset Production** | **FEASIBLE WITH PLAN** | `3ds Max 2018` is installed; installing `Blender` (free, lightweight) + sourcing properly licensed CC0/commercial-permitted base assets (verified license ledger) is recommended before Phase 3/4. |
| **CCGS Workflow** | **READY** | All 78 skills, 49 agents, 14 rules, and Unity 6.3 reference docs are intact and verified in `my-game\.agents\plugins\ccgs\`. |

