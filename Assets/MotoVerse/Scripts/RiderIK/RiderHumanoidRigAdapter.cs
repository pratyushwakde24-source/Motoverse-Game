using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace MotoVerse.RiderIK
{
    /// <summary>
    /// Bridges <see cref="RiderIkController"/> posture outputs to Unity Animation Rigging
    /// constraints (<see cref="TwoBoneIKConstraint"/> and <see cref="MultiAimConstraint"/>)
    /// for production Humanoid rider characters. Zero per-frame heap allocations in <c>LateUpdate</c>.
    /// </summary>
    [DefaultExecutionOrder(-15)]
    public sealed class RiderHumanoidRigAdapter : MonoBehaviour
    {
        private const float HeadWeightSmoothTimeSec = 0.10f;

        [Header("Source IK Controller")]
        [SerializeField] private RiderIkController ikController;

        [Header("Animation Rigging Constraints")]
        [SerializeField] private Rig rig;
        [SerializeField] private TwoBoneIKConstraint leftArmConstraint;
        [SerializeField] private TwoBoneIKConstraint rightArmConstraint;
        [SerializeField] private TwoBoneIKConstraint leftLegConstraint;
        [SerializeField] private TwoBoneIKConstraint rightLegConstraint;
        [SerializeField] private MultiAimConstraint headAimConstraint;

        private float _currentHeadAimWeight = 1.0f;

        private void Awake()
        {
            if (ikController == null)
            {
                ikController = GetComponent<RiderIkController>();
            }
            if (rig == null)
            {
                rig = GetComponent<Rig>();
            }
        }

        private void LateUpdate()
        {
            if (ikController == null)
            {
                return;
            }

            if (ikController.IsCrashReleased)
            {
                _currentHeadAimWeight = 0f;
                ApplyWeights(0f, 0f, 0f);
                return;
            }

            AeroTuckResult tuck = ikController.CurrentAeroTuck;
            float tuck01 = Mathf.Clamp01(tuck.TuckFactor01);
            float limbWeight = Mathf.Clamp01(1f - tuck01 * 0.3f);

            float targetHeadWeight = Mathf.Clamp01(1f - tuck01 * 0.5f);
            float alpha = RiderIkMath.ExpAlpha(Mathf.Max(Time.deltaTime, 0f), HeadWeightSmoothTimeSec);
            _currentHeadAimWeight = Mathf.Lerp(_currentHeadAimWeight, targetHeadWeight, alpha);

            ApplyWeights(1f, limbWeight, _currentHeadAimWeight);
        }

        private void ApplyWeights(float rigWeight, float limbWeight, float headWeight)
        {
            if (rig != null) rig.weight = rigWeight;
            if (leftArmConstraint != null) leftArmConstraint.weight = limbWeight;
            if (rightArmConstraint != null) rightArmConstraint.weight = limbWeight;
            if (leftLegConstraint != null) leftLegConstraint.weight = limbWeight;
            if (rightLegConstraint != null) rightLegConstraint.weight = limbWeight;
            if (headAimConstraint != null) headAimConstraint.weight = headWeight;
        }
    }
}
