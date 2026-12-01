using Unity.Mathematics;
using UnityEngine;

namespace MotoVerse.Traffic
{
    /// <summary>
    /// Four-phase intersection signal state for North/South (group 0) and East/West (group 1) corridors.
    /// </summary>
    public enum TrafficSignalPhase : byte
    {
        NorthSouthGreen = 0,
        NorthSouthAmber = 1,
        EastWestGreen = 2,
        EastWestAmber = 3
    }

    /// <summary>
    /// Zero-GC intersection traffic signal controller with deterministic phase evaluation and
    /// MaterialPropertyBlock emissive lens updates (zero material instancing).
    /// </summary>
    public sealed class CityTrafficSignalController : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("Phase Timings (Seconds)")]
        [Min(1.0f)] [SerializeField] private float greenDurationSec = 10.0f;
        [Min(0.5f)] [SerializeField] private float amberDurationSec = 2.5f;
        [Min(0.0f)] [SerializeField] private float initialElapsedOffsetSec = 0.0f;

        [Header("Optional North/South Lens Renderers (Group 0)")]
        [SerializeField] private Renderer[] northSouthRedLenses;
        [SerializeField] private Renderer[] northSouthAmberLenses;
        [SerializeField] private Renderer[] northSouthGreenLenses;

        [Header("Optional East/West Lens Renderers (Group 1)")]
        [SerializeField] private Renderer[] eastWestRedLenses;
        [SerializeField] private Renderer[] eastWestAmberLenses;
        [SerializeField] private Renderer[] eastWestGreenLenses;

        [Header("Emissive Lens Colors")]
        [ColorUsage(true, true)]
        [SerializeField] private Color redEmissionColor = new Color(3.2f, 0.12f, 0.08f, 1.0f);
        [ColorUsage(true, true)]
        [SerializeField] private Color amberEmissionColor = new Color(3.2f, 1.85f, 0.08f, 1.0f);
        [ColorUsage(true, true)]
        [SerializeField] private Color greenEmissionColor = new Color(0.12f, 3.2f, 0.35f, 1.0f);
        [ColorUsage(true, true)]
        [SerializeField] private Color offEmissionColor = new Color(0.02f, 0.02f, 0.02f, 1.0f);

        private MaterialPropertyBlock _mpb;
        private float _elapsedSec;
        private TrafficSignalPhase _currentPhase;
        private int _lastRenderedPhase = -1;

        public TrafficSignalPhase CurrentPhase => _currentPhase;
        public float PhaseElapsedSec => _elapsedSec;
        public float GreenDurationSec => greenDurationSec;
        public float AmberDurationSec => amberDurationSec;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _elapsedSec = math.max(0.0f, initialElapsedOffsetSec);
            _currentPhase = EvaluatePhase(_elapsedSec, greenDurationSec, amberDurationSec);
            ApplyLensVisualsIfChanged();
        }

        private void Update()
        {
            StepTimer(Time.deltaTime);
        }

        /// <summary>
        /// Configures phase durations at runtime or from scene builders.
        /// </summary>
        public void Configure(float greenSec, float amberSec, float startOffsetSec = 0.0f)
        {
            greenDurationSec = math.max(0.1f, greenSec);
            amberDurationSec = math.max(0.1f, amberSec);
            _elapsedSec = math.max(0.0f, startOffsetSec);
            _currentPhase = EvaluatePhase(_elapsedSec, greenDurationSec, amberDurationSec);
            _lastRenderedPhase = -1;
            ApplyLensVisualsIfChanged();
        }

        /// <summary>
        /// Binds optional lens renderers for North/South (group 0) and East/West (group 1) signals.
        /// </summary>
        public void BindLensRenderers(
            Renderer[] nsRed,
            Renderer[] nsAmber,
            Renderer[] nsGreen,
            Renderer[] ewRed,
            Renderer[] ewAmber,
            Renderer[] ewGreen)
        {
            northSouthRedLenses = nsRed;
            northSouthAmberLenses = nsAmber;
            northSouthGreenLenses = nsGreen;
            eastWestRedLenses = ewRed;
            eastWestAmberLenses = ewAmber;
            eastWestGreenLenses = ewGreen;
            _lastRenderedPhase = -1;
            ApplyLensVisualsIfChanged();
        }

        /// <summary>
        /// Advances the signal timer with zero managed heap allocations.
        /// </summary>
        public void StepTimer(float dt)
        {
            float clampedDt = math.max(0.0f, dt);
            float cycle = GetCycleDurationSec(greenDurationSec, amberDurationSec);
            _elapsedSec = (_elapsedSec + clampedDt) % cycle;
            _currentPhase = EvaluatePhase(_elapsedSec, greenDurationSec, amberDurationSec);
            ApplyLensVisualsIfChanged();
        }

        /// <summary>
        /// Returns true when the specified signal group (0 = North/South, 1 = East/West) has a Red aspect.
        /// </summary>
        public bool IsRedForGroup(int signalGroupId)
        {
            return IsRedForPhaseAndGroup(_currentPhase, signalGroupId);
        }

        /// <summary>
        /// Returns true when the specified signal group (0 = North/South, 1 = East/West) has an Amber aspect.
        /// </summary>
        public bool IsAmberForGroup(int signalGroupId)
        {
            if (signalGroupId == 0)
            {
                return _currentPhase == TrafficSignalPhase.NorthSouthAmber;
            }

            if (signalGroupId == 1)
            {
                return _currentPhase == TrafficSignalPhase.EastWestAmber;
            }

            return false;
        }

        /// <summary>
        /// Pure deterministic phase evaluator for EditMode verification.
        /// </summary>
        public static TrafficSignalPhase EvaluatePhase(float elapsedSec, float greenSec, float amberSec)
        {
            float g = math.max(0.1f, greenSec);
            float a = math.max(0.1f, amberSec);
            float cycle = 2.0f * (g + a);

            float t = elapsedSec % cycle;
            if (t < 0.0f)
            {
                t += cycle;
            }

            if (t < g)
            {
                return TrafficSignalPhase.NorthSouthGreen;
            }

            if (t < g + a)
            {
                return TrafficSignalPhase.NorthSouthAmber;
            }

            if (t < 2.0f * g + a)
            {
                return TrafficSignalPhase.EastWestGreen;
            }

            return TrafficSignalPhase.EastWestAmber;
        }

        /// <summary>
        /// Pure helper verifying whether a given phase displays Red for signalGroupId (0 = NS, 1 = EW).
        /// </summary>
        public static bool IsRedForPhaseAndGroup(TrafficSignalPhase phase, int signalGroupId)
        {
            if (signalGroupId == 0)
            {
                return phase == TrafficSignalPhase.EastWestGreen || phase == TrafficSignalPhase.EastWestAmber;
            }

            if (signalGroupId == 1)
            {
                return phase == TrafficSignalPhase.NorthSouthGreen || phase == TrafficSignalPhase.NorthSouthAmber;
            }

            return false;
        }

        private static float GetCycleDurationSec(float greenSec, float amberSec)
        {
            float g = math.max(0.1f, greenSec);
            float a = math.max(0.1f, amberSec);
            return 2.0f * (g + a);
        }

        private void ApplyLensVisualsIfChanged()
        {
            int phaseInt = (int)_currentPhase;
            if (phaseInt == _lastRenderedPhase)
            {
                return;
            }

            _lastRenderedPhase = phaseInt;

            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            bool nsGreen = _currentPhase == TrafficSignalPhase.NorthSouthGreen;
            bool nsAmber = _currentPhase == TrafficSignalPhase.NorthSouthAmber;
            bool nsRed = !nsGreen && !nsAmber;

            bool ewGreen = _currentPhase == TrafficSignalPhase.EastWestGreen;
            bool ewAmber = _currentPhase == TrafficSignalPhase.EastWestAmber;
            bool ewRed = !ewGreen && !ewAmber;

            ApplyColorToRenderers(northSouthRedLenses, nsRed ? redEmissionColor : offEmissionColor);
            ApplyColorToRenderers(northSouthAmberLenses, nsAmber ? amberEmissionColor : offEmissionColor);
            ApplyColorToRenderers(northSouthGreenLenses, nsGreen ? greenEmissionColor : offEmissionColor);

            ApplyColorToRenderers(eastWestRedLenses, ewRed ? redEmissionColor : offEmissionColor);
            ApplyColorToRenderers(eastWestAmberLenses, ewAmber ? amberEmissionColor : offEmissionColor);
            ApplyColorToRenderers(eastWestGreenLenses, ewGreen ? greenEmissionColor : offEmissionColor);
        }

        private void ApplyColorToRenderers(Renderer[] renderers, Color emissionColor)
        {
            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            _mpb.SetColor(EmissionColorId, emissionColor);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].SetPropertyBlock(_mpb);
                }
            }
        }
    }
}
