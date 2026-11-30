# MOTO-VERSE — Google Cloud Cost Estimate

> **Status:** Estimate only. No services provisioned. No costs incurred.
> **Developer Credits:** Google AI Pro plan includes \$10/month in developer credits.
> **Last Updated:** 2026-12-01
> **Currency:** USD

---

## 1. Credits Available

| Source | Monthly Value | Notes |
|--------|--------------|-------|
| **Google AI Pro — Developer Program** | \$10.00/month | Auto-renewed monthly; lasts 12 months from grant date |
| **Google Cloud Free Tier (Always Free)** | Ongoing | Specific per-service limits below; not counted as dollar credits |
| **GitHub Free (public repo)** | Unlimited CI minutes | No cost for public repositories |
| **Total monthly budget (credits + free tier)** | **\$10.00 + Always Free** | |

> [!NOTE]
> Credits are drawn first before any paid balance. The \$10/month is sufficient to cover this project's entire cloud footprint with margin to spare, based on the estimates below.

---

## 2. Service-by-Service Cost Breakdown

### 2.1 GitHub Actions (CI/CD)

| Item | Quantity | Unit Cost | Monthly Estimate |
|------|----------|-----------|-----------------|
| Linux runner minutes (public repo) | Unlimited | **\$0.00** | **\$0.00** |
| EditMode test runs (~5 min each, ~30/month) | 150 min | \$0.00 | **\$0.00** |
| Storage for artifacts | < 500 MB | Free tier (500 MB included) | **\$0.00** |
| **GitHub Actions Total** | | | **\$0.00/month** |

---

### 2.2 Cloud Run Jobs (Background Workers)

**Configuration per job:** 1 vCPU, 512 MiB RAM  
**Free Tier:** 240,000 vCPU-seconds/month + 450,000 GiB-seconds/month

| Job | Frequency | Duration | vCPU-sec/month | GiB-sec/month |
|-----|-----------|----------|----------------|---------------|
| Nightly doc-sync | 30×/month | ~60 sec | 1,800 | 900 |
| Weekly backup | 4×/month | ~120 sec | 480 | 240 |
| Spec review | 4×/month | ~90 sec | 360 | 180 |
| **Total** | | | **2,640** | **1,320** |
| **Free Tier Limit** | | | 240,000 | 450,000 |
| **% of Free Tier Used** | | | **1.1%** | **0.3%** |

| Item | Monthly Estimate |
|------|-----------------|
| Cloud Run Jobs compute | **\$0.00** (well within free tier) |
| **Cloud Run Jobs Total** | **\$0.00/month** |

---

### 2.3 Cloud Scheduler

| Item | Quantity | Free Tier | Monthly Estimate |
|------|----------|-----------|-----------------|
| Scheduled jobs | 3 | 3 jobs free | **\$0.00** |
| **Cloud Scheduler Total** | | | **\$0.00/month** |

> [!NOTE]
> Exactly 3 jobs are designed (nightly-doc-sync, weekly-backup, spec-review), which precisely matches the free tier limit. If a 4th job is needed, cost is \$0.10/month.

---

### 2.4 Cloud Storage — Backups (`motoverse-backups`, Coldline)

**Current repo size:** ~1.72 MB source. Estimated git bundle size: ~5 MB compressed.  
**Retention:** 4 weekly bundles (rolling 90-day) = ~20 MB max.

| Item | Quantity | Unit Cost | Monthly Estimate |
|------|----------|-----------|-----------------|
| Coldline storage (20 MB) | 0.02 GB | \$0.004–0.006/GB | **< \$0.001** |
| Write operations (4×/month) | 4 | ~\$0.10 per 10,000 ops | **< \$0.001** |
| Retrieval (assumed 0 in normal ops) | 0 GB | \$0.02/GB | **\$0.00** |
| **Backups Bucket Total** | | | **~\$0.00/month** (effectively free) |

---

### 2.5 Cloud Storage — Build Artifacts (`motoverse-build-artifacts`, Standard)

**Activation:** Deferred to Milestone 3. **Not currently needed.**

| Item | Projected Quantity | Unit Cost | Estimated When Active |
|------|-------------------|-----------|----------------------|
| Standard storage | ~500 MB/month (Windows build) | \$0.020/GB | ~\$0.01/month |
| Data egress (download to local) | ~500 MB/month | \$0.08/GB | ~\$0.04/month |
| **Build Artifacts Bucket Total** | | | **~\$0.05/month** (when active at Milestone 3) |

---

### 2.6 Gemini API (AI Pro Developer Credits)

**Model:** Gemini 1.5 Flash (cost-optimized) for doc generation and spec review jobs.

**Pricing (Pay-As-You-Go, after free quota):**
- Input: \$0.075 per 1M tokens (≤128K context), \$0.15 per 1M tokens (>128K)
- Output: \$0.30 per 1M tokens

**Estimated usage per month:**
- Nightly doc-sync: ~2,000 tokens in + ~1,000 tokens out × 30 = ~90,000 input + 30,000 output tokens
- Weekly spec review: ~8,000 tokens in + ~3,000 tokens out × 4 = ~32,000 input + 12,000 output tokens
- **Total: ~122,000 input + 42,000 output tokens/month**

| Item | Tokens | Unit Cost | Monthly Cost |
|------|--------|-----------|-------------|
| Input tokens | 122,000 (~0.12M) | \$0.075/1M | \$0.009 |
| Output tokens | 42,000 (~0.04M) | \$0.300/1M | \$0.013 |
| **Gemini API Subtotal** | | | **~\$0.022/month** |
| **Covered by \$10 credit** | | | **\$9.978 credit remaining** |

---

### 2.7 Artifact Registry (Container Images)

| Item | Quantity | Free Tier | Monthly Estimate |
|------|----------|-----------|-----------------|
| Container storage (job images) | ~200 MB | 0.5 GB free | **\$0.00** |
| **Artifact Registry Total** | | | **\$0.00/month** |

---

### 2.8 Secret Manager

| Item | Quantity | Free Tier | Monthly Estimate |
|------|----------|-----------|-----------------|
| Active secret versions | 2–3 (Gemini key, GitHub token) | 6 free versions | **\$0.00** |
| Access operations | ~40/month | 10,000 free | **\$0.00** |
| **Secret Manager Total** | | | **\$0.00/month** |

---

### 2.9 Always-On VM — NOT RECOMMENDED

> [!CAUTION]
> An always-on VM is **not needed** for this architecture and would be wasteful. Cloud Run Jobs scale to zero between executions.

For reference only:

| VM Type | Config | Monthly Cost |
|---------|--------|-------------|
| e2-micro (always-on) | 2 vCPU, 1 GB RAM | ~\$6.11/month |
| e2-small (always-on) | 2 vCPU, 2 GB RAM | ~\$13.72/month |
| Recommendation | — | **Don't use** — Cloud Run Jobs are serverless and free for this workload |

---

### 2.10 Unity Build Automation (Unity DevOps Cloud)

> **Status:** Deferred to Milestone 3. Not currently needed.

| Config | Free Tier | Overage Rate | Estimated Monthly (When Active) |
|--------|-----------|-------------|--------------------------------|
| Windows builds (20 min each, 2×/month) | — | \$0.02/min | **\$0.80/month** |
| Mac builds (iOS, 30 min each, 1×/month) | 100 Mac min/month | \$0.07/min | **\$0.00** (within free tier) |
| **Unity Build Automation Total (Milestone 3)** | | | **~\$0.80/month** |

---

## 3. Total Monthly Cost Summary

### Phase 3 (Current — Concept Stage)

| Service | Monthly Cost |
|---------|-------------|
| GitHub Actions | \$0.00 |
| Cloud Run Jobs | \$0.00 |
| Cloud Scheduler | \$0.00 |
| Cloud Storage — Backups | \$0.00 |
| Cloud Storage — Artifacts | \$0.00 (not yet active) |
| Gemini API | \$0.022 |
| Artifact Registry | \$0.00 |
| Secret Manager | \$0.00 |
| **Phase 3 Total** | **~\$0.022/month** |
| **\$10 Google AI Pro Credit** | \$10.00/month |
| **Net cost after credits** | **\$0.00/month** |
| **Credit remaining** | **~\$9.978/month** |

---

### Milestone 3 (First Playable Build — Future)

| Service | Monthly Cost |
|---------|-------------|
| All Phase 3 services | \$0.022 |
| Cloud Storage — Build Artifacts | \$0.05 |
| Unity Build Automation (Windows + iOS) | \$0.80 |
| **Milestone 3 Total** | **~\$0.87/month** |
| **\$10 Google AI Pro Credit** | \$10.00/month |
| **Net cost after credits** | **\$0.00/month** |
| **Credit remaining** | **~\$9.13/month** |

---

## 4. Cost Control Rules

> [!IMPORTANT]
> These rules must be enforced before any cloud provisioning is activated.

1. **Budget Alert:** Set a \$5.00/month billing alert in Google Cloud Console. Alert fires before credits are exhausted.
2. **Hard Cap:** Set a \$10.00/month budget cap. No resource should be provisioned that could exceed credits.
3. **No Always-On VMs:** Use Cloud Run Jobs exclusively. Zero idle cost.
4. **Coldline for backups:** Never use Standard storage for monthly/quarterly-access backup bundles.
5. **Public GitHub repo:** Keep `Motoverse-Game` public to retain unlimited free GitHub Actions minutes.
6. **Defer Unity Build Automation:** Only activate at Milestone 3 when builds are needed; until then, local batchmode builds are sufficient.
7. **Model selection:** Use Gemini 1.5 Flash (not Pro/Ultra) for automated background jobs — 10× cheaper per token.
8. **90-day backup retention:** Coldline requires 90-day minimum. Lifecycle policy auto-deletes after 90 days to cap storage growth.

---

## 5. Activation Checklist (Do Not Proceed Until Approved)

- [ ] User confirms Google Cloud project creation
- [ ] User confirms \$5 minimum prepay deposit in AI Studio to unlock developer credits
- [ ] User confirms GitHub repo visibility (public preferred)
- [ ] User confirms Milestone 3 Unity Build Automation timing
- [ ] Lead TD reviews and approves provisioning plan
- [ ] All secrets confirmed stored in Secret Manager (not in Git)
