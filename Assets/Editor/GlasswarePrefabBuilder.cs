using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class GlasswarePrefabBuilder
{
    private const string ModelFolder = "Assets/Models/Glassware";
    private const string PrefabFolder = "Assets/Prefabs/Glassware";
    private const string MaterialFolder = "Assets/Materials/Glassware";
    private const int RadialSegments = 32;

    private static Material glassMaterial;
    private static Material ceramicMaterial;
    private static Material scaleMaterial;
    private static Material liquidMaterial;

    private struct ProfilePoint
    {
        public float radius;
        public float height;

        public ProfilePoint(float radius, float height)
        {
            this.radius = radius;
            this.height = height;
        }
    }

    [MenuItem("Tools/Research Project/Create Glassware Prefabs")]
    private static void CreateGlasswarePrefabs()
    {
        if (!EditorUtility.DisplayDialog(
                "理科器具モデルを生成",
                "ビーカーなど8種類のモデルプレハブを作成または更新します。",
                "生成",
                "キャンセル"))
        {
            return;
        }

        EnsureAssetFolder(ModelFolder);
        EnsureAssetFolder(PrefabFolder);
        EnsureAssetFolder(MaterialFolder);
        CreateMaterials();

        BuildBeaker();
        BuildRoundBottomFlask();
        BuildTestTube();
        BuildGlassRod();
        BuildPetriDish();
        BuildGraduatedCylinder();
        BuildFunnel();
        BuildCrucible();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog(
            "器具モデルを作成しました",
            "Assets/Prefabs/Glassware に8種類のプレハブを保存しました。",
            "OK");
    }

    private static void CreateMaterials()
    {
        glassMaterial = GetOrCreateMaterial(
            "LaboratoryGlass", new Color32(164, 218, 224, 76), true);
        ceramicMaterial = GetOrCreateMaterial(
            "CrucibleCeramic", new Color32(226, 222, 205, 255), false);
        scaleMaterial = GetOrCreateMaterial(
            "GlasswareScale", new Color32(49, 64, 63, 255), false);
        liquidMaterial = GetOrCreateLiquidMaterial();
    }

    private static void BuildBeaker()
    {
        GameObject beaker = CreateRoot("Beaker");
        ProfilePoint[] profile =
        {
            P(0f, 0f), P(0.034f, 0f), P(0.039f, 0.003f), P(0.04f, 0.008f),
            P(0.04f, 0.078f), P(0.042f, 0.082f), P(0.042f, 0.088f),
            P(0.037f, 0.088f), P(0.037f, 0.083f), P(0.036f, 0.078f),
            P(0.036f, 0.01f), P(0f, 0.01f)
        };

        AddLathedPart(beaker, "Beaker glass", "BeakerMesh", profile, glassMaterial);
        AddGraduationMarks(beaker.transform, 0.04f, 0.018f, 0.052f, 8, 0.008f);
        AddBoxDetail(
            "Pouring lip",
            beaker.transform,
            new Vector3(0f, 0.087f, -0.04f),
            new Vector3(0.014f, 0.004f, 0.014f),
            glassMaterial);
        AddLiquidContents(beaker, 0.0358f, 0.01f, 0.078f, 0.65f, 0.25f);
        SavePrefab(
            beaker,
            "Beaker",
            new Vector3(0f, 0.0475f, 0f),
            new Vector3(0.09f, 0.095f, 0.09f));
    }

    private static void BuildRoundBottomFlask()
    {
        GameObject flask = CreateRoot("Round Bottom Flask");
        ProfilePoint[] profile =
        {
            P(0f, 0f), P(0.008f, 0.001f), P(0.021f, 0.005f), P(0.032f, 0.015f),
            P(0.038f, 0.03f), P(0.039f, 0.045f), P(0.033f, 0.06f),
            P(0.017f, 0.07f), P(0.01f, 0.073f), P(0.01f, 0.12f),
            P(0.012f, 0.12f), P(0.012f, 0.126f), P(0.009f, 0.126f),
            P(0.008f, 0.12f), P(0.008f, 0.073f), P(0.018f, 0.069f),
            P(0.031f, 0.058f), P(0.035f, 0.044f), P(0.035f, 0.032f),
            P(0.03f, 0.019f), P(0.02f, 0.01f), P(0.008f, 0.006f), P(0f, 0.006f)
        };

        AddLathedPart(flask, "Flask glass", "RoundBottomFlaskMesh", profile, glassMaterial);
        SavePrefab(flask, "RoundBottomFlask", Vector3.zero, new Vector3(0.09f, 0.13f, 0.09f));
    }

    private static void BuildTestTube()
    {
        GameObject testTube = CreateRoot("Test Tube");
        ProfilePoint[] profile =
        {
            P(0f, 0.004f), P(0.004f, 0.004f), P(0.006f, 0.009f),
            P(0.006f, 0.07f), P(0.0065f, 0.073f), P(0.0065f, 0.078f),
            P(0.005f, 0.078f), P(0.005f, 0.073f), P(0.0048f, 0.07f),
            P(0.0048f, 0.01f), P(0f, 0.01f)
        };

        AddLathedPart(testTube, "Test tube glass", "TestTubeMesh", profile, glassMaterial);
        AddLiquidContents(testTube, 0.0048f, 0.01f, 0.07f, 0.55f, 0.05f);
        SavePrefab(
            testTube,
            "TestTube",
            new Vector3(0f, 0.04f, 0f),
            new Vector3(0.016f, 0.08f, 0.016f));
    }

    private static void BuildGlassRod()
    {
        GameObject glassRod = CreateRoot("Glass Rod");
        ProfilePoint[] profile =
        {
            P(0f, 0f), P(0.0008f, 0f), P(0.0015f, 0.0015f),
            P(0.0015f, 0.1185f), P(0.0008f, 0.12f), P(0f, 0.12f)
        };

        AddLathedPart(glassRod, "Glass rod", "GlassRodMesh", profile, glassMaterial);
        SavePrefab(glassRod, "GlassRod", Vector3.zero, new Vector3(0.004f, 0.12f, 0.004f));
    }

    private static void BuildPetriDish()
    {
        GameObject petriDish = CreateRoot("Petri Dish");
        ProfilePoint[] dishProfile =
        {
            P(0f, 0.001f), P(0.038f, 0.001f), P(0.044f, 0.002f),
            P(0.044f, 0.01f), P(0.046f, 0.012f), P(0.046f, 0.014f),
            P(0.041f, 0.014f), P(0.041f, 0.011f), P(0.04f, 0.009f),
            P(0.04f, 0.004f), P(0f, 0.004f)
        };
        ProfilePoint[] lidProfile =
        {
            P(0f, 0.014f), P(0.044f, 0.014f), P(0.047f, 0.016f),
            P(0.047f, 0.02f), P(0.044f, 0.02f), P(0.044f, 0.017f), P(0f, 0.017f)
        };

        AddLathedPart(petriDish, "Petri dish base", "PetriDishBaseMesh", dishProfile, glassMaterial);
        AddLathedPart(petriDish, "Petri dish lid", "PetriDishLidMesh", lidProfile, glassMaterial);
        SavePrefab(petriDish, "PetriDish", Vector3.zero, new Vector3(0.096f, 0.022f, 0.096f));
    }

    private static void BuildGraduatedCylinder()
    {
        GameObject cylinder = CreateRoot("Graduated Cylinder");
        ProfilePoint[] profile =
        {
            P(0f, 0f), P(0.022f, 0f), P(0.025f, 0.002f), P(0.025f, 0.004f),
            P(0.009f, 0.006f), P(0.0085f, 0.009f), P(0.0085f, 0.115f),
            P(0.0095f, 0.118f), P(0.0095f, 0.122f), P(0.0065f, 0.122f),
            P(0.0065f, 0.118f), P(0.006f, 0.115f), P(0.006f, 0.01f),
            P(0.004f, 0.008f), P(0f, 0.008f)
        };

        AddLathedPart(cylinder, "Graduated cylinder glass", "GraduatedCylinderMesh", profile, glassMaterial);
        AddGraduationMarks(cylinder.transform, 0.0085f, 0.018f, 0.09f, 10, 0.0048f);
        AddLiquidContents(cylinder, 0.006f, 0.01f, 0.115f, 0.65f, 0.2f);
        SavePrefab(
            cylinder,
            "GraduatedCylinder",
            new Vector3(0f, 0.062f, 0f),
            new Vector3(0.052f, 0.124f, 0.052f));
    }

    private static void BuildFunnel()
    {
        GameObject funnel = CreateRoot("Funnel");
        ProfilePoint[] profile =
        {
            P(0f, 0f), P(0.0035f, 0f), P(0.004f, 0.003f), P(0.004f, 0.027f),
            P(0.037f, 0.08f), P(0.04f, 0.085f), P(0.04f, 0.089f),
            P(0.036f, 0.089f), P(0.036f, 0.085f), P(0.0055f, 0.031f),
            P(0.0055f, 0.006f), P(0.0035f, 0.004f), P(0f, 0.004f)
        };

        AddLathedPart(funnel, "Funnel glass", "FunnelMesh", profile, glassMaterial);
        SavePrefab(funnel, "Funnel", Vector3.zero, new Vector3(0.082f, 0.09f, 0.082f));
    }

    private static void BuildCrucible()
    {
        GameObject crucible = CreateRoot("Crucible");
        ProfilePoint[] bodyProfile =
        {
            P(0f, 0f), P(0.021f, 0f), P(0.024f, 0.002f), P(0.025f, 0.006f),
            P(0.03f, 0.034f), P(0.032f, 0.038f), P(0.032f, 0.043f),
            P(0.026f, 0.043f), P(0.025f, 0.039f), P(0.022f, 0.01f),
            P(0.019f, 0.007f), P(0f, 0.007f)
        };
        ProfilePoint[] lidProfile =
        {
            P(0f, 0.044f), P(0.03f, 0.044f), P(0.032f, 0.046f),
            P(0.032f, 0.049f), P(0.027f, 0.049f), P(0.023f, 0.052f),
            P(0.016f, 0.055f), P(0.008f, 0.056f), P(0.005f, 0.056f),
            P(0.004f, 0.061f), P(0.002f, 0.063f), P(0f, 0.063f)
        };

        AddLathedPart(crucible, "Crucible body", "CrucibleBodyMesh", bodyProfile, ceramicMaterial);
        AddLathedPart(crucible, "Crucible lid", "CrucibleLidMesh", lidProfile, ceramicMaterial);
        SavePrefab(crucible, "Crucible", Vector3.zero, new Vector3(0.066f, 0.065f, 0.066f));
    }

    private static void AddLathedPart(
        GameObject root,
        string partName,
        string meshName,
        ProfilePoint[] profile,
        Material material)
    {
        Mesh mesh = CreateLatheMesh(meshName, profile);
        string meshPath = ModelFolder + "/" + meshName + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
        {
            AssetDatabase.DeleteAsset(meshPath);
        }

        AssetDatabase.CreateAsset(mesh, meshPath);
        GameObject part = new GameObject(partName);
        part.transform.SetParent(root.transform, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static Mesh CreateLatheMesh(string meshName, ProfilePoint[] profile)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        for (int profileIndex = 0; profileIndex < profile.Length; profileIndex++)
        {
            for (int segment = 0; segment < RadialSegments; segment++)
            {
                float angle = 2f * Mathf.PI * segment / RadialSegments;
                vertices.Add(new Vector3(
                    profile[profileIndex].radius * Mathf.Cos(angle),
                    profile[profileIndex].height,
                    profile[profileIndex].radius * Mathf.Sin(angle)));
            }
        }

        for (int profileIndex = 0; profileIndex < profile.Length - 1; profileIndex++)
        {
            int currentRing = profileIndex * RadialSegments;
            int nextRing = (profileIndex + 1) * RadialSegments;
            for (int segment = 0; segment < RadialSegments; segment++)
            {
                int nextSegment = (segment + 1) % RadialSegments;
                int lowerCurrent = currentRing + segment;
                int lowerNext = currentRing + nextSegment;
                int upperCurrent = nextRing + segment;
                int upperNext = nextRing + nextSegment;

                triangles.Add(lowerCurrent);
                triangles.Add(upperCurrent);
                triangles.Add(upperNext);
                triangles.Add(lowerCurrent);
                triangles.Add(upperNext);
                triangles.Add(lowerNext);
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = meshName;
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddGraduationMarks(
        Transform parent,
        float radius,
        float startHeight,
        float totalHeight,
        int markCount,
        float longMarkWidth)
    {
        for (int index = 0; index < markCount; index++)
        {
            bool isLongMark = index % 5 == 0;
            float markWidth = isLongMark ? longMarkWidth : longMarkWidth * 0.55f;
            float height = startHeight + totalHeight * index / (markCount - 1f);
            AddBoxDetail(
                "Graduation " + (index + 1),
                parent,
                new Vector3(0f, height, -radius - 0.00012f),
                new Vector3(markWidth, 0.00055f, 0.00025f),
                scaleMaterial);
        }
    }

    private static void AddBoxDetail(
        string detailName,
        Transform parent,
        Vector3 localPosition,
        Vector3 localScale,
        Material material)
    {
        GameObject detail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        detail.name = detailName;
        detail.transform.SetParent(parent, false);
        detail.transform.localPosition = localPosition;
        detail.transform.localScale = localScale;
        detail.GetComponent<MeshRenderer>().sharedMaterial = material;
        Object.DestroyImmediate(detail.GetComponent<BoxCollider>());
    }

    private static void SavePrefab(
        GameObject root,
        string prefabName,
        Vector3 colliderCenter,
        Vector3 colliderSize)
    {
        BoxCollider collider = root.AddComponent<BoxCollider>();
        collider.center = colliderCenter;
        collider.size = colliderSize;
        PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + "/" + prefabName + ".prefab");
        Object.DestroyImmediate(root);
    }

    private static void AddLiquidContents(
        GameObject vessel,
        float innerRadius,
        float bottomHeight,
        float rimHeight,
        float fillFraction,
        float mass)
    {
        vessel.AddComponent<QuestGrabbable>().Configure(mass);
        vessel.AddComponent<LiquidContents>().Configure(
            innerRadius,
            bottomHeight,
            rimHeight,
            fillFraction,
            liquidMaterial);
    }

    private static GameObject CreateRoot(string objectName)
    {
        return new GameObject(objectName);
    }

    private static ProfilePoint P(float radius, float height)
    {
        return new ProfilePoint(radius, height);
    }

    private static Material GetOrCreateMaterial(string materialName, Color color, bool transparent)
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
        material.SetFloat("_Mode", transparent ? 3f : 0f);
        material.SetInt("_SrcBlend", transparent ? (int)BlendMode.SrcAlpha : (int)BlendMode.One);
        material.SetInt("_DstBlend", transparent ? (int)BlendMode.OneMinusSrcAlpha : (int)BlendMode.Zero);
        material.SetInt("_ZWrite", transparent ? 0 : 1);
        material.SetInt("_Cull", (int)CullMode.Off);
        material.renderQueue = transparent ? (int)RenderQueue.Transparent : -1;

        if (transparent)
        {
            material.EnableKeyword("_ALPHABLEND_ON");
        }
        else
        {
            material.DisableKeyword("_ALPHABLEND_ON");
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material GetOrCreateLiquidMaterial()
    {
        const string materialPath = MaterialFolder + "/LaboratoryLiquidBlue.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        Shader liquidShader = Shader.Find("ResearchProject/LiquidRefraction");
        if (liquidShader == null)
        {
            throw new System.InvalidOperationException(
                "The ResearchProject/LiquidRefraction shader is unavailable.");
        }

        if (material == null)
        {
            material = new Material(liquidShader);
            material.name = "LaboratoryLiquidBlue";
            AssetDatabase.CreateAsset(material, materialPath);
        }

        material.shader = liquidShader;
        material.SetColor("_Color", new Color32(65, 150, 178, 205));
        material.SetFloat("_IOR", 1.33f);
        material.SetFloat("_Thickness", 0.07f);
        material.SetFloat("_RefractionStrength", 0.8f);
        material.SetFloat("_Smoothness", 0.92f);
        material.renderQueue = (int)RenderQueue.Transparent + 1;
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