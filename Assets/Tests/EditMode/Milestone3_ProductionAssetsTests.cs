using MotoVerse.Rendering;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MotoVerse.Tests.EditMode
{
    public class Milestone3_ProductionAssetsTests
    {
        [Test]
        public void HeroBikeSport01_Prefab_ExistsWithLodGroupAndZeroMissingRefs()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/MotoVerse/Art/Motorcycles/MV_Sport01/HeroBike_Sport01.prefab");
            Assert.IsNotNull(prefab, "HeroBike_Sport01.prefab must exist.");

            var lodGroup = prefab.GetComponent<LODGroup>();
            Assert.IsNotNull(lodGroup, "HeroBike_Sport01 must have a LODGroup.");
            Assert.GreaterOrEqual(lodGroup.lodCount, 3, "HeroBike_Sport01 must have at least 3 LOD levels.");

            Assert.IsNotNull(prefab.transform.Find("SteeringHead_Rake/Steering_Pivot"), "Steering_Pivot must exist.");
            Assert.IsNotNull(prefab.transform.Find("Chassis_Main/Swingarm_Pivot/RearWheel_Hub/RearWheel_Spin"), "RearWheel_Spin must exist.");
            Assert.IsNotNull(prefab.transform.Find("SteeringHead_Rake/Steering_Pivot/FrontFork_Upper/FrontFork_Lower/FrontWheel_Hub/FrontWheel_Spin"), "FrontWheel_Spin must exist.");

            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var mat in r.sharedMaterials)
                {
                    Assert.IsNotNull(mat, $"Missing material on {r.name}");
                }
            }
        }

        [Test]
        public void RiderSport01_PrefabAndAvatar_AreValidHumanoid()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/MotoVerse/Art/Characters/Rider/Rider_Sport01.prefab");
            var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(
                "Assets/MotoVerse/Art/Characters/Rider/Rider_Sport01_Avatar.asset");

            Assert.IsNotNull(prefab, "Rider_Sport01.prefab must exist.");
            Assert.IsNotNull(avatar, "Rider_Sport01_Avatar.asset must exist.");
            Assert.IsTrue(avatar.isValid, "Rider_Sport01 Avatar must be valid.");
            Assert.IsTrue(avatar.isHuman, "Rider_Sport01 Avatar must be Humanoid.");

            var animator = prefab.GetComponent<Animator>();
            Assert.IsNotNull(animator, "Rider_Sport01 must have an Animator.");
            Assert.AreEqual(avatar, animator.avatar, "Rider_Sport01 Animator must reference Rider_Sport01_Avatar.");
        }

        [Test]
        public void RiderAnimatorController_HasAllDriverParameters()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                "Assets/MotoVerse/Animations/Rider_Sport01.controller");
            Assert.IsNotNull(controller, "Rider_Sport01.controller must exist.");
            Assert.GreaterOrEqual(controller.parameters.Length, 11, "Expected 11 RiderAnimationStateDriver parameters.");
        }

        [Test]
        public void QualityTierConfigSO_Asset_HasAllFourTiers()
        {
            var config = AssetDatabase.LoadAssetAtPath<QualityTierConfigSO>(
                "Assets/MotoVerse/ScriptableObjects/QualityTierConfigSO.asset");
            Assert.IsNotNull(config, "QualityTierConfigSO.asset must exist.");
            Assert.AreEqual(QualityTier.MobileLow, config.GetPreset(QualityTier.MobileLow).tier);
            Assert.AreEqual(QualityTier.MobileHigh, config.GetPreset(QualityTier.MobileHigh).tier);
            Assert.AreEqual(QualityTier.DesktopMedium, config.GetPreset(QualityTier.DesktopMedium).tier);
            Assert.AreEqual(QualityTier.DesktopUltra, config.GetPreset(QualityTier.DesktopUltra).tier);
        }
    }
}
