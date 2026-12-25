using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class ProjectSceneBuilder
{
    private const string ScifiRoot = "Assets/ScifiOfficeLite/Prefabs";
    private const string FloorPrefabPath = ScifiRoot + "/Carpets and Floors/20m Epoxy Ground.prefab";
    private const string Wall2Path = ScifiRoot + "/Wall/Wall 2.prefab";
    private const string Wall2VarPath = ScifiRoot + "/Wall/Wall 2 Variant.prefab";
    private const string Wall2HalfPath = ScifiRoot + "/Wall/Wall 2 Half.prefab";
    private const string Wall2HalfVarPath = ScifiRoot + "/Wall/Wall 2 Half Variant.prefab";
    private const string WallTopPath = ScifiRoot + "/Wall/Wall Top Piece.prefab";
    private const string WallTopHalfPath = ScifiRoot + "/Wall/Wall Top Piece Half.prefab";
    private const string WallPillarPath = ScifiRoot + "/Wall/Wall Pillar.prefab";
    private const string WallWindowPath = ScifiRoot + "/Wall/Wall Window Set 10.prefab";
    private const string DoorWallPath = ScifiRoot + "/Wall/Door Wall Opaque.prefab";
    private const string RoofPath = ScifiRoot + "/Wall/Roof.prefab";
    private const string CeilingLightPath = ScifiRoot + "/Lighting/Ceiling Lights/2D/Ceiling Light Bright.prefab";

    private const string ShelfEmptyPath = ScifiRoot + "/Shelf without Crates.prefab";
    private const string ShelfCratesPath = ScifiRoot + "/Shelf with Crates.prefab";
    private const string TableMetalPath = ScifiRoot + "/Tables/Metal/Table Metal Variant.prefab";
    private const string TableDarkOakPath = ScifiRoot + "/Tables/Dark Oak/Table Dark Oak.prefab";
    private const string TableGreyWoodPath = ScifiRoot + "/Tables/Grey Wood/Table Grey Wood Variant.prefab";
    private const string TableWhiteWoodPath = ScifiRoot + "/Tables/White Wood/Table White Wood Variant.prefab";

    private const string CharacterFbxPath = "Assets/Character/Dreyar By M.Aure.fbx";

    [MenuItem("Tools/Just Light It Away/Build All Assets & 7 Levels")]
    public static void BuildAll()
    {
        ProjectAssetBuilder.BuildAllAssets();

        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>();

        string menuPath = "Assets/Scenes/MainMenu.unity";
        BuildMainMenuScene(menuPath);
        buildScenes.Add(new EditorBuildSettingsScene(menuPath, true));

        for (int i = 1; i <= LevelProgress.TotalLevels; i++)
        {
            string lvlPath = $"Assets/Scenes/Level {i}.unity";
            BuildLevelScene(i, lvlPath);
            buildScenes.Add(new EditorBuildSettingsScene(lvlPath, true));
        }

        EditorBuildSettings.scenes = buildScenes.ToArray();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Open Level 1 in the Editor so user sees it immediately, or MainMenu.
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        Debug.Log("[ProjectSceneBuilder] Successfully built all assets, MainMenu, and Levels 1-7!");
    }

    private static void BuildMainMenuScene(string scenePath)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupLightingAndVolume(scene);

        Transform env = new GameObject("MenuBackdropLab").transform;
        BuildCompactRoom(env, 16f, 16f, 4.2f);

        // Live optical showcase in the backdrop
        SpawnLaser(env, LightFrequency.White, new Vector3(-5.0f, 0.72f, 1.5f), 90f, 0f);
        GameObject prism = SpawnPlacedOptic(env, "Prism", new Vector3(-1.2f, 0f, 1.5f), 0f);
        SnapBottomAndCenter(prism, new Vector3(-1.2f, 0f, 1.5f), 0f);

        // Position plants directly along the dispersed Red (-18 deg) & Green (-6 deg) / Blue (+6 deg) fan
        SpawnPlant(env, 2, new Vector3(4.2f, 0f, 1.5f - 5.4f * Mathf.Tan(18f * Mathf.Deg2Rad)), 0f, false, LightFrequency.Red, false);
        SpawnPlant(env, 3, new Vector3(4.2f, 0f, 1.5f - 5.4f * Mathf.Tan(6f * Mathf.Deg2Rad)), 0f, false, LightFrequency.Green, false);

        // Orbiting Camera inside the enclosed lab room
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(3.6f, 2.8f, -5.0f);
        Camera cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camGo.AddComponent<AudioListener>();
        var uacd = camGo.AddComponent<UniversalAdditionalCameraData>();
        uacd.renderPostProcessing = false;
        camGo.AddComponent<MenuBackdropCamera>();

        GameObject audioGo = (GameObject)PrefabUtility.InstantiatePrefab(Resources.Load<GameObject>("GameAudioManager"));
        if (audioGo == null)
        {
            audioGo = new GameObject("GameAudioManager");
            audioGo.AddComponent<GameAudioManager>();
        }

        ProjectUIBuilder.BuildMainMenuUI();

        EditorSceneManager.SaveScene(scene, scenePath);
    }

    private static void BuildLevelScene(int levelNumber, string scenePath)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupLightingAndVolume(scene);

        Transform env = new GameObject("Environment").transform;
        Transform puzzle = new GameObject("PuzzleObjects").transform;

        LevelMetadata meta = LevelProgress.GetMetadata(levelNumber);

        GameObject gmGo = new GameObject("GameManager");
        GameManager gm = gmGo.AddComponent<GameManager>();
        gm.ConfigureLevel(meta.Number, meta.Title, meta.Objective, 3.0f);

        GameObject audioPrefab = Resources.Load<GameObject>("GameAudioManager");
        if (audioPrefab != null)
            PrefabUtility.InstantiatePrefab(audioPrefab);

        Vector3 playerSpawn = new Vector3(-5.5f, 0.05f, -5.5f);
        float playerYaw = 25f;
        OpticalComponentType[] slots;

        switch (levelNumber)
        {
            case 1:
                slots = new[] { OpticalComponentType.FlatMirror };
                BuildLevel1(env, puzzle, out playerSpawn, out playerYaw);
                break;
            case 2:
                slots = new[] { OpticalComponentType.SphericalMirror, OpticalComponentType.FlatMirror };
                BuildLevel2(env, puzzle, out playerSpawn, out playerYaw);
                break;
            case 3:
                slots = new[] { OpticalComponentType.Prism, OpticalComponentType.FlatMirror };
                BuildLevel3(env, puzzle, out playerSpawn, out playerYaw);
                break;
            case 4:
                slots = new[] { OpticalComponentType.BlueFilter, OpticalComponentType.RedFilter, OpticalComponentType.GreenFilter, OpticalComponentType.FlatMirror };
                BuildLevel4(env, puzzle, out playerSpawn, out playerYaw);
                break;
            case 5:
                slots = new[] { OpticalComponentType.GreenFilter, OpticalComponentType.Lens, OpticalComponentType.FlatMirror };
                BuildLevel5(env, puzzle, out playerSpawn, out playerYaw);
                break;
            case 6:
                slots = new[] { OpticalComponentType.FlatMirror, OpticalComponentType.SphericalMirror, OpticalComponentType.UVFilter };
                BuildLevel6(env, puzzle, out playerSpawn, out playerYaw);
                break;
            default:
                slots = new[] { OpticalComponentType.Prism, OpticalComponentType.Lens, OpticalComponentType.VioletFilter, OpticalComponentType.FlatMirror, OpticalComponentType.SphericalMirror };
                BuildLevel7(env, puzzle, out playerSpawn, out playerYaw);
                break;
        }

        PlayerInventory inv = SpawnPlayer(playerSpawn, playerYaw, slots);
        ProjectUIBuilder.BuildLevelHUD(inv);

        EditorSceneManager.SaveScene(scene, scenePath);
    }

    // LEVEL 1: Intro Demo — Flat Mirror + Table/Shelf Parkour
    private static void BuildLevel1(Transform env, Transform puzzle, out Vector3 spawn, out float yaw)
    {
        BuildCompactRoom(env, 16f, 16f, 4.5f);
        spawn = new Vector3(-5.8f, 0.05f, -5.5f);
        yaw = 20f;

        // Partition wall forcing a mirror bounce
        BuildInteriorWall(env, Wall2Path, new Vector3(1.0f, 0f, 1.8f), 90f, 1.0f);
        BuildInteriorWall(env, WallPillarPath, new Vector3(1.0f, 0f, -0.2f), 0f, 1.0f);

        // Laser - White firing +X along z = 5.0
        SpawnLaser(puzzle, LightFrequency.White, new Vector3(-6.0f, 0.95f, 5.0f), 90f, 0f);

        // Target Plant on low plinth at (5.0, 0.35, -4.2) so floor/corner bounce hits cleanly
        float plantPlatTop = PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(5.0f, 0f, -4.2f), 0.35f, 0f, new Vector3(1.2f, 0.65f, 1f));
        SpawnPlant(puzzle, 6, new Vector3(5.0f, 0f, -4.2f), plantPlatTop, true, LightFrequency.White, false);

        // Parkour steps to collect Flat Mirrors (Tables -> Shelf -> Wall 2 Half flat platform)
        PlaceTableOrShelf(env, TableDarkOakPath, new Vector3(-5.2f, 0f, -1.8f), 0f, 90f);
        float shelfTop = PlaceTableOrShelf(env, ShelfWithoutCratesOrCrates(false), new Vector3(-2.6f, 0f, -2.0f), 0f, 0f);
        float platTop = PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(-2.6f, 0f, 1.5f), 2.1f, 0f, new Vector3(1.2f, 0.65f, 1f));

        SpawnPickup(puzzle, OpticalComponentType.FlatMirror, new Vector3(-2.6f, 0f, -2.0f), shelfTop);
        SpawnPickup(puzzle, OpticalComponentType.FlatMirror, new Vector3(-2.6f, 0f, 1.5f), platTop);

        // Helpful elevated placement platform near corner (5.0, 5.0)
        PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(5.0f, 0f, 5.0f), 0.35f, 0f, new Vector3(1.3f, 0.65f, 1f));
    }

    // LEVEL 2: Spherical Mirror + Flat Mirror + Elevated Wall Platforms
    private static void BuildLevel2(Transform env, Transform puzzle, out Vector3 spawn, out float yaw)
    {
        BuildCompactRoom(env, 16f, 16f, 5.0f);
        spawn = new Vector3(-5.8f, 0.05f, -5.5f);
        yaw = 35f;

        // Elevated Emitter platform on left back (-5.5, top=1.6, 4.8)
        float emitPlatTop = PlaceFlatWallPlatform(env, Wall2Path, new Vector3(-5.2f, 0f, 4.8f), 1.6f, 0f, new Vector3(0.85f, 0.65f, 1f));
        SpawnLaser(puzzle, LightFrequency.Red, new Vector3(-5.5f, emitPlatTop + 0.85f, 4.8f), 90f, 0f);

        // Elevated Target Plant platform at (5.0, top=1.6, -4.5)
        float plantPlatTop = PlaceFlatWallPlatform(env, Wall2Path, new Vector3(5.0f, 0f, -4.5f), 1.6f, 0f, new Vector3(0.85f, 0.7f, 1f));
        SpawnPlant(puzzle, 1, new Vector3(5.0f, 0f, -4.5f), plantPlatTop, false, LightFrequency.Red, false);

        // Center divider wall blocking direct shot
        BuildInteriorWall(env, Wall2VarPath, new Vector3(0f, 0f, 0.5f), 0f, 1.0f);

        // Parkour route up to elevated optics & bounce corner (4.8, top=1.6, 4.8)
        PlaceTableOrShelf(env, TableGreyWoodPath, new Vector3(-2.6f, 0f, -4.8f), 0f, 0f);
        float midPlatTop = PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(0.4f, 0f, -4.8f), 1.55f, 0f, new Vector3(1.2f, 0.6f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.SphericalMirror, new Vector3(0.4f, 0f, -4.8f), midPlatTop);

        // Wall Top Piece bridges toward (4.8, 4.8)
        PlaceFlatWallPlatform(env, WallTopPath, new Vector3(2.8f, 0f, -1.6f), 1.58f, 90f, new Vector3(1.0f, 1.0f, 1.0f));
        PlaceFlatWallPlatform(env, WallTopPath, new Vector3(3.8f, 0f, 1.5f), 1.58f, 90f, new Vector3(1.0f, 1.0f, 1.0f));
        float cornerPlatTop = PlaceFlatWallPlatform(env, Wall2Path, new Vector3(4.8f, 0f, 4.8f), 1.6f, 0f, new Vector3(0.95f, 0.85f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.FlatMirror, new Vector3(4.8f, 0f, 4.8f), cornerPlatTop);
    }

    // LEVEL 3: Prism Dispersion (White -> Red & Green into 2 Plants)
    private static void BuildLevel3(Transform env, Transform puzzle, out Vector3 spawn, out float yaw)
    {
        BuildCompactRoom(env, 18f, 16f, 4.8f);
        spawn = new Vector3(-6.8f, 0.05f, -5.2f);
        yaw = 25f;

        SpawnLaser(puzzle, LightFrequency.White, new Vector3(-6.8f, 0.72f, 0f), 90f, 0f);

        // Two colored target plants at +X side
        SpawnPlant(puzzle, 2, new Vector3(6.2f, 0f, -3.2f), 0f, false, LightFrequency.Red, false);
        SpawnPlant(puzzle, 3, new Vector3(6.2f, 0f, 3.2f), 0f, false, LightFrequency.Green, false);

        // Low pedestal right in front of white beam for convenient Prism placement
        PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(-1.8f, 0f, 0f), 0.22f, 0f, new Vector3(1.1f, 0.55f, 1f));

        // Parkour route along south & north walls to collect Prism + 2 Flat Mirrors
        PlaceTableOrShelf(env, TableDarkOakPath, new Vector3(-4.2f, 0f, -5.6f), 0f, 0f);
        float shelf1Top = PlaceTableOrShelf(env, ShelfCratesPath, new Vector3(-1.2f, 0f, -5.6f), 0f, 90f);
        SpawnPickup(puzzle, OpticalComponentType.Prism, new Vector3(-1.2f, 0f, -5.6f), shelf1Top);

        float platN1 = PlaceFlatWallPlatform(env, Wall2HalfVarPath, new Vector3(2.0f, 0f, -5.4f), 1.8f, 0f, new Vector3(1.2f, 0.6f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.FlatMirror, new Vector3(2.0f, 0f, -5.4f), platN1);

        float platN2 = PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(1.5f, 0f, 5.4f), 1.4f, 0f, new Vector3(1.2f, 0.6f, 1f));
        PlaceTableOrShelf(env, TableMetalPath, new Vector3(-1.5f, 0f, 5.4f), 0f, 0f);
        SpawnPickup(puzzle, OpticalComponentType.FlatMirror, new Vector3(1.5f, 0f, 5.4f), platN2);
    }

    // LEVEL 4: Color Filters (Blue Filter & Red Filter on 2 White Beams)
    private static void BuildLevel4(Transform env, Transform puzzle, out Vector3 spawn, out float yaw)
    {
        BuildCompactRoom(env, 18f, 16f, 4.8f);
        spawn = new Vector3(-6.8f, 0.05f, 0f);
        yaw = 90f;

        // Two White Emitters
        SpawnLaser(puzzle, LightFrequency.White, new Vector3(-6.8f, 0.85f, -3.4f), 90f, 0f);
        SpawnLaser(puzzle, LightFrequency.White, new Vector3(-6.8f, 0.85f, 3.4f), 90f, 0f);

        // Two Plants requiring Blue & Red
        SpawnPlant(puzzle, 4, new Vector3(6.2f, 0f, -3.4f), 0f, false, LightFrequency.Blue, false);
        SpawnPlant(puzzle, 5, new Vector3(6.2f, 0f, 3.4f), 0f, false, LightFrequency.Red, false);

        // Center divider wall with Window & parkour steps over/around it
        BuildInteriorWall(env, WallWindowPath, new Vector3(0f, 0f, 0f), 90f, 1.0f);

        // Parkour platforms to gather RedFilter, BlueFilter, GreenFilter (experimentation) & FlatMirror
        PlaceTableOrShelf(env, TableGreyWoodPath, new Vector3(-3.2f, 0f, -6.0f), 0f, 0f);
        float platSW = PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(0f, 0f, -6.0f), 1.7f, 0f, new Vector3(1.3f, 0.6f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.BlueFilter, new Vector3(0f, 0f, -6.0f), platSW);

        PlaceTableOrShelf(env, TableDarkOakPath, new Vector3(-3.2f, 0f, 6.0f), 0f, 0f);
        float platNW = PlaceFlatWallPlatform(env, Wall2HalfVarPath, new Vector3(0f, 0f, 6.0f), 1.7f, 0f, new Vector3(1.3f, 0.6f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.RedFilter, new Vector3(0f, 0f, 6.0f), platNW);

        float platMid = PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(3.2f, 0f, 0f), 1.5f, 0f, new Vector3(1.2f, 0.6f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.GreenFilter, new Vector3(3.2f, 0f, 0f), platMid);
        SpawnPickup(puzzle, OpticalComponentType.FlatMirror, new Vector3(3.2f, 0f, 0.8f), platMid);
    }

    // LEVEL 5: Convex Lens + Green Filter + Elevated Balcony Plant
    private static void BuildLevel5(Transform env, Transform puzzle, out Vector3 spawn, out float yaw)
    {
        BuildCompactRoom(env, 18f, 18f, 5.2f);
        spawn = new Vector3(-6.8f, 0.05f, -6.5f);
        yaw = 30f;

        SpawnLaser(puzzle, LightFrequency.White, new Vector3(-6.8f, 0.85f, 4.5f), 90f, 0f);

        // Elevated Balcony Plant requiring Focused Green
        float balconyTop = PlaceFlatWallPlatform(env, Wall2Path, new Vector3(5.6f, 0f, -5.2f), 1.9f, 0f, new Vector3(0.95f, 0.85f, 1f));
        SpawnPlant(puzzle, 2, new Vector3(5.6f, 0f, -5.2f), balconyTop, false, LightFrequency.Green, true);

        // Obstacle partition
        BuildInteriorWall(env, Wall2VarPath, new Vector3(1.5f, 0f, -1.5f), 0f, 1.0f);

        // Parkour sequence: Table -> WallTop bridge -> Shelf -> Elevated Platform
        PlaceTableOrShelf(env, TableWhiteWoodPath, new Vector3(-4.2f, 0f, -4.8f), 0f, 0f);
        float plat1 = PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(-1.2f, 0f, -5.2f), 1.55f, 0f, new Vector3(1.2f, 0.6f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.GreenFilter, new Vector3(-1.2f, 0f, -5.2f), plat1);

        float shelfTop = PlaceTableOrShelf(env, ShelfWithoutCratesOrCrates(true), new Vector3(-4.5f, 0f, 1.5f), 0f, 90f);
        SpawnPickup(puzzle, OpticalComponentType.Lens, new Vector3(-4.5f, 0f, 1.5f), shelfTop);

        float plat2 = PlaceFlatWallPlatform(env, Wall2HalfVarPath, new Vector3(5.5f, 0f, 4.5f), 1.4f, 0f, new Vector3(1.3f, 0.65f, 1f));
        PlaceTableOrShelf(env, TableMetalPath, new Vector3(2.8f, 0f, 4.5f), 0f, 0f);
        SpawnPickup(puzzle, OpticalComponentType.FlatMirror, new Vector3(5.5f, 0f, 4.5f), plat2);
        SpawnPickup(puzzle, OpticalComponentType.FlatMirror, new Vector3(5.5f, 0f, 3.6f), plat2);
    }

    // LEVEL 6: UV Radiation Hazard + Parkour Over Beam + UV Plant
    private static void BuildLevel6(Transform env, Transform puzzle, out Vector3 spawn, out float yaw)
    {
        BuildCompactRoom(env, 18f, 18f, 5.0f);
        spawn = new Vector3(-6.8f, 0.05f, -6.2f);
        yaw = 20f;

        // Sweeping UV Hazard Beam across z = 0
        SpawnLaser(puzzle, LightFrequency.UV, new Vector3(-7.0f, 0.85f, 0f), 90f, 0f);

        // Secondary White Laser on north side (can also use UVFilter!)
        SpawnLaser(puzzle, LightFrequency.White, new Vector3(-6.8f, 0.85f, 6.2f), 90f, 0f);

        // Partition wall shielding direct hit to UV plant
        BuildInteriorWall(env, Wall2Path, new Vector3(1.5f, 0f, -2.5f), 90f, 1.0f);

        // Target Plant requiring UV
        SpawnPlant(puzzle, 6, new Vector3(5.8f, 0f, -5.4f), 0f, false, LightFrequency.UV, false);

        // Parkour bridge OVER the lethal UV beam at x = -2.5
        PlaceTableOrShelf(env, TableDarkOakPath, new Vector3(-2.5f, 0f, -3.2f), 0f, 90f);
        float bridgeTop = PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(-2.5f, 0f, 0f), 1.95f, 0f, new Vector3(1.1f, 0.7f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.FlatMirror, new Vector3(-2.5f, 0f, 0f), bridgeTop);

        PlaceTableOrShelf(env, TableGreyWoodPath, new Vector3(-2.5f, 0f, 3.4f), 0f, 90f);
        float northPlat = PlaceFlatWallPlatform(env, Wall2HalfVarPath, new Vector3(2.2f, 0f, 5.8f), 1.55f, 0f, new Vector3(1.3f, 0.6f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.SphericalMirror, new Vector3(2.2f, 0f, 5.8f), northPlat);
        SpawnPickup(puzzle, OpticalComponentType.UVFilter, new Vector3(3.0f, 0f, 5.8f), northPlat);

        float eastPlat = PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(6.0f, 0f, 0.2f), 1.4f, 0f, new Vector3(1.2f, 0.6f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.FlatMirror, new Vector3(6.0f, 0f, 0.2f), eastPlat);
    }

    // LEVEL 7: X-Ray Radiation Finale + Prism + Lens + Violet Filter + Mirrors
    private static void BuildLevel7(Transform env, Transform puzzle, out Vector3 spawn, out float yaw)
    {
        BuildCompactRoom(env, 20f, 18f, 5.4f);
        spawn = new Vector3(-7.6f, 0.05f, -6.5f);
        yaw = 30f;

        // Hazard 1: Lethal X-Ray beam firing across center z = -1.2
        SpawnLaser(puzzle, LightFrequency.XR, new Vector3(-8.0f, 1.05f, -1.2f), 90f, 0f);

        // White beam along north lane z = 5.4
        SpawnLaser(puzzle, LightFrequency.White, new Vector3(-8.0f, 0.85f, 5.4f), 90f, 0f);

        // Interior Pillar & Wall barriers
        BuildInteriorWall(env, Wall2VarPath, new Vector3(1.5f, 0f, -4.5f), 90f, 1.0f);
        BuildInteriorWall(env, WallPillarPath, new Vector3(0f, 0f, 2.2f), 0f, 1.0f);

        // Plant A: XR Target on floor southeast
        SpawnPlant(puzzle, 4, new Vector3(6.8f, 0f, -6.2f), 0f, false, LightFrequency.XR, false);

        // Plant B: Focused Violet Target on elevated platform northeast
        float nePlat = PlaceFlatWallPlatform(env, Wall2Path, new Vector3(6.6f, 0f, 5.4f), 1.55f, 0f, new Vector3(0.95f, 0.85f, 1f));
        SpawnPlant(puzzle, 5, new Vector3(6.6f, 0f, 5.4f), nePlat, false, LightFrequency.Violet, true);

        // Parkour platforms around XR beam
        PlaceTableOrShelf(env, TableMetalPath, new Vector3(-4.5f, 0f, -4.6f), 0f, 0f);
        float bridgeTop = PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(-4.5f, 0f, -1.2f), 2.0f, 0f, new Vector3(1.1f, 0.7f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.FlatMirror, new Vector3(-4.5f, 0f, -1.2f), bridgeTop);

        PlaceTableOrShelf(env, TableWhiteWoodPath, new Vector3(-4.5f, 0f, 2.5f), 0f, 0f);

        float shelfNW = PlaceTableOrShelf(env, ShelfCratesPath, new Vector3(-1.2f, 0f, 6.8f), 0f, 90f);
        SpawnPickup(puzzle, OpticalComponentType.Prism, new Vector3(-1.2f, 0f, 6.8f), shelfNW);

        float platNorth = PlaceFlatWallPlatform(env, Wall2HalfVarPath, new Vector3(2.2f, 0f, 6.8f), 1.65f, 0f, new Vector3(1.3f, 0.6f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.VioletFilter, new Vector3(1.8f, 0f, 6.8f), platNorth);
        SpawnPickup(puzzle, OpticalComponentType.Lens, new Vector3(2.7f, 0f, 6.8f), platNorth);

        float platSouth = PlaceFlatWallPlatform(env, Wall2HalfPath, new Vector3(4.5f, 0f, -1.2f), 1.5f, 0f, new Vector3(1.2f, 0.6f, 1f));
        SpawnPickup(puzzle, OpticalComponentType.FlatMirror, new Vector3(4.5f, 0f, -1.2f), platSouth);
        SpawnPickup(puzzle, OpticalComponentType.SphericalMirror, new Vector3(4.5f, 0f, -2.0f), platSouth);
    }

    private static string ShelfWithoutCratesOrCrates(bool withCrates) =>
        withCrates ? ShelfCratesPath : ShelfEmptyPath;

    private static void SetupLightingAndVolume(Scene scene)
    {
        // Simple standard Unity directional light & default ambient lighting (beginner-friendly look)
        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Skybox;

        GameObject lightGo = new GameObject("Directional Light");
        Light dir = lightGo.AddComponent<Light>();
        dir.type = LightType.Directional;
        dir.color = new Color(1f, 0.97f, 0.92f);
        dir.intensity = 1.0f;
        dir.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static void BuildCompactRoom(Transform parent, float width, float depth, float height)
    {
        // Floor (PlacementSurface) — compute natural size at scale 1, then fit inside room perimeter
        GameObject floor = InstantiatePrefabAt(FloorPrefabPath, parent, Vector3.zero, Quaternion.identity);
        if (floor != null)
        {
            floor.name = "LabFloor";
            FitFloorToRoom(floor, Vector3.zero, width, depth);
            MarkAsPlacementSurface(floor);
        }

        float hw = width * 0.5f;
        float hd = depth * 0.5f;
        float wallScaleY = height / 4.0f;

        // North & South Walls (along X)
        int segsX = Mathf.Max(2, Mathf.RoundToInt(width / 4f));
        float segWidthX = width / segsX;
        for (int i = 0; i < segsX; i++)
        {
            float cx = -hw + (i + 0.5f) * segWidthX;
            string pNorth = (i == segsX / 2) ? WallWindowPath : Wall2VarPath;
            string pSouth = (i == 0) ? DoorWallPath : Wall2Path;
            PlaceWallPanel(parent, pNorth, new Vector3(cx, 0f, hd), 0f, segWidthX / 4f, wallScaleY);
            PlaceWallPanel(parent, pSouth, new Vector3(cx, 0f, -hd), 180f, segWidthX / 4f, wallScaleY);
        }

        // East & West Walls (along Z)
        int segsZ = Mathf.Max(2, Mathf.RoundToInt(depth / 4f));
        float segWidthZ = depth / segsZ;
        for (int i = 0; i < segsZ; i++)
        {
            float cz = -hd + (i + 0.5f) * segWidthZ;
            string pEast = (i == segsZ / 2) ? WallWindowPath : Wall2Path;
            string pWest = (i == segsZ / 2) ? Wall2VarPath : Wall2Path;
            PlaceWallPanel(parent, pEast, new Vector3(hw, 0f, cz), 90f, segWidthZ / 4f, wallScaleY);
            PlaceWallPanel(parent, pWest, new Vector3(-hw, 0f, cz), -90f, segWidthZ / 4f, wallScaleY);
        }

        // Ceiling Light fixtures & Roof
        GameObject roof = InstantiatePrefabAt(RoofPath, parent, Vector3.zero, Quaternion.identity);
        if (roof != null)
        {
            roof.name = "LabRoof";
            roof.transform.localScale = Vector3.one;
            Bounds rawRoof = ComputeBounds(roof);
            float rx = (width + 2f) / Mathf.Max(1f, rawRoof.size.x);
            float rz = (depth + 2f) / Mathf.Max(1f, rawRoof.size.z);
            roof.transform.localScale = new Vector3(rx, 1f, rz);
            Bounds rb = ComputeBounds(roof);
            roof.transform.position += new Vector3(-rb.center.x, height - rb.min.y, -rb.center.z);
        }

        for (int lx = -1; lx <= 1; lx += 2)
        {
            for (int lz = -1; lz <= 1; lz += 2)
            {
                GameObject cl = InstantiatePrefabAt(CeilingLightPath, parent, Vector3.zero, Quaternion.identity);
                if (cl != null)
                {
                    Bounds cb = ComputeBounds(cl);
                    cl.transform.position += new Vector3(lx * hw * 0.45f - cb.center.x, (height - 0.1f) - cb.max.y, lz * hd * 0.45f - cb.center.z);
                }
            }
        }

        CreateOrUpdateWorldBoundary(parent, Vector3.zero, width, depth, height);
    }

    [MenuItem("Tools/Just Light It Away/Trim Floors & Add World Boundaries")]
    public static void ApplyFloorTrimAndWorldBoundaryToExistingScenes()
    {
        string[] scenePaths = new string[LevelProgress.TotalLevels + 1];
        scenePaths[0] = "Assets/Scenes/MainMenu.unity";
        for (int i = 1; i <= LevelProgress.TotalLevels; i++)
            scenePaths[i] = $"Assets/Scenes/Level {i}.unity";

        string previousScene = EditorSceneManager.GetActiveScene().path;

        for (int s = 0; s < scenePaths.Length; s++)
        {
            string scenePath = scenePaths[s];
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Transform env = ResolveRoomRoot(scene);
            if (env == null)
                continue;

            if (!TryMeasureRoomBounds(env, out Vector3 centerXZ, out float width, out float depth, out float height))
                continue;

            Transform floorTf = env.Find("LabFloor");
            if (floorTf != null)
                FitFloorToRoom(floorTf.gameObject, centerXZ, width, depth);

            CreateOrUpdateWorldBoundary(env, centerXZ, width, depth, height);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        if (!string.IsNullOrEmpty(previousScene) && System.IO.File.Exists(previousScene))
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);

        AssetDatabase.SaveAssets();
        Debug.Log("[ProjectSceneBuilder] Trimmed floors to room footprint and added WorldBoundary colliders across existing scenes.");
    }

    private static Transform ResolveRoomRoot(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Environment" || root.name == "MenuBackdropLab")
                return root.transform;
        }
        return null;
    }

    private static bool TryMeasureRoomBounds(Transform env, out Vector3 centerXZ, out float width, out float depth, out float height)
    {
        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minZ = float.MaxValue;
        float maxZ = float.MinValue;
        float maxY = 0f;
        bool foundAny = false;

        foreach (Transform child in env)
        {
            if (!(child.name.StartsWith("Wall 2") || child.name.StartsWith("Wall Window") || child.name.StartsWith("Door Wall")))
                continue;

            Renderer[] rs = child.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0)
                continue;

            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++)
                b.Encapsulate(rs[i].bounds);

            minX = Mathf.Min(minX, b.min.x);
            maxX = Mathf.Max(maxX, b.max.x);
            minZ = Mathf.Min(minZ, b.min.z);
            maxZ = Mathf.Max(maxZ, b.max.z);
            maxY = Mathf.Max(maxY, b.max.y);
            foundAny = true;
        }

        if (!foundAny)
        {
            centerXZ = Vector3.zero;
            width = 16f;
            depth = 16f;
            height = 4.5f;
            return false;
        }

        width = Mathf.Max(4f, Mathf.Floor((maxX - minX) + 0.05f));
        depth = Mathf.Max(4f, Mathf.Floor((maxZ - minZ) + 0.05f));
        height = Mathf.Max(3.5f, maxY);
        centerXZ = new Vector3(Mathf.Round((minX + maxX) * 0.5f), 0f, Mathf.Round((minZ + maxZ) * 0.5f));
        return true;
    }

    private static void FitFloorToRoom(GameObject floor, Vector3 centerXZ, float width, float depth)
    {
        floor.transform.localScale = Vector3.one;
        Bounds rawBounds = ComputeBounds(floor);
        float sx = width / Mathf.Max(1f, rawBounds.size.x);
        float sz = depth / Mathf.Max(1f, rawBounds.size.z);
        floor.transform.localScale = new Vector3(sx, 1f, sz);
        Bounds fb = ComputeBounds(floor);
        floor.transform.position += new Vector3(centerXZ.x - fb.center.x, -fb.max.y, centerXZ.z - fb.center.z);

        // Update solid root BoxCollider to span the exact room footprint (removing exterior overhang)
        BoxCollider safetyFloor = floor.GetComponent<BoxCollider>();
        if (safetyFloor == null)
            safetyFloor = floor.AddComponent<BoxCollider>();

        safetyFloor.center = floor.transform.InverseTransformPoint(new Vector3(centerXZ.x, -0.25f, centerXZ.z));
        Vector3 localSize = floor.transform.InverseTransformVector(new Vector3(width, 0.5f, depth));
        safetyFloor.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
    }

    private static void CreateOrUpdateWorldBoundary(Transform parent, Vector3 centerXZ, float width, float depth, float height)
    {
        Transform existing = parent.Find("WorldBoundary");
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        GameObject boundaryRoot = new GameObject("WorldBoundary");
        boundaryRoot.transform.SetParent(parent, false);
        boundaryRoot.transform.position = centerXZ;

        const float wallThickness = 0.60f;
        const float innerInset = 0.10f;
        float wallHeight = height + 3.0f;
        float centerY = (wallHeight * 0.5f) - 0.5f;
        float hw = width * 0.5f;
        float hd = depth * 0.5f;
        float offsetX = hw - innerInset + (wallThickness * 0.5f);
        float offsetZ = hd - innerInset + (wallThickness * 0.5f);

        AddBoundaryWall(boundaryRoot.transform, "Boundary_North", new Vector3(0f, centerY, offsetZ), new Vector3(width + wallThickness * 2f, wallHeight, wallThickness));
        AddBoundaryWall(boundaryRoot.transform, "Boundary_South", new Vector3(0f, centerY, -offsetZ), new Vector3(width + wallThickness * 2f, wallHeight, wallThickness));
        AddBoundaryWall(boundaryRoot.transform, "Boundary_East", new Vector3(offsetX, centerY, 0f), new Vector3(wallThickness, wallHeight, depth + wallThickness * 2f));
        AddBoundaryWall(boundaryRoot.transform, "Boundary_West", new Vector3(-offsetX, centerY, 0f), new Vector3(wallThickness, wallHeight, depth + wallThickness * 2f));
    }

    private static void AddBoundaryWall(Transform parent, string wallName, Vector3 localPos, Vector3 size)
    {
        GameObject go = new GameObject(wallName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.size = size;
    }

    private static void PlaceWallPanel(Transform parent, string prefabPath, Vector3 targetCenterXZ, float yaw, float scaleX, float scaleY)
    {
        GameObject go = InstantiatePrefabAt(prefabPath, parent, Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
        if (go == null) return;
        go.transform.localScale = new Vector3(scaleX, scaleY, 1f);
        SnapBottomAndCenter(go, targetCenterXZ, 0f);
    }

    private static void BuildInteriorWall(Transform parent, string prefabPath, Vector3 centerXZ, float yaw, float scaleX)
    {
        GameObject go = InstantiatePrefabAt(prefabPath, parent, Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
        if (go == null) return;
        go.transform.localScale = new Vector3(scaleX, 0.85f, 1f);
        SnapBottomAndCenter(go, centerXZ, 0f);
    }

    private static float PlaceFlatWallPlatform(Transform parent, string prefabPath, Vector3 centerXZ, float topY, float yaw, Vector3 scale)
    {
        GameObject go = InstantiatePrefabAt(prefabPath, parent, Vector3.zero, Quaternion.Euler(90f, yaw, 0f));
        if (go == null) return topY;
        go.name = "WallPlatform";
        go.transform.localScale = scale;
        EnsureHasCollider(go);

        Bounds b = ComputeBounds(go);
        go.transform.position += new Vector3(centerXZ.x - b.center.x, topY - b.max.y, centerXZ.z - b.center.z);
        MarkAsPlacementSurface(go);
        return topY;
    }

    private static float PlaceTableOrShelf(Transform parent, string prefabPath, Vector3 centerXZ, float bottomY, float yaw)
    {
        GameObject go = InstantiatePrefabAt(prefabPath, parent, Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
        if (go == null) return bottomY + 1.0f;
        EnsureHasCollider(go);
        Bounds b = SnapBottomAndCenter(go, centerXZ, bottomY);
        MarkAsPlacementSurface(go);
        return b.max.y;
    }

    private static PlayerInventory SpawnPlayer(Vector3 spawnPos, float yaw, OpticalComponentType[] slots)
    {
        GameObject player = new GameObject("Player");
        player.transform.position = spawnPos;
        player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 2.0f;
        cc.radius = 0.38f;
        cc.center = new Vector3(0f, 1.0f, 0f);
        cc.stepOffset = 0.45f;
        cc.slopeLimit = 50f;

        player.AddComponent<PlayerMovement>();
        PlayerInteraction interaction = player.AddComponent<PlayerInteraction>();
        PlayerInventory inventory = player.AddComponent<PlayerInventory>();
        PlayerPlacementSystem placement = player.AddComponent<PlayerPlacementSystem>();
        player.AddComponent<PlayerRadiationHazard>();
        player.AddComponent<PlayerAnimationController>();

        foreach (OpticalComponentType t in slots)
            inventory.RegisterLevelComponentType(t);

        // Character Visual (Dreyar FBX + Humanoid Animator Controller)
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFbxPath);
        if (fbx != null)
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, player.transform);
            model.name = "DreyarModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            foreach (Collider col in model.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(col);

            // Normalize FBX scale (Dreyar By M.Aure.fbx imports at ~18.4m tall) to 1.80m human height;
            // Feet-anchored Humanoid clips place the soles cleanly at local Y = 0
            Bounds rawCharBounds = ComputeBounds(model);
            if (rawCharBounds.size.y > 0.1f)
            {
                float normScale = 1.80f / rawCharBounds.size.y;
                model.transform.localScale = Vector3.one * normScale;
            }
            model.transform.localPosition = Vector3.zero;

            // Enable visible animated character mesh for over-the-shoulder third-person view
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = ShadowCastingMode.On;

            Animator anim = model.GetComponentInChildren<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ProjectAssetBuilder.AnimatorPath);
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
        }

        // Camera Pivot + Main Camera (Over-the-Shoulder Third-Person default, V toggles)
        GameObject pivot = new GameObject("CameraPivot");
        pivot.transform.SetParent(player.transform, false);
        pivot.transform.localPosition = new Vector3(0f, 1.48f, 0f);

        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.SetParent(pivot.transform, false);
        camObj.transform.localPosition = new Vector3(0.55f, 0.24f, -2.30f);

        Camera cam = camObj.AddComponent<Camera>();
        cam.nearClipPlane = 0.08f;
        cam.farClipPlane = 120f;
        camObj.AddComponent<AudioListener>();

        var uacd = camObj.AddComponent<UniversalAdditionalCameraData>();
        uacd.renderPostProcessing = false;

        FirstPersonCamera fpsCam = camObj.AddComponent<FirstPersonCamera>();
        SetPrivateField(fpsCam, "playerBody", player.transform);
        SetPrivateField(fpsCam, "cameraPivot", pivot.transform);
        SetPrivateField(interaction, "playerCamera", cam);
        SetPrivateField(placement, "playerCamera", cam);
        SetPrivateField(placement, "inventory", inventory);

        return inventory;
    }

    private static void SpawnLaser(Transform parent, LightFrequency freq, Vector3 muzzlePos, float yaw, float pitch)
    {
        string suffix = freq.ToString();
        GameObject prefab = Resources.Load<GameObject>($"Laser - {suffix}");
        if (prefab == null)
        {
            Debug.LogWarning($"Missing laser prefab: Laser - {suffix}");
            return;
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = muzzlePos;
        go.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        LaserSource src = go.GetComponent<LaserSource>();
        if (src != null) src.beamFrequency = freq;
    }

    private static void SpawnPlant(
        Transform parent,
        int plantVariant,
        Vector3 centerXZ,
        float supportY,
        bool anyFreq,
        LightFrequency reqFreq,
        bool reqFocused)
    {
        string path = $"Assets/Prefabs_URP/alien_plant_ed_{plantVariant:00}_URP.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs_URP/alien_plant_ed_06_URP.prefab");

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        float scale = 5.0f;
        if (plantVariant == 1) scale = 3.8f;
        else if (plantVariant == 2 || plantVariant == 6) scale = 7.0f;
        else if (plantVariant == 3) scale = 9.5f;
        go.transform.localScale = Vector3.one * scale;

        // Clean duplicate ReactivePlant scripts on children
        ReactivePlant[] allPlants = go.GetComponentsInChildren<ReactivePlant>(true);
        for (int i = 0; i < allPlants.Length; i++)
        {
            if (allPlants[i].gameObject != go)
                Object.DestroyImmediate(allPlants[i]);
        }

        ReactivePlant plant = go.GetComponent<ReactivePlant>();
        if (plant == null) plant = go.AddComponent<ReactivePlant>();

        // Preserve real MeshColliders on plant parts (blossom bulbs & base) without overriding with BoxCollider
        List<Renderer> bulbRenderers = new List<Renderer>();
        List<Collider> bulbColliders = new List<Collider>();
        foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            MeshCollider mc = mf.GetComponent<MeshCollider>();
            if (mc == null)
            {
                mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
            }

            if (mf.gameObject.name.ToLowerInvariant().Contains("bl"))
            {
                Renderer r = mf.GetComponent<Renderer>();
                if (r != null) bulbRenderers.Add(r);
                bulbColliders.Add(mc);
            }
        }

        if (bulbRenderers.Count == 0)
        {
            Renderer[] allRenderers = go.GetComponentsInChildren<Renderer>(true);
            if (allRenderers.Length > 0)
                bulbRenderers.Add(allRenderers[0]);
        }
        if (bulbColliders.Count == 0)
        {
            Collider[] allCols = go.GetComponentsInChildren<Collider>(true);
            if (allCols.Length > 0)
                bulbColliders.Add(allCols[0]);
        }

        SetPrivateField(plant, "targetRenderer", bulbRenderers.Count > 0 ? bulbRenderers[0] : null);
        SetPrivateField(plant, "bulbRenderers", bulbRenderers.ToArray());
        SetPrivateField(plant, "bulbColliders", bulbColliders.ToArray());

        SnapBottomAndCenter(go, centerXZ, supportY + 0.04f);

        // Add Target Base Indicator Ring
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "TargetIndicatorRing";
        ring.transform.SetParent(go.transform, true);
        ring.transform.position = new Vector3(centerXZ.x, supportY + 0.03f, centerXZ.z);
        ring.transform.localScale = new Vector3(1.1f / go.transform.localScale.x, 0.03f / go.transform.localScale.y, 1.1f / go.transform.localScale.z);
        Object.DestroyImmediate(ring.GetComponent<Collider>());
        Renderer ringRend = ring.GetComponent<Renderer>();
        Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        ringRend.sharedMaterial = new Material(lit);
        SetPrivateField(plant, "indicatorRenderer", ringRend);

        plant.AcceptAnyFrequency = anyFreq;
        plant.RequiredFrequency = reqFreq;
        plant.RequiresFocused = reqFocused;
    }

    private static void SpawnPickup(Transform parent, OpticalComponentType type, Vector3 centerXZ, float supportY, float yaw = 0f)
    {
        GameObject prefab = Resources.Load<GameObject>(type.GetPrefabResourceName());
        if (prefab == null)
        {
            Debug.LogWarning($"Missing pickup prefab: {type.GetPrefabResourceName()}");
            return;
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        SnapBottomAndCenter(go, centerXZ, supportY + 0.02f);

        var pickup = go.GetComponent<OpticalComponentPickup>();
        if (pickup != null) pickup.ComponentType = type;
    }

    private static GameObject SpawnPlacedOptic(Transform parent, string resourceName, Vector3 pos, float yaw)
    {
        GameObject prefab = Resources.Load<GameObject>(resourceName);
        if (prefab == null) return new GameObject(resourceName);
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        return go;
    }

    private static GameObject InstantiatePrefabAt(string assetPath, Transform parent, Vector3 pos, Quaternion rot)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            Debug.LogWarning($"Prefab not found at {assetPath}");
            return null;
        }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = pos;
        go.transform.rotation = rot;
        return go;
    }

    private static Bounds SnapBottomAndCenter(GameObject go, Vector3 centerXZ, float bottomY)
    {
        Bounds b = ComputeBounds(go);
        go.transform.position += new Vector3(centerXZ.x - b.center.x, bottomY - b.min.y, centerXZ.z - b.center.z);
        return ComputeBounds(go);
    }

    private static Bounds ComputeBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(go.transform.position, Vector3.one);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }

    private static void EnsureHasCollider(GameObject go)
    {
        if (go.GetComponentInChildren<Collider>() != null)
            return;

        Bounds worldBounds = ComputeBounds(go);
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.center = go.transform.InverseTransformPoint(worldBounds.center);
        Vector3 localSize = go.transform.InverseTransformVector(worldBounds.size);
        bc.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
    }

    private static void MarkAsPlacementSurface(GameObject go)
    {
        if (go.GetComponent<PlacementSurface>() == null)
            go.AddComponent<PlacementSurface>();

        int surfaceLayer = LayerMask.NameToLayer("Placement Surface");
        if (surfaceLayer >= 0)
            SetLayerRecursively(go, surfaceLayer);
    }

    private static void SetLayerRecursively(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        if (target == null) return;
        var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null)
            field.SetValue(target, value);
    }
}
