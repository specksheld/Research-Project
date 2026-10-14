using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SpatialTracking;
using Unity.XR.CoreUtils;
using UnityEngine.SceneManagement;

public static class ScienceLabSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/ScienceLab.unity";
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

    [MenuItem("Tools/Research Project/Create Science Lab Scene")]
    private static void CreateScienceLabScene()
    {
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog(
                "理科室シーンの再生成",
                "既存のScienceLabシーンを上書きします。続行しますか？",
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
        PositionSceneCamera();

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            Debug.LogError("Could not save the Science Lab scene.");
            return;
        }

        AddSceneToBuildSettings(ScenePath);
        Selection.activeGameObject = room;
        EditorUtility.DisplayDialog(
            "理科室を作成しました",
            "左スティックで移動、右スティックで旋回、コントローラーのトリガーでドアや窓を操作できます。",
            "OK");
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
        float halfDepth = RoomDepth * 0.5f;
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

    private static void PositionSceneCamera()
    {
        Camera sceneCamera = Camera.main;
        if (sceneCamera == null)
        {
            return;
        }

        GameObject xrOriginObject = new GameObject("XR Origin");
        xrOriginObject.transform.position = new Vector3(-7.4f, 0f, -8f);
        xrOriginObject.transform.rotation = Quaternion.LookRotation(new Vector3(7.4f, 0f, 8f));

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

        BuildPlayerCharacter(xrOriginObject.transform, sceneCamera);

        Light[] sceneLights = Object.FindObjectsOfType<Light>();
        if (sceneLights.Length > 0)
        {
            sceneLights[0].transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sceneLights[0].intensity = 1.15f;
        }
    }

    private static void BuildPlayerCharacter(Transform xrOrigin, Camera sceneCamera)
    {
        CharacterController characterController = xrOrigin.gameObject.AddComponent<CharacterController>();
        characterController.height = 1.7f;
        characterController.radius = 0.24f;
        characterController.center = new Vector3(0f, 0.85f, 0f);
        characterController.stepOffset = 0.25f;
        characterController.skinWidth = 0.04f;

        GameObject avatar = new GameObject("Lab Student Avatar");
        avatar.transform.SetParent(xrOrigin, false);

        CreateAvatarCapsule(
            "Lab coat torso", avatar.transform, new Vector3(0f, 1.04f, 0.04f),
            new Vector3(0.44f, 0.32f, 0.25f), avatarCoatMaterial);
        CreateAvatarCapsule(
            "Left trouser leg", avatar.transform, new Vector3(-0.115f, 0.48f, 0.02f),
            new Vector3(0.16f, 0.39f, 0.18f), avatarTrouserMaterial);
        CreateAvatarCapsule(
            "Right trouser leg", avatar.transform, new Vector3(0.115f, 0.48f, 0.02f),
            new Vector3(0.16f, 0.39f, 0.18f), avatarTrouserMaterial);
        CreateBox(
            "Left shoe", avatar.transform, new Vector3(-0.12f, 0.08f, 0.09f),
            new Vector3(0.17f, 0.13f, 0.28f), avatarControllerMaterial, false);
        CreateBox(
            "Right shoe", avatar.transform, new Vector3(0.12f, 0.08f, 0.09f),
            new Vector3(0.17f, 0.13f, 0.28f), avatarControllerMaterial, false);

        Transform leftUpperArm = CreateAvatarCapsule(
            "Left coat sleeve", avatar.transform, new Vector3(-0.28f, 1.24f, 0.04f),
            new Vector3(0.105f, 0.2f, 0.105f), avatarCoatMaterial);
        Transform leftForearm = CreateAvatarCapsule(
            "Left forearm", avatar.transform, new Vector3(-0.34f, 1.15f, 0.14f),
            new Vector3(0.09f, 0.18f, 0.09f), avatarCoatMaterial);
        Transform rightUpperArm = CreateAvatarCapsule(
            "Right coat sleeve", avatar.transform, new Vector3(0.28f, 1.24f, 0.04f),
            new Vector3(0.105f, 0.2f, 0.105f), avatarCoatMaterial);
        Transform rightForearm = CreateAvatarCapsule(
            "Right forearm", avatar.transform, new Vector3(0.34f, 1.15f, 0.14f),
            new Vector3(0.09f, 0.18f, 0.09f), avatarCoatMaterial);

        Transform leftHand = CreateAvatarHand(avatar.transform, "Left tracked hand");
        Transform rightHand = CreateAvatarHand(avatar.transform, "Right tracked hand");

        xrOrigin.gameObject.AddComponent<QuestPlayerController>().Configure(
            sceneCamera,
            leftHand,
            rightHand,
            leftUpperArm,
            leftForearm,
            rightUpperArm,
            rightForearm);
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

    private static void AddSceneToBuildSettings(string scenePath)
    {
        EditorBuildSettingsScene[] existingScenes = EditorBuildSettings.scenes;
        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>();
        bool sceneWasRegistered = false;

        foreach (EditorBuildSettingsScene existingScene in existingScenes)
        {
            if (existingScene.path == scenePath)
            {
                buildScenes.Add(new EditorBuildSettingsScene(scenePath, true));
                sceneWasRegistered = true;
            }
            else
            {
                buildScenes.Add(existingScene);
            }
        }

        if (!sceneWasRegistered)
        {
            buildScenes.Add(new EditorBuildSettingsScene(scenePath, true));
        }

        EditorBuildSettings.scenes = buildScenes.ToArray();
    }

    private static GameObject CreateBox(
        string name,
        Transform parent,
        Vector3 localPosition,
        Vector3 localScale,
        Material material,
        bool keepCollider = true)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = localPosition;
        box.transform.localScale = localScale;
        box.GetComponent<MeshRenderer>().sharedMaterial = material;

        if (!keepCollider)
        {
            Object.DestroyImmediate(box.GetComponent<BoxCollider>());
        }

        return box;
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