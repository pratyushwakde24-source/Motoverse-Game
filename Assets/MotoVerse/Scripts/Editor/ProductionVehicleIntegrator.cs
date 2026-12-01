using System;
using System.IO;
using MotoVerse.Input;
using MotoVerse.Physics;
using MotoVerse.RiderIK;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Idempotently integrates the production <c>HeroBike_Sport01</c> vehicle prefab and
    /// <c>Rider_Sport01</c> Humanoid character (with <c>Animator</c>, <c>RigBuilder</c>,
    /// 4x <c>TwoBoneIKConstraint</c>, <c>MultiAimConstraint</c>, <see cref="RiderIkController"/>,
    /// <see cref="RiderHumanoidRigAdapter"/>, and <see cref="RiderAnimationStateDriver"/>)
    /// into <c>Assets/MotoVerse/Scenes/TestTrack_Greybox.unity</c>, while preserving
    /// <c>TestTrack_Greybox_Original.unity</c> as a clean greybox regression backup.
    /// </summary>
    public static class ProductionVehicleIntegrator
    {
        public const string TestTrackScenePath = "Assets/MotoVerse/Scenes/TestTrack_Greybox.unity";
        public const string TestTrackOriginalBackupPath = "Assets/MotoVerse/Scenes/TestTrack_Greybox_Original.unity";

        public const string HeroBikePrefabPath = "Assets/MotoVerse/Art/Motorcycles/MV_Sport01/HeroBike_Sport01.prefab";
        public const string RiderPrefabPath = "Assets/MotoVerse/Art/Characters/Rider/Rider_Sport01.prefab";
        public const string RiderAvatarPath = "Assets/MotoVerse/Art/Characters/Rider/Rider_Sport01_Avatar.asset";
        public const string RiderControllerPath = RiderAnimationAndRigBuilder.ControllerPath;

        [MenuItem("MotoVerse/Integration/Integrate Production Vehicle & Rider Into TestTrack")]
        public static void IntegrateIntoTestTrackScene()
        {
            if (!File.Exists(TestTrackScenePath))
            {
                Debug.LogError($"[ProductionVehicleIntegrator] Scene not found: '{TestTrackScenePath}'.");
                return;
            }

            // 1. Preserve original greybox regression scene (only if backup does not yet exist)
            if (!File.Exists(TestTrackOriginalBackupPath))
            {
                AssetDatabase.CopyAsset(TestTrackScenePath, TestTrackOriginalBackupPath);
                AssetDatabase.Refresh();
                Debug.Log($"[ProductionVehicleIntegrator] Preserved original greybox scene at '{TestTrackOriginalBackupPath}'.");
            }

            // 2. Open TestTrack_Greybox.unity and locate HeroBike_Greybox
            Scene scene = EditorSceneManager.OpenScene(TestTrackScenePath, OpenSceneMode.Single);
            GameObject bikeRoot = GameObject.Find("HeroBike_Greybox");
            if (bikeRoot == null)
            {
                Debug.LogError("[ProductionVehicleIntegrator] Could not find 'HeroBike_Greybox' in TestTrack_Greybox.unity.");
                return;
            }

            MotorcyclePhysicsController physicsController = bikeRoot.GetComponent<MotorcyclePhysicsController>();
            MotorcycleInputController inputController = bikeRoot.GetComponent<MotorcycleInputController>();
            if (physicsController == null || inputController == null)
            {
                Debug.LogError("[ProductionVehicleIntegrator] 'HeroBike_Greybox' is missing MotorcyclePhysicsController or MotorcycleInputController.");
                return;
            }

            // Capture RiderPostureConfigSO before removing old greybox rider proxy
            RiderPostureConfigSO postureConfig = null;
            RiderIkController existingIk = bikeRoot.GetComponentInChildren<RiderIkController>(true);
            if (existingIk != null)
            {
                SerializedObject oldIkSo = new SerializedObject(existingIk);
                postureConfig = oldIkSo.FindProperty("config")?.objectReferenceValue as RiderPostureConfigSO;
            }
            if (postureConfig == null)
            {
                postureConfig = FindFirstAsset<RiderPostureConfigSO>();
            }

            // Remove previous integration instances for idempotency
            DestroyDirectChildIfPresent(bikeRoot.transform, "HeroBike_Sport01");
            DestroyDirectChildIfPresent(bikeRoot.transform, "Rider_Sport01");

            // Remove old greybox visuals & proxy while preserving FrontAxleAnchor, RearAxleAnchor,
            // BoxCollider, Rigidbody, MotorcyclePhysicsController, and MotorcycleInputController
            DestroyDirectChildIfPresent(bikeRoot.transform, "Greybox_Chassis_Visuals");
            DestroyDirectChildIfPresent(bikeRoot.transform, "Swingarm_Pivot");
            DestroyDirectChildIfPresent(bikeRoot.transform, "SteeringHead_Rake");
            DestroyDirectChildIfPresent(bikeRoot.transform, "Rider_Root");
            DestroyDirectChildIfPresent(bikeRoot.transform, "Rider_Greybox_Proxy");
            DestroyDirectChildIfPresent(bikeRoot.transform, "IK_Foot_L");
            DestroyDirectChildIfPresent(bikeRoot.transform, "IK_Foot_R");

            // 3. Instantiate HeroBike_Sport01.prefab under HeroBike_Greybox
            GameObject bikePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HeroBikePrefabPath);
            if (bikePrefab == null)
            {
                Debug.LogError($"[ProductionVehicleIntegrator] Production bike prefab not found at '{HeroBikePrefabPath}'.");
                return;
            }

            GameObject sportBike = PrefabUtility.InstantiatePrefab(bikePrefab, bikeRoot.transform) as GameObject;
            if (sportBike == null)
            {
                Debug.LogError("[ProductionVehicleIntegrator] Failed to instantiate HeroBike_Sport01.prefab.");
                return;
            }

            sportBike.name = "HeroBike_Sport01";
            sportBike.transform.localPosition = Vector3.zero;
            sportBike.transform.localRotation = Quaternion.identity;
            sportBike.transform.localScale = Vector3.one;

            // 4. Re-wire MotorcyclePhysicsController pivots
            Transform steeringPivot = FindChildRecursive(sportBike.transform, "Steering_Pivot");
            Transform frontForkLower = FindChildRecursive(sportBike.transform, "FrontFork_Lower");
            Transform frontWheelSpin = FindChildRecursive(sportBike.transform, "FrontWheel_Spin")
                ?? FindChildRecursive(sportBike.transform, "FrontWheel_Hub");
            Transform rearWheelSpin = FindChildRecursive(sportBike.transform, "RearWheel_Spin")
                ?? FindChildRecursive(sportBike.transform, "RearWheel_Hub");

            SerializedObject physSo = new SerializedObject(physicsController);
            SetObjectRef(physSo, "steeringTripleClampPivot", steeringPivot);
            SetObjectRef(physSo, "frontForkLowerPivot", frontForkLower);
            SetObjectRef(physSo, "frontWheelVisual", frontWheelSpin);
            SetObjectRef(physSo, "rearWheelVisual", rearWheelSpin);
            physSo.ApplyModifiedPropertiesWithoutUndo();

            // 5. Instantiate Rider_Sport01.prefab under HeroBike_Sport01/Chassis_Main/Pelvis_Seat (or HeroBike_Greybox)
            GameObject riderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RiderPrefabPath);
            if (riderPrefab == null)
            {
                Debug.LogError($"[ProductionVehicleIntegrator] Production rider prefab not found at '{RiderPrefabPath}'.");
                return;
            }

            Transform chassisMain = FindChildByPathOrName(sportBike.transform, "Chassis_Main", "Chassis_Main");
            Transform riderParent = chassisMain != null ? chassisMain : bikeRoot.transform;

            GameObject riderGo = PrefabUtility.InstantiatePrefab(riderPrefab, riderParent) as GameObject;
            if (riderGo == null)
            {
                Debug.LogError("[ProductionVehicleIntegrator] Failed to instantiate Rider_Sport01.prefab.");
                return;
            }

            riderGo.name = "Rider_Sport01";
            riderGo.transform.localPosition = Vector3.zero;
            riderGo.transform.localRotation = Quaternion.identity;
            riderGo.transform.localScale = Vector3.one;

            // Configure Animator
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(RiderControllerPath);
            if (controller == null)
            {
                controller = RiderAnimationAndRigBuilder.BuildRiderAnimatorController();
            }

            Avatar riderAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(RiderAvatarPath);
            if (riderAvatar == null)
            {
                Debug.LogWarning($"[ProductionVehicleIntegrator] Rider avatar not found at '{RiderAvatarPath}'. Animator will use prefab avatar if present.");
            }

            Animator animator = riderGo.GetComponent<Animator>() ?? riderGo.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            if (riderAvatar != null)
            {
                animator.avatar = riderAvatar;
            }
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Resolve bike IK targets
            Transform handGripL = FindChildRecursive(sportBike.transform, "HandGrip_L")
                ?? FindChildRecursive(sportBike.transform, "IK_Hand_L");
            Transform handGripR = FindChildRecursive(sportBike.transform, "HandGrip_R")
                ?? FindChildRecursive(sportBike.transform, "IK_Hand_R");
            Transform footPegL = FindChildRecursive(sportBike.transform, "FootPeg_L")
                ?? FindChildRecursive(sportBike.transform, "IK_Foot_L");
            Transform footPegR = FindChildRecursive(sportBike.transform, "FootPeg_R")
                ?? FindChildRecursive(sportBike.transform, "IK_Foot_R");

            Transform lookAheadApexPivot = FindChildRecursive(sportBike.transform, "LookAhead_Apex_Pivot")
                ?? FindDirectChild(bikeRoot.transform, "LookAhead_Apex_Pivot");
            if (lookAheadApexPivot == null)
            {
                GameObject apexGo = new GameObject("LookAhead_Apex_Pivot");
                apexGo.transform.SetParent(bikeRoot.transform, false);
                apexGo.transform.localPosition = new Vector3(0f, 1.32f, 12f);
                lookAheadApexPivot = apexGo.transform;
            }

            // Resolve Humanoid bones for IK constraints & RiderIkController
            Transform pelvisBone = ResolveBone(animator, HumanBodyBones.Hips, riderGo.transform, "Hips", "Pelvis", "Pelvis_Bone");
            Transform torsoBone = ResolveBone(animator, HumanBodyBones.Chest, riderGo.transform, "Chest", "Spine2", "Torso", "Spine")
                ?? ResolveBone(animator, HumanBodyBones.Spine, riderGo.transform, "Spine");
            Transform headBone = ResolveBone(animator, HumanBodyBones.Head, riderGo.transform, "Head");

            Transform upperArmL = ResolveBone(animator, HumanBodyBones.LeftUpperArm, riderGo.transform, "UpperArm_L", "LeftUpperArm", "L_UpperArm");
            Transform forearmL = ResolveBone(animator, HumanBodyBones.LeftLowerArm, riderGo.transform, "Forearm_L", "LeftLowerArm", "L_Forearm");
            Transform handL = ResolveBone(animator, HumanBodyBones.LeftHand, riderGo.transform, "Hand_L", "LeftHand", "L_Hand");

            Transform upperArmR = ResolveBone(animator, HumanBodyBones.RightUpperArm, riderGo.transform, "UpperArm_R", "RightUpperArm", "R_UpperArm");
            Transform forearmR = ResolveBone(animator, HumanBodyBones.RightLowerArm, riderGo.transform, "Forearm_R", "RightLowerArm", "R_Forearm");
            Transform handR = ResolveBone(animator, HumanBodyBones.RightHand, riderGo.transform, "Hand_R", "RightHand", "R_Hand");

            Transform thighL = ResolveBone(animator, HumanBodyBones.LeftUpperLeg, riderGo.transform, "Thigh_L", "LeftUpperLeg", "L_Thigh");
            Transform shinL = ResolveBone(animator, HumanBodyBones.LeftLowerLeg, riderGo.transform, "Shin_L", "LeftLowerLeg", "L_Shin");
            Transform footL = ResolveBone(animator, HumanBodyBones.LeftFoot, riderGo.transform, "Foot_L", "LeftFoot", "L_Foot");

            Transform thighR = ResolveBone(animator, HumanBodyBones.RightUpperLeg, riderGo.transform, "Thigh_R", "RightUpperLeg", "R_Thigh");
            Transform shinR = ResolveBone(animator, HumanBodyBones.RightLowerLeg, riderGo.transform, "Shin_R", "RightLowerLeg", "R_Shin");
            Transform footR = ResolveBone(animator, HumanBodyBones.RightFoot, riderGo.transform, "Foot_R", "RightFoot", "R_Foot");

            // Attach & configure Animation Rigging (RigBuilder + Rig + 4x TwoBoneIKConstraint + MultiAimConstraint)
            Component rigBuilderComp = null;
            Component rigComp = null;
            Component leftArmIk = null;
            Component rightArmIk = null;
            Component leftLegIk = null;
            Component rightLegIk = null;
            Component headAimIk = null;

            Type rigBuilderType = Type.GetType("UnityEngine.Animations.Rigging.RigBuilder, Unity.Animation.Rigging");
            Type rigType = Type.GetType("UnityEngine.Animations.Rigging.Rig, Unity.Animation.Rigging");
            Type twoBoneIkType = Type.GetType("UnityEngine.Animations.Rigging.TwoBoneIKConstraint, Unity.Animation.Rigging");
            Type multiAimType = Type.GetType("UnityEngine.Animations.Rigging.MultiAimConstraint, Unity.Animation.Rigging");

            if (rigBuilderType != null && rigType != null && twoBoneIkType != null && multiAimType != null)
            {
                rigBuilderComp = riderGo.GetComponent(rigBuilderType) ?? riderGo.AddComponent(rigBuilderType);

                Transform existingRigTf = FindDirectChild(riderGo.transform, "RiderIK_Rig");
                if (existingRigTf != null)
                {
                    Object.DestroyImmediate(existingRigTf.gameObject);
                }

                GameObject rigGo = new GameObject("RiderIK_Rig");
                rigGo.transform.SetParent(riderGo.transform, false);
                rigComp = rigGo.AddComponent(rigType);

                SerializedObject rigSo = new SerializedObject(rigComp);
                SetFloat(rigSo, "m_Weight", 1.0f);
                rigSo.ApplyModifiedPropertiesWithoutUndo();

                leftArmIk = CreateTwoBoneIkConstraint(rigGo.transform, "LeftArmIK", twoBoneIkType, upperArmL, forearmL, handL, handGripL);
                rightArmIk = CreateTwoBoneIkConstraint(rigGo.transform, "RightArmIK", twoBoneIkType, upperArmR, forearmR, handR, handGripR);
                leftLegIk = CreateTwoBoneIkConstraint(rigGo.transform, "LeftLegIK", twoBoneIkType, thighL, shinL, footL, footPegL);
                rightLegIk = CreateTwoBoneIkConstraint(rigGo.transform, "RightLegIK", twoBoneIkType, thighR, shinR, footR, footPegR);
                headAimIk = CreateMultiAimConstraint(rigGo.transform, "HeadAimIK", multiAimType, headBone, lookAheadApexPivot);

                SerializedObject rbSo = new SerializedObject(rigBuilderComp);
                SerializedProperty layersProp = rbSo.FindProperty("m_RigLayers");
                if (layersProp != null)
                {
                    layersProp.arraySize = 1;
                    SerializedProperty layer0 = layersProp.GetArrayElementAtIndex(0);
                    SerializedProperty rigProp = layer0.FindPropertyRelative("m_Rig");
                    SerializedProperty activeProp = layer0.FindPropertyRelative("m_Active");
                    if (rigProp != null) rigProp.objectReferenceValue = rigComp;
                    if (activeProp != null) activeProp.boolValue = true;
                }
                rbSo.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning("[ProductionVehicleIntegrator] Unity.Animation.Rigging types not found; skipping RigBuilder setup.");
            }

            // Wire RiderIkController
            RiderIkController ikController = riderGo.GetComponent<RiderIkController>() ?? riderGo.AddComponent<RiderIkController>();
            SerializedObject ikSo = new SerializedObject(ikController);
            SetObjectRef(ikSo, "config", postureConfig);
            SetObjectRef(ikSo, "physicsStateBehaviour", physicsController);
            SetObjectRef(ikSo, "inputServiceBehaviour", inputController);
            SetObjectRef(ikSo, "riderRoot", riderGo.transform);
            SetObjectRef(ikSo, "pelvis", pelvisBone);
            SetObjectRef(ikSo, "torso", torsoBone);
            SetObjectRef(ikSo, "head", headBone);
            SetObjectRef(ikSo, "lookAheadApexPivot", lookAheadApexPivot);
            SetObjectRef(ikSo, "handGripTargetL", handGripL);
            SetObjectRef(ikSo, "handGripTargetR", handGripR);
            SetObjectRef(ikSo, "footPegTargetL", footPegL);
            SetObjectRef(ikSo, "footPegTargetR", footPegR);
            SetObjectRef(ikSo, "animator", animator);
            SetObjectRef(ikSo, "rigBuilder", rigBuilderComp);
            ikSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire RiderAnimationStateDriver
            RiderAnimationStateDriver animDriver = riderGo.GetComponent<RiderAnimationStateDriver>() ?? riderGo.AddComponent<RiderAnimationStateDriver>();
            SerializedObject driverSo = new SerializedObject(animDriver);
            SetObjectRef(driverSo, "animator", animator);
            SetObjectRef(driverSo, "physicsStateBehaviour", physicsController);
            SetObjectRef(driverSo, "inputServiceBehaviour", inputController);
            driverSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire RiderHumanoidRigAdapter
            RiderHumanoidRigAdapter rigAdapter = riderGo.GetComponent<RiderHumanoidRigAdapter>() ?? riderGo.AddComponent<RiderHumanoidRigAdapter>();
            SerializedObject adapterSo = new SerializedObject(rigAdapter);
            SetObjectRef(adapterSo, "ikController", ikController);
            SetObjectRef(adapterSo, "rig", rigComp);
            SetObjectRef(adapterSo, "leftArmConstraint", leftArmIk);
            SetObjectRef(adapterSo, "rightArmConstraint", rightArmIk);
            SetObjectRef(adapterSo, "leftLegConstraint", leftLegIk);
            SetObjectRef(adapterSo, "rightLegConstraint", rightLegIk);
            SetObjectRef(adapterSo, "headAimConstraint", headAimIk);
            adapterSo.ApplyModifiedPropertiesWithoutUndo();

            // 6. Save TestTrack_Greybox.unity (ChaseCameraRig, CinemachineCamera, MotoHudPresenter, Track geometry untouched)
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TestTrackScenePath);
            Debug.Log("[ProductionVehicleIntegrator] Successfully integrated HeroBike_Sport01 and Rider_Sport01 into TestTrack_Greybox.unity.");
        }

        private static Component CreateTwoBoneIkConstraint(
            Transform parent,
            string constraintName,
            Type constraintType,
            Transform root,
            Transform mid,
            Transform tip,
            Transform target)
        {
            GameObject go = new GameObject(constraintName);
            go.transform.SetParent(parent, false);
            Component comp = go.AddComponent(constraintType);

            SerializedObject so = new SerializedObject(comp);
            SetFloat(so, "m_Weight", 1.0f);
            SetObjectRef(so, "m_Data.m_Root", root);
            SetObjectRef(so, "m_Data.m_Mid", mid);
            SetObjectRef(so, "m_Data.m_Tip", tip);
            SetObjectRef(so, "m_Data.m_Target", target);
            SetFloat(so, "m_Data.m_TargetPositionWeight", 1.0f);
            SetFloat(so, "m_Data.m_TargetRotationWeight", 1.0f);
            SetFloat(so, "m_Data.m_HintWeight", 0.0f);
            so.ApplyModifiedPropertiesWithoutUndo();

            return comp;
        }

        private static Component CreateMultiAimConstraint(
            Transform parent,
            string constraintName,
            Type constraintType,
            Transform constrainedObject,
            Transform sourceTarget)
        {
            GameObject go = new GameObject(constraintName);
            go.transform.SetParent(parent, false);
            Component comp = go.AddComponent(constraintType);

            SerializedObject so = new SerializedObject(comp);
            SetFloat(so, "m_Weight", 1.0f);
            SetObjectRef(so, "m_Data.m_ConstrainedObject", constrainedObject);

            if (sourceTarget != null)
            {
                SerializedProperty lengthProp = so.FindProperty("m_Data.m_SourceObjects.m_Length");
                if (lengthProp != null)
                {
                    lengthProp.intValue = 1;
                }
                SetObjectRef(so, "m_Data.m_SourceObjects.m_Item0.transform", sourceTarget);
                SetFloat(so, "m_Data.m_SourceObjects.m_Item0.weight", 1.0f);
            }

            SetInt(so, "m_Data.m_AimAxis", 2); // Z forward
            SetInt(so, "m_Data.m_UpAxis", 1);  // Y up
            SetFloat(so, "m_Data.m_MinLimit", -60.0f);
            SetFloat(so, "m_Data.m_MaxLimit", 60.0f);
            so.ApplyModifiedPropertiesWithoutUndo();

            return comp;
        }

        private static Transform ResolveBone(Animator animator, HumanBodyBones bone, Transform root, params string[] fallbackNames)
        {
            if (animator != null && animator.isHuman)
            {
                Transform t = animator.GetBoneTransform(bone);
                if (t != null) return t;
            }

            for (int i = 0; i < fallbackNames.Length; i++)
            {
                Transform found = FindChildRecursive(root, fallbackNames[i]);
                if (found != null) return found;
            }

            return null;
        }

        private static Transform FindChildByPathOrName(Transform root, string relativePath, string fallbackName)
        {
            if (root == null) return null;
            Transform byPath = root.Find(relativePath);
            return byPath != null ? byPath : FindChildRecursive(root, fallbackName);
        }

        private static Transform FindDirectChild(Transform parent, string childName)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == childName) return child;
            }
            return null;
        }

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            if (parent == null) return null;
            if (parent.name == targetName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindChildRecursive(parent.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static void DestroyDirectChildIfPresent(Transform parent, string childName)
        {
            Transform child = FindDirectChild(parent, childName);
            if (child != null)
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        private static T FindFirstAsset<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            if (guids.Length == 0) return null;
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        private static void SetObjectRef(SerializedObject so, string propPath, Object value)
        {
            SerializedProperty prop = so.FindProperty(propPath);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
            }
        }

        private static void SetFloat(SerializedObject so, string propPath, float value)
        {
            SerializedProperty prop = so.FindProperty(propPath);
            if (prop != null)
            {
                prop.floatValue = value;
            }
        }

        private static void SetInt(SerializedObject so, string propPath, int value)
        {
            SerializedProperty prop = so.FindProperty(propPath);
            if (prop != null)
            {
                prop.intValue = value;
            }
        }
    }
}
