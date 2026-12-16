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
        "重曹瓶を置いて手を空ける",
        "作業台を1回操作する",
        "砂糖の瓶を持って傾ける（鍋に向けなくても注げます）",
        "砂糖瓶を置き、水差しを持って傾ける（鍋に向けなくても注げます）",
        "水差しを置き、鍋を加熱台に置く",
        "加熱ボタンを押す",
        "シロップの色を見ながら加熱を止める",
        "重曹の瓶を傾けて加える（鍋に向けなくても注げます）",
        "重曹瓶を置き、鍋を1回操作する。お玉が自動で手早く混ぜる",
        "生地が冷めたら冷却台を操作する"
    };

    private const float StepMarkerHeight = 0.42f;
    private const float StepMarkerBobAmount = 0.06f;
    private const float OverheatWarningTime = 12f;
    private const float FireStartTime = 18f;
    private const float FireBurnoutDuration = 50f;
    private const float FireExtinguishDuration = 2f;
    private const float FireExtinguisherRange = 7f;
    private static readonly Vector3[] FireSpreadPositions =
    {
        new Vector3(8.15f, 1.15f, 2.5f),
        new Vector3(7.1f, 1.2f, 2.7f),
        new Vector3(9.4f, 1.25f, 3.8f),
        new Vector3(11.9f, 1.2f, 1.2f),
        new Vector3(10.4f, 1.2f, -1.6f),
        new Vector3(7f, 1.2f, -1.4f),
        new Vector3(5.5f, 1.2f, 1.2f),
        new Vector3(2.8f, 1.2f, 2.5f),
        new Vector3(-1.5f, 1.2f, 1.5f),
        new Vector3(1f, 1.2f, -2f)
    };
    private const float InitialSugar = 0.24f;
    private const float InitialWater = 0.65f;
    private const float InitialBicarbonate = 0.18f;
    private const float SugarRequired = 0.16f;
    private const float WaterRequired = 0.35f;
    private const float BicarbonateRequired = 0.1f;
    private const float PrepStationZ = 2.5f;
    private const float PotX = 8.15f;
    private const float PotZ = PrepStationZ;
    private static readonly Vector3 HeatingPosition = new Vector3(PotX, 1.15f, PotZ);

    private Camera playerCamera;
    private QuestPlayerController playerController;
    private FireFlickerSettings fireFlickerSettings = new FireFlickerSettings();
    private Text instructionLabel;
    private Text desktopControlsLabel;
    private Text fireAlertLabel;
    private CanvasGroup fireAlertGroup;
    private GameObject fireFailureOverlay;
    private Transform fireVisualRoot;
    private Transform fireExtinguisher;
    private GameObject[] fireVisuals;
    private readonly List<Transform> fireFlames = new List<Transform>();
    private readonly List<Vector3> fireFlameBaseScales = new List<Vector3>();
    private Transform labRoot;
    private Transform extinguisherSprayHandle;
    private FireExtinguisherPowderSpray extinguisherPowderSpray;
    private Material fireOuterMaterial;
    private Material fireInnerMaterial;
    private Material smokeMaterial;
    private Mesh fireFlameMesh;
    private int currentStep;
    private readonly Transform[] stepTargets = new Transform[11];
    private readonly Collider[] stepTargetColliders = new Collider[11];
    private Transform stepMarker;
    private Material stepMarkerMaterial;
    private Transform sodiumBicarbonate;
    private Transform ladle;
    private QuestGrabbable sugarContainer;
    private QuestGrabbable waterContainer;
    private Transform bicarbonatePowder;
    private Transform bicarbonateCrystals;
    private Transform sugarContainerPowder;
    private Transform bottleWaterSurface;
    private Transform pot;
    private Transform potLiquid;
    private LineRenderer ingredientStream;
    private GameObject finishedCandy;
    private Vector3 sodiumBicarbonateShelfPosition;
    private CaramelCandyQuestTarget sodiumTarget;
    private CaramelCandyQuestTarget ladleTarget;
    private Material toolMaterial;
    private Material equipmentMaterial;
    private Material candyMaterial;
    private Material potMaterial;
    private Material waterMaterial;
    private Material sugarWaterMaterial;
    private Material syrupMaterial;
    private Material sugarMaterial;
    private Material bicarbonateMaterial;
    private Material foamMaterial;
    private Material heaterGlowMaterial;
    private Transform sugarCrystals;
    private Transform bicarbonateSprinkle;
    private Transform foamBubbles;
    private Renderer liquidRenderer;
    private float remainingSugar = InitialSugar;
    private float remainingWater = InitialWater;
    private float remainingBicarbonate = InitialBicarbonate;
    private float sugarInPot;
    private float potWaterAmount;
    private float bicarbonateInPot;
    private float mixtureReadyAt;
    private bool isHeating;
    private float heatingTime;
    private bool isFireActive;
    private bool roomBurnedOut;
    private float fireStartedAt;
    private float extinguisherProgress;
    private int lastFireAlertSecond = -1;

    public void Initialize(Camera cameraToTrack, FireFlickerSettings flickerSettings)
    {
        playerCamera = cameraToTrack;
        if (flickerSettings != null)
        {
            fireFlickerSettings = flickerSettings;
        }
    }

    private void Start()
    {
        playerController = GetComponent<QuestPlayerController>();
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
        sugarWaterMaterial = CreateMaterial(new Color32(233, 220, 180, 255), 0.82f);
        syrupMaterial = CreateMaterial(new Color32(226, 174, 77, 255), 0.92f, 0f);
        sugarMaterial = CreateMaterial(new Color32(246, 240, 218, 255), 0.24f, 0f);
        bicarbonateMaterial = CreateMaterial(new Color32(239, 238, 224, 255), 0.18f, 0f);
        foamMaterial = CreateMaterial(new Color32(250, 224, 167, 255), 0.88f, 0f);
        heaterGlowMaterial = CreateMaterial(new Color32(88, 52, 43, 255), 0.8f);
        labRoot = GameObject.Find("Science Lab")?.transform;
        if (labRoot == null)
        {
            Debug.LogError("Caramel candy tutorial requires the Science Lab room.");
            enabled = false;
            return;
        }

        RemoveAedLikeSafetyObjects();
        SimplifyLabStools();

        Material storageWallMaterial = CreateMaterial(new Color32(213, 218, 210, 255));
        Material storageTrimMaterial = CreateMaterial(new Color32(111, 130, 116, 255));
        sodiumBicarbonateShelfPosition = CaramelCandyStorageRoom.Build(
            labRoot,
            storageWallMaterial,
            storageTrimMaterial,
            toolMaterial);
        CreateQuestDisplay();
        CreateStepMarker();
        CreateShelfItems();
        CreateExperimentStation();
        CreateSugarContainer();
        CreateWaterContainer();
        CreateFireSystem();
        ValidateStepTargets();
        RefreshInstruction();
    }

    private void RemoveAedLikeSafetyObjects()
    {
        Transform[] sceneTransforms = labRoot.GetComponentsInChildren<Transform>(true);
        foreach (Transform item in sceneTransforms)
        {
            string name = item.name;
            if (name == "Safety equipment board"
                || name == "Safety board green panel"
                || name == "Safety cross"
                || name == "Safety cross vertical"
                || name == "Safety cross horizontal"
                || name == "Safety notice board"
                || name == "Safety notice panel"
                || name == "Safety badge cross"
                || name == "Safety badge cross horizontal")
            {
                Object.Destroy(item.gameObject);
            }
        }
    }

    private void SimplifyLabStools()
    {
        GameObject cylinderPrototype = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Mesh cylinderMesh = cylinderPrototype.GetComponent<MeshFilter>().sharedMesh;
        cylinderPrototype.SetActive(false);
        Object.Destroy(cylinderPrototype);

        Transform[] sceneTransforms = labRoot.GetComponentsInChildren<Transform>(true);
        foreach (Transform item in sceneTransforms)
        {
            if (item.name == "Lab stool post")
            {
                item.gameObject.SetActive(false);
                Object.Destroy(item.gameObject);
                continue;
            }

            if (item.name != "Lab stool leg")
            {
                continue;
            }

            MeshFilter meshFilter = item.GetComponent<MeshFilter>();
            if (meshFilter != null)
            {
                meshFilter.sharedMesh = cylinderMesh;
            }

            Collider collider = item.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }

            item.localPosition = new Vector3(item.localPosition.x, 0.28f, item.localPosition.z);
            item.localRotation = Quaternion.identity;
            item.localScale = new Vector3(0.055f, 0.28f, 0.055f);
        }
    }

    private void LateUpdate()
    {
        UpdatePouring();
        UpdateAutomaticQuestProgress();
        UpdateHeating();
        UpdateFire();
        UpdateStepMarker();
        UpdateDesktopControlsHint();
    }

    private void UpdateAutomaticQuestProgress()
    {
        if (isFireActive || roomBurnedOut)
        {
            return;
        }

        if (currentStep == 3)
        {
            QuestGrabbable sugar = sugarContainer;
            if (sugarInPot >= SugarRequired
                && (sugar == null || !sugar.IsHeld))
            {
                AdvanceStep();
            }
        }
        else if (currentStep == 4)
        {
            QuestGrabbable water = waterContainer;
            if (potWaterAmount >= WaterRequired
                && (water == null || !water.IsHeld))
            {
                PrepareSugarAndWater();
                AdvanceStep();
            }
        }
        else if (currentStep == 5)
        {
            QuestGrabbable potGrabbable = pot == null
                ? null
                : pot.GetComponent<QuestGrabbable>();
            if (potGrabbable != null
                && !potGrabbable.IsHeld
                && Vector3.Distance(pot.position, HeatingPosition) <= 0.3f)
            {
                AdvanceStep();
            }
        }
        else if (currentStep == 8)
        {
            QuestGrabbable bicarbonate = sodiumBicarbonate == null
                ? null
                : sodiumBicarbonate.GetComponent<QuestGrabbable>();
            if (bicarbonateInPot >= BicarbonateRequired
                && (bicarbonate == null || !bicarbonate.IsHeld))
            {
                AddBicarbonate();
                AdvanceStep();
            }
        }
    }

    private void AdvanceStep()
    {
        if (currentStep >= instructions.Length)
        {
            return;
        }

        currentStep++;
        RefreshInstruction();
    }

    private void UpdateDesktopControlsHint()
    {
        if (desktopControlsLabel == null || playerController == null)
        {
            return;
        }

        bool isDesktopMode = playerController.IsDesktopMode;
        if (desktopControlsLabel.gameObject.activeSelf != isDesktopMode)
        {
            desktopControlsLabel.gameObject.SetActive(isDesktopMode);
        }

        if (isDesktopMode)
        {
            string controlsHint = playerController.GetDesktopQuestControlsHint();
            if (desktopControlsLabel.text != controlsHint)
            {
                desktopControlsLabel.text = controlsHint;
            }
        }
    }

    public void TryAdvance(int targetStepIndex, Transform hand)
    {
        if (isFireActive
            || roomBurnedOut
            || targetStepIndex != currentStep
            || currentStep >= instructions.Length)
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
            if (sugarInPot < SugarRequired)
            {
                instructionLabel.text = "手順 4 / " + instructions.Length + "\n"
                    + instructions[currentStep] + "\n瓶を傾けるだけで砂糖が鍋に入ります";
                return;
            }

            return;
        }
        else if (currentStep == 4)
        {
            if (potWaterAmount < WaterRequired)
            {
                instructionLabel.text = "手順 5 / " + instructions.Length + "\n"
                    + instructions[currentStep] + "\n水差しを傾けるだけで水が鍋に入ります";
                return;
            }

            return;
        }
        else if (currentStep == 5)
        {
            if (sugarInPot < SugarRequired || potWaterAmount < WaterRequired)
            {
                instructionLabel.text = "砂糖と水を鍋に入れてから加熱台へ運んでください";
                return;
            }

            QuestGrabbable potGrabbable = pot == null
                ? null
                : pot.GetComponent<QuestGrabbable>();
            if ((potGrabbable != null && potGrabbable.IsHeld)
                || Vector3.Distance(pot.position, HeatingPosition) > 0.3f)
            {
                instructionLabel.text = "手順 6 / " + instructions.Length + "\n"
                    + instructions[currentStep] + "\n水差しを置き、鍋を加熱台に置いてください";
                return;
            }
        }
        else if (currentStep == 6)
        {
            if (sugarInPot < SugarRequired || potWaterAmount < WaterRequired)
            {
                instructionLabel.text = "砂糖と水を鍋に入れてから加熱してください";
                return;
            }

            HeatSyrup();
        }
        else if (currentStep == 7)
        {
            StopHeating();
        }
        else if (currentStep == 8)
        {
            if (bicarbonateInPot < BicarbonateRequired)
            {
                instructionLabel.text = "手順 9 / " + instructions.Length + "\n"
                    + instructions[currentStep] + "\n重曹の瓶を傾けるだけで鍋に入ります";
                return;
            }

            return;
        }
        else if (currentStep == 9)
        {
            StirMixture();
        }
        else if (currentStep == 10)
        {
            if (Time.time < mixtureReadyAt)
            {
                instructionLabel.text = "生地が冷めるまで少し待ってください";
                return;
            }

            CreateFinishedCandy();
        }

        AdvanceStep();
    }

    private void CreateQuestDisplay()
    {
        GameObject canvasObject = new GameObject(
            "Caramel Candy Quest HUD",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        RectTransform canvasTransform = canvasObject.GetComponent<RectTransform>();

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = playerCamera;
        canvas.planeDistance = 1f;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        GameObject background = new GameObject(
            "Quest background",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform backgroundTransform = background.GetComponent<RectTransform>();
        backgroundTransform.SetParent(canvasTransform, false);
        backgroundTransform.anchorMin = new Vector2(0.5f, 1f);
        backgroundTransform.anchorMax = new Vector2(0.5f, 1f);
        backgroundTransform.pivot = new Vector2(0.5f, 1f);
        backgroundTransform.anchoredPosition = new Vector2(0f, -90f);
        backgroundTransform.sizeDelta = new Vector2(560f, 280f);
        background.GetComponent<Image>().color = new Color(0.055f, 0.11f, 0.105f, 0.65f);
        background.GetComponent<Image>().raycastTarget = false;

        Text titleLabel = CreateLabel(
            backgroundTransform,
            "Quest title",
            "クエスト：カルメ焼きを制作せよ",
            new Vector2(20f, -18f),
            new Vector2(520f, 42f),
            26,
            FontStyle.Bold,
            Color.white);
        SetTopLeftLabelLayout(titleLabel.rectTransform);
        titleLabel.alignment = TextAnchor.MiddleLeft;

        instructionLabel = CreateLabel(
            backgroundTransform,
            "Current instruction",
            string.Empty,
            new Vector2(20f, -64f),
            new Vector2(520f, 92f),
            22,
            FontStyle.Normal,
            new Color32(220, 230, 219, 255));
        SetTopLeftLabelLayout(instructionLabel.rectTransform);
        instructionLabel.alignment = TextAnchor.UpperLeft;

        desktopControlsLabel = CreateLabel(
            backgroundTransform,
            "Desktop controls hint",
            string.Empty,
            new Vector2(20f, -166f),
            new Vector2(520f, 100f),
            18,
            FontStyle.Normal,
            new Color32(190, 210, 204, 255));
        SetTopLeftLabelLayout(desktopControlsLabel.rectTransform);
        desktopControlsLabel.alignment = TextAnchor.UpperLeft;
        desktopControlsLabel.gameObject.SetActive(playerController != null && playerController.IsDesktopMode);

        GameObject fireAlert = CreateFireAlertPanel(canvasTransform);
        fireAlertGroup = fireAlert.GetComponent<CanvasGroup>();
        fireAlertLabel = fireAlert.GetComponentInChildren<Text>();
        fireAlert.SetActive(false);

        GameObject failurePanel = new GameObject(
            "Fire game over overlay",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform failureRect = failurePanel.GetComponent<RectTransform>();
        failureRect.SetParent(canvasTransform, false);
        failureRect.anchorMin = Vector2.zero;
        failureRect.anchorMax = Vector2.one;
        failureRect.offsetMin = Vector2.zero;
        failureRect.offsetMax = Vector2.zero;
        failurePanel.GetComponent<Image>().color = new Color(0.08f, 0.015f, 0.01f, 0.88f);
        Text failureLabel = CreateLabel(
            failureRect,
            "Fire game over text",
            "火災が部屋全体に広がった\n実験失敗",
            Vector2.zero,
            new Vector2(900f, 220f),
            42,
            FontStyle.Bold,
            new Color32(255, 225, 210, 255));
        failureLabel.alignment = TextAnchor.MiddleCenter;
        failurePanel.SetActive(false);
        fireFailureOverlay = failurePanel;
    }

    private GameObject CreateFireAlertPanel(Transform canvasTransform)
    {
        GameObject alert = new GameObject(
            "Fire alert",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup));
        RectTransform alertRect = alert.GetComponent<RectTransform>();
        alertRect.SetParent(canvasTransform, false);
        alertRect.anchorMin = new Vector2(0.5f, 0f);
        alertRect.anchorMax = new Vector2(0.5f, 0f);
        alertRect.pivot = new Vector2(0.5f, 0f);
        alertRect.anchoredPosition = new Vector2(0f, 190f);
        alertRect.sizeDelta = new Vector2(760f, 106f);
        alert.GetComponent<Image>().color = new Color(0.3f, 0.035f, 0.015f, 0.94f);
        alert.GetComponent<Image>().raycastTarget = false;
        alert.GetComponent<CanvasGroup>().alpha = 1f;
        Text label = CreateLabel(
            alertRect,
            "Fire alert text",
            string.Empty,
            Vector2.zero,
            new Vector2(720f, 96f),
            24,
            FontStyle.Bold,
            new Color32(255, 240, 225, 255));
        label.alignment = TextAnchor.MiddleCenter;
        return alert;
    }

    private static void SetTopLeftLabelLayout(RectTransform labelTransform)
    {
        labelTransform.anchorMin = new Vector2(0f, 1f);
        labelTransform.anchorMax = new Vector2(0f, 1f);
        labelTransform.pivot = new Vector2(0f, 1f);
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
        bicarbonatePowder = powder.transform;
        Object.Destroy(powder.GetComponent<Collider>());
        bicarbonateCrystals = new GameObject("Bicarbonate crystals").transform;
        bicarbonateCrystals.SetParent(jar.transform, false);
        for (int i = 0; i < 18; i++)
        {
            float angle = i * 2.39996323f;
            float radius = 0.18f + (i % 3) * 0.05f;
            CreateCrystal(
                bicarbonateCrystals,
                "Bicarbonate crystal",
                new Vector3(Mathf.Cos(angle) * radius, -0.2f + (i % 4) * 0.008f, Mathf.Sin(angle) * radius),
                0.05f + (i % 3) * 0.012f,
                bicarbonateMaterial,
                i);
        }
        sodiumBicarbonate = jar.transform;
        SetStepTarget(0, jar.transform);
        SetStepTarget(8, jar.transform);
        jar.AddComponent<QuestGrabbable>().Configure(0.25f);
        sodiumTarget = jar.AddComponent<CaramelCandyQuestTarget>();
        sodiumTarget.Configure(this, 0);

        GameObject ladleObject = new GameObject("Ladle");
        ladleObject.transform.position = new Vector3(10.2f, 1.05f, 2.1f);
        CreateBoxPart(
            "Ladle handle", ladleObject.transform,
            new Vector3(0f, 0.12f, 0f), new Vector3(0.055f, 0.34f, 0.055f), toolMaterial);
        CreateBoxPart(
            "Ladle scoop", ladleObject.transform,
            new Vector3(0f, -0.07f, 0f), new Vector3(0.16f, 0.055f, 0.12f), toolMaterial);
        ladle = ladleObject.transform;
        ladleObject.AddComponent<BoxCollider>().size = new Vector3(0.18f, 0.45f, 0.18f);
        SetStepTarget(1, ladle);
        ladleObject.AddComponent<QuestGrabbable>().Configure(0.15f);
        ladleTarget = ladleObject.AddComponent<CaramelCandyQuestTarget>();
        ladleTarget.Configure(this, 1);
    }

    private void CreateExperimentStation()
    {
        Transform preparationRoom = GameObject.Find("Caramel Candy Material Store")?.transform;
        GameObject worktop = preparationRoom == null
            ? null
            : preparationRoom.Find("Preparation worktop")?.gameObject;
        if (worktop != null)
        {
            worktop.AddComponent<CaramelCandyQuestTarget>().Configure(this, 2);
            SetStepTarget(2, worktop.transform);
        }

        CreateHeatingStation();
        CreatePot(new Vector3(9.15f, 1.15f, PotZ));
        CreateTargetBox(
            "Heating plate placement button", new Vector3(8.75f, 1.04f, 1.82f),
            new Vector3(0.14f, 0.12f, 0.14f), toolMaterial, 5);
        CreateTargetBox(
            "Heating start button", new Vector3(9.1f, 1.04f, 1.82f),
            new Vector3(0.14f, 0.12f, 0.14f), candyMaterial, 6);
        CreateTargetBox(
            "Heating stop switch", new Vector3(9.45f, 1.04f, 1.82f),
            new Vector3(0.14f, 0.12f, 0.14f), equipmentMaterial, 7);
        CreateTargetBox(
            "Cooling tray", new Vector3(10.2f, 1.01f, 2.5f),
            new Vector3(0.68f, 0.08f, 0.48f), toolMaterial, 10);
    }

    private void CreateHeatingStation()
    {
        GameObject basePlate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        basePlate.name = "Heating plate";
        basePlate.transform.position = new Vector3(PotX, 0.975f, PotZ);
        basePlate.transform.localScale = new Vector3(0.58f, 0.055f, 0.58f);
        basePlate.GetComponent<MeshRenderer>().sharedMaterial = equipmentMaterial;
        Object.Destroy(basePlate.GetComponent<Collider>());

        GameObject heatingSurface = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        heatingSurface.name = "Heater surface";
        heatingSurface.transform.position = new Vector3(PotX, 1.035f, PotZ);
        heatingSurface.transform.localScale = new Vector3(0.44f, 0.015f, 0.44f);
        heatingSurface.GetComponent<MeshRenderer>().sharedMaterial = heaterGlowMaterial;
        Object.Destroy(heatingSurface.GetComponent<Collider>());
    }

    private void CreateFireSystem()
    {
        fireExtinguisher = GameObject.Find("Fire extinguisher")?.transform;
        if (fireExtinguisher != null && fireExtinguisher.Find("Tank shell") == null)
        {
            Material extinguisherRubberMaterial =
                CreateMaterial(new Color32(20, 20, 20, 255), 0.05f);
            SimplifyFireExtinguisherModel(extinguisherRubberMaterial);
        }

        fireOuterMaterial = CreateMaterial(new Color32(255, 91, 18, 255), 0.35f);
        fireInnerMaterial = CreateMaterial(new Color32(255, 208, 64, 255), 0.25f);
        smokeMaterial = CreateMaterial(new Color32(56, 49, 45, 205), 0.15f);
        fireFlameMesh = CreateFireFlameMesh();
        ConfigureEmission(fireOuterMaterial, new Color32(255, 74, 12, 255));
        ConfigureEmission(fireInnerMaterial, new Color32(255, 190, 48, 255));

        fireVisualRoot = new GameObject("Virtual fire effects").transform;
        fireVisualRoot.SetParent(labRoot, false);
        fireVisuals = new GameObject[FireSpreadPositions.Length];
        for (int i = 0; i < FireSpreadPositions.Length; i++)
        {
            GameObject cluster = new GameObject("Fire spread " + (i + 1));
            cluster.transform.SetParent(fireVisualRoot, false);
            cluster.transform.position = FireSpreadPositions[i];
            fireVisuals[i] = cluster;

            CreateFireOrb(
                cluster.transform,
                "Outer flame",
                new Vector3(0f, 0.24f, 0f),
                new Vector3(0.42f, 0.64f, 0.42f),
                fireOuterMaterial,
                true);
            CreateFireOrb(
                cluster.transform,
                "Inner flame",
                new Vector3(0f, 0.25f, 0f),
                new Vector3(0.22f, 0.42f, 0.22f),
                fireInnerMaterial,
                true);
            CreateFireOrb(
                cluster.transform,
                "Flame tip",
                new Vector3(0.12f, 0.57f, 0f),
                new Vector3(0.17f, 0.36f, 0.17f),
                fireOuterMaterial,
                true);
            CreateFireOrb(
                cluster.transform,
                "Smoke",
                new Vector3(0f, 0.9f, 0f),
                new Vector3(0.48f, 0.38f, 0.48f),
                smokeMaterial,
                false);
            GameObject fireLightObject = new GameObject("Fire glow");
            fireLightObject.transform.SetParent(cluster.transform, false);
            fireLightObject.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            Light fireLight = fireLightObject.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = Color.white;
            fireLight.intensity = fireFlickerSettings.baseIntensity;
            fireLight.range = 3.5f;
            fireLight.shadows = LightShadows.None;
            fireLightObject.AddComponent<FireFlicker>().Configure(fireFlickerSettings);

            cluster.SetActive(false);
        }

        extinguisherSprayHandle = GameObject.Find("Extinguisher spray handle")?.transform;
        GameObject nozzle = new GameObject("Extinguisher powder nozzle");
        nozzle.transform.SetParent(labRoot, false);
        nozzle.transform.position = extinguisherSprayHandle != null
            ? extinguisherSprayHandle.position
            : fireExtinguisher != null
                ? fireExtinguisher.TransformPoint(new Vector3(0.56f, 0.66f, 0f))
                : labRoot.position;

        extinguisherPowderSpray = nozzle.AddComponent<FireExtinguisherPowderSpray>();
    }

    private void SimplifyFireExtinguisherModel(Material rubberMaterial)
    {
        if (fireExtinguisher == null)
        {
            return;
        }

        if (fireExtinguisher.Find("Tank shell") != null)
        {
            return;
        }

        string[] extraPartNames =
        {
            "Extinguisher instruction label",
            "Extinguisher valve",
            "Extinguisher nozzle",
            "Extinguisher gauge rim",
            "Extinguisher gauge face",
            "Extinguisher gauge needle"
        };
        foreach (string partName in extraPartNames)
        {
            GameObject extraPart = GameObject.Find(partName);
            if (extraPart != null)
            {
                extraPart.SetActive(false);
                Object.Destroy(extraPart);
            }
        }

        Transform hose = GameObject.Find("Extinguisher hose")?.transform;
        if (hose != null)
        {
            hose.SetParent(fireExtinguisher, false);
            hose.localPosition = new Vector3(0.56f, 0.66f, 0f);
            hose.localScale = new Vector3(0.12f, 0.46f, 0.12f);
            hose.localEulerAngles = Vector3.zero;
            hose.GetComponent<MeshRenderer>().sharedMaterial = rubberMaterial;
        }

        Transform sprayHandle = GameObject.Find("Extinguisher spray handle")?.transform
            ?? GameObject.Find("Extinguisher carry handle")?.transform;
        if (sprayHandle != null)
        {
            sprayHandle.SetParent(fireExtinguisher, false);
            sprayHandle.name = "Extinguisher spray handle";
            sprayHandle.localPosition = new Vector3(0.45f, 1.03f, 0f);
            sprayHandle.localScale = new Vector3(0.12f, 0.32f, 0.12f);
            sprayHandle.localEulerAngles = new Vector3(0f, 0f, 90f);
            sprayHandle.GetComponent<MeshRenderer>().sharedMaterial = rubberMaterial;
        }
    }

    private static void ConfigureEmission(Material material, Color color)
    {
        if (material.HasProperty("_EmissionColor"))
        {
            material.SetColor("_EmissionColor", color);
            material.EnableKeyword("_EMISSION");
        }
    }

    private void CreateFireOrb(
        Transform parent,
        string objectName,
        Vector3 localPosition,
        Vector3 localScale,
        Material material,
        bool animate)
    {
        GameObject visual;
        if (animate)
        {
            visual = new GameObject(objectName);
            visual.AddComponent<MeshFilter>().sharedMesh = fireFlameMesh;
        }
        else
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(visual.GetComponent<Collider>());
        }

        visual.name = objectName;
        visual.transform.SetParent(parent, false);
        visual.transform.localPosition = localPosition;
        visual.transform.localScale = localScale;
        MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
        if (renderer == null)
        {
            renderer = visual.AddComponent<MeshRenderer>();
        }

        renderer.sharedMaterial = material;
        if (animate)
        {
            fireFlames.Add(visual.transform);
            fireFlameBaseScales.Add(localScale);
        }
    }

    private static Mesh CreateFireFlameMesh()
    {
        const int radialSegments = 12;
        float[] heights = { 0f, 0.14f, 0.36f, 0.61f, 0.84f, 1f };
        float[] radii = { 0.28f, 0.42f, 0.37f, 0.27f, 0.15f, 0.055f };
        float[] centerX = { 0f, -0.02f, 0.015f, 0.07f, 0.06f, 0.11f };
        float[] centerZ = { 0f, 0.01f, -0.015f, 0.025f, 0.01f, 0.025f };
        List<Vector3> vertices = new List<Vector3>(heights.Length * radialSegments + 2);
        List<int> triangles = new List<int>(heights.Length * radialSegments * 6);

        for (int ring = 0; ring < heights.Length; ring++)
        {
            for (int segment = 0; segment < radialSegments; segment++)
            {
                float angle = segment * Mathf.PI * 2f / radialSegments;
                vertices.Add(new Vector3(
                    centerX[ring] + Mathf.Cos(angle) * radii[ring],
                    heights[ring],
                    centerZ[ring] + Mathf.Sin(angle) * radii[ring]));
            }
        }

        int bottomCenter = vertices.Count;
        vertices.Add(Vector3.zero);
        int tip = vertices.Count;
        vertices.Add(new Vector3(0.16f, 1.16f, 0.04f));

        for (int ring = 0; ring < heights.Length - 1; ring++)
        {
            int lowerRing = ring * radialSegments;
            int upperRing = (ring + 1) * radialSegments;
            for (int segment = 0; segment < radialSegments; segment++)
            {
                int next = (segment + 1) % radialSegments;
                int lower = lowerRing + segment;
                int lowerNext = lowerRing + next;
                int upper = upperRing + segment;
                int upperNext = upperRing + next;
                triangles.Add(lower);
                triangles.Add(upper);
                triangles.Add(upperNext);
                triangles.Add(lower);
                triangles.Add(upperNext);
                triangles.Add(lowerNext);
            }
        }

        int topRing = (heights.Length - 1) * radialSegments;
        for (int segment = 0; segment < radialSegments; segment++)
        {
            int next = (segment + 1) % radialSegments;
            triangles.Add(topRing + segment);
            triangles.Add(tip);
            triangles.Add(topRing + next);
            triangles.Add(bottomCenter);
            triangles.Add(segment);
            triangles.Add((segment + 1) % radialSegments);
        }

        Mesh mesh = new Mesh();
        mesh.name = "Tapered flame";
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    public void UpdateFireExtinguisherSpray(
        QuestGrabbable extinguisher,
        Transform aim,
        bool spraying)
    {
        if (!isFireActive
            || roomBurnedOut
            || !spraying
            || extinguisher == null
            || extinguisher.gameObject.name != "Fire extinguisher"
            || aim == null)
        {
            extinguisherProgress = 0f;
            SetExtinguisherSpray(false, Vector3.zero);
            return;
        }

        Transform target = FindAimedFire(aim);
        if (target == null)
        {
            extinguisherProgress = 0f;
            SetExtinguisherSpray(false, Vector3.zero);
            return;
        }

        extinguisherProgress += Time.deltaTime;
        SetExtinguisherSpray(true, aim.forward);
        if (extinguisherProgress >= FireExtinguishDuration)
        {
            ExtinguishFire();
        }
    }

    private void SetExtinguisherSpray(bool spraying, Vector3 direction)
    {
        if (extinguisherPowderSpray != null)
        {
            Vector3 origin = extinguisherSprayHandle != null
                ? extinguisherSprayHandle.position
                : fireExtinguisher != null
                    ? fireExtinguisher.TransformPoint(new Vector3(0.56f, 0.66f, 0f))
                    : extinguisherPowderSpray.transform.position;
            extinguisherPowderSpray.SetSpraying(spraying, origin, direction);
        }
    }

    private Transform FindAimedFire(Transform aim)
    {
        Transform bestTarget = null;
        float bestAlignment = 0.86f;
        for (int i = 0; i < fireVisuals.Length; i++)
        {
            if (!fireVisuals[i].activeSelf)
            {
                continue;
            }

            Vector3 direction = fireVisuals[i].transform.position - aim.position;
            float distance = direction.magnitude;
            if (distance > FireExtinguisherRange || distance < 0.1f)
            {
                continue;
            }

            float alignment = Vector3.Dot(aim.forward, direction / distance);
            if (alignment > bestAlignment)
            {
                bestAlignment = alignment;
                bestTarget = fireVisuals[i].transform;
            }
        }

        return bestTarget;
    }

    private void UpdateFire()
    {
        if (!isFireActive && !roomBurnedOut)
        {
            return;
        }

        for (int i = 0; i < fireFlames.Count; i++)
        {
            float flicker = 0.86f + Mathf.Sin(Time.time * 12f + i * 1.7f) * 0.14f;
            fireFlames[i].localScale = fireFlameBaseScales[i] * flicker;
        }

        if (!isFireActive)
        {
            return;
        }

        float elapsed = Time.time - fireStartedAt;
        for (int i = 1; i < fireVisuals.Length; i++)
        {
            float spreadAt = (FireBurnoutDuration - 5f) * i / (fireVisuals.Length - 1f);
            if (elapsed >= spreadAt && !fireVisuals[i].activeSelf)
            {
                fireVisuals[i].SetActive(true);
            }
        }

        if (fireAlertLabel != null)
        {
            int remaining = Mathf.Max(Mathf.CeilToInt(FireBurnoutDuration - elapsed), 0);
            if (remaining != lastFireAlertSecond)
            {
                lastFireAlertSecond = remaining;
                fireAlertLabel.text = "火災発生！消火器を持って炎に向けて操作してください\n"
                    + "部屋が全焼するまで: " + remaining + " 秒";
            }
        }

        if (elapsed >= FireBurnoutDuration)
        {
            BurnOutRoom();
        }
    }

    private void StartFire()
    {
        isHeating = false;
        isFireActive = true;
        fireStartedAt = Time.time;
        extinguisherProgress = 0f;
        lastFireAlertSecond = -1;
        heaterGlowMaterial.color = new Color32(190, 32, 13, 255);
        fireVisuals[0].SetActive(true);
        if (instructionLabel != null)
        {
            instructionLabel.text = "加熱しすぎで火災が発生した！";
        }

        fireAlertGroup.gameObject.SetActive(true);
    }

    private void ExtinguishFire()
    {
        isFireActive = false;
        extinguisherProgress = 0f;
        SetExtinguisherSpray(false, Vector3.zero);
        for (int i = 0; i < fireVisuals.Length; i++)
        {
            fireVisuals[i].SetActive(false);
        }

        heaterGlowMaterial.color = new Color32(88, 52, 43, 255);
        fireAlertGroup.gameObject.SetActive(false);
        RefreshInstruction();
    }

    private void BurnOutRoom()
    {
        isFireActive = false;
        roomBurnedOut = true;
        SetExtinguisherSpray(false, Vector3.zero);
        for (int i = 0; i < fireVisuals.Length; i++)
        {
            fireVisuals[i].SetActive(true);
        }

        Renderer[] roomRenderers = labRoot.GetComponentsInChildren<Renderer>(true);
        MaterialPropertyBlock burnedBlock = new MaterialPropertyBlock();
        Color burnedColor = new Color32(47, 33, 29, 255);
        foreach (Renderer roomRenderer in roomRenderers)
        {
            if (roomRenderer.transform.IsChildOf(fireVisualRoot))
            {
                continue;
            }

            roomRenderer.GetPropertyBlock(burnedBlock);
            burnedBlock.SetColor("_Color", burnedColor);
            burnedBlock.SetColor("_BaseColor", burnedColor);
            roomRenderer.SetPropertyBlock(burnedBlock);
        }

        fireAlertGroup.gameObject.SetActive(false);
        fireFailureOverlay.SetActive(true);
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
        PlaceOnBench(ladle, new Vector3(10.2f, 1.05f, 2.1f));
        PlaceOnBench(sugarContainer.transform, new Vector3(9.55f, 1.08f, 3f));
        PlaceOnBench(waterContainer.transform, new Vector3(10.4f, 1.08f, 3f));
        PlaceOnBench(sodiumBicarbonate, new Vector3(8.55f, 1.08f, 3f));
        sodiumTarget.Configure(this, 8);
    }

    private static void PlaceOnBench(Transform item, Vector3 position)
    {
        if (item == null)
        {
            return;
        }

        QuestGrabbable grabbable = item.GetComponent<QuestGrabbable>();
        if (grabbable != null)
        {
            grabbable.Release(Vector3.zero);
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
        if (finishedCandy != null)
        {
            return;
        }

        finishedCandy = new GameObject("Finished caramel candy");
        finishedCandy.transform.position = new Vector3(10.2f, 1.04f, 2.5f);
        GameObject candyBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        candyBase.name = "Caramel honeycomb base";
        candyBase.transform.SetParent(finishedCandy.transform, false);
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
            bubble.transform.SetParent(finishedCandy.transform, false);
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
        pot.AddComponent<QuestGrabbable>().Configure(0.65f);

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
        UpdatePotWaterSurface();
        liquid.SetActive(false);
        Object.Destroy(liquid.GetComponent<Collider>());

        sugarCrystals = new GameObject("Sugar crystals in pot").transform;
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
        pot.AddComponent<CaramelCandyQuestTarget>().Configure(this, 9);
        SetStepTarget(9, pot.transform);
        foamBubbles.gameObject.SetActive(false);
    }

    private void CreateSugarContainer()
    {
        GameObject container = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        container.name = "Sugar jar";
        container.transform.position = new Vector3(9.55f, 1.08f, 3f);
        container.transform.localScale = new Vector3(0.18f, 0.16f, 0.18f);
        container.GetComponent<MeshRenderer>().sharedMaterial = CreateGlassMaterial();

        GameObject sugar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        sugar.name = "Sugar in jar";
        sugar.transform.SetParent(container.transform, false);
        sugar.transform.localPosition = new Vector3(0f, -0.07f, 0f);
        sugar.transform.localScale = new Vector3(0.72f, 0.25f, 0.72f);
        sugar.GetComponent<MeshRenderer>().sharedMaterial = sugarMaterial;
        sugarContainerPowder = sugar.transform;
        Object.Destroy(sugar.GetComponent<Collider>());

        sugarContainer = container.AddComponent<QuestGrabbable>();
        sugarContainer.Configure(0.3f);
        container.AddComponent<CaramelCandyQuestTarget>().Configure(this, 3);
        SetStepTarget(3, container.transform);
    }

    private void CreateWaterContainer()
    {
        GameObject container = new GameObject("Water flask");
        container.transform.position = new Vector3(10.4f, 1.08f, 3f);
        container.AddComponent<CapsuleCollider>().radius = 0.065f;
        container.GetComponent<CapsuleCollider>().height = 0.29f;
        waterContainer = container.AddComponent<QuestGrabbable>();
        waterContainer.Configure(0.3f);
        container.AddComponent<CaramelCandyQuestTarget>().Configure(this, 4);
        SetStepTarget(4, container.transform);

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
        UpdateContainerContents(bottleWaterSurface, remainingWater, InitialWater);

        ingredientStream = new GameObject("Pouring ingredient stream").AddComponent<LineRenderer>();
        ingredientStream.positionCount = 8;
        ingredientStream.useWorldSpace = true;
        ingredientStream.startWidth = 0.018f;
        ingredientStream.endWidth = 0.012f;
        ingredientStream.numCapVertices = 2;
        ingredientStream.sharedMaterial = waterMaterial;
        ingredientStream.enabled = false;
    }

    private void UpdatePouring()
    {
        QuestGrabbable source;
        Transform contents;
        Material streamMaterial;
        float remaining;
        float initialAmount;
        float rate;

        switch (currentStep)
        {
            case 3:
                source = sugarContainer;
                contents = sugarContainerPowder;
                streamMaterial = sugarMaterial;
                remaining = remainingSugar;
                initialAmount = InitialSugar;
                rate = 0.24f;
                break;
            case 4:
                source = waterContainer;
                contents = bottleWaterSurface;
                streamMaterial = waterMaterial;
                remaining = remainingWater;
                initialAmount = InitialWater;
                rate = 0.24f;
                break;
            case 8:
                source = sodiumBicarbonate == null ? null : sodiumBicarbonate.GetComponent<QuestGrabbable>();
                contents = bicarbonatePowder;
                streamMaterial = bicarbonateMaterial;
                remaining = remainingBicarbonate;
                initialAmount = InitialBicarbonate;
                rate = 0.08f;
                break;
            default:
                ingredientStream.enabled = false;
                return;
        }

        bool isEasyPourStep = currentStep == 3 || currentStep == 4 || currentStep == 8;
        if (source == null
            || !source.IsHeld
            || remaining <= 0f
            || Vector3.Dot(source.transform.up, Vector3.up) >= (isEasyPourStep ? 0.85f : 0.45f))
        {
            ingredientStream.enabled = false;
            return;
        }

        Vector3 spout = source.transform.TransformPoint(new Vector3(0f, 0.18f, 0f));
        Vector3 localSpout = pot.InverseTransformPoint(spout);
        bool overPot = isEasyPourStep
            || (localSpout.y >= 0.08f
                && localSpout.y <= 0.45f
                && new Vector2(localSpout.x, localSpout.z).sqrMagnitude <= 0.0256f);
        float poured = Mathf.Min(remaining, Time.deltaTime * rate);
        remaining -= poured;
        SetRemainingIngredientAmount(currentStep, remaining);
        UpdateContainerContents(contents, remaining, initialAmount);

        Vector3 streamEnd;
        if (overPot)
        {
            if (currentStep == 3)
            {
                sugarInPot += poured;
                sugarCrystals.gameObject.SetActive(sugarInPot > 0f);
            }
            else if (currentStep == 4)
            {
                potWaterAmount += poured;
            }
            else
            {
                bicarbonateInPot += poured;
            }

            UpdatePotWaterSurface();
            streamEnd = pot.TransformPoint(
                new Vector3(0f, -0.105f + GetPotLiquidHeight() * 0.5f, 0f));
        }
        else
        {
            streamEnd = new Vector3(spout.x, 0.02f, spout.z);
        }

        ingredientStream.sharedMaterial = streamMaterial;
        UpdateWaterStream(spout, streamEnd);
    }

    private void SetRemainingIngredientAmount(int step, float amount)
    {
        if (step == 3)
        {
            remainingSugar = amount;
        }
        else if (step == 4)
        {
            remainingWater = amount;
        }
        else
        {
            remainingBicarbonate = amount;
        }
    }

    private void UpdateContainerContents(Transform contents, float amount, float initialAmount)
    {
        float fill = Mathf.Clamp01(amount / initialAmount);
        if (contents == bottleWaterSurface)
        {
            float halfHeight = fill * 0.07f;
            contents.localScale = new Vector3(0.075f, halfHeight, 0.075f);
            contents.localPosition = new Vector3(0f, -0.12f + halfHeight, 0f);
        }
        else
        {
            float halfHeight = 0.25f * fill;
            contents.localScale = new Vector3(0.72f, halfHeight, 0.72f);
            contents.localPosition = new Vector3(0f, -0.75f + halfHeight, 0f);
            if (contents == bicarbonatePowder && bicarbonateCrystals != null)
            {
                bicarbonateCrystals.gameObject.SetActive(fill > 0.05f);
            }
        }

        contents.gameObject.SetActive(fill > 0.01f);
    }

    private float GetPotLiquidHeight()
    {
        return Mathf.Clamp01(potWaterAmount / InitialWater + sugarInPot / InitialSugar * 0.22f)
            * 0.14f;
    }

    private void UpdatePotWaterSurface()
    {
        float height = GetPotLiquidHeight();
        potLiquid.localPosition = new Vector3(0f, -0.105f + height * 0.5f, 0f);
        potLiquid.localScale = new Vector3(0.34f, height * 0.5f, 0.34f);
        liquidRenderer.gameObject.SetActive(height > 0.001f);
    }

    private void UpdateWaterStream(Vector3 spout, Vector3 end)
    {
        ingredientStream.enabled = true;
        for (int i = 0; i < ingredientStream.positionCount; i++)
        {
            float t = i / (ingredientStream.positionCount - 1f);
            Vector3 point = Vector3.Lerp(spout, end, t);
            point.y -= 0.12f * t * (1f - t);
            ingredientStream.SetPosition(i, point);
        }
    }

    private void PrepareSugarAndWater()
    {
        liquidRenderer.sharedMaterial = sugarWaterMaterial;
        sugarCrystals.gameObject.SetActive(false);
    }

    private void HeatSyrup()
    {
        isHeating = true;
        heatingTime = 0f;
        liquidRenderer.sharedMaterial = syrupMaterial;
        syrupMaterial.color = new Color32(221, 193, 139, 255);
        heaterGlowMaterial.color = new Color32(241, 85, 35, 255);
    }

    private void UpdateHeating()
    {
        if (!isHeating)
        {
            return;
        }

        heatingTime += Time.deltaTime;
        float progress = Mathf.Clamp01(heatingTime / 12f);
        syrupMaterial.color = Color.Lerp(
            new Color32(221, 193, 139, 255),
            new Color32(176, 91, 39, 255),
            progress);
        if (heatingTime >= FireStartTime)
        {
            StartFire();
        }
        else if (heatingTime >= OverheatWarningTime && instructionLabel != null)
        {
            instructionLabel.text = "過加熱です！今すぐ加熱を止めてください";
        }
    }

    private void StopHeating()
    {
        isHeating = false;
        mixtureReadyAt = Time.time + 3f;
        heaterGlowMaterial.color = new Color32(88, 52, 43, 255);
    }

    private void AddBicarbonate()
    {
        bicarbonateSprinkle.gameObject.SetActive(true);
        syrupMaterial.color = new Color32(216, 145, 71, 255);
    }

    private void StirMixture()
    {
        syrupMaterial.color = new Color32(207, 130, 53, 255);
        bicarbonateSprinkle.gameObject.SetActive(false);
        foamBubbles.gameObject.SetActive(true);
        mixtureReadyAt = Time.time + 3f;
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

        if (currentStep >= instructions.Length)
        {
            instructionLabel.text = "完成\nカルメ焼きの断面を観察しよう";
        }
        else if (currentStep == 2)
        {
            instructionLabel.text = "手順 3 / " + instructions.Length + "\n"
                + instructions[currentStep] + "\n材料とお玉は自動で並びます";
        }
        else
        {
            instructionLabel.text = "手順 " + (currentStep + 1) + " / " + instructions.Length
                + "\n" + instructions[currentStep];
        }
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
        SetStepTarget(targetStepIndex, targetObject.transform);
        return targetObject;
    }

    private void SetStepTarget(int stepIndex, Transform target)
    {
        if (stepIndex < 0 || stepIndex >= stepTargets.Length)
        {
            return;
        }

        stepTargets[stepIndex] = target;
        stepTargetColliders[stepIndex] = target == null ? null : target.GetComponent<Collider>();
    }

    private void ValidateStepTargets()
    {
        for (int step = 0; step < instructions.Length; step++)
        {
            Transform target = stepTargets[step];
            Collider targetCollider = stepTargetColliders[step];
            if (target == null || targetCollider == null || !targetCollider.enabled)
            {
                Debug.LogError(
                    "Caramel candy step " + (step + 1) + " has no active marker target collider.",
                    this);
                continue;
            }

            if (target.GetComponent<CaramelCandyQuestTarget>() == null)
            {
                Debug.LogError(
                    "Caramel candy step " + (step + 1) + " has no interaction target.",
                    this);
            }

            bool requiresGrabbable = step == 0
                || step == 1
                || step == 3
                || step == 4
                || step == 8
                || step == 9;
            if (requiresGrabbable && target.GetComponent<QuestGrabbable>() == null)
            {
                Debug.LogError(
                    "Caramel candy step " + (step + 1) + " has no grabbable item.",
                    this);
            }
        }
    }

    private void CreateStepMarker()
    {
        stepMarkerMaterial = CreateMaterial(new Color32(255, 195, 55, 255), 0.72f);
        if (stepMarkerMaterial.HasProperty("_EmissionColor"))
        {
            stepMarkerMaterial.SetColor("_EmissionColor", new Color32(255, 145, 22, 255));
            stepMarkerMaterial.EnableKeyword("_EMISSION");
        }

        stepMarker = new GameObject("Caramel candy next step marker").transform;

        GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        shaft.name = "Marker arrow shaft";
        shaft.transform.SetParent(stepMarker, false);
        shaft.transform.localPosition = new Vector3(0f, 0.11f, 0f);
        shaft.transform.localScale = new Vector3(0.045f, 0.12f, 0.045f);
        shaft.GetComponent<MeshRenderer>().sharedMaterial = stepMarkerMaterial;
        Object.Destroy(shaft.GetComponent<Collider>());

        GameObject arrowHead = new GameObject("Marker arrow head");
        arrowHead.transform.SetParent(stepMarker, false);
        arrowHead.transform.localPosition = new Vector3(0f, -0.01f, 0f);
        arrowHead.AddComponent<MeshFilter>().sharedMesh = CreateStepMarkerArrowMesh();
        arrowHead.AddComponent<MeshRenderer>().sharedMaterial = stepMarkerMaterial;
    }

    private void UpdateStepMarker()
    {
        if (stepMarker == null)
        {
            return;
        }

        if (currentStep >= stepTargets.Length)
        {
            if (stepMarker.gameObject.activeSelf)
            {
                stepMarker.gameObject.SetActive(false);
            }

            return;
        }

        Transform target = isFireActive ? fireExtinguisher : stepTargets[currentStep];
        Collider targetCollider = isFireActive
            ? fireExtinguisher == null ? null : fireExtinguisher.GetComponent<Collider>()
            : stepTargetColliders[currentStep];
        if (target == null || targetCollider == null || !target.gameObject.activeInHierarchy)
        {
            if (stepMarker.gameObject.activeSelf)
            {
                stepMarker.gameObject.SetActive(false);
            }

            return;
        }

        if (!stepMarker.gameObject.activeSelf)
        {
            stepMarker.gameObject.SetActive(true);
        }

        Bounds bounds = targetCollider.bounds;
        float bob = Mathf.Sin(Time.time * 2.8f) * StepMarkerBobAmount;
        stepMarker.position = new Vector3(
            bounds.center.x,
            bounds.max.y + StepMarkerHeight + bob,
            bounds.center.z);
        stepMarker.rotation = Quaternion.Euler(0f, Time.time * 35f, 0f);
    }

    private static Mesh CreateStepMarkerArrowMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "Downward tutorial marker arrow";
        mesh.vertices = new[]
        {
            new Vector3(-0.13f, 0.06f, -0.13f),
            new Vector3(0.13f, 0.06f, -0.13f),
            new Vector3(0.13f, 0.06f, 0.13f),
            new Vector3(-0.13f, 0.06f, 0.13f),
            new Vector3(0f, -0.16f, 0f)
        };
        mesh.triangles = new[]
        {
            0, 4, 1,
            1, 4, 2,
            2, 4, 3,
            3, 4, 0
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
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