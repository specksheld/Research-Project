using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CaramelCandyTutorial : MonoBehaviour
{
    private readonly string[] instructions =
    {
        "棚から炭酸水素ナトリウムを取ってくる",
        "棚からお玉を取ってくる",
        "化学実験台まで戻る",
        "鍋に砂糖と水を入れる",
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
    private Vector3 sodiumBicarbonateShelfPosition;
    private CaramelCandyQuestTarget sodiumTarget;
    private CaramelCandyQuestTarget ladleTarget;
    private Material shelfItemMaterial;
    private Material toolMaterial;
    private Material equipmentMaterial;
    private Material candyMaterial;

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

        shelfItemMaterial = CreateMaterial(new Color32(222, 226, 212, 255));
        toolMaterial = CreateMaterial(new Color32(183, 190, 182, 255));
        equipmentMaterial = CreateMaterial(new Color32(53, 65, 62, 255));
        candyMaterial = CreateMaterial(new Color32(196, 123, 55, 255));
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
        RefreshInstruction();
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
        jar.GetComponent<MeshRenderer>().sharedMaterial = shelfItemMaterial;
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

        CreateTargetBox(
            "Sugar and water pot", new Vector3(-4.25f, 1.08f, 0.82f),
            new Vector3(0.42f, 0.24f, 0.42f), shelfItemMaterial, 3);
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
        GameObject candy = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        candy.name = "Finished caramel candy";
        candy.transform.position = new Vector3(-4.25f, 1.08f, -0.05f);
        candy.transform.localScale = new Vector3(0.32f, 0.06f, 0.32f);
        candy.GetComponent<MeshRenderer>().sharedMaterial = candyMaterial;
        Object.Destroy(candy.GetComponent<Collider>());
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

    private static Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
        }

        Material material = new Material(shader);
        material.color = color;
        return material;
    }
}