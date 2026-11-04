using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CaramelCandyTutorial : MonoBehaviour
{
    private readonly string[] instructions =
    {
        "棚から炭酸水素ナトリウムを取ってくる",
        "棚からお玉を取ってくる",
        "化学実験台まで戻る",
        "水差しを傾けて鍋に水を注ぐ",
        "鍋を加熱台に置いて、加熱を始める",
        "シロップの色を見ながら加熱を止める",
        "炭酸水素ナトリウムを加える",
        "お玉で手早く混ぜる",
        "冷まして、カルメ焼きの断面を観察する"
    };

    private Camera playerCamera;
    private Text instructionLabel;
    private int currentStep;
    private Transform sodiumBicarbonate;
    private Transform ladle;
    private QuestGrabbable waterContainer;
    private Transform waterContainerSpout;
    private Transform bottleWaterSurface;
    private Transform pot;
    private Transform potLiquid;
    private LineRenderer waterStream;
    private Vector3 sodiumBicarbonateShelfPosition;
    private CaramelCandyQuestTarget sodiumTarget;
    private CaramelCandyQuestTarget ladleTarget;
    private Material toolMaterial;
    private Material equipmentMaterial;
    private Material candyMaterial;
    private Material potMaterial;
    private Material waterMaterial;
    private Material syrupMaterial;
    private Material sugarMaterial;
    private Material bicarbonateMaterial;
    private Material foamMaterial;
    private Transform sugarCrystals;
    private Transform bicarbonateSprinkle;
    private Transform foamBubbles;
    private Renderer liquidRenderer;
    private float remainingWater = 0.65f;
    private float potWaterAmount;

    public void Initialize(Camera cameraToTrack)
    {
        playerCamera = cameraToTrack;
    }

    private void Start()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        if (playerCamera == null)
        {
            Debug.LogError("Caramel candy tutorial requires a player camera.");
            enabled = false;
            return;
        }

        toolMaterial = CreateMaterial(new Color32(183, 190, 182, 255));
        equipmentMaterial = CreateMaterial(new Color32(53, 65, 62, 255));
        candyMaterial = CreateMaterial(new Color32(196, 123, 55, 255));
        potMaterial = CreateMaterial(new Color32(47, 54, 53, 255), 0.72f, 0.68f);
        waterMaterial = CreateTransparentMaterial(new Color32(171, 207, 204, 205), 0.9f);
        syrupMaterial = CreateMaterial(new Color32(226, 174, 77, 255), 0.92f, 0f);
        sugarMaterial = CreateMaterial(new Color32(246, 240, 218, 255), 0.24f, 0f);
        bicarbonateMaterial = CreateMaterial(new Color32(239, 238, 224, 255), 0.18f, 0f);
        foamMaterial = CreateMaterial(new Color32(250, 224, 167, 255), 0.88f, 0f);
        Transform labRoot = GameObject.Find("Science Lab")?.transform;
        if (labRoot == null)
        {
            Debug.LogError("Caramel candy tutorial requires the Science Lab room.");
            enabled = false;
            return;
        }

        Material storageWallMaterial = CreateMaterial(new Color32(213, 218, 210, 255));
        Material storageTrimMaterial = CreateMaterial(new Color32(111, 130, 116, 255));
        sodiumBicarbonateShelfPosition = CaramelCandyStorageRoom.Build(
            labRoot,
            storageWallMaterial,
            storageTrimMaterial,
            toolMaterial);
        CreateQuestDisplay();
        CreateShelfItems();
        CreateExperimentStation();
        CreateWaterContainer();
        RefreshInstruction();
    }

    private void LateUpdate()
    {
        UpdatePouring();
    }

    public void TryAdvance(int targetStepIndex, Transform hand)
    {
        if (targetStepIndex != currentStep || currentStep >= instructions.Length)
        {
            return;
        }

        if (currentStep == 0)
        {
            PickUp(sodiumBicarbonate, hand);
        }
        else if (currentStep == 1)
        {
            PickUp(ladle, hand);
        }
        else if (currentStep == 2)
        {
            PlaceItemsOnBench();
        }
        else if (currentStep == 3)
        {
            if (potWaterAmount < 0.45f)
            {
                instructionLabel.text = "手順 4 / " + instructions.Length + "\n"
                    + instructions[currentStep] + "\n鍋の上で水差しを傾けてください";
                return;
            }

            PrepareSugarAndWater();
        }
        else if (currentStep == 4)
        {
            HeatSyrup();
        }
        else if (currentStep == 5)
        {
            StopHeating();
        }
        else if (currentStep == 6)
        {
            AddBicarbonate();
        }
        else if (currentStep == 7)
        {
            StirMixture();
        }
        else if (currentStep == 8)
        {
            CreateFinishedCandy();
        }

        currentStep++;
        RefreshInstruction();
    }

    private void CreateQuestDisplay()
    {
        GameObject canvasObject = new GameObject(
            "Caramel Candy Quest HUD",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        RectTransform canvasTransform = canvasObject.GetComponent<RectTransform>();
        canvasTransform.SetParent(playerCamera.transform, false);
        canvasTransform.localPosition = new Vector3(-0.35f, 0.24f, 1.15f);
        canvasTransform.localRotation = Quaternion.identity;
        canvasTransform.localScale = Vector3.one * 0.001f;
        canvasTransform.sizeDelta = new Vector2(760f, 270f);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = playerCamera;
        canvas.sortingOrder = 20;

        GameObject background = new GameObject(
            "Quest background",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform backgroundTransform = background.GetComponent<RectTransform>();
        backgroundTransform.SetParent(canvasTransform, false);
        backgroundTransform.anchorMin = Vector2.zero;
        backgroundTransform.anchorMax = Vector2.one;
        backgroundTransform.offsetMin = Vector2.zero;
        backgroundTransform.offsetMax = Vector2.zero;
        background.GetComponent<Image>().color = new Color(0.055f, 0.11f, 0.105f, 0.92f);

        CreateLabel(
            canvasTransform,
            "Quest title",
            "クエスト：カルメ焼きを制作せよ",
            new Vector2(0f, 86f),
            new Vector2(700f, 76f),
            30,
            FontStyle.Bold,
            Color.white);
        instructionLabel = CreateLabel(
            canvasTransform,
            "Current instruction",
            string.Empty,
            new Vector2(0f, -23f),
            new Vector2(700f, 120f),
            23,
            FontStyle.Normal,
            new Color32(220, 230, 219, 255));
        instructionLabel.alignment = TextAnchor.UpperLeft;
    }

    private void CreateShelfItems()
    {
        GameObject jar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        jar.name = "Sodium bicarbonate jar";
        jar.transform.position = sodiumBicarbonateShelfPosition;
        jar.transform.localScale = new Vector3(0.18f, 0.16f, 0.18f);
        jar.GetComponent<MeshRenderer>().sharedMaterial = CreateGlassMaterial();
        GameObject powder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        powder.name = "Sodium bicarbonate powder";
        powder.transform.SetParent(jar.transform, false);
        powder.transform.localPosition = new Vector3(0f, -0.45f, 0f);
        powder.transform.localScale = new Vector3(0.72f, 0.25f, 0.72f);
        powder.GetComponent<MeshRenderer>().sharedMaterial = bicarbonateMaterial;
        Object.Destroy(powder.GetComponent<Collider>());
        for (int i = 0; i < 18; i++)
        {
            float angle = i * 2.39996323f;
            float radius = 0.18f + (i % 3) * 0.05f;
            CreateCrystal(
                jar.transform,
                "Bicarbonate crystal",
                new Vector3(Mathf.Cos(angle) * radius, -0.2f + (i % 4) * 0.008f, Mathf.Sin(angle) * radius),
                0.05f + (i % 3) * 0.012f,
                bicarbonateMaterial,
                i);
        }
        sodiumBicarbonate = jar.transform;
        jar.AddComponent<QuestGrabbable>().Configure(0.25f);
        sodiumTarget = jar.AddComponent<CaramelCandyQuestTarget>();
        sodiumTarget.Configure(this, 0);

        GameObject ladleObject = new GameObject("Ladle");
        ladleObject.transform.position = new Vector3(0.42f, 1.04f, 3.78f);
        CreateBoxPart(
            "Ladle handle", ladleObject.transform,
            new Vector3(0f, 0.12f, 0f), new Vector3(0.055f, 0.34f, 0.055f), toolMaterial);
        CreateBoxPart(
            "Ladle scoop", ladleObject.transform,
            new Vector3(0f, -0.07f, 0f), new Vector3(0.16f, 0.055f, 0.12f), toolMaterial);
        ladle = ladleObject.transform;
        ladleObject.AddComponent<BoxCollider>().size = new Vector3(0.18f, 0.45f, 0.18f);
        ladleObject.AddComponent<QuestGrabbable>().Configure(0.15f);
        ladleTarget = ladleObject.AddComponent<CaramelCandyQuestTarget>();
        ladleTarget.Configure(this, 1);
    }

    private void CreateExperimentStation()
    {
        GameObject worktop = GameObject.Find("Left Chemistry Bench worktop");
        if (worktop != null)
        {
            worktop.AddComponent<CaramelCandyQuestTarget>().Configure(this, 2);
        }

        CreatePot(new Vector3(-4.25f, 1.08f, 0.82f));
        CreateTargetBox(
            "Heating plate", new Vector3(-4.25f, 0.98f, 1.45f),
            new Vector3(0.62f, 0.12f, 0.62f), equipmentMaterial, 4);
        CreateTargetBox(
            "Heating stop switch", new Vector3(-4.25f, 1.03f, 2.05f),
            new Vector3(0.22f, 0.12f, 0.18f), candyMaterial, 5);
        CreateTargetBox(
            "Cooling tray", new Vector3(-4.25f, 0.96f, -0.05f),
            new Vector3(0.68f, 0.08f, 0.48f), toolMaterial, 8);
    }

    private void PickUp(Transform item, Transform hand)
    {
        if (item == null)
        {
            return;
        }

        QuestGrabbable grabbable = item.GetComponent<QuestGrabbable>();
        if (grabbable == null)
        {
            foreach (Collider itemCollider in item.GetComponentsInChildren<Collider>())
            {
                itemCollider.enabled = false;
            }
        }

        if (hand != null)
        {
            if (grabbable == null || !grabbable.IsHeldBy(hand))
            {
                item.SetParent(hand, false);
            }

            item.localPosition = new Vector3(0f, -0.04f, 0.12f);
            item.localRotation = Quaternion.identity;
        }
    }

    private void PlaceItemsOnBench()
    {
        PlaceOnBench(sodiumBicarbonate, new Vector3(-4.62f, 0.98f, 1.1f));
        PlaceOnBench(ladle, new Vector3(-3.88f, 0.98f, 1.1f));
        sodiumTarget.Configure(this, 6);
        ladleTarget.Configure(this, 7);
    }

    private static void PlaceOnBench(Transform item, Vector3 position)
    {
        if (item == null)
        {
            return;
        }

        item.SetParent(null, true);
        item.position = position;
        foreach (Collider itemCollider in item.GetComponentsInChildren<Collider>())
        {
            itemCollider.enabled = true;
        }
    }

    private void CreateFinishedCandy()
    {
        GameObject candy = new GameObject("Finished caramel candy");
        candy.transform.position = new Vector3(-4.25f, 1.05f, -0.05f);
        GameObject candyBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        candyBase.name = "Caramel honeycomb base";
        candyBase.transform.SetParent(candy.transform, false);
        candyBase.transform.localScale = new Vector3(0.32f, 0.05f, 0.32f);
        candyBase.GetComponent<MeshRenderer>().sharedMaterial = candyMaterial;
        Object.Destroy(candyBase.GetComponent<Collider>());

        for (int i = 0; i < 18; i++)
        {
            float angle = i * 2.39996323f;
            float radius = i == 0 ? 0f : 0.105f + (i % 4) * 0.018f;
            float bubbleSize = 0.035f + (i % 3) * 0.009f;
            GameObject bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bubble.name = "Caramel honeycomb cell";
            bubble.transform.SetParent(candy.transform, false);
            bubble.transform.localPosition = new Vector3(
                Mathf.Cos(angle) * radius,
                0.052f + (i % 2) * 0.006f,
                Mathf.Sin(angle) * radius);
            bubble.transform.localScale = new Vector3(bubbleSize, bubbleSize * 0.48f, bubbleSize);
            bubble.GetComponent<MeshRenderer>().sharedMaterial = candyMaterial;
            Object.Destroy(bubble.GetComponent<Collider>());
        }
    }

    private void CreatePot(Vector3 position)
    {
        GameObject pot = new GameObject("Sugar and water pot");
        this.pot = pot.transform;
        this.pot.position = position;
        pot.AddComponent<BoxCollider>().size = new Vector3(0.42f, 0.22f, 0.42f);
        pot.AddComponent<CaramelCandyQuestTarget>().Configure(this, 3);

        GameObject body = new GameObject("Open metal pot");
        body.transform.SetParent(pot.transform, false);
        body.AddComponent<MeshFilter>().sharedMesh = CreatePotMesh();
        body.AddComponent<MeshRenderer>().sharedMaterial = potMaterial;

        GameObject liquid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        liquid.name = "Water and sugar solution";
        liquid.transform.SetParent(pot.transform, false);
        liquid.transform.localPosition = new Vector3(0f, 0.005f, 0f);
        liquid.transform.localScale = new Vector3(0.34f, 0.035f, 0.34f);
        liquid.GetComponent<MeshRenderer>().sharedMaterial = waterMaterial;
        liquidRenderer = liquid.GetComponent<Renderer>();
        potLiquid = liquid.transform;
        liquid.SetActive(false);
        Object.Destroy(liquid.GetComponent<Collider>());

        sugarCrystals = new GameObject("Sugar crystals").transform;
        sugarCrystals.SetParent(pot.transform, false);
        sugarCrystals.localPosition = new Vector3(0f, 0.055f, 0f);
        sugarCrystals.gameObject.SetActive(false);
        for (int i = 0; i < 32; i++)
        {
            float angle = i * 2.39996323f;
            float radius = 0.025f + (i % 5) * 0.022f;
            CreateCrystal(
                sugarCrystals,
                "Sugar crystal",
                new Vector3(Mathf.Cos(angle) * radius, (i % 3) * 0.004f, Mathf.Sin(angle) * radius),
                0.012f + (i % 3) * 0.003f,
                sugarMaterial,
                i);
        }

        bicarbonateSprinkle = CreateParticles(pot.transform, "Bicarbonate added to syrup", 24);
        foamBubbles = CreateParticles(pot.transform, "Caramel foam bubbles", 20);
        bicarbonateSprinkle.gameObject.SetActive(false);
        foamBubbles.gameObject.SetActive(false);
    }

    private void PrepareSugarAndWater()
    {
        sugarCrystals.gameObject.SetActive(true);
    }

    private void CreateWaterContainer()
    {
        GameObject container = new GameObject("Water flask");
        container.transform.position = new Vector3(-3.55f, 1.12f, 0.82f);
        container.AddComponent<CapsuleCollider>().radius = 0.065f;
        container.GetComponent<CapsuleCollider>().height = 0.29f;
        container.AddComponent<Rigidbody>().isKinematic = true;
        waterContainer = container.AddComponent<QuestGrabbable>();
        waterContainer.Configure(0.3f);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Water flask glass";
        body.transform.SetParent(container.transform, false);
        body.transform.localScale = new Vector3(0.13f, 0.12f, 0.13f);
        body.GetComponent<MeshRenderer>().sharedMaterial = CreateGlassMaterial();
        Object.Destroy(body.GetComponent<Collider>());

        GameObject neck = new GameObject("Water flask neck");
        neck.AddComponent<MeshFilter>().sharedMesh = CreateBottleNeckMesh();
        neck.AddComponent<MeshRenderer>().sharedMaterial = CreateGlassMaterial();
        neck.name = "Water flask neck";
        neck.transform.SetParent(container.transform, false);
        neck.transform.localPosition = new Vector3(0f, 0.105f, 0f);

        GameObject water = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        water.name = "Water in flask";
        water.transform.SetParent(container.transform, false);
        bottleWaterSurface = water.transform;
        water.GetComponent<MeshRenderer>().sharedMaterial = waterMaterial;
        Object.Destroy(water.GetComponent<Collider>());
        UpdateBottleWaterSurface();

        waterContainerSpout = container.transform;
        waterStream = new GameObject("Pouring water stream").AddComponent<LineRenderer>();
        waterStream.positionCount = 8;
        waterStream.useWorldSpace = true;
        waterStream.startWidth = 0.018f;
        waterStream.endWidth = 0.012f;
        waterStream.numCapVertices = 2;
        waterStream.sharedMaterial = waterMaterial;
        waterStream.enabled = false;
    }

    private void UpdatePouring()
    {
        bool isPouring = currentStep == 3
            && waterContainer != null
            && waterContainer.IsHeld
            && remainingWater > 0f
            && Vector3.Dot(waterContainer.transform.up, Vector3.up) < 0.45f;
        if (!isPouring)
        {
            waterStream.enabled = false;
            return;
        }

        Vector3 spout = waterContainerSpout.TransformPoint(new Vector3(0f, 0.18f, 0f));
        Vector3 localSpout = pot.InverseTransformPoint(spout);
        bool overPot = localSpout.y >= 0.08f
            && localSpout.y <= 0.45f
            && new Vector2(localSpout.x, localSpout.z).sqrMagnitude <= 0.0256f;
        float poured = Mathf.Min(remainingWater, Time.deltaTime * 0.24f);
        remainingWater -= poured;
        UpdateBottleWaterSurface();
        Vector3 streamEnd;
        if (overPot)
        {
            potWaterAmount = Mathf.Min(1f, potWaterAmount + poured);
            UpdatePotWaterSurface();
            sugarCrystals.gameObject.SetActive(true);
            streamEnd = pot.TransformPoint(
                new Vector3(0f, -0.105f + potWaterAmount * 0.14f, 0f));
        }
        else
        {
            streamEnd = new Vector3(spout.x, 0.02f, spout.z);
        }

        UpdateWaterStream(spout, streamEnd);
    }

    private void UpdateBottleWaterSurface()
    {
        float fill = remainingWater / 0.65f;
        float halfHeight = fill * 0.07f;
        bottleWaterSurface.localScale = new Vector3(0.075f, halfHeight, 0.075f);
        bottleWaterSurface.localPosition = new Vector3(0f, -0.12f + halfHeight, 0f);
        bottleWaterSurface.gameObject.SetActive(fill > 0.01f);
    }

    private void UpdatePotWaterSurface()
    {
        float height = potWaterAmount * 0.14f;
        potLiquid.localPosition = new Vector3(0f, -0.105f + height * 0.5f, 0f);
        potLiquid.localScale = new Vector3(0.34f, height * 0.5f, 0.34f);
        liquidRenderer.gameObject.SetActive(potWaterAmount > 0.01f);
    }

    private void UpdateWaterStream(Vector3 spout, Vector3 end)
    {
        waterStream.enabled = true;
        for (int i = 0; i < waterStream.positionCount; i++)
        {
            float t = i / (waterStream.positionCount - 1f);
            Vector3 point = Vector3.Lerp(spout, end, t);
            point.y -= 0.12f * t * (1f - t);
            waterStream.SetPosition(i, point);
        }
    }

    private void HeatSyrup()
    {
        liquidRenderer.sharedMaterial = syrupMaterial;
        sugarCrystals.gameObject.SetActive(false);
        syrupMaterial.color = new Color32(224, 177, 86, 255);
    }

    private void StopHeating()
    {
        syrupMaterial.color = new Color32(176, 91, 39, 255);
    }

    private void AddBicarbonate()
    {
        bicarbonateSprinkle.gameObject.SetActive(true);
    }

    private void StirMixture()
    {
        syrupMaterial.color = new Color32(207, 130, 53, 255);
        bicarbonateSprinkle.gameObject.SetActive(false);
        foamBubbles.gameObject.SetActive(true);
    }

    private Transform CreateParticles(Transform parent, string groupName, int count)
    {
        bool isFoam = groupName.Contains("foam");
        Transform group = new GameObject(groupName).transform;
        group.SetParent(parent, false);
        group.localPosition = new Vector3(0f, 0.05f, 0f);
        for (int i = 0; i < count; i++)
        {
            float angle = i * 2.39996323f;
            float radius = 0.025f + (i % 5) * 0.026f;
            float size = 0.012f + (i % 4) * 0.004f;
            GameObject particle = GameObject.CreatePrimitive(
                isFoam ? PrimitiveType.Sphere : PrimitiveType.Cube);
            particle.name = isFoam ? "Foam bubble" : "Powder grain";
            particle.transform.SetParent(group, false);
            particle.transform.localPosition = new Vector3(
                Mathf.Cos(angle) * radius,
                (i % 4) * 0.009f,
                Mathf.Sin(angle) * radius);
            particle.transform.localScale = isFoam
                ? new Vector3(size, size, size)
                : new Vector3(size, size * 0.35f, size);
            particle.GetComponent<MeshRenderer>().sharedMaterial =
                isFoam ? foamMaterial : bicarbonateMaterial;
            Object.Destroy(particle.GetComponent<Collider>());
        }

        return group;
    }

    private static void CreateCrystal(
        Transform parent,
        string objectName,
        Vector3 position,
        float size,
        Material material,
        int index)
    {
        GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
        crystal.name = objectName;
        crystal.transform.SetParent(parent, false);
        crystal.transform.localPosition = position;
        crystal.transform.localRotation = Quaternion.Euler(index * 17f, index * 31f, index * 13f);
        crystal.transform.localScale = new Vector3(size, size * 0.65f, size * 0.8f);
        crystal.GetComponent<MeshRenderer>().sharedMaterial = material;
        Object.Destroy(crystal.GetComponent<Collider>());
    }

    private static Mesh CreatePotMesh()
    {
        const int segments = 32;
        const float outerRadius = 0.21f;
        const float innerRadius = 0.185f;
        const float bottom = -0.11f;
        const float top = 0.11f;
        List<Vector3> vertices = new List<Vector3>(segments * 4 + 1);
        List<int> triangles = new List<int>(segments * 24);

        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            float x = Mathf.Cos(angle);
            float z = Mathf.Sin(angle);
            vertices.Add(new Vector3(x * outerRadius, bottom, z * outerRadius));
            vertices.Add(new Vector3(x * outerRadius, top, z * outerRadius));
            vertices.Add(new Vector3(x * innerRadius, top, z * innerRadius));
            vertices.Add(new Vector3(x * innerRadius, bottom, z * innerRadius));
        }

        int bottomCenter = vertices.Count;
        vertices.Add(new Vector3(0f, bottom, 0f));
        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments;
            int current = i * 4;
            int following = next * 4;
            AddTriangle(triangles, current, current + 1, following + 1);
            AddTriangle(triangles, current, following + 1, following);
            AddTriangle(triangles, current + 1, current + 2, following + 2);
            AddTriangle(triangles, current + 1, following + 2, following + 1);
            AddTriangle(triangles, current + 2, current + 3, following + 3);
            AddTriangle(triangles, current + 2, following + 3, following + 2);
            AddTriangle(triangles, current, following, following + 3);
            AddTriangle(triangles, current, following + 3, current + 3);
            AddTriangle(triangles, bottomCenter, following + 3, current + 3);
        }

        Mesh mesh = new Mesh();
        mesh.name = "Open laboratory pot";
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateBottleNeckMesh()
    {
        const int segments = 24;
        const float outerRadius = 0.025f;
        const float innerRadius = 0.018f;
        const float height = 0.07f;
        List<Vector3> vertices = new List<Vector3>(segments * 4);
        List<int> triangles = new List<int>(segments * 12);

        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            float x = Mathf.Cos(angle);
            float z = Mathf.Sin(angle);
            vertices.Add(new Vector3(x * outerRadius, 0f, z * outerRadius));
            vertices.Add(new Vector3(x * outerRadius, height, z * outerRadius));
            vertices.Add(new Vector3(x * innerRadius, height, z * innerRadius));
            vertices.Add(new Vector3(x * innerRadius, 0f, z * innerRadius));
        }

        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments;
            int current = i * 4;
            int following = next * 4;
            AddTriangle(triangles, current, current + 1, following + 1);
            AddTriangle(triangles, current, following + 1, following);
            AddTriangle(triangles, current + 1, current + 2, following + 2);
            AddTriangle(triangles, current + 1, following + 2, following + 1);
            AddTriangle(triangles, current + 2, current + 3, following + 3);
            AddTriangle(triangles, current + 2, following + 3, following + 2);
        }

        Mesh mesh = new Mesh();
        mesh.name = "Open water flask neck";
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddTriangle(List<int> triangles, int first, int second, int third)
    {
        triangles.Add(first);
        triangles.Add(second);
        triangles.Add(third);
    }

    private void RefreshInstruction()
    {
        if (instructionLabel == null)
        {
            return;
        }

        instructionLabel.text = currentStep < instructions.Length
            ? "手順 " + (currentStep + 1) + " / " + instructions.Length + "\n" + instructions[currentStep]
            : "完成\nカルメ焼きの断面を観察しよう";
    }

    private GameObject CreateTargetBox(
        string objectName,
        Vector3 position,
        Vector3 scale,
        Material material,
        int targetStepIndex)
    {
        GameObject targetObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        targetObject.name = objectName;
        targetObject.transform.position = position;
        targetObject.transform.localScale = scale;
        targetObject.GetComponent<MeshRenderer>().sharedMaterial = material;
        targetObject.AddComponent<CaramelCandyQuestTarget>().Configure(this, targetStepIndex);
        return targetObject;
    }

    private static GameObject CreateBoxPart(
        string objectName,
        Transform parent,
        Vector3 localPosition,
        Vector3 localScale,
        Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = objectName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
        return part;
    }

    private static Text CreateLabel(
        Transform parent,
        string objectName,
        string labelText,
        Vector2 anchoredPosition,
        Vector2 size,
        int fontSize,
        FontStyle fontStyle,
        Color color)
    {
        GameObject labelObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        RectTransform labelTransform = labelObject.GetComponent<RectTransform>();
        labelTransform.SetParent(parent, false);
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
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        return label;
    }

    private static Material CreateMaterial(Color color, float smoothness = 0.5f, float metallic = 0f)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
        }

        Material material = new Material(shader);
        material.color = color;
        material.SetFloat("_Glossiness", smoothness);
        material.SetFloat("_Metallic", metallic);
        return material;
    }

    private static Material CreateGlassMaterial()
    {
        return CreateTransparentMaterial(new Color32(220, 237, 232, 85), 0.95f);
    }

    private static Material CreateTransparentMaterial(Color color, float smoothness)
    {
        Material material = CreateMaterial(color, smoothness);
        material.SetFloat("_Mode", 3f);
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = (int)RenderQueue.Transparent;
        return material;
    }
}