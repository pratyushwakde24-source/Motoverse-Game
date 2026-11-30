using UnityEngine;
using UnityEngine.UIElements;

namespace MotoVerse.UI
{
    /// <summary>
    /// Custom UI Toolkit radial tachometer arc rendered via <see cref="Painter2D"/>
    /// (<c>design/gdd/ui-toolkit-hud-menus-gdd.md</c> §1).
    /// </summary>
    [UxmlElement]
    public partial class RadialTachometerElement : VisualElement
    {
        private float _rpmNorm;
        private float _startDeg = -120f;
        private float _spanDeg = 240f;
        private RpmZone _zone = RpmZone.Normal;

        private float _lastRenderedNorm = -1f;
        private RpmZone _lastRenderedZone = (RpmZone)255;

        private Color _trackColor = new Color(0.11f, 0.14f, 0.18f, 0.90f);
        private Color _normalColor = new Color(0.957f, 0.969f, 0.980f, 1.0f);
        private Color _warnColor = new Color(0.961f, 0.651f, 0.137f, 1.0f);
        private Color _redlineColor = new Color(1.0f, 0.180f, 0.231f, 1.0f);

        public RadialTachometerElement()
        {
            generateVisualContent += OnGenerateVisualContent;
        }

        public void ConfigureStyle(float startDeg, float spanDeg, Color trackColor, Color normalColor, Color warnColor, Color redlineColor)
        {
            _startDeg = startDeg;
            _spanDeg = spanDeg;
            _trackColor = trackColor;
            _normalColor = normalColor;
            _warnColor = warnColor;
            _redlineColor = redlineColor;
            MarkDirtyRepaint();
        }

        public void SetTelemetry(float rpmNorm, RpmZone zone)
        {
            float clamped = Mathf.Clamp01(rpmNorm);
            if (Mathf.Abs(clamped - _lastRenderedNorm) > 0.002f || zone != _lastRenderedZone)
            {
                _rpmNorm = clamped;
                _zone = zone;
                _lastRenderedNorm = clamped;
                _lastRenderedZone = zone;
                MarkDirtyRepaint();
            }
        }

        private void OnGenerateVisualContent(MeshGenerationContext mgc)
        {
            Rect rect = contentRect;
            if (rect.width < 16f || rect.height < 16f) return;

            Vector2 center = new Vector2(rect.width * 0.5f, rect.height * 0.54f);
            float radius = Mathf.Min(rect.width, rect.height) * 0.43f;
            float startAngle = _startDeg - 90f;
            float endAngle = startAngle + _spanDeg;

            Painter2D p = mgc.painter2D;
            p.lineWidth = 12f;
            p.lineCap = LineCap.Round;

            p.strokeColor = _trackColor;
            p.BeginPath();
            p.Arc(center, radius, Angle.Degrees(startAngle), Angle.Degrees(endAngle));
            p.Stroke();

            if (_rpmNorm > 0.005f)
            {
                p.strokeColor = _zone switch
                {
                    RpmZone.Redline => _redlineColor,
                    RpmZone.ShiftWarning => _warnColor,
                    _ => _normalColor
                };
                p.BeginPath();
                p.Arc(center, radius, Angle.Degrees(startAngle), Angle.Degrees(startAngle + _rpmNorm * _spanDeg));
                p.Stroke();
            }
        }
    }
}
