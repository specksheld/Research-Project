using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SpatialTracking;
using Unity.XR.CoreUtils;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ScienceLabSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/ScienceLab.unity";
    private const string TitleScenePath = "Assets/Scenes/Title.unity";
    private const string MaterialFolder = "Assets/Materials/ScienceLab";
    private const float RoomWidth = 12f;
    private const float RoomDepth = 9f;
    private const float WallHeight = 3.4f;
    private const float WallThickness = 0.18f;

    private static Material floorMaterial;
    private static Material lowerWallMaterial;
    private static Material upperWallMaterial;
    private static Material trimMaterial;
    private static Material doorMaterial;
    private static Material doorInsetMaterial;
    private static Material glassMaterial;
    private static Material hardwareMaterial;
    private static Material avatarCoatMaterial;
    private static Material avatarTrouserMaterial;
    private static Material avatarGloveMaterial;
    private static Material avatarControllerMaterial;
    private static Material humanSkinMaterial;
    private static Material humanHairMaterial;
    private static Material titleBoardMaterial;
    private static Material titleButtonMaterial;
    private static Material benchTopMaterial;
    private static Material cabinetMaterial;
    private static Material steelMaterial;
    private static Material equipmentMaterial;
    private static Material labGlassMaterial;
    private static Material chemicalBlueMaterial;
    private static Material chemicalAmberMaterial;
    private static Material safetyRedMaterial;
    private static Material exteriorWallMaterial;
    private static Material pavingMaterial;
    private static Material yardMaterial;
    private static Material planterMaterial;
    private static Material leafMaterial;
    private static Material signMaterial;

    [MenuItem("Tools/Research Project/Create Science Lab Scene")]
    private static void CreateScienceLabScene()
    {
        if ((File.Exists(ScenePath) || File.Exists(TitleScenePath)) && !EditorUtility.DisplayDialog(
                "理科室シーンの再生成",
                "既存の理科室シーンとタイトル画面を再生成します。続行しますか？",
                "上書き",
                "キャンセル"))
        {
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        EnsureAssetFolder("Assets/Materials");
        EnsureAssetFolder(MaterialFolder);
        CreateMaterials();

        Scene scene = EditorSceneManager.NewScene(
            NewSceneSetup.DefaultGameObjects,
            NewSceneMode.Single);
        GameObject room = new GameObject("Science Lab");

        BuildFloor(room.transform);
        BuildSideWalls(room.transform);
        BuildFrontWall(room.transform);
        BuildBackWall(room.transform);
        BuildLabContents(room.transform);
        BuildLabExterior(room.transform);
        PositionSceneCamera(
            new Vector3(0f, 0f, -2.8f),
            Vector3.forward,
            true);

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            Debug.LogError("Could not save the Science Lab scene.");
            return;
        }

        AddSceneToBuildSettings(ScenePath);
        CreateTitleScene();
        EditorUtility.DisplayDialog(
            "理科室を作成しました",
            "タイトル画面を起動シーンに設定しました。STARTから入り、左スティックで移動できます。",
            "OK");
    }

    [MenuItem("Tools/Research Project/Optimize Science Lab Static Batching")]
    private static void OptimizeScienceLabStaticBatching()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        int markedRendererCount = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            MarkStaticRenderers(root.transform, false, ref markedRendererCount);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
        {
            Debug.LogError("Could not save the optimized Science Lab scene.");
            return;
        }

        EditorUtility.DisplayDialog(
            "Static Batchingを設定しました",
            $"移動しないRenderer {markedRendererCount} 個をStatic Batching対象にしました。",
            "OK");
    }

    [MenuItem("Tools/Research Project/Optimize Science Lab Static Batching", true)]
    private static bool CanOptimizeScienceLabStaticBatching()
    {
        return SceneManager.GetActiveScene().path == ScenePath;
    }

    private static void MarkStaticRenderers(Transform current, bool parentCanMove, ref int markedRendererCount)
    {
        bool canMove = parentCanMove
            || current.GetComponent<OperablePanel>() != null
            || current.GetComponent<GrabbableObject>() != null
            || current.GetComponent<QuestPlayerController>() != null
            || current.GetComponent<Rigidbody>() != null
            || current.GetComponent<Animator>() != null
            || current.GetComponent<Animation>() != null;

        MeshRenderer meshRenderer = current.GetComponent<MeshRenderer>();
        if (!canMove && meshRenderer != null)
        {
            GameObject target = meshRenderer.gameObject;
            StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(target);
            if ((flags & StaticEditorFlags.BatchingStatic) == 0)
            {
                Undo.RecordObject(target, "Enable Static Batching");
                GameObjectUtility.SetStaticEditorFlags(target, flags | StaticEditorFlags.BatchingStatic);
                markedRendererCount++;
            }
        }

        for (int i = 0; i < current.childCount; i++)
        {
            MarkStaticRenderers(current.GetChild(i), canMove, ref markedRendererCount);
        }
    }

    [MenuItem("Tools/Research Project/Populate Science Lab Contents")]
    private static void PopulateScienceLabContents()
    {
        if (!File.Exists(ScenePath))
        {
            Debug.LogError("Science Lab scene does not exist.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject room = GameObject.Find("Science Lab");
        if (room == null)
        {
            Debug.LogError("Could not find the Science Lab root object.");
            return;
        }

        if (room.transform.Find("Lab Contents") != null)
        {
            Debug.Log("Science Lab contents are already present.");
            return;
        }

        EnsureAssetFolder("Assets/Materials");
        EnsureAssetFolder(MaterialFolder);
        CreateMaterials();
        BuildLabContents(room.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
    }

    [MenuItem("Tools/Research Project/Add Science Lab Exterior")]
    private static void AddScienceLabExterior()
    {
        if (!File.Exists(ScenePath))
        {
            Debug.LogError("Science Lab scene does not exist.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject room = GameObject.Find("Science Lab");
        if (room == null)
        {
            Debug.LogError("Could not find the Science Lab root object.");
            return;
        }

        if (room.transform.Find("Lab Exterior") != null)
        {
            Debug.Log("Science Lab exterior is already present.");
            return;
        }

        EnsureAssetFolder("Assets/Materials");
        EnsureAssetFolder(MaterialFolder);
        CreateMaterials();
        BuildLabExterior(room.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
    }

    [MenuItem("Tools/Research Project/Replace Player With Cylinder")]
    private static void ReplacePlayerWithCylinderInScene()
    {
        if (!File.Exists(ScenePath))
        {
            Debug.LogError("Science Lab scene does not exist.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject xrOrigin = GameObject.Find("XR Origin");
        if (xrOrigin == null)
        {
            Debug.LogError("Could not find the XR Origin in the Science Lab scene.");
            return;
        }

        Camera playerCamera = xrOrigin.GetComponentInChildren<Camera>(true);
        if (playerCamera == null)
        {
            Debug.LogError("Could not find the player camera in the Science Lab scene.");
            return;
        }

        EnsureAssetFolder("Assets/Materials");
        EnsureAssetFolder(MaterialFolder);
        avatarCoatMaterial = AssetDatabase.LoadAssetAtPath<Material>(
            MaterialFolder + "/LabAvatarCoat.mat");
        if (avatarCoatMaterial == null)
        {
            avatarCoatMaterial = GetOrCreateMaterial(
                "LabAvatarCoat", new Color32(230, 233, 223, 255));
        }

        CharacterController characterController = xrOrigin.GetComponent<CharacterController>();
        if (characterController == null)
        {
            characterController = xrOrigin.AddComponent<CharacterController>();
            characterController.height = 1.7f;
            characterController.radius = 0.24f;
            characterController.center = new Vector3(0f, 0.85f, 0f);
            characterController.stepOffset = 0.25f;
            characterController.skinWidth = 0.04f;
        }

        string[] oldVisualNames =
        {
            "Lab Student Avatar",
            "Lab Player",
            "Player Cylinder",
            "Player Body"
        };
        foreach (string visualName in oldVisualNames)
        {
            Transform oldVisual = xrOrigin.transform.Find(visualName);
            if (oldVisual != null)
            {
                Object.DestroyImmediate(oldVisual.gameObject);
            }
        }

        CreatePlayerCylinder(xrOrigin.transform, characterController);
        Transform cameraOffset = playerCamera.transform.parent != null
            ? playerCamera.transform.parent
            : xrOrigin.transform;
        QuestPlayerController playerController = xrOrigin.GetComponent<QuestPlayerController>();
        if (playerController == null)
        {
            playerController = xrOrigin.AddComponent<QuestPlayerController>();
        }

        playerController.Configure(
            playerCamera,
            cameraOffset,
            null,
            null,
            null,
            null,
            null,
            null);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
    }

    private static void CreateMaterials()
    {
        floorMaterial = GetOrCreateMaterial(
            "LabFloor", new Color32(151, 160, 157, 255));
        lowerWallMaterial = GetOrCreateMaterial(
            "LabLowerWall", new Color32(76, 119, 112, 255));
        upperWallMaterial = GetOrCreateMaterial(
            "LabUpperWall", new Color32(224, 230, 225, 255));
        trimMaterial = GetOrCreateMaterial(
            "LabTrim", new Color32(239, 239, 229, 255));
        doorMaterial = GetOrCreateMaterial(
            "LabDoor", new Color32(128, 88, 55, 255));
        doorInsetMaterial = GetOrCreateMaterial(
            "LabDoorInset", new Color32(153, 109, 69, 255));
        glassMaterial = GetOrCreateMaterial(
            "LabWindowGlass", new Color32(127, 196, 207, 90), true);
        hardwareMaterial = GetOrCreateMaterial(
            "LabHardware", new Color32(181, 181, 165, 255));
        avatarCoatMaterial = GetOrCreateMaterial(
            "LabAvatarCoat", new Color32(230, 233, 223, 255));
        avatarTrouserMaterial = GetOrCreateMaterial(
            "LabAvatarTrousers", new Color32(56, 75, 79, 255));
        avatarGloveMaterial = GetOrCreateMaterial(
            "LabAvatarGloves", new Color32(189, 115, 73, 255));
        avatarControllerMaterial = GetOrCreateMaterial(
            "LabAvatarController", new Color32(49, 57, 59, 255));
        humanSkinMaterial = GetOrCreateMaterial(
            "HumanSkin", new Color32(216, 180, 133, 255));
        humanHairMaterial = GetOrCreateMaterial(
            "HumanHair", new Color32(44, 31, 24, 255));
        titleBoardMaterial = GetOrCreateMaterial(
            "LabTitleBoard", new Color32(49, 76, 73, 255));
        titleButtonMaterial = GetOrCreateMaterial(
            "LabTitleButton", new Color32(184, 115, 69, 255));
        benchTopMaterial = GetOrCreateMaterial(
            "LabBenchTop", new Color32(181, 190, 180, 255));
        cabinetMaterial = GetOrCreateMaterial(
            "LabCabinet", new Color32(73, 104, 96, 255));
        steelMaterial = GetOrCreateMaterial(
            "LabSteel", new Color32(159, 171, 166, 255));
        equipmentMaterial = GetOrCreateMaterial(
            "LabEquipment", new Color32(48, 61, 60, 255));
        labGlassMaterial = GetOrCreateMaterial(
            "LabGlass", new Color32(190, 224, 216, 110), true);
        chemicalBlueMaterial = GetOrCreateMaterial(
            "LabChemicalBlue", new Color32(65, 150, 178, 220), true);
        chemicalAmberMaterial = GetOrCreateMaterial(
            "LabChemicalAmber", new Color32(218, 157, 65, 230), true);
        safetyRedMaterial = GetOrCreateMaterial(
            "LabSafetyRed", new Color32(190, 62, 48, 255));
        exteriorWallMaterial = GetOrCreateMaterial(
            "LabExteriorWall", new Color32(205, 212, 204, 255));
        pavingMaterial = GetOrCreateMaterial(
            "LabPaving", new Color32(139, 150, 145, 255));
        yardMaterial = GetOrCreateMaterial(
            "LabYard", new Color32(103, 132, 99, 255));
        planterMaterial = GetOrCreateMaterial(
            "LabPlanter", new Color32(91, 103, 96, 255));
        leafMaterial = GetOrCreateMaterial(
            "LabLeaves", new Color32(91, 128, 83, 255));
        signMaterial = GetOrCreateMaterial(
            "LabExteriorSign", new Color32(49, 76, 73, 255));
    }

    private static void BuildLabContents(Transform room)
    {
        Transform contents = new GameObject("Lab Contents").transform;
        contents.SetParent(room, false);

        BuildLabBench(contents, "Left Chemistry Bench", -4.25f, 1f, true);
        BuildLabBench(contents, "Right Instrument Bench", 4.25f, 1f, false);
        BuildStool(contents, -2.8f, -0.55f);
        BuildStool(contents, -2.8f, 2.6f);
        BuildStool(contents, 2.8f, -0.55f);
        BuildStool(contents, 2.8f, 2.6f);
        BuildGlassware(contents, -4.25f, -0.65f);
        BuildMicroscope(contents, 4.25f, 0.35f);
        BuildTestTubeRack(contents, 4.25f, 2.55f);
        BuildBackStorage(contents);
        BuildSafetyStation(contents);
        BuildChemicalStorage(contents, -1.1f, 3.15f);
        BuildDryingRack(contents, 1.8f, -2.0f);
        BuildWallCabinet(contents, -5.8f, 1.2f);
        BuildSafetyNoticeBoard(contents, 5.9f, 2.1f);
    }

    private static void BuildLabExterior(Transform room)
    {
        Transform exterior = new GameObject("Lab Exterior").transform;
        exterior.SetParent(room, false);

        float frontZ = -RoomDepth * 0.5f;
        float doorCenterX = -4.15f;
        float doorWidth = 1.1f;
        float doorHeight = 2.15f;
        float leftEdge = doorCenterX - doorWidth * 0.5f;
        float rightEdge = doorCenterX + doorWidth * 0.5f;
        float halfWidth = RoomWidth * 0.5f;
        float facadeZ = frontZ - WallThickness * 0.55f;
        float bandHeight = 1.05f;

        CreateBox(
            "Exterior left lower facade", exterior,
            new Vector3((-halfWidth + leftEdge) * 0.5f, bandHeight * 0.5f, facadeZ),
            new Vector3(leftEdge + halfWidth, bandHeight, 0.07f), lowerWallMaterial, false);
        CreateBox(
            "Exterior left upper facade", exterior,
            new Vector3((-halfWidth + leftEdge) * 0.5f, (bandHeight + WallHeight) * 0.5f, facadeZ),
            new Vector3(leftEdge + halfWidth, WallHeight - bandHeight, 0.07f),
            exteriorWallMaterial, false);
        CreateBox(
            "Exterior right lower facade", exterior,
            new Vector3((rightEdge + halfWidth) * 0.5f, bandHeight * 0.5f, facadeZ),
            new Vector3(halfWidth - rightEdge, bandHeight, 0.07f), lowerWallMaterial, false);
        CreateBox(
            "Exterior right upper facade", exterior,
            new Vector3((rightEdge + halfWidth) * 0.5f, (bandHeight + WallHeight) * 0.5f, facadeZ),
            new Vector3(halfWidth - rightEdge, WallHeight - bandHeight, 0.07f),
            exteriorWallMaterial, false);

        CreateBox(
            "Exterior door frame left", exterior,
            new Vector3(leftEdge + 0.045f, doorHeight * 0.5f, facadeZ - 0.055f),
            new Vector3(0.09f, doorHeight, 0.12f), trimMaterial, false);
        CreateBox(
            "Exterior door frame right", exterior,
            new Vector3(rightEdge - 0.045f, doorHeight * 0.5f, facadeZ - 0.055f),
            new Vector3(0.09f, doorHeight, 0.12f), trimMaterial, false);
        CreateBox(
            "Exterior door frame header", exterior,
            new Vector3(doorCenterX, doorHeight - 0.045f, facadeZ - 0.055f),
            new Vector3(doorWidth, 0.09f, 0.12f), trimMaterial, false);

        CreateBox(
            "Exterior yard", exterior, new Vector3(0f, -0.24f, -8.5f),
            new Vector3(16f, 0.42f, 8f), yardMaterial);
        CreateBox(
            "Entrance landing", exterior, new Vector3(doorCenterX, 0.02f, -5.05f),
            new Vector3(2.5f, 0.12f, 1.1f), pavingMaterial);
        CreateBox(
            "Entrance step upper", exterior, new Vector3(doorCenterX, -0.01f, -5.72f),
            new Vector3(2.35f, 0.1f, 0.38f), pavingMaterial);
        CreateBox(
            "Entrance step lower", exterior, new Vector3(doorCenterX, -0.08f, -6.08f),
            new Vector3(2.15f, 0.1f, 0.34f), pavingMaterial);
        CreateBox(
            "Entrance walkway", exterior, new Vector3(doorCenterX, -0.005f, -8.15f),
            new Vector3(1.85f, 0.07f, 3.9f), pavingMaterial);

        CreateBox(
            "Entrance canopy", exterior, new Vector3(doorCenterX, 2.48f, -5.02f),
            new Vector3(2.35f, 0.14f, 1.05f), doorMaterial, false);
        for (int support = -1; support <= 1; support += 2)
        {
            CreateBox(
                "Entrance canopy support", exterior,
                new Vector3(doorCenterX + support * 0.98f, 2.13f, -5.27f),
                new Vector3(0.075f, 0.62f, 0.075f), trimMaterial, false);
        }

        GameObject sign = CreateBox(
            "Science Lab exterior sign", exterior,
            new Vector3(doorCenterX, 2.27f, facadeZ - 0.13f),
            new Vector3(1.85f, 0.36f, 0.07f), signMaterial, false);
        GameObject signText = new GameObject("Science Lab sign text");
        signText.transform.SetParent(sign.transform, false);
        signText.transform.localPosition = new Vector3(0f, 0f, -0.51f);
        signText.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        signText.transform.localScale = new Vector3(-1f, 1f, 1f);
        TextMesh label = signText.AddComponent<TextMesh>();
        label.text = "SCIENCE LAB";
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontSize = 48;
        label.characterSize = 0.055f;
        label.color = Color.white;
        DepthTestedText depthTestedText = signText.AddComponent<DepthTestedText>();
        depthTestedText.Configure(Shader.Find("ResearchProject/DepthTestedText"));

        CreateBox(
            "Exterior light left", exterior, new Vector3(-5.05f, 2.05f, facadeZ - 0.08f),
            new Vector3(0.18f, 0.3f, 0.12f), hardwareMaterial, false);
        CreateBox(
            "Exterior light right", exterior, new Vector3(-3.22f, 2.05f, facadeZ - 0.08f),
            new Vector3(0.18f, 0.3f, 0.12f), hardwareMaterial, false);

        BuildPlanter(exterior, -5.55f, -5.15f);
        BuildPlanter(exterior, -2.75f, -5.15f);
    }

    private static void BuildPlanter(Transform parent, float x, float z)
    {
        CreateBox(
            "Entrance planter", parent, new Vector3(x, 0.2f, z),
            new Vector3(0.68f, 0.4f, 1.05f), planterMaterial);
        CreateBox(
            "Planter soil", parent, new Vector3(x, 0.415f, z),
            new Vector3(0.58f, 0.04f, 0.92f), equipmentMaterial, false);
        for (int plant = 0; plant < 3; plant++)
        {
            float plantZ = z - 0.3f + plant * 0.3f;
            CreateCylinder(
                "Planter stem", parent, new Vector3(x, 0.62f, plantZ),
                new Vector3(0.045f, 0.2f, 0.045f), leafMaterial, false);
            CreateSphere(
                "Planter foliage", parent, new Vector3(x, 0.76f, plantZ),
                new Vector3(0.3f, 0.32f, 0.3f), leafMaterial);
        }
    }

    private static void BuildLabBench(Transform parent, string name, float x, float z, bool hasSink)
    {
        float width = 1.8f;
        float length = 5.2f;
        float inward = x < 0f ? 1f : -1f;
        float frontX = x + inward * (width * 0.5f + 0.025f);

        CreateBox(
            name + " cabinet body", parent, new Vector3(x, 0.4f, z),
            new Vector3(width - 0.08f, 0.76f, length - 0.08f), cabinetMaterial);
        CreateBox(
            name + " worktop", parent, new Vector3(x, 0.84f, z),
            new Vector3(width, 0.12f, length), benchTopMaterial);

        for (int section = 0; section < 3; section++)
        {
            float sectionZ = z - 1.55f + section * 1.55f;
            for (int drawer = 0; drawer < 2; drawer++)
            {
                float drawerY = 0.27f + drawer * 0.31f;
                CreateBox(
                    name + " drawer " + section + "-" + drawer,
                    parent,
                    new Vector3(frontX, drawerY, sectionZ),
                    new Vector3(0.035f, 0.25f, 1.45f),
                    cabinetMaterial);
                CreateBox(
                    name + " drawer pull " + section + "-" + drawer,
                    parent,
                    new Vector3(frontX + inward * 0.03f, drawerY, sectionZ),
                    new Vector3(0.035f, 0.035f, 0.22f),
                    steelMaterial,
                    false);
            }
        }

        if (hasSink)
        {
            BuildSink(parent, x, z + 1.45f, inward);
        }
    }

    private static void BuildSink(Transform parent, float x, float z, float inward)
    {
        CreateBox(
            "Sink rim", parent, new Vector3(x, 0.91f, z),
            new Vector3(0.9f, 0.035f, 0.95f), equipmentMaterial, false);
        CreateBox(
            "Sink basin", parent, new Vector3(x, 0.935f, z),
            new Vector3(0.72f, 0.018f, 0.74f), steelMaterial, false);
        CreateCylinder(
            "Sink faucet", parent, new Vector3(x + inward * 0.23f, 1.13f, z + 0.35f),
            new Vector3(0.045f, 0.19f, 0.045f), steelMaterial, false);
        CreateBox(
            "Sink faucet spout", parent,
            new Vector3(x - inward * 0.02f, 1.29f, z + 0.35f),
            new Vector3(0.3f, 0.045f, 0.045f), steelMaterial, false);
    }

    private static void BuildStool(Transform parent, float x, float z)
    {
        CreateCylinder(
            "Lab stool seat", parent, new Vector3(x, 0.63f, z),
            new Vector3(0.56f, 0.07f, 0.56f), cabinetMaterial);
        CreateCylinder(
            "Lab stool post", parent, new Vector3(x, 0.34f, z),
            new Vector3(0.09f, 0.24f, 0.09f), steelMaterial, false);
        for (int leg = 0; leg < 4; leg++)
        {
            float angle = 45f + leg * 90f;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0.23f, 0f, 0f);
            CreateBox(
                "Lab stool leg", parent,
                new Vector3(x + offset.x, 0.16f, z + offset.z),
                new Vector3(0.055f, 0.32f, 0.055f), steelMaterial, false);
        }
    }

    private static void BuildGlassware(Transform parent, float x, float z)
    {
        CreateCylinder(
            "Graduated beaker", parent, new Vector3(x - 0.38f, 1.08f, z),
            new Vector3(0.24f, 0.16f, 0.24f), labGlassMaterial, false, false);
        CreateCylinder(
            "Blue solution", parent, new Vector3(x - 0.38f, 1.0f, z),
            new Vector3(0.19f, 0.07f, 0.19f), chemicalBlueMaterial, false, false);
        CreateSphere(
            "Round flask", parent, new Vector3(x + 0.12f, 1.12f, z - 0.08f),
            new Vector3(0.34f, 0.38f, 0.34f), labGlassMaterial, false);
        CreateCylinder(
            "Round flask neck", parent, new Vector3(x + 0.12f, 1.38f, z - 0.08f),
            new Vector3(0.1f, 0.12f, 0.1f), labGlassMaterial, false, false);
        CreateCylinder(
            "Amber sample bottle", parent, new Vector3(x + 0.55f, 1.08f, z + 0.12f),
            new Vector3(0.18f, 0.16f, 0.18f), labGlassMaterial, false, false);
        CreateCylinder(
            "Amber sample", parent, new Vector3(x + 0.55f, 1.02f, z + 0.12f),
            new Vector3(0.14f, 0.07f, 0.14f), chemicalAmberMaterial, false, false);
        CreateBox(
            "Bottle stopper", parent, new Vector3(x + 0.55f, 1.27f, z + 0.12f),
            new Vector3(0.12f, 0.06f, 0.12f), safetyRedMaterial, false, false);
    }

    private static void BuildMicroscope(Transform parent, float x, float z)
    {
        CreateBox(
            "Microscope base", parent, new Vector3(x, 0.98f, z),
            new Vector3(0.48f, 0.1f, 0.36f), equipmentMaterial, false);
        CreateBox(
            "Microscope stand", parent, new Vector3(x, 1.19f, z + 0.11f),
            new Vector3(0.09f, 0.38f, 0.1f), steelMaterial, false);
        CreateBox(
            "Microscope stage", parent, new Vector3(x, 1.2f, z - 0.08f),
            new Vector3(0.34f, 0.045f, 0.32f), equipmentMaterial, false);
        GameObject tube = CreateBox(
            "Microscope optical tube", parent, new Vector3(x, 1.43f, z - 0.03f),
            new Vector3(0.14f, 0.34f, 0.15f), steelMaterial, false);
        tube.transform.localRotation = Quaternion.Euler(16f, 0f, 0f);
        CreateCylinder(
            "Microscope eyepiece", parent, new Vector3(x, 1.62f, z + 0.01f),
            new Vector3(0.1f, 0.1f, 0.1f), equipmentMaterial, false);
        CreateCylinder(
            "Microscope objective", parent, new Vector3(x, 1.28f, z - 0.12f),
            new Vector3(0.075f, 0.09f, 0.075f), safetyRedMaterial, false);
        CreateBox(
            "Microscope slide", parent, new Vector3(x, 1.23f, z - 0.08f),
            new Vector3(0.12f, 0.015f, 0.22f), labGlassMaterial, false);
    }

    private static void BuildTestTubeRack(Transform parent, float x, float z)
    {
        CreateBox(
            "Test tube rack base", parent, new Vector3(x, 0.98f, z),
            new Vector3(0.68f, 0.08f, 0.42f), equipmentMaterial, false);
        CreateBox(
            "Test tube rack upper rail", parent, new Vector3(x, 1.18f, z),
            new Vector3(0.68f, 0.045f, 0.42f), steelMaterial, false);
        for (int tube = 0; tube < 5; tube++)
        {
            float tubeX = x - 0.24f + tube * 0.12f;
            CreateCylinder(
                "Test tube", parent, new Vector3(tubeX, 1.25f, z),
                new Vector3(0.065f, 0.17f, 0.065f), labGlassMaterial, false);
            CreateCylinder(
                "Test sample", parent, new Vector3(tubeX, 1.13f, z),
                new Vector3(0.048f, 0.07f, 0.048f),
                tube % 2 == 0 ? chemicalBlueMaterial : chemicalAmberMaterial,
                false);
        }
    }

    private static void BuildBackStorage(Transform parent)
    {
        CreateBox(
            "Back supply cabinet", parent, new Vector3(0f, 0.43f, 4.05f),
            new Vector3(2.1f, 0.82f, 0.58f), cabinetMaterial);
        CreateBox(
            "Back supply cabinet top", parent, new Vector3(0f, 0.87f, 3.98f),
            new Vector3(2.25f, 0.08f, 0.72f), benchTopMaterial, false);
        for (int door = 0; door < 2; door++)
        {
            float doorX = door == 0 ? -0.52f : 0.52f;
            CreateBox(
                "Supply cabinet door", parent, new Vector3(doorX, 0.44f, 3.744f),
                new Vector3(0.98f, 0.68f, 0.035f), cabinetMaterial, false);
            CreateCylinder(
                "Supply cabinet knob", parent,
                new Vector3(doorX + (door == 0 ? 0.36f : -0.36f), 0.44f, 3.71f),
                new Vector3(0.045f, 0.035f, 0.045f), steelMaterial, false);
        }
        for (int bottle = 0; bottle < 4; bottle++)
        {
            float bottleX = -0.72f + bottle * 0.48f;
            CreateCylinder(
                "Supply bottle", parent, new Vector3(bottleX, 1.02f, 3.96f),
                new Vector3(0.16f, 0.14f, 0.16f), labGlassMaterial, false);
            CreateBox(
                "Supply bottle cap", parent, new Vector3(bottleX, 1.21f, 3.96f),
                new Vector3(0.1f, 0.07f, 0.1f),
                bottle % 2 == 0 ? chemicalBlueMaterial : chemicalAmberMaterial,
                false);
        }
    }

    private static void BuildSafetyStation(Transform parent)
    {
        CreateCylinder(
            "Fire extinguisher", parent, new Vector3(5.25f, 0.45f, -2.3f),
            new Vector3(0.22f, 0.38f, 0.22f), safetyRedMaterial);
        CreateBox(
            "Extinguisher instruction label", parent, new Vector3(5.025f, 0.48f, -2.3f),
            new Vector3(0.012f, 0.15f, 0.13f), trimMaterial, false);
        CreateCylinder(
            "Extinguisher valve", parent, new Vector3(5.25f, 0.91f, -2.3f),
            new Vector3(0.07f, 0.06f, 0.07f), steelMaterial, false);
        CreateCylinder(
            "Extinguisher carry handle", parent, new Vector3(5.25f, 1.015f, -2.3f),
            new Vector3(0.025f, 0.07f, 0.025f), equipmentMaterial, false,
            new Vector3(0f, 0f, 90f));
        CreateCylinder(
            "Extinguisher nozzle", parent, new Vector3(5.12f, 0.98f, -2.3f),
            new Vector3(0.025f, 0.08f, 0.025f), equipmentMaterial, false,
            new Vector3(0f, 0f, 90f));
        CreateCylinder(
            "Extinguisher hose", parent, new Vector3(5.47f, 0.58f, -2.3f),
            new Vector3(0.025f, 0.28f, 0.025f), equipmentMaterial, false);
        CreateCylinder(
            "Extinguisher gauge rim", parent, new Vector3(5.005f, 0.78f, -2.3f),
            new Vector3(0.075f, 0.035f, 0.075f), steelMaterial, false,
            new Vector3(0f, 0f, 90f));
        CreateCylinder(
            "Extinguisher gauge face", parent, new Vector3(4.965f, 0.78f, -2.3f),
            new Vector3(0.056f, 0.015f, 0.056f), trimMaterial, false,
            new Vector3(0f, 0f, 90f));
        CreateBox(
            "Extinguisher gauge needle", parent, new Vector3(4.946f, 0.78f, -2.3f),
            new Vector3(0.008f, 0.008f, 0.035f), safetyRedMaterial, false);
    }

    private static void BuildChemicalStorage(Transform parent, float x, float z)
    {
        CreateBox(
            "Chemical storage cabinet", parent, new Vector3(x, 0.8f, z),
            new Vector3(1.15f, 1.55f, 0.52f), cabinetMaterial);
        CreateBox(
            "Chemical storage cabinet door", parent, new Vector3(x - 0.28f, 0.8f, z + 0.265f),
            new Vector3(0.46f, 1.3f, 0.04f), steelMaterial, false);
        CreateBox(
            "Chemical storage cabinet door 2", parent, new Vector3(x + 0.28f, 0.8f, z + 0.265f),
            new Vector3(0.46f, 1.3f, 0.04f), steelMaterial, false);
        for (int i = 0; i < 4; i++)
        {
            float bottleX = x - 0.36f + i * 0.24f;
            CreateCylinder(
                "Storage bottle", parent, new Vector3(bottleX, 1.4f, z - 0.03f),
                new Vector3(0.1f, 0.2f, 0.1f), i % 2 == 0 ? chemicalBlueMaterial : chemicalAmberMaterial, false);
            CreateBox(
                "Storage bottle cap", parent, new Vector3(bottleX, 1.58f, z - 0.03f),
                new Vector3(0.06f, 0.05f, 0.06f), steelMaterial, false);
        }
    }

    private static void BuildDryingRack(Transform parent, float x, float z)
    {
        CreateBox(
            "Drying rack base", parent, new Vector3(x, 0.72f, z),
            new Vector3(0.88f, 0.08f, 0.42f), steelMaterial, false);
        for (int side = -1; side <= 1; side += 2)
        {
            CreateCylinder(
                "Drying rack leg", parent, new Vector3(x + side * 0.26f, 0.38f, z),
                new Vector3(0.06f, 0.72f, 0.06f), steelMaterial, false);
        }
        for (int tube = 0; tube < 5; tube++)
        {
            float offset = -0.3f + tube * 0.15f;
            CreateCylinder(
                "Drying tube", parent, new Vector3(x + offset, 1.15f, z),
                new Vector3(0.05f, 0.4f, 0.05f), labGlassMaterial, false);
        }
    }

    private static void BuildWallCabinet(Transform parent, float x, float z)
    {
        CreateBox(
            "Wall cabinet body", parent, new Vector3(x, 1.55f, z),
            new Vector3(0.8f, 1.1f, 0.42f), cabinetMaterial);
        CreateBox(
            "Wall cabinet door", parent, new Vector3(x - 0.18f, 1.55f, z + 0.22f),
            new Vector3(0.3f, 0.86f, 0.04f), steelMaterial, false);
        CreateBox(
            "Wall cabinet door 2", parent, new Vector3(x + 0.18f, 1.55f, z + 0.22f),
            new Vector3(0.3f, 0.86f, 0.04f), steelMaterial, false);
        CreateCylinder(
            "Wall cabinet handle", parent, new Vector3(x + 0.18f, 1.55f, z + 0.27f),
            new Vector3(0.04f, 0.08f, 0.04f), hardwareMaterial, false);
    }

    private static void BuildSafetyNoticeBoard(Transform parent, float x, float z)
    {
        CreateBox(
            "Safety notice board", parent, new Vector3(x, 1.65f, z),
            new Vector3(0.08f, 0.9f, 1.15f), trimMaterial, false);
        CreateBox(
            "Safety notice panel", parent, new Vector3(x - 0.02f, 1.65f, z),
            new Vector3(0.04f, 0.75f, 0.98f), titleBoardMaterial, false);
        CreateBox(
            "Safety badge cross", parent, new Vector3(x - 0.02f, 1.78f, z + 0.1f),
            new Vector3(0.05f, 0.3f, 0.12f), safetyRedMaterial, false);
        CreateBox(
            "Safety badge cross horizontal", parent, new Vector3(x - 0.02f, 1.78f, z + 0.1f),
            new Vector3(0.15f, 0.05f, 0.12f), safetyRedMaterial, false);
    }

    private static GameObject CreateCylinder(
        string name,
        Transform parent,
        Vector3 localPosition,
        Vector3 localScale,
        Material material,
        bool keepCollider = true,
        Vector3 localEulerAngles = default(Vector3))
    {
        return CreateCylinder(name, parent, localPosition, localScale, material, keepCollider, false, localEulerAngles);
    }

    private static GameObject CreateCylinder(
        string name,
        Transform parent,
        Vector3 localPosition,
        Vector3 localScale,
        Material material,
        bool keepCollider,
        bool grabbable)
    {
        return CreateCylinder(name, parent, localPosition, localScale, material, keepCollider, grabbable, default(Vector3));
    }

    private static GameObject CreateCylinder(
        string name,
        Transform parent,
        Vector3 localPosition,
        Vector3 localScale,
        Material material,
        bool keepCollider,
        bool grabbable,
        Vector3 localEulerAngles)
    {
        GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        cylinder.transform.SetParent(parent, false);
        cylinder.transform.localPosition = localPosition;
        cylinder.transform.localScale = localScale;
        cylinder.transform.localEulerAngles = localEulerAngles;
        cylinder.GetComponent<MeshRenderer>().sharedMaterial = material;
        bool makeGrabbable = ShouldBeGrabbable(name, grabbable);
        if (!keepCollider && !makeGrabbable)
        {
            Object.DestroyImmediate(cylinder.GetComponent<CapsuleCollider>());
        }

        if (makeGrabbable && cylinder.GetComponent<QuestGrabbable>() == null)
        {
            cylinder.AddComponent<QuestGrabbable>();
        }

        return cylinder;
    }

    private static GameObject CreateSphere(
        string name,
        Transform parent,
        Vector3 localPosition,
        Vector3 localScale,
        Material material,
        bool grabbable = false)
    {
        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = name;
        sphere.transform.SetParent(parent, false);
        sphere.transform.localPosition = localPosition;
        sphere.transform.localScale = localScale;
        sphere.GetComponent<MeshRenderer>().sharedMaterial = material;
        bool makeGrabbable = ShouldBeGrabbable(name, grabbable);
        if (!makeGrabbable)
        {
            Object.DestroyImmediate(sphere.GetComponent<SphereCollider>());
        }
        else if (sphere.GetComponent<QuestGrabbable>() == null)
        {
            sphere.AddComponent<QuestGrabbable>();
        }
        return sphere;
    }

    private static void BuildFloor(Transform room)
    {
        CreateBox(
            "Floor",
            room,
            new Vector3(0f, -0.1f, 0f),
            new Vector3(RoomWidth + 0.4f, 0.2f, RoomDepth + 0.4f),
            floorMaterial);
    }

    private static void BuildSideWalls(Transform room)
    {
        float halfWidth = RoomWidth * 0.5f;
        float bandHeight = 1.05f;

        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * halfWidth;
            CreateBox(
                side < 0 ? "Left lower wall" : "Right lower wall",
                room,
                new Vector3(x, bandHeight * 0.5f, 0f),
                new Vector3(WallThickness, bandHeight, RoomDepth),
                lowerWallMaterial);
            CreateBox(
                side < 0 ? "Left upper wall" : "Right upper wall",
                room,
                new Vector3(x, (WallHeight + bandHeight) * 0.5f, 0f),
                new Vector3(WallThickness, WallHeight - bandHeight, RoomDepth),
                upperWallMaterial);
        }
    }

    private static void BuildFrontWall(Transform room)
    {
        float halfWidth = RoomWidth * 0.5f;
        float frontZ = -RoomDepth * 0.5f;
        float doorWidth = 1.1f;
        float doorHeight = 2.15f;
        float doorCenterX = -4.15f;
        float leftEdge = doorCenterX - doorWidth * 0.5f;
        float rightEdge = doorCenterX + doorWidth * 0.5f;

        AddBandWallSegment(
            "Front left wall",
            room,
            (-halfWidth + leftEdge) * 0.5f,
            leftEdge + halfWidth,
            frontZ);
        AddBandWallSegment(
            "Front right wall",
            room,
            (rightEdge + halfWidth) * 0.5f,
            halfWidth - rightEdge,
            frontZ);
        CreateBox(
            "Front wall above door",
            room,
            new Vector3(doorCenterX, (doorHeight + WallHeight) * 0.5f, frontZ),
            new Vector3(doorWidth, WallHeight - doorHeight, WallThickness),
            upperWallMaterial);

        BuildDoor(room, doorCenterX, frontZ, doorWidth, doorHeight);
    }

    private static void AddBandWallSegment(
        string name,
        Transform room,
        float centerX,
        float width,
        float z)
    {
        float bandHeight = 1.05f;
        CreateBox(
            name + " lower",
            room,
            new Vector3(centerX, bandHeight * 0.5f, z),
            new Vector3(width, bandHeight, WallThickness),
            lowerWallMaterial);
        CreateBox(
            name + " upper",
            room,
            new Vector3(centerX, (WallHeight + bandHeight) * 0.5f, z),
            new Vector3(width, WallHeight - bandHeight, WallThickness),
            upperWallMaterial);
    }

    private static void BuildDoor(
        Transform room,
        float centerX,
        float frontZ,
        float width,
        float height)
    {
        float frameThickness = 0.08f;
        float leftEdge = centerX - width * 0.5f;
        float insideZ = frontZ + WallThickness * 0.5f;

        CreateBox(
            "Door frame left",
            room,
            new Vector3(leftEdge + frameThickness * 0.5f, height * 0.5f, insideZ),
            new Vector3(frameThickness, height, 0.12f),
            trimMaterial,
            false);
        CreateBox(
            "Door frame right",
            room,
            new Vector3(leftEdge + width - frameThickness * 0.5f, height * 0.5f, insideZ),
            new Vector3(frameThickness, height, 0.12f),
            trimMaterial,
            false);
        CreateBox(
            "Door frame header",
            room,
            new Vector3(centerX, height - frameThickness * 0.5f, insideZ),
            new Vector3(width, frameThickness, 0.12f),
            trimMaterial,
            false);

        GameObject hinge = new GameObject("Door - click to open");
        hinge.transform.SetParent(room, false);
        hinge.transform.localPosition = new Vector3(leftEdge, 0f, insideZ);
        BoxCollider collider = hinge.AddComponent<BoxCollider>();
        collider.center = new Vector3(width * 0.5f, height * 0.5f, 0f);
        collider.size = new Vector3(width, height, 0.12f);
        hinge.AddComponent<OperablePanel>().Configure(-100f, 0.75f, true);

        CreateBox(
            "Door leaf",
            hinge.transform,
            new Vector3(width * 0.5f, height * 0.5f, 0f),
            new Vector3(width - 0.06f, height - 0.06f, 0.07f),
            doorMaterial,
            false);
        CreateBox(
            "Upper door panel",
            hinge.transform,
            new Vector3(width * 0.5f, height * 0.69f, 0.041f),
            new Vector3(width * 0.64f, height * 0.32f, 0.012f),
            doorInsetMaterial,
            false);
        CreateBox(
            "Lower door panel",
            hinge.transform,
            new Vector3(width * 0.5f, height * 0.28f, 0.041f),
            new Vector3(width * 0.64f, height * 0.36f, 0.012f),
            doorInsetMaterial,
            false);
        CreateBox(
            "Door handle",
            hinge.transform,
            new Vector3(width - 0.15f, 1.0f, 0.055f),
            new Vector3(0.06f, 0.12f, 0.06f),
            hardwareMaterial,
            false);
    }

    private static void BuildBackWall(Transform room)
    {
        float halfWidth = RoomWidth * 0.5f;
        float backZ = RoomDepth * 0.5f;
        float sillHeight = 1.05f;
        float windowHeight = 1.25f;
        float windowWidth = 1.8f;
        float windowTop = sillHeight + windowHeight;
        float[] windowCenters = { -2.15f, 2.15f };

        CreateBox(
            "Back wall sill section",
            room,
            new Vector3(0f, sillHeight * 0.5f, backZ),
            new Vector3(RoomWidth, sillHeight, WallThickness),
            lowerWallMaterial);
        CreateBox(
            "Back wall header section",
            room,
            new Vector3(0f, (windowTop + WallHeight) * 0.5f, backZ),
            new Vector3(RoomWidth, WallHeight - windowTop, WallThickness),
            upperWallMaterial);

        float previousRightEdge = -halfWidth;
        for (int index = 0; index < windowCenters.Length; index++)
        {
            float leftEdge = windowCenters[index] - windowWidth * 0.5f;
            float rightEdge = windowCenters[index] + windowWidth * 0.5f;
            float sideWallHeight = windowTop - sillHeight;

            CreateBox(
                "Back wall between openings " + index,
                room,
                new Vector3(
                    (previousRightEdge + leftEdge) * 0.5f,
                    sillHeight + sideWallHeight * 0.5f,
                    backZ),
                new Vector3(leftEdge - previousRightEdge, sideWallHeight, WallThickness),
                upperWallMaterial);
            BuildWindow(room, windowCenters[index], backZ, windowWidth, sillHeight, windowHeight, index + 1);
            previousRightEdge = rightEdge;
        }

        float finalSideWallHeight = windowTop - sillHeight;
        CreateBox(
            "Back wall right end",
            room,
            new Vector3((previousRightEdge + halfWidth) * 0.5f, sillHeight + finalSideWallHeight * 0.5f, backZ),
            new Vector3(halfWidth - previousRightEdge, finalSideWallHeight, WallThickness),
            upperWallMaterial);
    }

    private static void BuildWindow(
        Transform room,
        float centerX,
        float backZ,
        float width,
        float sillHeight,
        float height,
        int windowNumber)
    {
        float frameThickness = 0.08f;
        float centerY = sillHeight + height * 0.5f;
        float insideZ = backZ - WallThickness * 0.5f;

        CreateBox(
            "Window " + windowNumber + " fixed left frame",
            room,
            new Vector3(centerX - width * 0.5f + frameThickness * 0.5f, centerY, insideZ),
            new Vector3(frameThickness, height, 0.12f),
            trimMaterial,
            false);
        CreateBox(
            "Window " + windowNumber + " fixed right frame",
            room,
            new Vector3(centerX + width * 0.5f - frameThickness * 0.5f, centerY, insideZ),
            new Vector3(frameThickness, height, 0.12f),
            trimMaterial,
            false);
        CreateBox(
            "Window " + windowNumber + " sill",
            room,
            new Vector3(centerX, sillHeight + frameThickness * 0.5f, insideZ),
            new Vector3(width, frameThickness, 0.12f),
            trimMaterial,
            false);
        CreateBox(
            "Window " + windowNumber + " top frame",
            room,
            new Vector3(centerX, sillHeight + height - frameThickness * 0.5f, insideZ),
            new Vector3(width, frameThickness, 0.12f),
            trimMaterial,
            false);

        float sashWidth = width - frameThickness * 2f;
        float sashHeight = height - frameThickness * 2f;
        GameObject hinge = new GameObject("Window " + windowNumber + " - click to open");
        hinge.transform.SetParent(room, false);
        hinge.transform.localPosition = new Vector3(
            centerX - width * 0.5f + frameThickness,
            sillHeight + frameThickness,
            insideZ - 0.025f);
        BoxCollider collider = hinge.AddComponent<BoxCollider>();
        collider.center = new Vector3(sashWidth * 0.5f, sashHeight * 0.5f, 0f);
        collider.size = new Vector3(sashWidth, sashHeight, 0.08f);
        hinge.AddComponent<OperablePanel>().Configure(72f, 0.65f);

        CreateBox(
            "Window " + windowNumber + " glass",
            hinge.transform,
            new Vector3(sashWidth * 0.5f, sashHeight * 0.5f, 0f),
            new Vector3(sashWidth - 0.1f, sashHeight - 0.1f, 0.025f),
            glassMaterial,
            false);
        CreateBox(
            "Window " + windowNumber + " sash left",
            hinge.transform,
            new Vector3(frameThickness * 0.5f, sashHeight * 0.5f, 0.015f),
            new Vector3(frameThickness, sashHeight, 0.06f),
            trimMaterial,
            false);
        CreateBox(
            "Window " + windowNumber + " sash right",
            hinge.transform,
            new Vector3(sashWidth - frameThickness * 0.5f, sashHeight * 0.5f, 0.015f),
            new Vector3(frameThickness, sashHeight, 0.06f),
            trimMaterial,
            false);
        CreateBox(
            "Window " + windowNumber + " sash bottom",
            hinge.transform,
            new Vector3(sashWidth * 0.5f, frameThickness * 0.5f, 0.015f),
            new Vector3(sashWidth - frameThickness * 2f, frameThickness, 0.06f),
            trimMaterial,
            false);
        CreateBox(
            "Window " + windowNumber + " sash top",
            hinge.transform,
            new Vector3(sashWidth * 0.5f, sashHeight - frameThickness * 0.5f, 0.015f),
            new Vector3(sashWidth - frameThickness * 2f, frameThickness, 0.06f),
            trimMaterial,
            false);
        CreateBox(
            "Window " + windowNumber + " latch",
            hinge.transform,
            new Vector3(sashWidth - frameThickness * 0.5f, sashHeight * 0.5f, 0.055f),
            new Vector3(0.045f, 0.11f, 0.04f),
            hardwareMaterial,
            false);
    }

    private static void PositionSceneCamera(
        Vector3 originPosition,
        Vector3 forwardDirection,
        bool buildPlayerCharacter)
    {
        Camera sceneCamera = Camera.main;
        if (sceneCamera == null)
        {
            return;
        }

        GameObject xrOriginObject = new GameObject("XR Origin");
    xrOriginObject.transform.position = originPosition;
    xrOriginObject.transform.rotation = Quaternion.LookRotation(forwardDirection);

        GameObject cameraOffset = new GameObject("Camera Offset");
        cameraOffset.transform.SetParent(xrOriginObject.transform, false);
        sceneCamera.transform.SetParent(cameraOffset.transform, false);
        sceneCamera.transform.localPosition = Vector3.zero;
        sceneCamera.transform.localRotation = Quaternion.identity;
        sceneCamera.fieldOfView = 72f;

        XROrigin xrOrigin = xrOriginObject.AddComponent<XROrigin>();
        xrOrigin.Camera = sceneCamera;
        xrOrigin.CameraFloorOffsetObject = cameraOffset;
        xrOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;

        TrackedPoseDriver poseDriver = sceneCamera.gameObject.AddComponent<TrackedPoseDriver>();
        poseDriver.SetPoseSource(
            TrackedPoseDriver.DeviceType.GenericXRDevice,
            TrackedPoseDriver.TrackedPose.Center);
        poseDriver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        poseDriver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;

        if (buildPlayerCharacter)
        {
            BuildPlayerCharacter(xrOriginObject.transform, sceneCamera, cameraOffset.transform);
        }

        Light[] sceneLights = Object.FindObjectsOfType<Light>();
        if (sceneLights.Length > 0)
        {
            sceneLights[0].transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sceneLights[0].intensity = 1.15f;
        }
    }

    private static void CreateTitleScene()
    {
        Scene titleScene = EditorSceneManager.NewScene(
            NewSceneSetup.DefaultGameObjects,
            NewSceneMode.Single);
        PositionSceneCamera(Vector3.zero, Vector3.forward, false);
        GameObject titleScreen = BuildTitleScreen();

        EditorSceneManager.MarkSceneDirty(titleScene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(titleScene, TitleScenePath))
        {
            Debug.LogError("Could not save the Title scene.");
            return;
        }

        AddSceneToBuildSettings(TitleScenePath, true);
        Selection.activeGameObject = titleScreen;
    }

    private static GameObject BuildTitleScreen()
    {
        GameObject titleScreen = new GameObject("Title Screen");
        CreateBox(
            "Title board",
            titleScreen.transform,
            new Vector3(0f, 1.65f, 2.45f),
            new Vector3(2.4f, 1.5f, 0.12f),
            titleBoardMaterial,
            false);

        GameObject canvasObject = new GameObject(
            "Title Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        RectTransform canvasTransform = canvasObject.GetComponent<RectTransform>();
        canvasTransform.SetParent(titleScreen.transform, false);
        canvasTransform.localPosition = new Vector3(0f, 1.65f, 2.15f);
        canvasTransform.localScale = Vector3.one * 0.0015f;
        canvasTransform.sizeDelta = new Vector2(1600f, 1000f);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        canvasObject.AddComponent<GraphicRaycaster>();

        CreateTitleLabel(
            canvasTransform, "SCIENCE LAB", new Vector2(0f, 250f),
            new Vector2(1450f, 180f), 112, FontStyle.Bold, Color.white);
        CreateTitleLabel(
            canvasTransform, "VIRTUAL CHEMISTRY CLASSROOM", new Vector2(0f, 95f),
            new Vector2(1450f, 100f), 44, FontStyle.Normal, new Color32(185, 214, 203, 255));
        CreateTitleLabel(
            canvasTransform, "START", new Vector2(0f, -175f),
            new Vector2(620f, 150f), 68, FontStyle.Bold, Color.white);
        CreateTitleLabel(
            canvasTransform, "LEFT STICK: MOVE    RIGHT STICK: TURN", new Vector2(0f, -365f),
            new Vector2(1450f, 80f), 30, FontStyle.Normal, new Color32(226, 232, 221, 255));
        CreateTitleLabel(
            canvasTransform, "PRESS A/X OR A TRIGGER TO START", new Vector2(0f, -435f),
            new Vector2(1450f, 70f), 26, FontStyle.Normal, new Color32(226, 232, 221, 255));

        GameObject startButton = GameObject.CreatePrimitive(PrimitiveType.Cube);
        startButton.name = "Start Button";
        startButton.transform.SetParent(titleScreen.transform, false);
        startButton.transform.localPosition = new Vector3(0f, 1.3875f, 2.29f);
        startButton.transform.localScale = new Vector3(0.98f, 0.25f, 0.1f);
        startButton.GetComponent<MeshRenderer>().sharedMaterial = titleButtonMaterial;
        startButton.AddComponent<QuestTitleStartButton>();
        return titleScreen;
    }

    private static void CreateTitleLabel(
        Transform canvas,
        string labelText,
        Vector2 anchoredPosition,
        Vector2 size,
        int fontSize,
        FontStyle fontStyle,
        Color color)
    {
        GameObject labelObject = new GameObject(
            labelText,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        RectTransform labelTransform = labelObject.GetComponent<RectTransform>();
        labelTransform.SetParent(canvas, false);
        labelTransform.anchorMin = new Vector2(0.5f, 0.5f);
        labelTransform.anchorMax = new Vector2(0.5f, 0.5f);
        labelTransform.anchoredPosition = anchoredPosition;
        labelTransform.sizeDelta = size;

        Text label = labelObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.text = labelText;
        label.fontSize = fontSize;
        label.fontStyle = fontStyle;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
    }

    private static void BuildHumanModel(Transform parent, float x, float z)
    {
        GameObject figure = new GameObject("Human Model");
        figure.transform.SetParent(parent, false);
        figure.transform.localPosition = new Vector3(x, 0f, z);

        CreateAvatarCapsule(
            "Human neck", figure.transform, new Vector3(0f, 1.57f, 0f),
            new Vector3(0.12f, 0.12f, 0.12f), humanSkinMaterial);

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Human head";
        head.transform.SetParent(figure.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.9f, 0f);
        head.transform.localScale = new Vector3(0.22f, 0.24f, 0.22f);
        head.GetComponent<MeshRenderer>().sharedMaterial = humanSkinMaterial;
        Object.DestroyImmediate(head.GetComponent<SphereCollider>());

        GameObject hair = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hair.transform.localScale = new Vector3(0.23f, 0.12f, 0.23f);
        hair.GetComponent<MeshRenderer>().sharedMaterial = humanHairMaterial;
        Object.DestroyImmediate(hair.GetComponent<SphereCollider>());

        CreateAvatarCapsule(
            "Human chest", figure.transform, new Vector3(0f, 1.2f, 0f),
            new Vector3(0.42f, 0.54f, 0.24f), avatarCoatMaterial);
        CreateAvatarCapsule(
            "Human abdomen", figure.transform, new Vector3(0f, 0.82f, 0f),
            new Vector3(0.3f, 0.28f, 0.18f), avatarCoatMaterial);
        CreateAvatarCapsule(
            "Human pelvis", figure.transform, new Vector3(0f, 0.6f, 0f),
            new Vector3(0.26f, 0.18f, 0.16f), avatarTrouserMaterial);

        CreateAvatarCapsule(
            "Human left upper arm", figure.transform, new Vector3(-0.28f, 1.2f, 0f),
            new Vector3(0.11f, 0.42f, 0.11f), avatarCoatMaterial);
        CreateAvatarCapsule(
            "Human right upper arm", figure.transform, new Vector3(0.28f, 1.2f, 0f),
            new Vector3(0.11f, 0.42f, 0.11f), avatarCoatMaterial);
        CreateAvatarCapsule(
            "Human left forearm", figure.transform, new Vector3(-0.42f, 0.95f, 0f),
            new Vector3(0.1f, 0.35f, 0.1f), avatarCoatMaterial);
        CreateAvatarCapsule(
            "Human right forearm", figure.transform, new Vector3(0.42f, 0.95f, 0f),
            new Vector3(0.1f, 0.35f, 0.1f), avatarCoatMaterial);

        CreateAvatarCapsule(
            "Human left upper leg", figure.transform, new Vector3(-0.12f, 0.24f, 0f),
            new Vector3(0.13f, 0.46f, 0.13f), avatarTrouserMaterial);
        CreateAvatarCapsule(
            "Human right upper leg", figure.transform, new Vector3(0.12f, 0.24f, 0f),
            new Vector3(0.13f, 0.46f, 0.13f), avatarTrouserMaterial);
        CreateAvatarCapsule(
            "Human left lower leg", figure.transform, new Vector3(-0.12f, -0.28f, 0.05f),
            new Vector3(0.12f, 0.42f, 0.12f), avatarTrouserMaterial);
        CreateAvatarCapsule(
            "Human right lower leg", figure.transform, new Vector3(0.12f, -0.28f, 0.05f),
            new Vector3(0.12f, 0.42f, 0.12f), avatarTrouserMaterial);

        CreateBox(
            "Human left shoe", figure.transform, new Vector3(-0.12f, -0.67f, 0.14f),
            new Vector3(0.19f, 0.12f, 0.3f), avatarControllerMaterial, false);
        CreateBox(
            "Human right shoe", figure.transform, new Vector3(0.12f, -0.67f, 0.14f),
            new Vector3(0.19f, 0.12f, 0.3f), avatarControllerMaterial, false);

        CreateBox(
            "Human left hand", figure.transform, new Vector3(-0.52f, 0.72f, 0.04f),
            new Vector3(0.12f, 0.12f, 0.12f), humanSkinMaterial, false);
        CreateBox(
            "Human right hand", figure.transform, new Vector3(0.52f, 0.72f, 0.04f),
            new Vector3(0.12f, 0.12f, 0.12f), humanSkinMaterial, false);

        GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
        nose.name = "Human nose";
        nose.transform.SetParent(figure.transform, false);
        nose.transform.localPosition = new Vector3(0f, 1.87f, 0.13f);
        nose.transform.localScale = new Vector3(0.04f, 0.06f, 0.04f);
        nose.GetComponent<MeshRenderer>().sharedMaterial = humanSkinMaterial;
        Object.DestroyImmediate(nose.GetComponent<BoxCollider>());
    }

    private static void BuildPlayerCharacter(
        Transform xrOrigin,
        Camera sceneCamera,
        Transform cameraOffset)
    {
        CharacterController characterController = xrOrigin.gameObject.AddComponent<CharacterController>();
        characterController.height = 1.7f;
        characterController.radius = 0.24f;
        characterController.center = new Vector3(0f, 0.85f, 0f);
        characterController.stepOffset = 0.25f;
        characterController.skinWidth = 0.04f;

        CreatePlayerCylinder(xrOrigin, characterController);
        GameObject avatar = new GameObject("Tracked Hands");
        avatar.transform.SetParent(xrOrigin, false);

        Transform leftHand = CreateAvatarHand(avatar.transform, "Left tracked hand");
        Transform rightHand = CreateAvatarHand(avatar.transform, "Right tracked hand");

        xrOrigin.gameObject.AddComponent<QuestPlayerController>().Configure(
            sceneCamera,
            cameraOffset,
            leftHand,
            rightHand,
            null,
            null,
            null,
            null);
    }

    private static Transform CreateAvatarHand(Transform parent, string name)
    {
        GameObject hand = new GameObject(name);
        hand.transform.SetParent(parent, false);

        GameObject glove = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        glove.name = "Gloved hand";
        glove.transform.SetParent(hand.transform, false);
        glove.transform.localScale = new Vector3(0.13f, 0.085f, 0.16f);
        glove.GetComponent<MeshRenderer>().sharedMaterial = avatarGloveMaterial;
        Object.DestroyImmediate(glove.GetComponent<SphereCollider>());

        CreateBox(
            "Controller grip", hand.transform, new Vector3(0f, -0.065f, -0.045f),
            new Vector3(0.055f, 0.1f, 0.055f), avatarControllerMaterial, false);
        CreateBox(
            "Controller body", hand.transform, new Vector3(0f, -0.01f, 0.035f),
            new Vector3(0.085f, 0.055f, 0.095f), avatarControllerMaterial, false);
        return hand.transform;
    }

    private static Transform CreateAvatarCapsule(
        string name,
        Transform parent,
        Vector3 localPosition,
        Vector3 localScale,
        Material material)
    {
        GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        capsule.name = name;
        capsule.transform.SetParent(parent, false);
        capsule.transform.localPosition = localPosition;
        capsule.transform.localScale = localScale;
        capsule.GetComponent<MeshRenderer>().sharedMaterial = material;
        Object.DestroyImmediate(capsule.GetComponent<CapsuleCollider>());
        return capsule.transform;
    }

    private static void CreatePlayerCylinder(
        Transform xrOrigin,
        CharacterController characterController)
    {
        GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = "Player Cylinder";
        cylinder.transform.SetParent(xrOrigin, false);
        cylinder.transform.localPosition = new Vector3(
            0f,
            characterController.height * 0.5f,
            0f);
        cylinder.transform.localScale = new Vector3(
            characterController.radius * 2f,
            characterController.height * 0.5f,
            characterController.radius * 2f);
        cylinder.GetComponent<MeshRenderer>().sharedMaterial = avatarCoatMaterial;
        Object.DestroyImmediate(cylinder.GetComponent<CapsuleCollider>());
    }

    private static void AddSceneToBuildSettings(string scenePath, bool addFirst = false)
    {
        EditorBuildSettingsScene[] existingScenes = EditorBuildSettings.scenes;
        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>();

        foreach (EditorBuildSettingsScene existingScene in existingScenes)
        {
            if (existingScene.path != scenePath)
            {
                buildScenes.Add(existingScene);
            }
        }

        EditorBuildSettingsScene sceneToAdd = new EditorBuildSettingsScene(scenePath, true);
        if (addFirst)
        {
            buildScenes.Insert(0, sceneToAdd);
        }
        else
        {
            buildScenes.Add(sceneToAdd);
        }

        EditorBuildSettings.scenes = buildScenes.ToArray();
    }

    private static GameObject CreateBox(
        string name,
        Transform parent,
        Vector3 localPosition,
        Vector3 localScale,
        Material material,
        bool keepCollider = true,
        bool grabbable = false)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = localPosition;
        box.transform.localScale = localScale;
        box.GetComponent<MeshRenderer>().sharedMaterial = material;

        bool makeGrabbable = ShouldBeGrabbable(name, grabbable);
        if (!keepCollider && !makeGrabbable)
        {
            Object.DestroyImmediate(box.GetComponent<BoxCollider>());
        }

        if (makeGrabbable && box.GetComponent<QuestGrabbable>() == null)
        {
            box.AddComponent<QuestGrabbable>();
        }

        return box;
    }

    private static bool ShouldBeGrabbable(string name, bool requested)
    {
        if (!requested)
        {
            return false;
        }

        string lowerName = name.ToLowerInvariant();
        if (lowerName.Contains("floor") || lowerName.Contains("wall") || lowerName.Contains("frame") ||
            lowerName.Contains("trim") || lowerName.Contains("exterior") || lowerName.Contains("title") ||
            lowerName.Contains("canvas") || lowerName.Contains("screen") || lowerName.Contains("sign"))
        {
            return false;
        }

        return true;
    }

    private static Material GetOrCreateMaterial(string materialName, Color color, bool transparent = false)
    {
        string materialPath = MaterialFolder + "/" + materialName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            Shader standardShader = Shader.Find("Standard");
            if (standardShader == null)
            {
                throw new System.InvalidOperationException("The built-in Standard shader is unavailable.");
            }

            material = new Material(standardShader);
            material.name = materialName;
            AssetDatabase.CreateAsset(material, materialPath);
        }

        material.color = color;
        if (transparent)
        {
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        else
        {
            material.SetFloat("_Mode", 0f);
            material.SetInt("_SrcBlend", (int)BlendMode.One);
            material.SetInt("_DstBlend", (int)BlendMode.Zero);
            material.SetInt("_ZWrite", 1);
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = -1;
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureAssetFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string parentFolder = Path.GetDirectoryName(folderPath).Replace('\\', '/');
        string folderName = Path.GetFileName(folderPath);
        EnsureAssetFolder(parentFolder);
        AssetDatabase.CreateFolder(parentFolder, folderName);
    }
}