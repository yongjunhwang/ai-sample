using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Tartarus.Combat;
using Tartarus.Infrastructure.Composition;
using Tartarus.Infrastructure.UnityViews;

namespace Tartarus.EditorTools
{
    /// <summary>
    /// Builds the 4-Zone Tutorial Progression Map (ZONE 1 Movement -> ZONE 2 Stalkers -> ZONE 3 Plaza -> ZONE 4 Boss Arena)
    /// using ONLY real FBX models (no primitives), while preserving the configured FPS_Player + Vanguard + WeaponCamera rig.
    /// </summary>
    public static class BuildTutorialStageMap
    {
        [MenuItem("Tartarus/Build 4-Zone Tutorial Stage Map")]
        public static void BuildMap()
        {
            Scene scene = SceneManager.GetActiveScene();

            // Load real FBX assets (Zero primitives)
            GameObject floorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Environment/SM_Crater_Floor_8x8.fbx");
            GameObject wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Environment/SM_Blast_Wall_4m.fbx");
            GameObject barricadePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Environment/SM_Cover_Low_Barricade.fbx");
            GameObject stalkerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Characters/CH_Monster_Stalker.fbx");
            GameObject guardianPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Characters/CH_Monster_GuardianBeast.fbx");

            if (floorPrefab == null || wallPrefab == null || barricadePrefab == null || stalkerPrefab == null || guardianPrefab == null)
            {
                Debug.LogError("[Tartarus] Missing required FBX assets in Assets/Art/Models/. Aborting map build.");
                return;
            }

            // Clean old environment, legacy target monster, old stage root, old HUD (PRESERVE FPS_Player & Directional Light!)
            string[] toRemove = new string[] { "Environment", "CH_Monster_GuardianBeast", "FPS_HUD", "TutorialStageRoot", "Stage1_Context" };
            foreach (string objName in toRemove)
            {
                GameObject existing = GameObject.Find(objName);
                if (existing != null) Object.DestroyImmediate(existing);
            }

            // Position FPS_Player cleanly at Zone 1 Spawn (floor top surface is at y = 0.0)
            GameObject player = GameObject.Find("FPS_Player");
            if (player != null)
            {
                player.transform.position = new Vector3(0f, 1.0f, 2f);
                player.transform.rotation = Quaternion.identity;
            }

            GameObject stageRoot = new GameObject("TutorialStageRoot");
            GameObject floorRoot = new GameObject("Floors");
            floorRoot.transform.SetParent(stageRoot.transform, false);
            GameObject wallRoot = new GameObject("PerimeterWalls");
            wallRoot.transform.SetParent(stageRoot.transform, false);
            GameObject coverRoot = new GameObject("TacticalCover");
            coverRoot.transform.SetParent(stageRoot.transform, false);
            GameObject gateRoot = new GameObject("ZoneGates");
            gateRoot.transform.SetParent(stageRoot.transform, false);
            GameObject triggerRoot = new GameObject("ZoneTriggers");
            triggerRoot.transform.SetParent(stageRoot.transform, false);
            GameObject enemyRoot = new GameObject("Enemies");
            enemyRoot.transform.SetParent(stageRoot.transform, false);

            // ------------------------------------------------------------------
            // 1. FLOOR TILES (8m x 8m grid covering Z = -4 .. 108m, flat & sealed)
            // ------------------------------------------------------------------
            // SM_Crater_Floor_8x8 native mesh is 8.00 x 7.13 x 1.61 (Z-up in FBX -> rotated -90 X).
            // Shifting floorY = -1.61f places the walkable top surface cleanly at y = 0.00m!
            Vector3 floorScale = new Vector3(1.03f, 1.15f, 1.0f);
            float floorY = -1.61f;

            // ZONE 1 & 2 Corridor (Z = 0, 8, 16, 24, 32) -> 2 tiles wide (x = -4, +4)
            for (int z = 0; z <= 32; z += 8)
            {
                PlaceStaticMesh(floorPrefab, floorRoot.transform, new Vector3(-4f, floorY, z), Quaternion.identity, floorScale);
                PlaceStaticMesh(floorPrefab, floorRoot.transform, new Vector3(4f, floorY, z), Quaternion.identity, floorScale);
            }

            // ZONE 3 Tactical Plaza (Z = 40, 48, 56, 64) -> 3 tiles wide (x = -8, 0, +8)
            for (int z = 40; z <= 64; z += 8)
            {
                for (int x = -8; x <= 8; x += 8)
                {
                    PlaceStaticMesh(floorPrefab, floorRoot.transform, new Vector3(x, floorY, z), Quaternion.identity, floorScale);
                }
            }

            // ZONE 4 Boss Arena (Z = 72, 80, 88, 96, 104) -> 4 tiles wide (x = -12, -4, +4, +12)
            for (int z = 72; z <= 104; z += 8)
            {
                for (int x = -12; x <= 12; x += 8)
                {
                    PlaceStaticMesh(floorPrefab, floorRoot.transform, new Vector3(x, floorY, z), Quaternion.identity, floorScale);
                }
            }

            // ------------------------------------------------------------------
            // 2. PERIMETER BLAST WALLS (4m segments)
            // ------------------------------------------------------------------
            // South back wall (Z = -4)
            for (int x = -6; x <= 6; x += 4)
                PlaceStaticMesh(wallPrefab, wallRoot.transform, new Vector3(x, 0f, -4f), Quaternion.identity, Vector3.one);

            // Zone 1 & 2 side walls (X = -8, +8, Z = -2 .. 36)
            for (int z = -2; z <= 34; z += 4)
            {
                PlaceStaticMesh(wallPrefab, wallRoot.transform, new Vector3(-8f, 0f, z), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
                PlaceStaticMesh(wallPrefab, wallRoot.transform, new Vector3(8f, 0f, z), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            }

            // Zone 2 -> 3 shoulder walls at Z = 36
            PlaceStaticMesh(wallPrefab, wallRoot.transform, new Vector3(-10f, 0f, 36f), Quaternion.identity, Vector3.one);
            PlaceStaticMesh(wallPrefab, wallRoot.transform, new Vector3(10f, 0f, 36f), Quaternion.identity, Vector3.one);

            // Zone 3 side walls (X = -12, +12, Z = 38 .. 66)
            for (int z = 38; z <= 66; z += 4)
            {
                PlaceStaticMesh(wallPrefab, wallRoot.transform, new Vector3(-12f, 0f, z), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
                PlaceStaticMesh(wallPrefab, wallRoot.transform, new Vector3(12f, 0f, z), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            }

            // Zone 3 -> 4 shoulder walls at Z = 68
            PlaceStaticMesh(wallPrefab, wallRoot.transform, new Vector3(-14f, 0f, 68f), Quaternion.identity, Vector3.one);
            PlaceStaticMesh(wallPrefab, wallRoot.transform, new Vector3(14f, 0f, 68f), Quaternion.identity, Vector3.one);

            // Zone 4 Boss Arena side walls (X = -16, +16, Z = 70 .. 106)
            for (int z = 70; z <= 106; z += 4)
            {
                PlaceStaticMesh(wallPrefab, wallRoot.transform, new Vector3(-16f, 0f, z), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
                PlaceStaticMesh(wallPrefab, wallRoot.transform, new Vector3(16f, 0f, z), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            }

            // North Arena back wall (Z = 108)
            for (int x = -14; x <= 14; x += 4)
                PlaceStaticMesh(wallPrefab, wallRoot.transform, new Vector3(x, 0f, 108f), Quaternion.identity, Vector3.one);

            // ------------------------------------------------------------------
            // 3. TACTICAL COVER (SM_Cover_Low_Barricade)
            // ------------------------------------------------------------------
            // Zone 1: Jump/Crouch warm-up barricades
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(-2.2f, 0f, 8f), Quaternion.Euler(0f, 10f, 0f), Vector3.one);
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(2.2f, 0f, 11f), Quaternion.Euler(0f, -12f, 0f), Vector3.one);

            // Zone 2: Skirmish corridor cover
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(-2.6f, 0f, 20f), Quaternion.Euler(0f, 15f, 0f), Vector3.one);
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(2.8f, 0f, 25f), Quaternion.Euler(0f, -18f, 0f), Vector3.one);
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(-1.5f, 0f, 30f), Quaternion.Euler(0f, 8f, 0f), Vector3.one);

            // Zone 3: Tactical plaza cover
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(-5.5f, 0f, 45f), Quaternion.Euler(0f, 20f, 0f), Vector3.one);
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(5.5f, 0f, 46f), Quaternion.Euler(0f, -20f, 0f), Vector3.one);
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(0f, 0f, 52f), Quaternion.identity, Vector3.one);
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(-6.0f, 0f, 58f), Quaternion.Euler(0f, -15f, 0f), Vector3.one);
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(6.0f, 0f, 58f), Quaternion.Euler(0f, 15f, 0f), Vector3.one);

            // Zone 4: Boss Arena cover ring
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(-7f, 0f, 78f), Quaternion.Euler(0f, 25f, 0f), Vector3.one);
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(7f, 0f, 78f), Quaternion.Euler(0f, -25f, 0f), Vector3.one);
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(-9f, 0f, 90f), Quaternion.Euler(0f, 45f, 0f), Vector3.one);
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(9f, 0f, 90f), Quaternion.Euler(0f, -45f, 0f), Vector3.one);
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(-5f, 0f, 98f), Quaternion.Euler(0f, -15f, 0f), Vector3.one);
            PlaceStaticMesh(barricadePrefab, coverRoot.transform, new Vector3(5f, 0f, 98f), Quaternion.Euler(0f, 15f, 0f), Vector3.one);

            // ------------------------------------------------------------------
            // 4. ZONE BLAST GATES (slide upward when previous zone is cleared)
            // ------------------------------------------------------------------
            CreateBlastGate(wallPrefab, gateRoot.transform, "BlastGate_Zone2To3", new Vector3(0f, 0f, 36f), unlockWhenZoneCleared: 1, segments: 4);
            CreateBlastGate(wallPrefab, gateRoot.transform, "BlastGate_Zone3To4", new Vector3(0f, 0f, 68f), unlockWhenZoneCleared: 2, segments: 6);

            // ------------------------------------------------------------------
            // 5. ZONE ENTRY TRIGGERS
            // ------------------------------------------------------------------
            CreateZoneTrigger(triggerRoot.transform, "Trigger_EnterZone2", new Vector3(0f, 2f, 15f), new Vector3(16f, 4f, 2f), targetZoneIndex: 1);
            CreateZoneTrigger(triggerRoot.transform, "Trigger_EnterZone3", new Vector3(0f, 2f, 39f), new Vector3(20f, 4f, 2f), targetZoneIndex: 2);
            CreateZoneTrigger(triggerRoot.transform, "Trigger_EnterZone4", new Vector3(0f, 2f, 71f), new Vector3(24f, 4f, 2f), targetZoneIndex: 3);

            // ------------------------------------------------------------------
            // 6. ENEMIES & FINAL BOSS (Zero primitives - Real FBX Monsters, grounded at y = 0.0)
            // ------------------------------------------------------------------
            // ZONE 2: 3x Stalker (~1.2m tall, clearly visible down the corridor)
            SpawnEnemy(stalkerPrefab, enemyRoot.transform, "Zone2_Stalker_01", new Vector3(-2.5f, 0f, 19f), 3.2f, zoneIndex: 1, isBoss: false, hp: 110f, speed: 3.8f, dmg: 10f);
            SpawnEnemy(stalkerPrefab, enemyRoot.transform, "Zone2_Stalker_02", new Vector3(3.0f, 0f, 25f), 3.2f, zoneIndex: 1, isBoss: false, hp: 110f, speed: 4.0f, dmg: 10f);
            SpawnEnemy(stalkerPrefab, enemyRoot.transform, "Zone2_Stalker_03", new Vector3(0.0f, 0f, 31f), 3.4f, zoneIndex: 1, isBoss: false, hp: 130f, speed: 3.6f, dmg: 12f);

            // ZONE 3: 2x Stalker + 1x Elite GuardianBeast (~2.2m tall)
            SpawnEnemy(stalkerPrefab, enemyRoot.transform, "Zone3_Stalker_01", new Vector3(-6.0f, 0f, 49f), 3.3f, zoneIndex: 2, isBoss: false, hp: 130f, speed: 4.1f, dmg: 12f);
            SpawnEnemy(stalkerPrefab, enemyRoot.transform, "Zone3_Stalker_02", new Vector3(6.0f, 0f, 49f), 3.3f, zoneIndex: 2, isBoss: false, hp: 130f, speed: 4.1f, dmg: 12f);
            SpawnEnemy(guardianPrefab, enemyRoot.transform, "Zone3_Elite_Guardian", new Vector3(0.0f, 0f, 59f), 3.2f, zoneIndex: 2, isBoss: false, hp: 260f, speed: 3.2f, dmg: 18f);

            // ZONE 4: FINAL BOSS (GuardianBeast Alpha - ~3.3m towering 2-Phase Boss!)
            SpawnEnemy(guardianPrefab, enemyRoot.transform, "Zone4_BOSS_GuardianAlpha", new Vector3(0.0f, 0f, 92f), 4.8f, zoneIndex: 3, isBoss: true, hp: 650f, speed: 3.6f, dmg: 22f);

            // ------------------------------------------------------------------
            // 7. COMPOSITION ROOT & TUTORIAL STAGE HUD
            // ------------------------------------------------------------------
            GameObject contextObj = new GameObject("Stage1_Context");
            TutorialStageHUD hud = contextObj.AddComponent<TutorialStageHUD>();
            Stage1SceneContext ctx = contextObj.AddComponent<Stage1SceneContext>();

            AudioClip hitClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Packages/MentalDreamsAssets/SoldierSoundsPack/kick.wav");
            AudioClip gateClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Packages/MentalDreamsAssets/SoldierSoundsPack/reload.mp3");

            SerializedObject hudSo = new SerializedObject(hud);
            hudSo.FindProperty("hitConfirmClip").objectReferenceValue = hitClip;
            hudSo.FindProperty("gateOpenClip").objectReferenceValue = gateClip;
            if (player != null)
            {
                hudSo.FindProperty("fpsController").objectReferenceValue = player.GetComponent<FPSController>();
                hudSo.FindProperty("weaponView").objectReferenceValue = player.GetComponentInChildren<FPSWeaponView>();
            }
            hudSo.ApplyModifiedProperties();

            SerializedObject ctxSo = new SerializedObject(ctx);
            if (player != null) ctxSo.FindProperty("playerController").objectReferenceValue = player.GetComponent<FPSController>();
            ctxSo.FindProperty("stageHud").objectReferenceValue = hud;
            ctxSo.ApplyModifiedProperties();

            // Increase reserve ammo so player has plenty for all 4 zones + Boss
            if (player != null)
            {
                FPSWeaponView wv = player.GetComponentInChildren<FPSWeaponView>();
                if (wv != null)
                {
                    SerializedObject wvSo = new SerializedObject(wv);
                    wvSo.FindProperty("reserveAmmo").intValue = 300;
                    wvSo.ApplyModifiedProperties();
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("<color=cyan>[Tartarus]</color> Built 4-Zone Tutorial Progression Stage Map cleanly (0 primitives)!");
        }

        private static GameObject PlaceStaticMesh(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = pos;
            // Preserve the FBX prefab's native Blender-to-Unity axis rotation (-90 X)!
            inst.transform.rotation = rot * prefab.transform.rotation;
            inst.transform.localScale = scale;
            foreach (MeshFilter mf in inst.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
                {
                    // Use BoxCollider matched to mesh bounds (reliable even when FBX isReadable == false)
                    BoxCollider bc = mf.gameObject.AddComponent<BoxCollider>();
                    bc.center = mf.sharedMesh.bounds.center;
                    bc.size = mf.sharedMesh.bounds.size;
                }
            }
            return inst;
        }

        private static void CreateBlastGate(GameObject wallPrefab, Transform parent, string gateName, Vector3 centerPos, int unlockWhenZoneCleared, int segments)
        {
            GameObject gateObj = new GameObject(gateName);
            gateObj.transform.SetParent(parent, false);
            gateObj.transform.position = centerPos;

            float startX = -(segments - 1) * 2f;
            for (int i = 0; i < segments; i++)
            {
                PlaceStaticMesh(wallPrefab, gateObj.transform, centerPos + new Vector3(startX + i * 4f, 0f, 0f), Quaternion.identity, Vector3.one);
            }

            ZoneBlastGate gate = gateObj.AddComponent<ZoneBlastGate>();
            SerializedObject so = new SerializedObject(gate);
            so.FindProperty("unlockWhenZoneCleared").intValue = unlockWhenZoneCleared;
            so.ApplyModifiedProperties();
        }

        private static void CreateZoneTrigger(Transform parent, string name, Vector3 pos, Vector3 size, int targetZoneIndex)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = pos;

            BoxCollider col = obj.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;

            ZoneTriggerVolume trig = obj.AddComponent<ZoneTriggerVolume>();
            SerializedObject so = new SerializedObject(trig);
            so.FindProperty("targetZoneIndex").intValue = targetZoneIndex;
            so.ApplyModifiedProperties();
        }

        private static void SpawnEnemy(
            GameObject prefab,
            Transform parent,
            string enemyName,
            Vector3 pos,
            float scale,
            int zoneIndex,
            bool isBoss,
            float hp,
            float speed,
            float dmg)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = enemyName;
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            inst.transform.localScale = Vector3.one * scale;

            // Auto-ground monster so its feet sit cleanly on y = 0.00m (never buried under the floor!)
            Renderer[] rends = inst.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds combined = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) combined.Encapsulate(rends[i].bounds);
                float liftY = pos.y - combined.min.y;
                inst.transform.position += new Vector3(0f, liftY, 0f);
                combined.center += new Vector3(0f, liftY, 0f);

                // Fit CapsuleCollider accurately to the monster's real visual bounds
                CapsuleCollider col = inst.GetComponent<CapsuleCollider>();
                if (col == null) col = inst.AddComponent<CapsuleCollider>();
                col.center = inst.transform.InverseTransformPoint(combined.center);
                col.height = combined.size.y / Mathf.Max(0.01f, scale);
                col.radius = Mathf.Max(combined.size.x, combined.size.z) * 0.42f / Mathf.Max(0.01f, scale);
            }
            else
            {
                CapsuleCollider col = inst.GetComponent<CapsuleCollider>();
                if (col == null) col = inst.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 1.0f, 0f);
                col.radius = isBoss ? 1.05f : 0.85f;
                col.height = 2.2f;
            }

            // Apply high-contrast bio-emissive materials so enemies stand out clearly against the dark crater arena
            string matPath = isBoss
                ? "Assets/Art/Materials/M_Enemy_Boss_Alpha.mat"
                : (enemyName.Contains("Guardian")
                    ? "Assets/Art/Materials/M_Enemy_Guardian_Elite.mat"
                    : "Assets/Art/Materials/M_Enemy_Stalker.mat");
            Material enemyMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (enemyMat != null)
            {
                foreach (Renderer r in rends)
                {
                    Material[] mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = enemyMat;
                    r.sharedMaterials = mats;
                }
            }

            EnemyCombatAI ai = inst.AddComponent<EnemyCombatAI>();
            SerializedObject so = new SerializedObject(ai);
            so.FindProperty("enemyName").stringValue = isBoss ? "GUARDIAN BEAST ALPHA" : enemyName.Replace("_", " ");
            so.FindProperty("zoneIndex").intValue = zoneIndex;
            so.FindProperty("isBoss").boolValue = isBoss;
            so.FindProperty("maxHealth").floatValue = hp;
            so.FindProperty("moveSpeed").floatValue = speed;
            so.FindProperty("attackDamage").floatValue = dmg;
            so.FindProperty("attackRange").floatValue = isBoss ? 3.8f : 2.5f;
            so.ApplyModifiedProperties();
        }
    }
}
