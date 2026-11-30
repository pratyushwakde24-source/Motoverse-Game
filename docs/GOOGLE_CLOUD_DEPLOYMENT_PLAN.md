# MOTO-VERSE — Google Cloud Deployment Plan

> **Status:** DESIGN ONLY — No services provisioned. No paid resources activated.
> **Purpose:** Architecture for running CCGS background jobs and Unity builds without keeping the local Antigravity IDE open.
> **Last Updated:** 2026-12-01

---

## 1. The Core Problem

The local Antigravity IDE on `E:\MOTO-VERSE` must remain open for:
- Agent swarms to continue running
- Scheduled background tasks to fire
- Git operations and Unity batchmode builds to execute

**Goal:** Move background automation, documentation generation, and Unity build/test pipelines to cloud services that run independently 24/7.

---

## 2. Architecture Overview

```mermaid
flowchart TD
    GH["GitHub\npratyushwakde24-source/Motoverse-Game"]
    CS["Cloud Scheduler\n(Cron triggers)"]
    CRJ["Cloud Run Jobs\n(Serverless containers)"]
    AR["Artifact Registry\n(Container images)"]
    GCS["Cloud Storage\n(Backups + build artifacts)"]
    UBA["Unity Build Automation\n(Unity DevOps)"]
    GA["GitHub Actions\n(CI/CD pipeline)"]
    GEM["Gemini API\n(AI Pro credits)"]
    LOCAL["Local Machine\nE:\\MOTO-VERSE"]

    LOCAL -->|"git push"| GH
    GH -->|"push trigger"| GA
    GA -->|"checkout + test"| GA
    GA -->|"trigger build"| UBA
    CS -->|"daily cron"| CRJ
    CRJ -->|"pull image"| AR
    CRJ -->|"write reports"| GCS
    CRJ -->|"commit docs"| GH
    CRJ -->|"call API"| GEM
    UBA -->|"upload artifacts"| GCS
    GH -->|"pull artifacts"| LOCAL
```

---

## 3. Component-by-Component Plan

### 3.1 GitHub Actions — Primary CI/CD (Free for Public Repos)

**What it replaces:** Manually running Unity batchmode builds and tests from the local machine.

**Workflow triggers:**
- On every push to `main` → run EditMode + PlayMode test suite
- On pull request (branch merge) → full lint, build, test gate
- On schedule (nightly, UTC 00:00) → full project validation report

**Proposed workflow file:** `.github/workflows/unity-ci.yml`

```yaml
name: Unity CI
on:
  push:
    branches: [main]
  pull_request:
    branches: [main]
  schedule:
    - cron: '0 18 * * *'   # 00:00 IST daily

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
        with:
          lfs: false          # No LFS in this project
      - uses: game-ci/unity-test-runner@v4
        with:
          unityVersion: 6000.3.28f1
          testMode: EditMode
          artifactsPath: TestResults
      - uses: actions/upload-artifact@v4
        with:
          name: test-results
          path: TestResults
```

> [!NOTE]
> `game-ci/unity-test-runner` is the community-maintained GitHub Action for Unity. It requires a Unity license secret (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`) stored in GitHub repository secrets — no license file is committed to the repo.

**Cost:** Free for public repositories (unlimited minutes). For private repos: 2,000 min/month free; Linux runner at \$0.006/min if exceeded.

---

### 3.2 Google Cloud Run Jobs — Serverless Background Workers

**What it replaces:** Scheduled Antigravity IDE tasks that require the local IDE to remain open.

**Use cases for MOTO-VERSE:**
1. **Nightly doc-sync job** — Pulls latest `main`, runs a Gemini API call to summarize sprint status, commits updated `PARALLEL_DEVELOPMENT_STATUS.md` back to a `docs/auto-status` branch.
2. **Weekly backup job** — Packages a `git bundle` of the full repo and uploads to Cloud Storage Nearline.
3. **Spec review job** — Calls Gemini API to cross-check new spec docs against ADRs and writes a brief consistency report.

**Execution model:** Container-based, scales to zero between runs. No VM to manage.

**Container stack (per job):**
```dockerfile
FROM python:3.12-slim
RUN pip install gitpython google-generativeai
COPY job_script.py .
CMD ["python", "job_script.py"]
```

**Trigger:** Cloud Scheduler → HTTP POST → Cloud Run Job execution.

---

### 3.3 Cloud Scheduler — Cron Triggers (Free for ≤ 3 jobs)

| Job Name | Schedule | Trigger Target | Purpose |
|----------|----------|---------------|---------|
| `motoverse-nightly-doc-sync` | `0 18 * * *` (00:00 IST) | Cloud Run Job | Auto-status doc update |
| `motoverse-weekly-backup` | `0 1 * * 0` (Sunday 06:30 IST) | Cloud Run Job | Full git bundle to GCS |
| `motoverse-spec-review` | `0 2 * * 1` (Monday 07:30 IST) | Cloud Run Job | ADR consistency check |

All 3 jobs fit within the **free tier** (3 free jobs per billing account).

---

### 3.4 Cloud Storage — Backups & Build Artifacts

**Two buckets:**

| Bucket | Storage Class | Purpose |
|--------|--------------|---------|
| `motoverse-backups` | Coldline | Weekly `git bundle` snapshots (accessed < quarterly) |
| `motoverse-build-artifacts` | Standard | Unity build outputs, test XML reports (frequently accessed) |

**Lifecycle policy for backups bucket:**
- Delete objects older than 90 days (rolling 90-day retention)
- Versioning disabled (bundles are self-contained)

---

### 3.5 Gemini API Integration (AI Pro Credits)

**Claim path:** Google AI Studio → Left nav → "Get API key" → Link to Cloud Billing project.

**How credits apply:**
- \$10/month developer credit auto-applied from Google Developer Program
- Credits are consumed before any paid balance
- Used for: spec review jobs, nightly summary generation, consistency checks

**Rate limits on AI Pro:** Higher RPM and TPM than free tier — sufficient for nightly batch jobs.

**Security:** API key stored as a Cloud Secret Manager secret, injected into Cloud Run Job via environment variable at runtime. **Never committed to Git.**

---

### 3.6 Unity Build Automation (Optional — Unity DevOps)

**What it does:** Cloud-hosted Unity builds triggered by GitHub push; produces Windows/Android builds without a local Unity Editor.

**Free tier:** ~100 Mac minutes/month; Windows builds at ~\$0.02/minute.

**When to activate:** At Milestone 3 (first playable build candidate). Not required during Concept/Phase 3 development.

**Integration path:**
1. Connect GitHub repo `pratyushwakde24-source/Motoverse-Game` in Unity Cloud dashboard.
2. Set build target: Windows 64-bit (primary), Android (secondary).
3. Trigger: on push to `main` or manually from Unity Cloud dashboard.

---

## 4. Independent Operation Without Local IDE

The following cloud components are **fully autonomous** — the Antigravity IDE on your local machine does **not** need to be open:

| Task | Cloud Component | IDE Required? |
|------|----------------|---------------|
| Run EditMode tests on push | GitHub Actions | ❌ No |
| Nightly doc updates | Cloud Run Jobs + Cloud Scheduler | ❌ No |
| Weekly git bundle backup | Cloud Run Jobs + GCS | ❌ No |
| Spec consistency review | Cloud Run Jobs + Gemini API | ❌ No |
| Unity builds | Unity Build Automation | ❌ No |
| Agent swarm parallel work | Local Antigravity IDE | ✅ Yes (by design) |
| Sequential branch integration | Local (Lead TD role) | ✅ Yes (requires Unity Editor) |

> [!IMPORTANT]
> Agent swarms and sequential branch integration require the **local machine and Antigravity IDE** to be active because they run Unity in batchmode and directly access the worktree filesystem. These cannot be fully delegated to cloud-only services at this stage.

---

## 5. CCGS Execution on Cloud

**Limitation:** CCGS 1.3.0 and Antigravity are local IDE tools. They cannot run natively on a remote VM without additional setup.

**Supported cloud execution methods today:**
1. **GitHub Actions** — Run `game-ci/unity-test-runner` for Unity EditMode/PlayMode tests. ✅ Supported now.
2. **Cloud Run Jobs + Gemini API** — Python scripts calling Gemini API for doc generation and spec review. ✅ Supported now.
3. **Cloud Run Jobs + `git` CLI** — Automated commit/push of documentation updates. ✅ Supported now.

**Future options (not yet required):**
- Containerized Gemini CLI on Cloud Run (once Gemini CLI supports headless batch mode)
- Vertex AI Agents for persistent background orchestration

---

## 6. Implementation Order (When Ready to Activate)

> ⚠️ **STOP**: Do not provision any service until this plan is approved. This section is for future reference.

```
Step 1: Create Google Cloud Project "motoverse-game"
Step 2: Link Google Developer Program credits ($10/month) to billing account
Step 3: Enable APIs: Cloud Run, Cloud Scheduler, Cloud Storage, Secret Manager, Artifact Registry
Step 4: Create Cloud Storage buckets (motoverse-backups, motoverse-build-artifacts)
Step 5: Store Gemini API key in Secret Manager as "gemini-api-key"
Step 6: Build and push job container to Artifact Registry
Step 7: Create Cloud Run Jobs (nightly-doc-sync, weekly-backup, spec-review)
Step 8: Create Cloud Scheduler triggers for all 3 jobs
Step 9: Add GitHub Actions workflow .github/workflows/unity-ci.yml to repo
Step 10: Connect Unity Build Automation (defer to Milestone 3)
```

---

## 7. Security Architecture

| Concern | Mitigation |
|---------|-----------|
| Gemini API key | Stored in Cloud Secret Manager; injected at runtime; never in Git |
| GitHub auth in Cloud Run | Use GitHub App token with repo:write scope, stored in Secret Manager |
| Cloud Run identity | Dedicated Service Account with minimal IAM roles (only GCS write, Secret Manager accessor) |
| Unity license in GitHub Actions | `UNITY_LICENSE` stored as encrypted GitHub repository secret |
| No credentials in project files | ✅ Enforced by existing `.gitignore` (`.env`, `.key`, `.pem` excluded) |
