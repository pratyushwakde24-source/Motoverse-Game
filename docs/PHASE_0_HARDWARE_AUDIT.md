# MOTO VERSE — Phase 0 Hardware & Environment Audit

**Audit Date:** 2026-11-12
**Target Project Path:** `E:\MOTO-VERSE` (moved from `C:\Users\PRASHANSHA\Downloads\game studio\MOTO-VERSE` after Phase 0 audit)
**Verification Method:** Direct Windows CIM/WMI, `nvidia-smi`, `Get-PSDrive`, and filesystem probes.

---

## 1. Inspected Hardware Specifications

| Component | Verified Value | Assessment for Unity 6 3D Open-World Game |
| :--- | :--- | :--- |
| **System Model** | ASUSTeK COMPUTER INC. ASUS TUF Gaming F15 (`FX507ZV4_FX507ZV4`) | Gaming laptop with MUX/Optimus hybrid graphics; ensure Unity Editor & builds run on the NVIDIA dGPU, not Intel iGPU. |
| **CPU** | 12th Gen Intel Core i7-12700H (14 cores / 20 threads, 2.30 GHz base) | Strong multi-core throughput for Unity C# compilation, Burst/Jobs traffic simulation, shader compilation, and lightmap baking. |
| **System RAM** | **15.64 GiB** (~16 GB installed) | **Updated from prior 8 GB assumption.** Sufficient for Unity 6 Editor + Visual Studio/IDE + moderate open-world scenes, provided Asset/Texture streaming and scene partitioning are kept disciplined (avoid loading all high-res regions simultaneously). |
| **Discrete GPU** | **NVIDIA GeForce RTX 4060 Laptop GPU** | Mid-high laptop GPU (Ada Lovelace, DLSS/hardware ray-tracing capable). Target 1080p 60 FPS achievable in **URP** (High/Ultra) or **HDRP** (Medium with strict culling/LODs). |
| **Dedicated VRAM** | **8,188 MiB (~8 GB)** | Healthy for 1080p PBR gameplay, but open-world city + mountain + 4K textures + HDRP render targets can exhaust 8 GB quickly. Cap default world textures at 1K–2K (hero bike/garage at 2K–4K) and enable mipmap streaming. |
| **Integrated GPU** | Intel Iris Xe Graphics (2048 MB shared reported, Driver `32.0.101.6790`) | Fallback/battery GPU only; do not benchmark on iGPU. |
| **NVIDIA Driver** | **546.80** (`31.0.15.4680`) | Older 2024 driver branch; functional for DX11/DX12/Vulkan, though updating to a current NVIDIA Game Ready / Studio driver is recommended for Unity 6.3 LTS stability. |

---

## 2. Inspected Disk Space & Storage Risk (CRITICAL)

| Drive | Used (GB) | Free (GB) | Risk / Suitability |
| :--- | :---: | :---: | :--- |
| **`C:`** | 224.31 GB | **10.29 GB** | **CRITICAL RISK / BLOCKER.** Insufficient for Unity Hub + Unity 6.3 LTS Editor (~10–15 GB) + Unity `Library/` shader/import cache + assets + standalone builds (10–30 GB). Installing Unity or growing `MOTO-VERSE` directly on `C:` will exhaust OS disk space and cause Editor/OS failures. |
| **`D:`** | 106.11 GB | **108.74 GB** | Suitable for tools or secondary assets. |
| **`E:`** | 79.43 GB | **386.32 GB** | **RECOMMENDED.** Ample space for Unity 6.3 LTS Editor installation (`E:\Unity\Editors\`), Unity Hub cache, Blender/3D source files, large art backups, and (if user approves) either the `MOTO-VERSE` project itself or a directory junction for `MOTO-VERSE\Library` & `Builds`. |

### Storage Mitigation Options (Require User Decision)
1. **Option A (Recommended):** Install Unity Hub & Unity 6.3 LTS Editor on `E:\Unity\`. Either place the Unity project on `E:\MOTO-VERSE\` (with a lightweight link/reference from `C:\Users\PRASHANSHA\Downloads\game studio\MOTO-VERSE` if needed) OR keep `MOTO-VERSE` at `C:\Users\PRASHANSHA\Downloads\game studio\MOTO-VERSE` while placing `Library/` and `Builds/` on `E:\MOTO-VERSE-CACHE\` via NTFS directory junction (`mklink /J`) plus freeing space on `C:`.
2. **Option B:** Free at least 35–40 GB on `C:` before creating the full Unity project assets/Library on `C:`.

---

## 3. Destination & Existing Workspace Safety Check

| Path | Status Inspected | Action Taken |
| :--- | :--- | :--- |
| `C:\Users\PRASHANSHA\Downloads\game studio\MOTO-VERSE` | Did not exist prior to Phase 0 (`False`). | Created for Phase 0 documentation (`docs/`) and `.gitignore` + `git init` only (< 200 KB). |
| `C:\Users\PRASHANSHA\Downloads\game studio\MOTO VERSE A OPEN-WORLD MOTORCYCLE DRIVING SIMULATOR` | Existing empty directory (created `2026-11-12 12:16:40`, 0 children). | Untouched. |
| `C:\Users\PRASHANSHA\Downloads\game studio\my-game` | Existing CCGS v1.3.0 framework repo (intact). | Read-only inspection only; zero files modified. |
| `CCGS-Endless-Runner` | Not found under `game studio\`. (`D:\3D Endless Runner` exists and is empty). | Untouched. |

---

## 4. Render Pipeline Technical Feasibility Evaluation (HDRP vs. URP)

Prompt requirement: *"Evaluate HDRP first for premium PC visuals. Evaluate actual hardware capability before selecting HDRP. Use URP if HDRP would make the project impractical on the target laptop. Document the decision and explain the quality/performance trade-offs."*

### Evaluation Against Target Hardware (RTX 4060 Laptop 8 GB VRAM / i7-12700H / 16 GB RAM)

| Criterion | HDRP (High Definition Render Pipeline) | URP (Universal Render Pipeline, Unity 6.3 + RenderGraph) |
| :--- | :--- | :--- |
| **Visual Ceiling** | Native volumetric fog/clouds, physically based sky, SSR, contact shadows, clear-coat automotive shaders, path/ray-traced reflections. | Physically based Lit + Coat/Clearcoat shaders, Screen-Space Ambient Occlusion (SSAO), Screen-Space Shadows, custom RenderGraph wet-road/reflection passes, Bloom/Tone-mapping/Fog/VFX Graph. |
| **VRAM & Frame Time on RTX 4060 Laptop (8 GB)** | Heavy G-buffer + volumetric + SSR + shadow atlas overhead leaves tight VRAM headroom in an open world with traffic + terrain + city buildings + wet night scenes; laptop thermal throttling easily drops HDRP below 60 FPS without aggressive resolution scaling. | Lightweight forward+/deferred+ RenderGraph path + Unity 6 **GPU Resident Drawer**; easily sustains **60+ FPS at 1080p High/Ultra** with 8 GB VRAM headroom for dense city props, trees, traffic, and wet asphalt reflections. |
| **CCGS Unity 6.3 Alignment** | Supported, but `my-game/docs/engine-reference/unity/current-best-practices.md` & `rendering.md` explicitly recommend **URP** with RenderGraph + GPU Resident Drawer for most 3D games and warn HDRP uses a separate CustomPass API. | First-class CCGS Unity 6.3 LTS reference coverage (`RenderGraph`, `Shader Graph`, `GPU Resident Drawer`, `Deferred+`). |
| **Scalability (Low/Med/High/Ultra)** | Harder to scale down cleanly for Low/Medium laptop/battery modes. | Cleanly scales across Low -> Ultra quality presets via URP Asset tiers. |

### Recommendation
- **Primary Recommendation:** **URP (Deferred+ / Forward+ with Unity 6 RenderGraph + GPU Resident Drawer + Shader Graph Clearcoat & Planar/SSR Wet-Road Passes)**.
  - Why: On an RTX 4060 Laptop GPU (8 GB VRAM, 16 GB system RAM), URP delivers reliable 60 FPS across open-world city, mountain highway, racing circuit, and rainy night scenes while still achieving high-end PBR visuals (clear-coat bike paint, metallic brake rotors, volumetric light cones, wet road specular reflections, god rays, atmospheric fog) and clean Low/Medium/High/Ultra presets.
- **Alternative (If User Strictly Wants HDRP):** HDRP is feasible **only** at 1080p Medium/High with strict texture budgets (<= 2K world textures), DLSS/FSR upscaling, aggressive LODs/occlusion culling, and baked/probe lighting rather than real-time ray tracing. This decision will be formally ratified in **Phase 1 ADR-001** with user approval.

---

## 5. Git & Backup Strategy

1. **Repository:** Initialize Git inside `MOTO-VERSE` (`main` branch, trunk-based development per CCGS standards) with a Unity-specific `.gitignore` excluding `Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/`, `.vs/`, `*.csproj`, `*.sln`, and `.env*` / keystores / secrets.
2. **Large Binary Assets (LFS / External Backup):** Configure Git LFS for `.fbx`, `.blend`, `.png`, `.tga`, `.exr`, `.wav`, `.ogg`, `.unitypackage` once art assets are introduced, and mirror milestone snapshots/builds to `E:\MOTO-VERSE-BACKUPS\` (386 GB free).
3. **Commit Policy:** Never commit secrets, API keys, or private credentials; commit only on explicit user approval per CCGS rules.

