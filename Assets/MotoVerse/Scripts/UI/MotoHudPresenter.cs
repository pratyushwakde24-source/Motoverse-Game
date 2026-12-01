using System.Text;
using MotoVerse.Contracts;
using MotoVerse.Input;
using UnityEngine;
using UnityEngine.UIElements;

namespace MotoVerse.UI
{
    /// <summary>
    /// Read-only UI Toolkit HUD presenter (<c>design/gdd/ui-toolkit-hud-menus-gdd.md</c>, <c>ADR-004</c>).
    /// Never mutates physics/gameplay state; caches all UXML queries in <c>OnEnable</c> with zero per-frame string allocations.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MotoHudPresenter : MonoBehaviour
    {
        [SerializeField] private HudConfigSO config;
        [SerializeField] private MonoBehaviour physicsStateBehaviour;
        [SerializeField] private MonoBehaviour inputServiceBehaviour;
        [SerializeField] private UIDocument uiDocument;

        private IMotorcyclePhysicsState _physicsState;
        private IInputService _inputService;
        private MotorcycleInputController _concreteInput;

        private VisualElement _hudRoot;
        private RadialTachometerElement _tachArc;
        private Label _speedValueLabel;
        private Label _speedUnitLabel;
        private Label _gearValueLabel;
        private Label _shiftUpGlyph;
        private Label _rpmValueLabel;
        private Label _rpmUnitLabel;
        private VisualElement _rpmBarFill;
        private Label _absBadge;
        private Label _tcsBadge;
        private Label _ebsBadge;
        private Button _debugToggleBtn;
        private VisualElement _debugPanel;

        private Label _dbgTitle;
        private Label _dbgLeanKey, _dbgLeanVal;
        private Label _dbgTargetKey, _dbgTargetVal;
        private Label _dbgSlipKey, _dbgSlipVal;
        private Label _dbgSuspKey, _dbgSuspVal;
        private Label _dbgFzKey, _dbgFzVal;
        private Label _dbgGroundedBadge, _dbgWheelieBadge;

        private readonly StringBuilder _dbgSb = new StringBuilder(32);
        private readonly string[] _absPillTexts = new string[3];
        private readonly string[] _tcsPillTexts = new string[3];
        private readonly string[] _ebsPillTexts = new string[3];

        private float _smoothedRpmNorm;
        private int _lastSpeedInt = -1;
        private int _lastGearIndex = -1;
        private int _lastRpmBucket = -1;
        private RpmZone _lastZone = (RpmZone)255;
        private bool _lastShiftVisible;
        private int _lastAssistMask = -1;
        private bool _debugVisible;
        private float _nextDebugRefreshTime;
        private int _lastGroundedState = -1;
        private int _lastWheelieState = -1;
        private HudResponsiveProfile _lastProfile;
        private bool _hasProfile;
        private bool _isBound;

        public bool IsDebugPanelVisible => _debugVisible;
        public string DisplayedSpeedText => _speedValueLabel != null ? _speedValueLabel.text : string.Empty;
        public string DisplayedGearText => _gearValueLabel != null ? _gearValueLabel.text : string.Empty;

        private void Awake()
        {
            if (uiDocument == null) uiDocument = GetComponent<UIDocument>();
            if (physicsStateBehaviour is IMotorcyclePhysicsState phys) _physicsState = phys;
            if (inputServiceBehaviour is IInputService inp) _inputService = inp;
            _concreteInput = inputServiceBehaviour as MotorcycleInputController;
        }

        public void Configure(HudConfigSO hudConfig, IMotorcyclePhysicsState physicsState, IInputService inputService = null)
        {
            config = hudConfig;
            _physicsState = physicsState;
            _inputService = inputService;
            _concreteInput = inputService as MotorcycleInputController;
        }

        private void OnEnable()
        {
            BindVisualTree();
        }

        private void OnDisable()
        {
            if (_debugToggleBtn != null)
            {
                _debugToggleBtn.clicked -= ToggleDebugPanel;
            }
            _isBound = false;
        }

        public void BindVisualTree()
        {
            if (uiDocument == null || uiDocument.rootVisualElement == null) return;

            VisualElement root = uiDocument.rootVisualElement;
            _hudRoot = root.Q<VisualElement>("hud-root");
            _tachArc = root.Q<RadialTachometerElement>("tach-arc");
            _speedValueLabel = root.Q<Label>("speed-value");
            _speedUnitLabel = root.Q<Label>("speed-unit");
            _gearValueLabel = root.Q<Label>("gear-value");
            _shiftUpGlyph = root.Q<Label>("shift-up-glyph");
            _rpmValueLabel = root.Q<Label>("rpm-value");
            _rpmUnitLabel = root.Q<Label>("rpm-unit");
            _rpmBarFill = root.Q<VisualElement>("rpm-bar-fill");
            _absBadge = root.Q<Label>("badge-abs");
            _tcsBadge = root.Q<Label>("badge-tcs");
            _ebsBadge = root.Q<Label>("badge-ebs");
            _debugToggleBtn = root.Q<Button>("debug-toggle-btn");
            _debugPanel = root.Q<VisualElement>("debug-panel");

            _dbgTitle = root.Q<Label>("dbg-title");
            _dbgLeanKey = root.Q<Label>("dbg-lean-key");
            _dbgLeanVal = root.Q<Label>("dbg-lean-val");
            _dbgTargetKey = root.Q<Label>("dbg-target-lean-key");
            _dbgTargetVal = root.Q<Label>("dbg-target-lean-val");
            _dbgSlipKey = root.Q<Label>("dbg-slip-key");
            _dbgSlipVal = root.Q<Label>("dbg-slip-val");
            _dbgSuspKey = root.Q<Label>("dbg-susp-key");
            _dbgSuspVal = root.Q<Label>("dbg-susp-val");
            _dbgFzKey = root.Q<Label>("dbg-fz-key");
            _dbgFzVal = root.Q<Label>("dbg-fz-val");
            _dbgGroundedBadge = root.Q<Label>("dbg-grounded-badge");
            _dbgWheelieBadge = root.Q<Label>("dbg-wheelie-badge");

            if (_debugToggleBtn != null)
            {
                _debugToggleBtn.clicked -= ToggleDebugPanel;
                _debugToggleBtn.clicked += ToggleDebugPanel;
            }

            if (config != null)
            {
                ApplyStaticLabels(config.labels);
                if (_tachArc != null)
                {
                    _tachArc.ConfigureStyle(
                        config.arcStartDeg, config.arcSpanDeg,
                        config.trackArcColor, config.normalArcColor,
                        config.shiftWarnArcColor, config.redlineArcColor);
                }

                SetAccessibility(config.defaultScale, config.defaultColorblindMode, config.steadyGlowEnabled, config.reduceMotion);
                SetDebugPanelVisible(config.showDebugOnStart);
            }

            _lastSpeedInt = -1;
            _lastGearIndex = -1;
            _lastRpmBucket = -1;
            _lastZone = (RpmZone)255;
            _lastAssistMask = -1;
            _lastGroundedState = -1;
            _lastWheelieState = -1;
            _hasProfile = false;
            _isBound = _hudRoot != null;
        }

        public void ToggleDebugPanel()
        {
            SetDebugPanelVisible(!_debugVisible);
        }

        public void SetDebugPanelVisible(bool visible)
        {
            _debugVisible = visible;
            if (_debugPanel != null)
            {
                _debugPanel.EnableInClassList("debug-panel--hidden", !visible);
            }
        }

        public void SetAccessibility(HudScalePreset scale, HudColorblindMode cbMode, bool steadyGlow, bool reduceMotion)
        {
            if (_hudRoot == null) return;

            _hudRoot.EnableInClassList("hud-scale-100", scale == HudScalePreset.Scale100);
            _hudRoot.EnableInClassList("hud-scale-115", scale == HudScalePreset.Scale115);
            _hudRoot.EnableInClassList("hud-scale-130", scale == HudScalePreset.Scale130);

            _hudRoot.EnableInClassList("cb-none", cbMode == HudColorblindMode.None);
            _hudRoot.EnableInClassList("cb-deuteranopia", cbMode == HudColorblindMode.Deuteranopia);
            _hudRoot.EnableInClassList("cb-protanopia", cbMode == HudColorblindMode.Protanopia);
            _hudRoot.EnableInClassList("cb-tritanopia", cbMode == HudColorblindMode.Tritanopia);
            _hudRoot.EnableInClassList("reduce-motion", reduceMotion);
        }

        private void ApplyStaticLabels(HudLabelSet l)
        {
            if (_speedUnitLabel != null) _speedUnitLabel.text = l.speedUnit;
            if (_rpmUnitLabel != null) _rpmUnitLabel.text = l.rpmUnit;
            if (_shiftUpGlyph != null) _shiftUpGlyph.text = l.shiftUpGlyph;
            if (_debugToggleBtn != null) _debugToggleBtn.text = l.debugButtonLabel;
            if (_dbgTitle != null) _dbgTitle.text = l.debugTitle;
            if (_dbgLeanKey != null) _dbgLeanKey.text = l.leanKey;
            if (_dbgTargetKey != null) _dbgTargetKey.text = l.targetLeanKey;
            if (_dbgSlipKey != null) _dbgSlipKey.text = l.slipKey;
            if (_dbgSuspKey != null) _dbgSuspKey.text = l.suspKey;
            if (_dbgFzKey != null) _dbgFzKey.text = l.normalForceKey;

            HudTelemetryMath.PopulateAssistPillCache(_absPillTexts, l.absLabel);
            HudTelemetryMath.PopulateAssistPillCache(_tcsPillTexts, l.tcsLabel);
            HudTelemetryMath.PopulateAssistPillCache(_ebsPillTexts, l.ebsLabel);
        }

        private void ApplyResponsiveProfile(HudResponsiveProfile profile)
        {
            if (_hudRoot == null) return;
            _hudRoot.EnableInClassList(HudResponsiveLayoutMath.GetUssClass(HudResponsiveProfile.Desktop16x9), profile == HudResponsiveProfile.Desktop16x9);
            _hudRoot.EnableInClassList(HudResponsiveLayoutMath.GetUssClass(HudResponsiveProfile.Ultrawide21x9), profile == HudResponsiveProfile.Ultrawide21x9);
            _hudRoot.EnableInClassList(HudResponsiveLayoutMath.GetUssClass(HudResponsiveProfile.MobileLandscape), profile == HudResponsiveProfile.MobileLandscape);
            _hudRoot.EnableInClassList(HudResponsiveLayoutMath.GetUssClass(HudResponsiveProfile.MobilePortrait), profile == HudResponsiveProfile.MobilePortrait);
        }

        private void Update()
        {
            if (_concreteInput != null && _concreteInput.ConsumeDebugHudToggle())
            {
                ToggleDebugPanel();
            }

            if (!_isBound || config == null || _physicsState == null)
            {
                return;
            }

            HudResponsiveProfile profile = HudResponsiveLayoutMath.ComputeProfile(Screen.width, Screen.height);
            if (!_hasProfile || profile != _lastProfile)
            {
                _lastProfile = profile;
                _hasProfile = true;
                ApplyResponsiveProfile(profile);
            }

            BikeTelemetrySnapshot snap = _physicsState.Current;
            AssistPreset preset = _inputService != null ? _inputService.ActiveAssistPreset : AssistPreset.Standard;

            // 1. Digital Speed & Gear (zero-GC pre-allocated strings)
            if (_speedValueLabel != null && HudTelemetryMath.TryUpdateSpeedInt(snap.SpeedKmh, config.speedHysteresisKmh, ref _lastSpeedInt, out string spdStr))
            {
                _speedValueLabel.text = spdStr;
            }

            if (_gearValueLabel != null && HudTelemetryMath.TryUpdateGearInt(snap.GearIndex, ref _lastGearIndex, out string gearStr))
            {
                _gearValueLabel.text = gearStr;
            }

            if (_rpmValueLabel != null && HudTelemetryMath.TryUpdateRpmStep(snap.EngineRpm, ref _lastRpmBucket, out string rpmStr))
            {
                _rpmValueLabel.text = rpmStr;
            }

            // 2. Smoothed Tachometer Arc & Linear RPM Bar
            _smoothedRpmNorm = HudTelemetryMath.SmoothTachNormalized(_smoothedRpmNorm, snap.RpmNormalized, Time.deltaTime, config.tachSmoothingSec);
            RpmZone zone = HudTelemetryMath.EvaluateRpmZone(_smoothedRpmNorm, config.rpmShiftWarnThreshold, config.rpmRedlineThreshold);

            if (_tachArc != null)
            {
                _tachArc.SetTelemetry(_smoothedRpmNorm, zone);
            }

            if (_rpmBarFill != null)
            {
                _rpmBarFill.style.scale = new StyleScale(new Scale(new Vector3(_smoothedRpmNorm, 1f, 1f)));
                if (zone != _lastZone)
                {
                    _rpmBarFill.EnableInClassList("rpm-zone-warn", zone == RpmZone.ShiftWarning);
                    _rpmBarFill.EnableInClassList("rpm-zone-redline", zone == RpmZone.Redline);
                    _lastZone = zone;
                }
            }

            bool flashOn = HudTelemetryMath.EvaluateWarningFlashOn(Time.unscaledTime, config.warningFlashHz, config.steadyGlowEnabled);
            bool shiftVisible = zone == RpmZone.Redline && flashOn;
            if (_shiftUpGlyph != null && shiftVisible != _lastShiftVisible)
            {
                _shiftUpGlyph.EnableInClassList("shift-up-glyph--hidden", !shiftVisible);
                _lastShiftVisible = shiftVisible;
            }

            // 3. ABS / TCS / EBS Status Badges
            UpdateAssistBadges(in preset, in snap, flashOn);

            // 4. Toggleable Debug Telemetry Drawer (zero cost when hidden)
            if (_debugVisible && Time.unscaledTime >= _nextDebugRefreshTime)
            {
                _nextDebugRefreshTime = Time.unscaledTime + (1f / Mathf.Max(config.debugRefreshHz, 1f));
                UpdateDebugPanel(in snap);
            }
        }

        private void UpdateAssistBadges(in AssistPreset preset, in BikeTelemetrySnapshot snap, bool flashOn)
        {
            int absState = preset.AbsLevel <= 0.01f ? 0 : (snap.AbsActive && flashOn ? 2 : 1);
            int tcsState = preset.TcsLevel <= 0.01f ? 0 : (snap.TcsActive && flashOn ? 2 : 1);
            int ebsState = preset.EbsLevel <= 0.01f ? 0 : (snap.EbsActive && flashOn ? 2 : 1);

            int mask = absState | (tcsState << 2) | (ebsState << 4);
            if (mask == _lastAssistMask) return;
            _lastAssistMask = mask;

            ApplyAidPill(_absBadge, _absPillTexts, absState);
            ApplyAidPill(_tcsBadge, _tcsPillTexts, tcsState);
            ApplyAidPill(_ebsBadge, _ebsPillTexts, ebsState);
        }

        private static void ApplyAidPill(Label pill, string[] cachedTexts, int state)
        {
            if (pill == null) return;
            pill.EnableInClassList("assist-pill--off", state == 0);
            pill.EnableInClassList("assist-pill--armed", state == 1);
            pill.EnableInClassList("assist-pill--intervening", state == 2);
            int idx = state == 2 ? 2 : (state == 1 ? 1 : 0);
            pill.text = cachedTexts[idx];
        }

        private void UpdateDebugPanel(in BikeTelemetrySnapshot snap)
        {
            if (_dbgLeanVal != null)
            {
                _dbgSb.Clear().Append(snap.LeanAngleDeg.ToString("F1")).Append("°");
                _dbgLeanVal.text = _dbgSb.ToString();
            }
            if (_dbgTargetVal != null)
            {
                _dbgSb.Clear().Append(snap.TargetLeanDeg.ToString("F1")).Append("°");
                _dbgTargetVal.text = _dbgSb.ToString();
            }
            if (_dbgSlipVal != null)
            {
                _dbgSb.Clear().Append(snap.SlipRatioRear.ToString("F3"));
                _dbgSlipVal.text = _dbgSb.ToString();
            }
            if (_dbgSuspVal != null)
            {
                _dbgSb.Clear()
                    .Append(Mathf.RoundToInt(snap.FrontCompression01 * 100f)).Append("% / ")
                    .Append(Mathf.RoundToInt(snap.RearCompression01 * 100f)).Append('%');
                _dbgSuspVal.text = _dbgSb.ToString();
            }
            if (_dbgFzVal != null)
            {
                _dbgSb.Clear()
                    .Append(Mathf.RoundToInt(snap.FrontNormalForceN)).Append(" / ")
                    .Append(Mathf.RoundToInt(snap.RearNormalForceN)).Append(" N");
                _dbgFzVal.text = _dbgSb.ToString();
            }

            int g = snap.IsGrounded ? 1 : 0;
            if (_dbgGroundedBadge != null && g != _lastGroundedState)
            {
                _lastGroundedState = g;
                _dbgGroundedBadge.text = snap.IsGrounded ? config.labels.groundedOnLabel : config.labels.groundedOffLabel;
                _dbgGroundedBadge.EnableInClassList("dbg-state-pill--on", snap.IsGrounded);
            }

            int w = snap.IsWheelie ? 1 : 0;
            if (_dbgWheelieBadge != null && w != _lastWheelieState)
            {
                _lastWheelieState = w;
                _dbgWheelieBadge.text = snap.IsWheelie ? config.labels.wheelieOnLabel : config.labels.wheelieOffLabel;
                _dbgWheelieBadge.EnableInClassList("dbg-state-pill--warn", snap.IsWheelie);
            }
        }
    }
}
