using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Tartarus.Combat;

namespace Tartarus.EditorTools
{
    public static class SetupFPSCombatScene
    {
        [MenuItem("Tartarus/Setup FPS Combat Scene")]
        public static void SetupScene()
        {
            // Open or create SampleScene
            string scenePath = "Assets/Scenes/SampleScene.unity";
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Clear existing objects except camera/light if needed
            GameObject[] rootObjects = scene.GetRootGameObjects();
            foreach (var root in rootObjects)
            {
                Object.DestroyImmediate(root);
            }

            // 1. Lighting & Environment
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.08f, 0.12f, 0.18f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.04f, 0.08f, 1f);
            RenderSettings.fogDensity = 0.025f;

            GameObject dirLightObj = new GameObject("Directional Light");
            Light dirLight = dirLightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.7f, 0.85f, 1.0f);
            dirLight.intensity = 1.1f;
            dirLightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 2. Environment (Floor & Walls)
            GameObject envParent = new GameObject("Environment");

            // Floor
            GameObject floorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Environment/SM_Crater_Floor_8x8.fbx");
            if (floorPrefab != null)
            {
                for (int x = -1; x <= 1; x++)
                {
                    for (int z = -1; z <= 2; z++)
                    {
                        GameObject floorInstance = (GameObject)PrefabUtility.InstantiatePrefab(floorPrefab, envParent.transform);
                        floorInstance.transform.position = new Vector3(x * 8f, 0f, z * 8f);
                        AddMeshCollider(floorInstance);
                    }
                }
            }
            else
            {
                // Fallback plane
                GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
                plane.transform.parent = envParent.transform;
                plane.transform.position = Vector3.zero;
                plane.transform.localScale = new Vector3(5f, 1f, 5f);
            }

            // Barricades & Walls
            GameObject barricadePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Environment/SM_Cover_Low_Barricade.fbx");
            if (barricadePrefab != null)
            {
                GameObject b1 = (GameObject)PrefabUtility.InstantiatePrefab(barricadePrefab, envParent.transform);
                b1.transform.position = new Vector3(-2f, 0f, 4.5f);
                b1.transform.rotation = Quaternion.Euler(0f, 15f, 0f);
                AddMeshCollider(b1);

                GameObject b2 = (GameObject)PrefabUtility.InstantiatePrefab(barricadePrefab, envParent.transform);
                b2.transform.position = new Vector3(2.5f, 0f, 5f);
                b2.transform.rotation = Quaternion.Euler(0f, -20f, 0f);
                AddMeshCollider(b2);
            }

            GameObject wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Environment/SM_Blast_Wall_4m.fbx");
            if (wallPrefab != null)
            {
                GameObject w1 = (GameObject)PrefabUtility.InstantiatePrefab(wallPrefab, envParent.transform);
                w1.transform.position = new Vector3(0f, 0f, 16f);
                AddMeshCollider(w1);
            }

            // 3. Monster Setup
            GameObject monsterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Characters/CH_Monster_GuardianBeast.fbx");
            GameObject monsterObj;
            if (monsterPrefab != null)
            {
                monsterObj = (GameObject)PrefabUtility.InstantiatePrefab(monsterPrefab);
                monsterObj.name = "CH_Monster_GuardianBeast";
                monsterObj.transform.position = new Vector3(0f, 0.2f, 9f);
                monsterObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                monsterObj.transform.localScale = Vector3.one * 1.5f;
            }
            else
            {
                monsterObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                monsterObj.name = "TargetMonster";
                monsterObj.transform.position = new Vector3(0f, 1.2f, 8f);
            }

            CapsuleCollider monsterCol = monsterObj.GetComponent<CapsuleCollider>();
            if (monsterCol == null) monsterCol = monsterObj.AddComponent<CapsuleCollider>();
            monsterCol.center = new Vector3(0f, 1.0f, 0f);
            monsterCol.radius = 1.0f;
            monsterCol.height = 2.4f;

            TargetMonster monsterComp = monsterObj.AddComponent<TargetMonster>();

            // 4. Player Setup
            GameObject playerObj = new GameObject("FPS_Player");
            playerObj.transform.position = new Vector3(0f, 1f, 0f);

            CharacterController cc = playerObj.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.radius = 0.4f;
            cc.height = 1.8f;

            FPSController fpsCtrl = playerObj.AddComponent<FPSController>();

            GameObject camHolder = new GameObject("CameraHolder");
            camHolder.transform.SetParent(playerObj.transform, false);
            camHolder.transform.localPosition = new Vector3(0f, 1.6f, 0f);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(camHolder.transform, false);
            camObj.transform.localPosition = Vector3.zero;

            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.05f;
            camObj.AddComponent<AudioListener>();

            // 5. Weapon & Arms Viewmodel Setup
            GameObject weaponHolder = new GameObject("WeaponHolder");
            weaponHolder.transform.SetParent(camObj.transform, false);
            weaponHolder.transform.localPosition = new Vector3(0.2f, -0.22f, 0.45f);

            AudioSource weaponAudio = weaponHolder.AddComponent<AudioSource>();
            weaponAudio.playOnAwake = false;
            weaponAudio.spatialBlend = 0f; // 2D for first person weapon

            FPSWeaponView weaponView = weaponHolder.AddComponent<FPSWeaponView>();
            HitImpactSystem hitSystem = weaponHolder.AddComponent<HitImpactSystem>();

            // Load and instantiate Arms & Weapon FBX
            GameObject armsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Weapons/FPS_Arms_Valkyrie.fbx");
            if (armsPrefab != null)
            {
                GameObject armsInstance = (GameObject)PrefabUtility.InstantiatePrefab(armsPrefab, weaponHolder.transform);
                armsInstance.name = "FPS_Arms_Valkyrie";
                armsInstance.transform.localPosition = Vector3.zero;
                armsInstance.transform.localRotation = Quaternion.identity;
                armsInstance.transform.localScale = Vector3.one;

                // Find sockets or magazine
                Transform magTransform = armsInstance.transform.Find("Socket_AmmoScreen");
                if (magTransform != null) weaponView.SetMagazine(magTransform);

                Transform muzzleTransform = armsInstance.transform.Find("Socket_Muzzle");
                if (muzzleTransform != null)
                {
                    // Add muzzle flash particle
                    GameObject flashObj = new GameObject("MuzzleFlashLight");
                    flashObj.transform.SetParent(muzzleTransform, false);
                    Light flashLight = flashObj.AddComponent<Light>();
                    flashLight.type = LightType.Point;
                    flashLight.color = new Color(0.3f, 0.8f, 1.0f);
                    flashLight.range = 5f;
                    flashLight.intensity = 3.5f;
                    flashLight.enabled = false;
                }
            }

            // Assign Audio Clips
            AudioClip fireClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Packages/MentalDreamsAssets/SoldierSoundsPack/fire.mp3");
            AudioClip reloadClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Packages/MentalDreamsAssets/SoldierSoundsPack/reload.mp3");
            AudioClip shellClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Packages/MentalDreamsAssets/SoldierSoundsPack/bulletshells01.mp3");
            AudioClip hitFleshClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Packages/MentalDreamsAssets/SoldierSoundsPack/kick.wav");

            SerializedObject weaponViewSo = new SerializedObject(weaponView);
            weaponViewSo.FindProperty("fireSound").objectReferenceValue = fireClip;
            weaponViewSo.FindProperty("reloadSound").objectReferenceValue = reloadClip;
            weaponViewSo.FindProperty("shellSound").objectReferenceValue = shellClip;
            weaponViewSo.FindProperty("hipPosition").vector3Value = new Vector3(0.2f, -0.22f, 0.45f);
            weaponViewSo.FindProperty("adsPosition").vector3Value = new Vector3(0.0f, -0.165f, 0.35f);
            weaponViewSo.ApplyModifiedProperties();

            // Assign Impact VFX Prefabs
            GameObject hitMetal = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Packages/Travis Game Assets/Hit Impact Effects/Prefabs/Hits/Hit_01.prefab");
            GameObject hitExplosion = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Packages/Travis Game Assets/Hit Impact Effects/Prefabs/Hits/Hit_02.prefab");
            GameObject hitFlesh = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Packages/100BestEffectPack/Effects/BloodEffect/BloodEffect1.prefab");
            if (hitFlesh == null)
            {
                hitFlesh = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Packages/Travis Game Assets/Hit Impact Effects/Prefabs/Hits/Hit_03.prefab");
            }

            SerializedObject hitSystemSo = new SerializedObject(hitSystem);
            hitSystemSo.FindProperty("hitImpactMetalPrefab").objectReferenceValue = hitMetal;
            hitSystemSo.FindProperty("hitImpactExplosionPrefab").objectReferenceValue = hitExplosion;
            hitSystemSo.FindProperty("hitImpactFleshPrefab").objectReferenceValue = hitFlesh;
            hitSystemSo.FindProperty("impactFleshSound").objectReferenceValue = hitFleshClip;
            hitSystemSo.ApplyModifiedProperties();

            // 6. HUD
            GameObject hudObj = new GameObject("FPS_HUD");
            FPSHUD hud = hudObj.AddComponent<FPSHUD>();

            // Save Scene
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("<color=cyan>[Tartarus]</color> FPS Combat Scene setup completed successfully!");
        }

        private static void AddMeshCollider(GameObject obj)
        {
            MeshFilter[] mfs = obj.GetComponentsInChildren<MeshFilter>();
            foreach (var mf in mfs)
            {
                if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
                {
                    MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
        }
    }
}
