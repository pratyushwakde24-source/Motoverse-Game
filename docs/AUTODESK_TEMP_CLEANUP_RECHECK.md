# Autodesk Temporary Installer Verification & Recheck Report

> **Target Directory:** `C:\Users\PRASHANSHA\AppData\Local\Temp\odis_download_dest\`  
> **Date:** 2026-11-30  
> **Role:** Windows Storage Engineer & CCGS Production Lead  
> **Operation Mode:** **READ-ONLY VERIFICATION** (0 files modified, deleted, moved, or renamed)  

---

## 1. Directory Overview & Attributes

- **Physical Path:** `C:\Users\PRASHANSHA\AppData\Local\Temp\odis_download_dest\`
- **Directory Exists:** `True`
- **NTFS Junction / Symlink:** None (`LinkType: Normal Directory`, resides directly on physical Drive `C:`)
- **Creation Date:** 2025-08-03 11:56:12
- **Last Modified Date:** 2026-11-08 17:52:30

---

## 2. Recursive File Inventory & Exact Sizes

The directory contains **4 subdirectories** (3 populated historical versions + 1 empty directory) and **9 total files**:

| File Path | File Size (Bytes) | Size (MB) | Size (GB) | Last Modified Date | Description / File Type |
|---|:---:|:---:|:---:|:---:|---|
| `...\29421846-DF68-3880-9427-4F539040F31B\pkg.odis.tar` | `429,565,440` | `409.67 MB` | `0.400 GB` | 2026-04-27 14:29:45 | Autodesk ODIS package payload (Version 1) |
| `...\29421846-DF68-3880-9427-4F539040F31B\pkg.odis.tar.info` | `307` | `< 0.01 MB` | `< 0.001 GB` | 2026-04-27 14:29:45 | Download chunk & checksum metadata |
| `...\29421846-DF68-3880-9427-4F539040F31B\ODIS\AdODIS-installer.exe` | `429,563,864` | `409.66 MB` | `0.400 GB` | 2026-02-09 11:02:07 | Extracted standalone installer executable |
| `...\7CD87A4A-3177-3C72-901C-8FE72FD87EFD\pkg.odis.tar` | `430,078,976` | `410.16 MB` | `0.401 GB` | 2026-11-08 17:54:48 | Autodesk ODIS package payload (Version 2) |
| `...\7CD87A4A-3177-3C72-901C-8FE72FD87EFD\pkg.odis.tar.info` | `309` | `< 0.01 MB` | `< 0.001 GB` | 2026-11-08 17:54:48 | Download chunk & checksum metadata |
| `...\7CD87A4A-3177-3C72-901C-8FE72FD87EFD\ODIS\AdODIS-installer.exe` | `430,077,344` | `410.15 MB` | `0.401 GB` | 2026-11-02 16:39:41 | Extracted standalone installer executable |
| `...\CEF17611-EAAF-34BE-8C95-EAA2817C6AD7\pkg.odis.tar` | `402,717,184` | `384.06 MB` | `0.375 GB` | 2026-01-08 21:41:25 | Autodesk ODIS package payload (Version 0) |
| `...\CEF17611-EAAF-34BE-8C95-EAA2817C6AD7\pkg.odis.tar.info` | `303` | `< 0.01 MB` | `< 0.001 GB` | 2026-01-08 21:41:25 | Download chunk & checksum metadata |
| `...\CEF17611-EAAF-34BE-8C95-EAA2817C6AD7\ODIS\AdODIS-installer.exe` | `402,715,144` | `384.06 MB` | `0.375 GB` | 2025-12-05 19:13:14 | Extracted standalone installer executable |

- **Empty Directory:** `C:\Users\PRASHANSHA\AppData\Local\Temp\odis_download_dest\5C5ECA5C-75E2-3A2A-9EAF-BEBBB3888525\ODIS\` (0 bytes)

---

## 3. Total Recoverable Size

- **Total File Count:** **9 files**
- **Total Recoverable Bytes:** **`2,524,718,871 bytes`**
- **Total Recoverable Size (MB):** **`2,407.76 MB`**
- **Total Recoverable Size (GB):** **`2.351 GB`**

Because this folder resides directly on physical Drive `C:` (not an NTFS junction), removing this directory will directly free **`2.351 GB`** of physical storage on Drive `C:`.

---

## 4. Active Autodesk / Update Process Scan

A process audit was conducted across the operating system:
- **Active Background Services:**
  - `AdskAccessService.exe` (`PID 17828`): Core system service running from `C:\Program Files\Autodesk\AdODIS\V1\Setup\AdskAccessService.exe`
  - `AdskAccessCore.exe` (`PID 32544`): Access management core from `C:\Program Files\Autodesk\AdODIS\V1\Access\AdskAccessCore.exe`
  - `AdskIdentityManager.exe`, `AdSSO.exe`, `AdSync.exe`, `GenuineService.exe`: Licensing and authentication background helpers
- **Installer / Update Execution Status:**
  - **Zero** `AdODIS-installer.exe`, `Setup.exe`, or active download worker processes are running.
  - The installed Autodesk Access service version is `2.24.0.12` running from `C:\Program Files\Autodesk\AdODIS\V1\`.
  - The latest downloaded installer in Temp (`7CD87A4A-...`) dates from **November 8, 2026** (over 3 weeks old); the others date from **January 2026** and **April 2026**.

---

## 5. File Nature & Disposability Confirmation

- **Analysis:**
  1. The files are staged installer tarballs (`pkg.odis.tar`) and self-extracting bootstrap binaries (`AdODIS-installer.exe`) downloaded by the Autodesk Access updater to apply historical client updates.
  2. Once the update has completed, Autodesk writes the production binaries into `C:\Program Files\Autodesk\AdODIS\V1\Setup\`.
  3. The files inside `AppData\Local\Temp\odis_download_dest\` are **stale staging remnants** and are never referenced during normal 3ds Max / DCC runtime operations.
  4. If an Autodesk update ever runs again in the future, Autodesk Access automatically recreates this temporary directory and downloads a fresh package.

---

## 6. Current Drive C: Space & Projected Impact

- **Current Drive `C:` Free Space:** **`5.297 GB`** (`5,687,128,064 bytes`)
- **CCGS Hardware Gate Target (`ENG-GATE-04`):** **`>= 8.000 GB`**
- **Current Deficit:** **`-2.703 GB`**
- **Projected Drive `C:` Space After Cleaning `odis_download_dest`:**
  - `5.297 GB + 2.351 GB` = **`7.648 GB` free**
- **Additional Headroom Available:**
  - In addition to this folder, `AppData\Local\Temp\` contains **`2.600 GB`** of orphaned OneDrive delta patch folders (`<32-hex-GUID>` folders from mid-2025/2026).
  - Cleaning both `odis_download_dest` (`2.35 GB`) and the orphaned OneDrive temp folders (`2.60 GB`) will yield **`~10.25 GB` free on Drive `C:`**, comprehensively clearing the `8.0 GB` gate.

---

## 7. Official Recommendation

### **Recommendation: SAFE TO CLEAN**

- **Rationale:**
  1. The files are disposable temporary setup packages dating from January, April, and November 2026.
  2. No active Autodesk installations or updates are currently in flight.
  3. The directory is located within the user's disposable `Temp` path (`AppData\Local\Temp\`).
  4. Deleting this directory will directly reclaim **`2.351 GB` on physical Drive `C:`** without touching installed applications, licenses, user assets, or MOTO-VERSE project data.

*Note: Per the strict safety protocol, no files were modified or deleted during this verification.*
