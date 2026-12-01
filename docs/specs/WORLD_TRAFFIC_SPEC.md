# World Traffic Architecture Specification

> **Module:** `MotoVerse.Traffic` (`Assets/MotoVerse/Scripts/Traffic/`)
> **Target:** Unity 6.3 LTS, <= 2.0 ms CPU budget, 0 B/frame GC allocation

---

## 1. Overview & Contracts (`TrafficContracts.cs`)

The Traffic System simulates spline-following AI vehicles around the player motorcycle using a pre-allocated blittable agent pool, a zero-allocation spatial hash grid, Intelligent Driver Model (IDM) car-following physics, and three distance-based LOD tiers.

### Data Contracts

- **`TrafficVehicleClass` (`byte` enum):** `Sedan = 0`, `Hatchback = 1`, `Suv = 2`, `Van = 3`, `Truck = 4`, `SportsCar = 5`
- **`TrafficLodTier` (`byte` enum):**
  - `Kinematic3D = 0` (`distance <= 150 m`): Full 3D mesh, wheel spin, headlights/taillights, Doppler audio eligibility.
  - `Simplified = 1` (`150 m < distance <= 350 m`): Simplified proxy/billboard, reduced spline update cadence.
  - `Culled = 2` (`distance > 350 m`): Renderer disabled; lightweight spline-distance integration or pooled standby.
- **`TrafficAgentState` (`struct`, sequential/blittable):** Fixed-size value type storing `AgentId`, `SplineIndex`, `LaneIndex`, `SplineDistanceM`, `SpeedMs`, `TargetSpeedMs`, `AccelerationMs2`, `VehicleLengthM`, `WorldPosition`, `WorldRotation`, `VehicleClass`, `LodTier`, `IsBraking`, `IsActive`.

---

## 2. Mathematical Model (`TrafficSpatialGridMath.cs`)

### 2.1 Spatial Hash Cell Indexing

**Named Expression:**
```
cell_x = floor(world_x / cell_size)
cell_z = floor(world_z / cell_size)
hash   = (cell_x * 73856093) ^ (cell_z * 19349663)
```

**Variable Table:**

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `world_x, world_z` | float | unbounded | World-space XZ coordinates |
| `cell_size` | float | `5.0 – 100.0 m` | Spatial grid cell width (default `25.0 m`) |
| `cell_x, cell_z` | int | `[-2^30, 2^30]` | Integer grid cell coordinates |
| `hash` | int | `[-2^31, 2^31 - 1]` | Deterministic spatial hash key |

**Output Range:** Unbounded 32-bit signed integer; mapped to bucket index via `(hash & 0x7FFFFFFF) % bucketCount`.

**Worked Example:** `world_x = 62.5`, `world_z = -12.0`, `cell_size = 25.0`:
- `cell_x = floor(2.5) = 2`, `cell_z = floor(-0.48) = -1`.
- `hash = (2 * 73856093) ^ (-1 * 19349663) = 147712186 ^ -19349663`.

---

### 2.2 IDM Car-Following Safe Gap & Acceleration

**Named Expression:**
```
s_star = s_0 + max(0.0, v * T + (v * dv) / (2.0 * sqrt(max(a_max * b_comf, 0.0001))))
s_eff  = max(gap, 0.05)
a_idm  = a_max * (1.0 - pow(v / max(v_0, 0.5), 4.0) - pow(s_star / s_eff, 2.0))
a_out  = clamp(a_idm, -2.5 * b_comf, a_max)
```

**Variable Table:**

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `v` | float | `0.0 – 50.0 m/s` | Ego traffic vehicle speed |
| `v_0` | float | `5.0 – 50.0 m/s` | Desired free-flow lane speed |
| `gap` | float | `0.0 – 500.0 m` | Bumper-to-bumper distance to leading vehicle |
| `dv` | float | `-50.0 – 50.0 m/s` | Approaching speed (`v - v_lead`) |
| `s_0` | float | `1.5 – 5.0 m` | Minimum jam standstill gap |
| `T` | float | `0.8 – 2.5 s` | Safe time headway |
| `a_max` | float | `1.0 – 4.0 m/s^2` | Maximum comfortable acceleration |
| `b_comf` | float | `1.5 – 6.0 m/s^2` | Comfortable braking deceleration |
| `s_star` | float | `[s_0, inf) m` | Desired dynamic following gap |
| `a_out` | float | `[-2.5*b_comf, a_max]` | Clamped longitudinal acceleration |

**Output Range:** `s_star >= s_0`; `a_out` clamped to `[-2.5 * b_comf, a_max]` to prevent extreme numerical spikes when `gap -> 0`.

**Worked Example:** `v = 20.0`, `v_0 = 20.0`, `gap = 15.0`, `dv = 5.0`, `s_0 = 2.5`, `T = 1.5`, `a_max = 2.2`, `b_comf = 3.5`:
- `2 * sqrt(2.2 * 3.5) = 2 * 2.7749 = 5.5498`
- `s_star = 2.5 + (20 * 1.5 + 100 / 5.5498) = 2.5 + 30.0 + 18.019 = 50.519 m`
- `a_idm = 2.2 * (1 - 1 - (50.519 / 15.0)^2) = 2.2 * (-11.343) = -24.95 m/s^2`
- Clamped `a_out = -2.5 * 3.5 = -8.75 m/s^2` (emergency braking).

---

### 2.3 Lane-Change Clearance

**Named Expression:**
```
req_lead = s_min_lead + max(0.0, (v_ego - v_lead) * T_safe)
req_lag  = s_min_lag  + max(0.0, (v_lag - v_ego) * T_safe)
is_safe  = (gap_lead >= req_lead) && (gap_lag >= req_lag)
```

**Variable Table:**

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `gap_lead`, `gap_lag` | float | `0.0 – 500.0 m` | Clearance to target-lane lead and lag vehicles |
| `v_ego`, `v_lead`, `v_lag` | float | `0.0 – 50.0 m/s` | Speeds of ego, target-lead, and target-lag vehicles |
| `s_min_lead`, `s_min_lag` | float | `3.0 – 15.0 m` | Minimum static safety margins |
| `T_safe` | float | `0.5 – 2.0 s` | Closing-speed safety headway |
| `is_safe` | bool | `{false, true}` | True when both lead and lag clearances are satisfied |

**Output Range:** Boolean `{false, true}`.

**Worked Example:** `gap_lead = 18.0`, `gap_lag = 12.0`, `v_ego = 20.0`, `v_lead = 18.0`, `v_lag = 22.0`, `s_min_lead = 6.0`, `s_min_lag = 6.0`, `T_safe = 1.2`:
- `req_lead = 6.0 + 2.0 * 1.2 = 8.4 m <= 18.0` (OK)
- `req_lag = 6.0 + 2.0 * 1.2 = 8.4 m <= 12.0` (OK) -> `is_safe = true`.

---

### 2.4 Distance-Based LOD Tiering

**Named Expression:**
```
lod_tier = (sqr_dist <= d_kin^2) ? Kinematic3D : ((sqr_dist <= d_simp^2) ? Simplified : Culled)
```

**Variable Table:**

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `sqr_dist` | float | `[0, inf) m^2` | Squared Euclidean distance from agent to player |
| `d_kin` | float | `150.0 m` | Max distance for `Kinematic3D` tier |
| `d_simp` | float | `350.0 m` | Max distance for `Simplified` tier |
| `lod_tier` | `TrafficLodTier` | `{0, 1, 2}` | Assigned LOD tier |

**Output Range:** Discrete `{Kinematic3D (0), Simplified (1), Culled (2)}`.

**Worked Example:** `sqr_dist = 200^2 = 40000`, `d_kin = 150` (`22500`), `d_simp = 350` (`122500`): `lod_tier = Simplified (1)`.

---

## 3. Pooling & Frame Budget (`TrafficSimulationController.cs`)

- Pre-allocates `TrafficAgentState[]` (`maxActiveAgents = 64`) and fixed spatial hash bucket arrays (`bucketHeads`, `agentNext`) in `Awake()` / `InitializePool()`.
- **<= 2.0 ms CPU budget:** Integrates active agents, updates spatial hash, evaluates IDM car-following, and updates LOD tiers with **0 B** managed heap allocations per frame.
