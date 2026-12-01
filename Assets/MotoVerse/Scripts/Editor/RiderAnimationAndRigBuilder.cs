using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Generates the 6 procedural Humanoid <see cref="AnimationClip"/> assets and the
    /// <c>Rider_Sport01.controller</c> AnimatorController with all 11 parameters matching
    /// <see cref="MotoVerse.RiderIK.RiderAnimationStateDriver"/>.
    /// </summary>
    public static class RiderAnimationAndRigBuilder
    {
        public const string AnimationsFolder = "Assets/MotoVerse/Animations";
        public const string ControllerPath = AnimationsFolder + "/Rider_Sport01.controller";

        private static readonly string[] ClipPaths =
        {
            AnimationsFolder + "/Rider_Idle_Sit.anim",
            AnimationsFolder + "/Rider_AeroTuck.anim",
            AnimationsFolder + "/Rider_Lean_Left.anim",
            AnimationsFolder + "/Rider_Lean_Right.anim",
            AnimationsFolder + "/Rider_FootDab_L.anim",
            AnimationsFolder + "/Rider_Wheelie.anim"
        };

        private static HashSet<string> _validMuscleNames;

        [MenuItem("MotoVerse/Art/Build Rider Animations & Controller")]
        public static void BuildRiderAnimationsAndControllerMenu()
        {
            AnimatorController controller = BuildRiderAnimatorController();
            if (controller != null)
            {
                Selection.activeObject = controller;
                Debug.Log($"[RiderAnimationAndRigBuilder] Built 6 AnimationClips and AnimatorController at '{ControllerPath}'.");
            }
        }

        public static AnimatorController BuildRiderAnimatorController()
        {
            EnsureFolder(AnimationsFolder);
            CacheValidMuscleNames();

            AnimationClip idleClip = CreateOrReplaceClip(ClipPaths[0], "Rider_Idle_Sit", BuildIdleSitCurves);
            AnimationClip aeroTuckClip = CreateOrReplaceClip(ClipPaths[1], "Rider_AeroTuck", BuildAeroTuckCurves);
            AnimationClip leanLeftClip = CreateOrReplaceClip(ClipPaths[2], "Rider_Lean_Left", BuildLeanLeftCurves);
            AnimationClip leanRightClip = CreateOrReplaceClip(ClipPaths[3], "Rider_Lean_Right", BuildLeanRightCurves);
            AnimationClip footDabLClip = CreateOrReplaceClip(ClipPaths[4], "Rider_FootDab_L", BuildFootDabLeftCurves);
            AnimationClip wheelieClip = CreateOrReplaceClip(ClipPaths[5], "Rider_Wheelie", BuildWheelieCurves);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            // 11 parameters matching RiderAnimationStateDriver
            controller.AddParameter("SpeedNorm", AnimatorControllerParameterType.Float);
            controller.AddParameter("LeanNorm", AnimatorControllerParameterType.Float);
            controller.AddParameter("Tuck01", AnimatorControllerParameterType.Float);
            controller.AddParameter("FootDab01", AnimatorControllerParameterType.Float);
            controller.AddParameter("FootDabSide", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsWheelie", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsStoppie", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsCrashed", AnimatorControllerParameterType.Bool);
            controller.AddParameter("ThrottleLoad", AnimatorControllerParameterType.Float);
            controller.AddParameter("BrakeLoad", AnimatorControllerParameterType.Float);

            // Sensible parameter defaults
            AnimatorControllerParameter[] parameters = controller.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name == "IsGrounded")
                {
                    parameters[i].defaultBool = true;
                }
                else if (parameters[i].name == "FootDabSide")
                {
                    parameters[i].defaultFloat = -1f;
                }
            }
            controller.parameters = parameters;

            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;

            // 2D Freeform Cartesian BlendTree for Locomotion (LeanNorm X Tuck01)
            BlendTree locomotionTree = new BlendTree
            {
                name = "Locomotion_BlendTree",
                blendType = BlendTreeType.FreeformCartesian2D,
                blendParameter = "LeanNorm",
                blendParameterY = "Tuck01",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(locomotionTree, controller);

            locomotionTree.AddChild(idleClip, new Vector2(0f, 0f));
            locomotionTree.AddChild(leanLeftClip, new Vector2(-1f, 0f));
            locomotionTree.AddChild(leanRightClip, new Vector2(1f, 0f));
            locomotionTree.AddChild(aeroTuckClip, new Vector2(0f, 1f));

            AnimatorState locomotionState = rootSm.AddState("Locomotion_BlendTree", new Vector3(260f, 120f, 0f));
            locomotionState.motion = locomotionTree;
            rootSm.defaultState = locomotionState;

            // FootDab Left state
            AnimatorState footDabState = rootSm.AddState("FootDab_Left", new Vector3(260f, 260f, 0f));
            footDabState.motion = footDabLClip;

            AnimatorStateTransition toFootDab = locomotionState.AddTransition(footDabState);
            toFootDab.hasExitTime = false;
            toFootDab.duration = 0.15f;
            toFootDab.AddCondition(AnimatorConditionMode.Greater, 0.25f, "FootDab01");
            toFootDab.AddCondition(AnimatorConditionMode.Less, 0.0f, "FootDabSide");

            AnimatorStateTransition fromFootDab = footDabState.AddTransition(locomotionState);
            fromFootDab.hasExitTime = false;
            fromFootDab.duration = 0.15f;
            fromFootDab.AddCondition(AnimatorConditionMode.Less, 0.15f, "FootDab01");

            // Wheelie state
            AnimatorState wheelieState = rootSm.AddState("Wheelie", new Vector3(540f, 120f, 0f));
            wheelieState.motion = wheelieClip;

            AnimatorStateTransition toWheelie = locomotionState.AddTransition(wheelieState);
            toWheelie.hasExitTime = false;
            toWheelie.duration = 0.15f;
            toWheelie.AddCondition(AnimatorConditionMode.If, 0f, "IsWheelie");

            AnimatorStateTransition fromWheelie = wheelieState.AddTransition(locomotionState);
            fromWheelie.hasExitTime = false;
            fromWheelie.duration = 0.15f;
            fromWheelie.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsWheelie");

            // Crashed state (Animator/RigBuilder are also disabled by RiderIkController on crash)
            AnimatorState crashedState = rootSm.AddState("Crashed", new Vector3(540f, 260f, 0f));
            crashedState.motion = idleClip;

            AnimatorStateTransition anyToCrashed = rootSm.AddAnyStateTransition(crashedState);
            anyToCrashed.hasExitTime = false;
            anyToCrashed.canTransitionToSelf = false;
            anyToCrashed.duration = 0.10f;
            anyToCrashed.AddCondition(AnimatorConditionMode.If, 0f, "IsCrashed");

            AnimatorStateTransition fromCrashed = crashedState.AddTransition(locomotionState);
            fromCrashed.hasExitTime = false;
            fromCrashed.duration = 0.20f;
            fromCrashed.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCrashed");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return controller;
        }

        private static AnimationClip CreateOrReplaceClip(string assetPath, string clipName, Action<AnimationClip> populateCurves)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            AnimationClip clip = new AnimationClip
            {
                name = clipName,
                frameRate = 30f,
                wrapMode = WrapMode.Loop
            };

            populateCurves(clip);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionY = true;
            settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, assetPath);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static void BuildIdleSitCurves(AnimationClip clip)
        {
            // Upright seated sport posture with subtle breathing motion over 2.0s
            SetMuscleLoopCurve(clip, "Spine Front-Back", -0.22f, -0.20f);
            SetMuscleLoopCurve(clip, "Chest Front-Back", -0.18f, -0.15f);
            SetMuscleLoopCurve(clip, "Neck Nod Down-Up", 0.12f, 0.14f);
            SetMuscleLoopCurve(clip, "Left Arm Down-Up", -0.15f, -0.13f);
            SetMuscleLoopCurve(clip, "Right Arm Down-Up", -0.15f, -0.13f);
            SetMuscleLoopCurve(clip, "Left Arm Front-Back", 0.45f, 0.45f);
            SetMuscleLoopCurve(clip, "Right Arm Front-Back", 0.45f, 0.45f);
            SetMuscleLoopCurve(clip, "Left Forearm Stretch", -0.45f, -0.45f);
            SetMuscleLoopCurve(clip, "Right Forearm Stretch", -0.45f, -0.45f);
            SetMuscleLoopCurve(clip, "Left Upper Leg Front-Back", 0.52f, 0.52f);
            SetMuscleLoopCurve(clip, "Right Upper Leg Front-Back", 0.52f, 0.52f);
            SetMuscleLoopCurve(clip, "Left Lower Leg Stretch", -0.65f, -0.65f);
            SetMuscleLoopCurve(clip, "Right Lower Leg Stretch", -0.65f, -0.65f);
        }

        private static void BuildAeroTuckCurves(AnimationClip clip)
        {
            // Chest/spine pitched forward over tank, elbows tucked inward
            SetMuscleLoopCurve(clip, "Spine Front-Back", -0.58f, -0.56f);
            SetMuscleLoopCurve(clip, "Chest Front-Back", -0.52f, -0.50f);
            SetMuscleLoopCurve(clip, "Neck Nod Down-Up", 0.42f, 0.44f);
            SetMuscleLoopCurve(clip, "Left Arm Down-Up", -0.35f, -0.34f);
            SetMuscleLoopCurve(clip, "Right Arm Down-Up", -0.35f, -0.34f);
            SetMuscleLoopCurve(clip, "Left Arm Front-Back", 0.62f, 0.62f);
            SetMuscleLoopCurve(clip, "Right Arm Front-Back", 0.62f, 0.62f);
            SetMuscleLoopCurve(clip, "Left Forearm Stretch", -0.78f, -0.78f);
            SetMuscleLoopCurve(clip, "Right Forearm Stretch", -0.78f, -0.78f);
            SetMuscleLoopCurve(clip, "Left Upper Leg Front-Back", 0.58f, 0.58f);
            SetMuscleLoopCurve(clip, "Right Upper Leg Front-Back", 0.58f, 0.58f);
            SetMuscleLoopCurve(clip, "Left Lower Leg Stretch", -0.70f, -0.70f);
            SetMuscleLoopCurve(clip, "Right Lower Leg Stretch", -0.70f, -0.70f);
            SetRootCurve(clip, "RootT.y", -0.05f, -0.05f);
            SetRootCurve(clip, "RootT.z", -0.08f, -0.08f);
        }

        private static void BuildLeanLeftCurves(AnimationClip clip)
        {
            // Subtle spine counter-roll & hip shift to inside (left)
            SetMuscleLoopCurve(clip, "Spine Front-Back", -0.30f, -0.28f);
            SetMuscleLoopCurve(clip, "Chest Front-Back", -0.24f, -0.22f);
            SetMuscleLoopCurve(clip, "Spine Left-Right", -0.18f, -0.18f);
            SetMuscleLoopCurve(clip, "Chest Left-Right", -0.16f, -0.16f);
            SetMuscleLoopCurve(clip, "Spine Twist Left-Right", -0.14f, -0.14f);
            SetMuscleLoopCurve(clip, "Left Upper Leg In-Out", 0.35f, 0.35f);
            SetMuscleLoopCurve(clip, "Right Upper Leg In-Out", -0.08f, -0.08f);
            SetRootCurve(clip, "RootT.x", -0.12f, -0.12f);
            SetRootCurve(clip, "RootT.y", -0.03f, -0.03f);
        }

        private static void BuildLeanRightCurves(AnimationClip clip)
        {
            // Subtle spine counter-roll & hip shift to inside (right)
            SetMuscleLoopCurve(clip, "Spine Front-Back", -0.30f, -0.28f);
            SetMuscleLoopCurve(clip, "Chest Front-Back", -0.24f, -0.22f);
            SetMuscleLoopCurve(clip, "Spine Left-Right", 0.18f, 0.18f);
            SetMuscleLoopCurve(clip, "Chest Left-Right", 0.16f, 0.16f);
            SetMuscleLoopCurve(clip, "Spine Twist Left-Right", 0.14f, 0.14f);
            SetMuscleLoopCurve(clip, "Right Upper Leg In-Out", 0.35f, 0.35f);
            SetMuscleLoopCurve(clip, "Left Upper Leg In-Out", -0.08f, -0.08f);
            SetRootCurve(clip, "RootT.x", 0.12f, 0.12f);
            SetRootCurve(clip, "RootT.y", -0.03f, -0.03f);
        }

        private static void BuildFootDabLeftCurves(AnimationClip clip)
        {
            // Low-speed left leg extension toward ground
            SetMuscleLoopCurve(clip, "Spine Front-Back", -0.18f, -0.16f);
            SetMuscleLoopCurve(clip, "Spine Left-Right", -0.10f, -0.10f);
            SetMuscleLoopCurve(clip, "Left Upper Leg Front-Back", 0.25f, 0.27f);
            SetMuscleLoopCurve(clip, "Left Upper Leg In-Out", 0.38f, 0.40f);
            SetMuscleLoopCurve(clip, "Left Lower Leg Stretch", -0.18f, -0.16f);
            SetMuscleLoopCurve(clip, "Right Upper Leg Front-Back", 0.52f, 0.52f);
            SetMuscleLoopCurve(clip, "Right Lower Leg Stretch", -0.65f, -0.65f);
        }

        private static void BuildWheelieCurves(AnimationClip clip)
        {
            // Torso lean-back balance shift with extended arms
            SetMuscleLoopCurve(clip, "Spine Front-Back", 0.12f, 0.15f);
            SetMuscleLoopCurve(clip, "Chest Front-Back", 0.10f, 0.12f);
            SetMuscleLoopCurve(clip, "Neck Nod Down-Up", -0.15f, -0.15f);
            SetMuscleLoopCurve(clip, "Left Arm Front-Back", 0.58f, 0.58f);
            SetMuscleLoopCurve(clip, "Right Arm Front-Back", 0.58f, 0.58f);
            SetMuscleLoopCurve(clip, "Left Forearm Stretch", -0.18f, -0.18f);
            SetMuscleLoopCurve(clip, "Right Forearm Stretch", -0.18f, -0.18f);
            SetRootCurve(clip, "RootT.z", -0.06f, -0.06f);
        }

        private static void SetMuscleLoopCurve(AnimationClip clip, string muscleName, float startVal, float midVal)
        {
            if (!_validMuscleNames.Contains(muscleName))
            {
                return;
            }

            AnimationCurve curve = new AnimationCurve(
                new Keyframe(0f, startVal),
                new Keyframe(1f, midVal),
                new Keyframe(2f, startVal));

            EditorCurveBinding binding = EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), muscleName);
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }

        private static void SetRootCurve(AnimationClip clip, string propertyName, float startVal, float midVal)
        {
            AnimationCurve curve = new AnimationCurve(
                new Keyframe(0f, startVal),
                new Keyframe(1f, midVal),
                new Keyframe(2f, startVal));

            EditorCurveBinding binding = EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), propertyName);
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }

        private static void CacheValidMuscleNames()
        {
            if (_validMuscleNames != null) return;
            _validMuscleNames = new HashSet<string>(HumanTrait.MuscleName);
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;

            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
