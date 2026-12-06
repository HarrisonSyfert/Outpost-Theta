#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Makes editable visual snapshots without replacing the gameplay components used at runtime.
[InitializeOnLoad]
public static class GenerateVisualPrefabs
{
    private const string PendingKey = "NoMansGround.GenerateVisualPrefabs";
    private const string Output = "Assets/GeneratedVisualPrefabs";

    static GenerateVisualPrefabs()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("Tools/No Man's Ground/Generate Visual Prefabs")]
    public static void Generate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play mode before generating visual prefabs.");
            return;
        }
        if (!EditorSceneManagerSavePrompt()) return;
        SessionState.SetBool(PendingKey, true);
        EditorApplication.isPlaying = true;
    }

    private static bool EditorSceneManagerSavePrompt()
    {
        return UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PendingKey, false)) return;
        SessionState.EraseBool(PendingKey);
        try
        {
            CreateFolder("Assets", "GeneratedVisualPrefabs");
            CreateFolder(Output, "Materials");
            GenerateAll();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Visual prefabs created in " + Output + ". These are editable visual snapshots used by the game.");
        }
        catch (Exception exception) { Debug.LogException(exception); }
        finally { EditorApplication.isPlaying = false; }
    }

    private static void CreateFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    private static void GenerateAll()
    {
        Save("Laser Turret", root => root.AddComponent<RifleNestVisual>());
        Save("Railgun", root => root.AddComponent<SpecialistTowerVisual>().Build(TowerType.Sniper));
        Save("Plasma Grenade", root => root.AddComponent<SpecialistTowerVisual>().Build(TowerType.Grenade));
        Save("Arc Emitter", root => root.AddComponent<SpecialistTowerVisual>().Build(TowerType.Flamethrower));
        Save("Autocannon", root => root.AddComponent<SpecialistTowerVisual>().Build(TowerType.MachineGun));
        Save("Plasma Artillery", root => root.AddComponent<SpecialistTowerVisual>().Build(TowerType.Mortar));
        Save("Tachyon Sensor", root => root.AddComponent<SupportBuildingVisual>().Build(TowerType.Searchlight));
        Save("BioChemical", root => root.AddComponent<SupportBuildingVisual>().Build(TowerType.Medic));
        Save("Civil Enlistment", root => root.AddComponent<SupportBuildingVisual>().Build(TowerType.RecruitmentCenter));
        Save("3D Fabrication", root => root.AddComponent<SupportBuildingVisual>().Build(TowerType.EngineeringStation));
        Save("Requisition Hub", root => root.AddComponent<SupportBuildingVisual>().Build(TowerType.SupplyCenter));
        Save("Research Lab", root => root.AddComponent<SupportBuildingVisual>().Build(TowerType.ResearchLab));
        Save("Barricade", root => root.AddComponent<FieldDefenseVisual>().BuildBarricade());
        Save("Plasma Fence", root => root.AddComponent<FieldDefenseVisual>().BuildWire());
        Save("Launch Pad", root => { root.transform.localScale = new Vector3(3f, 1f, 3f); root.AddComponent<AirfieldVisual>().BuildRunway(); });
        Save("Airship", root => root.AddComponent<AirfieldVisual>().BuildAircraft());
        Save("Vehicle Foundry", root => { root.transform.localScale = new Vector3(4f, 1f, 4f); root.AddComponent<ArmoryTankVisual>().BuildArmory(); });
        Save("Hover Tank", root => root.AddComponent<ArmoryTankVisual>().BuildTank());
        Save("Headquarters", root => { root.transform.localScale = new Vector3(1.4f, 1f, 1.4f); root.AddComponent<HeadquartersVisual>(); });
        Save("Alien Crawler", root => root.AddComponent<ZombieVisual>());
        Save("Breach Beast", root => root.AddComponent<BreachBeastVisual>());
        Save("Spewer", root => root.AddComponent<SpewerVisual>());
        Save("Stealth Stalker", root => root.AddComponent<StealthStalkerVisual>());
        Save("Swarm Lord", root => root.AddComponent<SwarmLordVisual>());
        Save("Swarm Emperor", root => root.AddComponent<SwarmEmperorVisual>());
    }

    private static void Save(string name, Action<GameObject> build)
    {
        string prefabPath = Output + "/" + name + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
        {
            Debug.LogWarning("Skipped existing prefab: " + prefabPath);
            return;
        }

        GameObject root = new GameObject(name);
        try
        {
            build(root);
            if (root.transform.childCount == 0)
                throw new InvalidOperationException("Cannot generate " + name + ": restore its source prefab from version control.");
            var copies = new Dictionary<Material, Material>();
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material original = renderer.sharedMaterial;
                if (original == null) continue;
                if (!copies.TryGetValue(original, out Material persistent))
                {
                    persistent = new Material(original);
                    string path = AssetDatabase.GenerateUniqueAssetPath(Output + "/Materials/" + name + "_" + copies.Count + ".mat");
                    AssetDatabase.CreateAsset(persistent, path);
                    copies.Add(original, persistent);
                }
                renderer.sharedMaterial = persistent;
            }
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
            foreach (MonoBehaviour component in root.GetComponents<MonoBehaviour>()) UnityEngine.Object.DestroyImmediate(component);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
#endif
