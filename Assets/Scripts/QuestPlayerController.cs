using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.SpatialTracking;
using UnityEngine.UI;
using UnityEngine.XR;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class QuestPlayerController : MonoBehaviour
{
    private static readonly string[] GrabbableItemNames =
    {
        "Graduated beaker",
        "Round flask",
        "Amber sample bottle",
        "Test tube",
        "Fire extinguisher"
    };

    private const float PickupNotificationDuration = 2.4f;
    private const float DefaultDesktopLookSensitivity = 2f;
    private const float MinimumDesktopLookSensitivity = 0.5f;
    private const float MaximumDesktopLookSensitivity = 8f;
    private const float PauseMenuDistance = 1.5f;
    private const float XrDebugToggleHoldDuration = 1.2f;

    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform cameraOffset;
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform rightHand;
    [SerializeField] private Transform leftUpperArm;
    [SerializeField] private Transform leftForearm;
    [SerializeField] private Transform rightUpperArm;
    [SerializeField] private Transform rightForearm;
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float smoothTurnSpeed = 45f;
    [SerializeField] private float interactionDistance = 3f;
    [SerializeField] private float desktopLookSensitivity = DefaultDesktopLookSensitivity;
    [SerializeField] private float grabRadius = 0.28f;

    private CharacterController characterController;
    private TrackedPoseDriver trackedPoseDriver;
    private CaramelCandyTutorial caramelCandyTutorial;
    private InputDevice leftController;
    private InputDevice rightController;
    private readonly List<InputDevice> controllerDevices = new List<InputDevice>();
    private readonly List<XRNodeState> trackedNodeStates = new List<XRNodeState>();
    private Vector3 leftShoulder;
    private Vector3 rightShoulder;
    private Vector3 firstPersonCameraOffset;
    private float verticalSpeed;
    private bool isThirdPerson;
    private float desktopPitch;
    private bool isDesktopMode;
    private bool leftTriggerWasPressed;
    private bool rightTriggerWasPressed;
    private bool leftGripWasPressed;
    private bool rightGripWasPressed;
    private QuestGrabbable leftHeldObject;
    private QuestGrabbable rightHeldObject;
    private Vector3 previousLeftHandPosition;
    private Vector3 previousRightHandPosition;
    private Vector3 leftHandVelocity;
    private Vector3 rightHandVelocity;
    private bool leftHandWasTracked;
    private bool rightHandWasTracked;
    private bool desktopCursorLocked;
    private KeyCode moveForwardKey = KeyCode.W;
    private KeyCode moveBackwardKey = KeyCode.S;
    private KeyCode moveLeftKey = KeyCode.A;
    private KeyCode moveRightKey = KeyCode.D;
    private KeyCode grabKey = KeyCode.E;
    private KeyCode extinguisherKey = KeyCode.F;
    private bool pauseMenuOpen;
    private bool pauseButtonWasPressed;
    private bool pauseUiTriggerWasPressed;
    private bool swapQuestControls;
    private float pausePreviousTimeScale = 1f;
    private KeyCode? rebindingKey;
    private int rebindStartFrame;
    private Canvas pauseMenuCanvas;
    private GameObject pauseMainPanel;
    private GameObject pauseSettingsPanel;
    private GraphicRaycaster pauseMenuRaycaster;
    private readonly Text[] keyBindingLabels = new Text[6];
    private Button questLayoutButton;
    private Text settingsStatusLabel;
    private Text pickupNotificationLabel;
    private CanvasGroup pickupNotificationCanvasGroup;
    private float pickupNotificationHideAt;
    private Canvas xrDebugCanvas;
    private Text xrDebugLabel;
    private bool xrDebugModeEnabled;
    private bool xrDebugToggleLatched;
    private float xrDebugToggleHeldFor;
    private float nextXrDebugRefreshAt;
    private float nextXrDebugLogAt;
    private readonly StringBuilder xrDebugText = new StringBuilder(768);

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        leftShoulder = new Vector3(-0.22f, 1.34f, 0.08f);
        rightShoulder = new Vector3(0.22f, 1.34f, 0.08f);
        RefreshDevices();
    }

    private void OnEnable()
    {
        InputDevices.deviceConnected += OnDeviceConnected;
        InputDevices.deviceDisconnected += OnDeviceDisconnected;
        RefreshDevices();
        Application.onBeforeRender += KeepCameraInsideCharacterController;
    }

    private void OnDisable()
    {
        InputDevices.deviceConnected -= OnDeviceConnected;
        InputDevices.deviceDisconnected -= OnDeviceDisconnected;
        Application.onBeforeRender -= KeepCameraInsideCharacterController;
        SetDesktopCursorLocked(false);
        SetPauseMenuVisible(false);
    }

    private void Start()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        if (cameraOffset == null && playerCamera != null)
        {
            cameraOffset = playerCamera.transform.parent;
            if (cameraOffset != null)
            {
                firstPersonCameraOffset = cameraOffset.localPosition;
            }
        }

        SetDesktopMode(Application.isEditor && !XRSettings.isDeviceActive);
        LoadControlSettings();
        CreatePickupNotification();
        CreatePauseMenu();
        CreateXrDebugOverlay();
        RegisterSceneGrabbables();
        caramelCandyTutorial = GetComponent<CaramelCandyTutorial>();
        if (caramelCandyTutorial == null)
        {
            caramelCandyTutorial = gameObject.AddComponent<CaramelCandyTutorial>();
        }

        caramelCandyTutorial.Initialize(playerCamera);
    }

    private void Update()
    {
        UpdatePickupNotification();
        UpdateXrDebugOverlay();
        bool pauseMenuWasOpen = pauseMenuOpen;

        if (isDesktopMode)
        {
            if (Input.GetKeyDown(KeyCode.Escape) && !pauseMenuOpen)
            {
                SetPauseMenuVisible(true);
            }
        }
        else
        {
            UpdatePauseButton();
        }

        UpdateDebugModeToggle();

        if (pauseMenuOpen)
        {
            if (pauseMenuWasOpen)
            {
                UpdatePauseMenuInput();
            }

            return;
        }

        if (pauseMenuWasOpen)
        {
            return;
        }
        if (Input.GetKeyDown(KeyCode.F5))
        {
            SetThirdPersonView(!isThirdPerson);
        }

        bool shouldUseDesktopControls = Application.isEditor && !XRSettings.isDeviceActive;
        if (shouldUseDesktopControls != isDesktopMode)
        {
            SetDesktopMode(shouldUseDesktopControls);
        }

        if (isDesktopMode)
        {
            SetDesktopCursorLocked(Input.GetMouseButton(1));
            UpdateDesktopLook();
            UpdateDesktopHands();
            UpdateHandVelocity(leftHand, ref previousLeftHandPosition, ref leftHandVelocity);
            if (caramelCandyTutorial != null && playerCamera != null)
            {
                caramelCandyTutorial.UpdateFireExtinguisherSpray(
                    leftHeldObject,
                    playerCamera.transform,
                    Input.GetKey(extinguisherKey));
            }

            if (Input.GetMouseButtonDown(0) && playerCamera != null)
            {
                Ray mouseRay = playerCamera.ScreenPointToRay(Input.mousePosition);
                QuestGrabbable interactedObject = TryInteract(mouseRay, leftHand);
                if (interactedObject == null)
                {
                    interactedObject = TryGrabFromRay(mouseRay, leftHand);
                }

                if (interactedObject != null)
                {
                    leftHeldObject = interactedObject;
                }
                else if (leftHeldObject != null
                    && !Input.GetKey(KeyCode.E)
                    && ShouldReleaseHeldObjectOnDesktopClick(mouseRay))
                {
                    ReleaseHeldObject(ref leftHeldObject, leftHandVelocity);
                }
            }

            if (leftHeldObject == null && Input.GetKeyDown(grabKey) && playerCamera != null)
            {
                leftHeldObject = TryGrabFromRay(
                    new Ray(playerCamera.transform.position, playerCamera.transform.forward),
                    leftHand);
            }

            if (Input.GetKeyUp(grabKey) && !Input.GetMouseButton(0))
            {
                ReleaseHeldObject(ref leftHeldObject, leftHandVelocity);
            }

            UpdateMovement(GetDesktopMovementInput(), Vector2.zero);
            return;
        }

        if (!IsControllerDevice(leftController) || !IsControllerDevice(rightController))
        {
            RefreshDevices();
        }

        InputTracking.GetNodeStates(trackedNodeStates);
        bool leftHandTracked = UpdateTrackedHand(
            leftController, XRNode.LeftHand, leftHand, leftShoulder, leftUpperArm, leftForearm);
        bool rightHandTracked = UpdateTrackedHand(
            rightController, XRNode.RightHand, rightHand, rightShoulder, rightUpperArm, rightForearm);
        UpdateTrackedHandVelocity(
            leftHand, leftHandTracked, ref leftHandWasTracked,
            ref previousLeftHandPosition, ref leftHandVelocity);
        UpdateTrackedHandVelocity(
            rightHand, rightHandTracked, ref rightHandWasTracked,
            ref previousRightHandPosition, ref rightHandVelocity);
        Vector2 movementInput = Vector2.zero;
        Vector2 turnInput = Vector2.zero;
        leftController.TryGetFeatureValue(CommonUsages.primary2DAxis, out movementInput);
        rightController.TryGetFeatureValue(CommonUsages.primary2DAxis, out turnInput);
        UpdateMovement(movementInput, turnInput);
        UpdateInteractions();
    }

    private void LateUpdate()
    {
        KeepCameraInsideCharacterController();
    }

    public void Configure(
        Camera cameraToTrack,
        Transform cameraOffsetTransform,
        Transform leftHandTransform,
        Transform rightHandTransform,
        Transform leftUpperArmTransform,
        Transform leftForearmTransform,
        Transform rightUpperArmTransform,
        Transform rightForearmTransform)
    {
        playerCamera = cameraToTrack;
        cameraOffset = cameraOffsetTransform;
        firstPersonCameraOffset = cameraOffset.localPosition;
        leftHand = leftHandTransform;
        rightHand = rightHandTransform;
        leftUpperArm = leftUpperArmTransform;
        leftForearm = leftForearmTransform;
        rightUpperArm = rightUpperArmTransform;
        rightForearm = rightForearmTransform;
    }

    private void SetThirdPersonView(bool enabled)
    {
        if (cameraOffset == null)
        {
            return;
        }

        isThirdPerson = enabled;
        cameraOffset.localPosition = firstPersonCameraOffset
            + (isThirdPerson ? Vector3.back * 3f : Vector3.zero);
    }

    private void RefreshDevices()
    {
        leftController = default;
        rightController = default;
        InputDevices.GetDevicesWithCharacteristics(
            InputDeviceCharacteristics.Controller,
            controllerDevices);
        foreach (InputDevice device in controllerDevices)
        {
            InputDeviceCharacteristics characteristics = device.characteristics;
            if (!leftController.isValid
                && (characteristics & InputDeviceCharacteristics.Left) != 0)
            {
                leftController = device;
            }
            else if (!rightController.isValid
                && (characteristics & InputDeviceCharacteristics.Right) != 0)
            {
                rightController = device;
            }
        }

        if (!leftController.isValid)
        {
            leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        }

        if (!rightController.isValid)
        {
            rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        }
    }

    private static bool IsControllerDevice(InputDevice device)
    {
        return device.isValid
            && (device.characteristics & InputDeviceCharacteristics.Controller) != 0;
    }

    private void OnDeviceConnected(InputDevice device)
    {
        if (Debug.isDebugBuild)
        {
            Debug.LogFormat(
                "[XR Input Debug] Connected: {0}, characteristics={1}",
                device.name,
                device.characteristics);
        }

        RefreshDevices();
    }

    private void OnDeviceDisconnected(InputDevice device)
    {
        if (Debug.isDebugBuild)
        {
            Debug.LogFormat(
                "[XR Input Debug] Disconnected: {0}, characteristics={1}",
                device.name,
                device.characteristics);
        }

        leftController = default;
        rightController = default;
    }

    private void SetDesktopMode(bool enabled)
    {
        isDesktopMode = enabled;
        SetDesktopCursorLocked(false);
        if (playerCamera == null)
        {
            return;
        }

        trackedPoseDriver = playerCamera.GetComponent<TrackedPoseDriver>();
        if (trackedPoseDriver != null)
        {
            trackedPoseDriver.enabled = !enabled;
        }

        playerCamera.transform.localPosition = enabled
            ? new Vector3(0f, 1.6f, 0f)
            : Vector3.zero;
        if (enabled)
        {
            desktopPitch = Mathf.DeltaAngle(0f, playerCamera.transform.localEulerAngles.x);
        }
        else
        {
            playerCamera.transform.localRotation = Quaternion.identity;
        }
    }

    private void SetDesktopCursorLocked(bool locked)
    {
        if (desktopCursorLocked == locked)
        {
            return;
        }

        desktopCursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void UpdatePauseButton()
    {
        if (!leftController.isValid || !rightController.isValid)
        {
            RefreshDevices();
        }

        bool menuPressed = IsDeviceButtonPressed(leftController, CommonUsages.menuButton)
            || IsDeviceButtonPressed(rightController, CommonUsages.menuButton);
        bool fallbackPressed = IsDeviceButtonPressed(leftController, CommonUsages.primaryButton);
        bool pausePressed = menuPressed || fallbackPressed;
        if (pausePressed && !pauseButtonWasPressed)
        {
            SetPauseMenuVisible(!pauseMenuOpen);
        }

        pauseButtonWasPressed = pausePressed;
    }

    private static bool IsDeviceButtonPressed(InputDevice device, InputFeatureUsage<bool> feature)
    {
        return device.isValid
            && device.TryGetFeatureValue(feature, out bool pressed)
            && pressed;
    }

    private void SetPauseMenuVisible(bool visible)
    {
        if (pauseMenuOpen == visible)
        {
            return;
        }

        pauseMenuOpen = visible;
        rebindingKey = null;
        pauseUiTriggerWasPressed = false;
        SetDesktopCursorLocked(false);
        if (pauseMenuCanvas != null)
        {
            pauseMenuCanvas.gameObject.SetActive(visible);
        }

        if (visible)
        {
            pausePreviousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (pauseMainPanel != null)
            {
                ShowPauseMainPanel();
            }
        }
        else
        {
            Time.timeScale = pausePreviousTimeScale;
            leftTriggerWasPressed = GetQuestInteractionPressed(leftController);
            rightTriggerWasPressed = GetQuestInteractionPressed(rightController);
            leftGripWasPressed = GetQuestPickupPressed(leftController);
            rightGripWasPressed = GetQuestPickupPressed(rightController);
        }
    }

    private void ShowPauseMainPanel()
    {
        pauseMainPanel.SetActive(true);
        pauseSettingsPanel.SetActive(false);
    }

    private void ShowPauseSettingsPanel()
    {
        rebindingKey = null;
        UpdateKeyBindingLabels();
        settingsStatusLabel.text = "変更は自動で保存されます";
        if (!isDesktopMode)
        {
            settingsStatusLabel.text =
                "移動速度とQuest操作配置は全環境で有効、マウス感度とキー配置はPC向けです";
        }
        pauseMainPanel.SetActive(false);
        pauseSettingsPanel.SetActive(true);
    }

    private void UpdatePauseMenuInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (rebindingKey.HasValue)
            {
                rebindingKey = null;
                settingsStatusLabel.text = "キー割り当てをキャンセルしました";
                UpdateKeyBindingLabels();
            }
            else
            {
                SetPauseMenuVisible(false);
            }

            return;
        }

        if (rebindingKey.HasValue)
        {
            CaptureKeyBinding();
            return;
        }

        if (isDesktopMode || playerCamera == null)
        {
            return;
        }

        InputTracking.GetNodeStates(trackedNodeStates);
        UpdateTrackedHand(
            leftController, XRNode.LeftHand, leftHand, leftShoulder, leftUpperArm, leftForearm);
        UpdateTrackedHand(
            rightController, XRNode.RightHand, rightHand, rightShoulder, rightUpperArm, rightForearm);
        bool triggerPressed = IsTriggerPressed(leftController) || IsTriggerPressed(rightController);
        if (triggerPressed && !pauseUiTriggerWasPressed)
        {
            Transform hand = IsTriggerPressed(leftController) ? leftHand : rightHand;
            ClickPauseMenuAt(hand);
        }

        pauseUiTriggerWasPressed = triggerPressed;
    }

    private void ClickPauseMenuAt(Transform hand)
    {
        if (hand == null || EventSystem.current == null || pauseMenuRaycaster == null)
        {
            return;
        }

        Plane menuPlane = new Plane(
            playerCamera.transform.forward,
            playerCamera.transform.position
                + playerCamera.transform.forward * PauseMenuDistance);
        Ray controllerRay = new Ray(hand.position, hand.forward);
        if (!menuPlane.Raycast(controllerRay, out float distance) || distance <= 0f)
        {
            return;
        }

        Vector3 screenPoint = playerCamera.WorldToScreenPoint(controllerRay.GetPoint(distance));
        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = screenPoint
        };
        List<RaycastResult> results = new List<RaycastResult>();
        pauseMenuRaycaster.Raycast(pointerData, results);
        foreach (RaycastResult result in results)
        {
            Slider slider = result.gameObject.GetComponentInParent<Slider>();
            if (slider != null)
            {
                RectTransform sliderRect = slider.GetComponent<RectTransform>();
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    sliderRect,
                    screenPoint,
                    null,
                    out Vector2 localPoint))
                {
                    float normalizedValue = Mathf.InverseLerp(
                        sliderRect.rect.xMin,
                        sliderRect.rect.xMax,
                        localPoint.x);
                    slider.value = Mathf.Lerp(slider.minValue, slider.maxValue, normalizedValue);
                }

                return;
            }

            Button button = result.gameObject.GetComponentInParent<Button>();
            if (button != null && button.interactable)
            {
                button.onClick.Invoke();
                return;
            }
        }
    }

    private void LoadControlSettings()
    {
        desktopLookSensitivity = PlayerPrefs.GetFloat(
            "QuestPlayer.MouseSensitivity",
            DefaultDesktopLookSensitivity);
        desktopLookSensitivity = Mathf.Clamp(
            desktopLookSensitivity,
            MinimumDesktopLookSensitivity,
            MaximumDesktopLookSensitivity);
        moveSpeed = Mathf.Clamp(PlayerPrefs.GetFloat("QuestPlayer.MoveSpeed", moveSpeed), 1f, 5f);
        swapQuestControls = PlayerPrefs.GetInt("QuestPlayer.SwapQuestControls", 0) != 0;
        moveForwardKey = LoadKeyBinding("QuestPlayer.MoveForward", KeyCode.W);
        moveBackwardKey = LoadKeyBinding("QuestPlayer.MoveBackward", KeyCode.S);
        moveLeftKey = LoadKeyBinding("QuestPlayer.MoveLeft", KeyCode.A);
        moveRightKey = LoadKeyBinding("QuestPlayer.MoveRight", KeyCode.D);
        grabKey = LoadKeyBinding("QuestPlayer.Grab", KeyCode.E);
        extinguisherKey = LoadKeyBinding("QuestPlayer.Extinguisher", KeyCode.F);
    }

    public bool IsDesktopMode => isDesktopMode;

    public string GetDesktopQuestControlsHint()
    {
        return "・" + moveForwardKey + "/" + moveLeftKey + "/" + moveBackwardKey
            + "/" + moveRightKey + "キー:移動 / 右マウスボタン＋マウス:視点操作\n"
            + "・左クリック:操作・取得 / 空き場所をクリック:アイテムを置く\n"
            + "・" + grabKey + "長押し:正面のアイテムを持つ・離す / "
            + extinguisherKey + "長押し:消火";
    }

    private static KeyCode LoadKeyBinding(string preference, KeyCode defaultKey)
    {
        int savedKey = PlayerPrefs.GetInt(preference, (int)defaultKey);
        return Enum.IsDefined(typeof(KeyCode), savedKey) ? (KeyCode)savedKey : defaultKey;
    }

    private void SaveControlSettings()
    {
        PlayerPrefs.SetFloat("QuestPlayer.MouseSensitivity", desktopLookSensitivity);
        PlayerPrefs.SetFloat("QuestPlayer.MoveSpeed", moveSpeed);
        PlayerPrefs.SetInt("QuestPlayer.SwapQuestControls", swapQuestControls ? 1 : 0);
        PlayerPrefs.SetInt("QuestPlayer.MoveForward", (int)moveForwardKey);
        PlayerPrefs.SetInt("QuestPlayer.MoveBackward", (int)moveBackwardKey);
        PlayerPrefs.SetInt("QuestPlayer.MoveLeft", (int)moveLeftKey);
        PlayerPrefs.SetInt("QuestPlayer.MoveRight", (int)moveRightKey);
        PlayerPrefs.SetInt("QuestPlayer.Grab", (int)grabKey);
        PlayerPrefs.SetInt("QuestPlayer.Extinguisher", (int)extinguisherKey);
        PlayerPrefs.Save();
    }

    private Vector2 GetDesktopMovementInput()
    {
        float horizontal = (Input.GetKey(moveRightKey) ? 1f : 0f)
            - (Input.GetKey(moveLeftKey) ? 1f : 0f);
        float vertical = (Input.GetKey(moveForwardKey) ? 1f : 0f)
            - (Input.GetKey(moveBackwardKey) ? 1f : 0f);
        return new Vector2(horizontal, vertical);
    }

    private void CreatePauseMenu()
    {
        if (EventSystem.current == null)
        {
            GameObject eventSystemObject = new GameObject(
                "Pause menu event system",
                typeof(EventSystem),
                typeof(StandaloneInputModule));
            eventSystemObject.transform.SetParent(transform, false);
        }

        GameObject canvasObject = new GameObject(
            "Pause menu",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        pauseMenuCanvas = canvasObject.GetComponent<Canvas>();
        pauseMenuCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        pauseMenuCanvas.worldCamera = playerCamera;
        pauseMenuCanvas.planeDistance = PauseMenuDistance;
        pauseMenuCanvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        pauseMenuRaycaster = canvasObject.GetComponent<GraphicRaycaster>();

        GameObject overlay = new GameObject(
            "Pause menu backdrop",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform overlayRect = overlay.GetComponent<RectTransform>();
        overlayRect.SetParent(canvasObject.transform, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        overlay.GetComponent<Image>().color = new Color(0.015f, 0.025f, 0.035f, 0.82f);

        pauseMainPanel = CreateMenuPanel(canvasObject.transform, "Pause menu main panel", 690f, 660f);
        CreateMenuLabel(
            pauseMainPanel.transform,
            "Pause menu title",
            "メニュー",
            new Vector2(0f, 255f),
            new Vector2(580f, 76f),
            46,
            FontStyle.Bold);
        CreateMenuButton(pauseMainPanel.transform, "Resume button", "ゲームに戻る", 145f, ShowGame);
        CreateMenuButton(pauseMainPanel.transform, "Settings button", "設定", 35f, ShowPauseSettingsPanel);
        CreateMenuButton(pauseMainPanel.transform, "Reset button", "リセット", -75f, ResetCurrentScene);
        CreateMenuButton(pauseMainPanel.transform, "Quit button", "ゲームを終了", -185f, QuitGame);
        CreateMenuLabel(
            pauseMainPanel.transform,
            "Pause menu hint",
            "Esc / コントローラーのメニューボタンで再開",
            new Vector2(0f, -275f),
            new Vector2(600f, 42f),
            20,
            FontStyle.Normal);

        pauseSettingsPanel = CreateMenuPanel(
            canvasObject.transform,
            "Pause menu settings panel",
            920f,
            900f);
        CreateMenuLabel(
            pauseSettingsPanel.transform,
            "Settings title",
            "設定",
            new Vector2(0f, 390f),
            new Vector2(700f, 72f),
            42,
            FontStyle.Bold);
        CreateMenuLabel(
            pauseSettingsPanel.transform,
            "Sensitivity label",
            "マウス感度（PC）",
            new Vector2(-270f, 305f),
            new Vector2(300f, 50f),
            26,
            FontStyle.Normal);
        CreateRangeSlider(
            pauseSettingsPanel.transform,
            "Mouse sensitivity slider",
            new Vector2(170f, 305f),
            MinimumDesktopLookSensitivity,
            MaximumDesktopLookSensitivity,
            desktopLookSensitivity,
            value =>
            {
                desktopLookSensitivity = value;
                PlayerPrefs.SetFloat("QuestPlayer.MouseSensitivity", value);
                PlayerPrefs.Save();
            });
        CreateMenuLabel(
            pauseSettingsPanel.transform,
            "Movement speed label",
            "移動速度",
            new Vector2(-270f, 245f),
            new Vector2(300f, 50f),
            26,
            FontStyle.Normal);
        CreateRangeSlider(
            pauseSettingsPanel.transform,
            "Movement speed slider",
            new Vector2(170f, 245f),
            1f,
            5f,
            moveSpeed,
            value =>
            {
                moveSpeed = value;
                PlayerPrefs.SetFloat("QuestPlayer.MoveSpeed", value);
                PlayerPrefs.Save();
            });
        CreateMenuLabel(
            pauseSettingsPanel.transform,
            "Quest control layout label",
            "Quest操作配置",
            new Vector2(-260f, 182f),
            new Vector2(340f, 54f),
            24,
            FontStyle.Normal);
        questLayoutButton = CreateMenuButton(
            pauseSettingsPanel.transform,
            "Quest control layout button",
            string.Empty,
            new Vector2(180f, 182f),
            new Vector2(440f, 58f),
            ToggleQuestControlLayout);
        string[] bindingNames =
        {
            "前進",
            "後退",
            "左移動",
            "右移動",
            "取得 / 解放",
            "消火操作"
        };
        for (int i = 0; i < bindingNames.Length; i++)
        {
            float rowY = 112f - i * 65f;
            CreateMenuLabel(
                pauseSettingsPanel.transform,
                bindingNames[i] + " label",
                bindingNames[i],
                new Vector2(-260f, rowY),
                new Vector2(340f, 54f),
                24,
                FontStyle.Normal);
            int bindingIndex = i;
            Button bindingButton = CreateMenuButton(
                pauseSettingsPanel.transform,
                bindingNames[i] + " binding button",
                string.Empty,
                new Vector2(180f, rowY),
                new Vector2(300f, 58f),
                () => BeginKeyRebind(bindingIndex));
            keyBindingLabels[i] = bindingButton.GetComponentInChildren<Text>();
        }

        settingsStatusLabel = CreateMenuLabel(
            pauseSettingsPanel.transform,
            "Settings status",
            string.Empty,
            new Vector2(0f, -285f),
            new Vector2(780f, 50f),
            20,
            FontStyle.Normal);
        CreateMenuButton(
            pauseSettingsPanel.transform,
            "Settings back button",
            "戻る",
            new Vector2(0f, -360f),
            new Vector2(330f, 64f),
            ShowPauseMainPanel);

        UpdateQuestControlLayoutLabel();
        UpdateKeyBindingLabels();
        pauseMenuCanvas.gameObject.SetActive(false);
    }

    private static GameObject CreateMenuPanel(
        Transform canvas,
        string objectName,
        float width,
        float height)
    {
        GameObject panel = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.SetParent(canvas, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        panel.GetComponent<Image>().color = new Color(0.075f, 0.12f, 0.14f, 0.98f);
        return panel;
    }

    private static Text CreateMenuLabel(
        Transform parent,
        string objectName,
        string labelText,
        Vector2 position,
        Vector2 size,
        int fontSize,
        FontStyle fontStyle)
    {
        GameObject labelObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text label = labelObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.text = labelText;
        label.fontSize = fontSize;
        label.fontStyle = fontStyle;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    private static Button CreateMenuButton(
        Transform parent,
        string objectName,
        string label,
        float y,
        UnityEngine.Events.UnityAction onClick)
    {
        return CreateMenuButton(
            parent,
            objectName,
            label,
            new Vector2(0f, y),
            new Vector2(510f, 82f),
            onClick);
    }

    private static Button CreateMenuButton(
        Transform parent,
        string objectName,
        string label,
        Vector2 position,
        Vector2 size,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button));
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color32(57, 91, 94, 255);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color32(57, 91, 94, 255);
        colors.highlightedColor = new Color32(82, 132, 128, 255);
        colors.pressedColor = new Color32(39, 67, 69, 255);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;
        button.onClick.AddListener(onClick);
        CreateMenuLabel(
            buttonObject.transform,
            objectName + " label",
            label,
            Vector2.zero,
            size - new Vector2(24f, 12f),
            26,
            FontStyle.Bold);
        return button;
    }

    private Slider CreateRangeSlider(
        Transform parent,
        string objectName,
        Vector2 position,
        float minimum,
        float maximum,
        float value,
        Action<float> onValueChanged)
    {
        GameObject sliderObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Slider));
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.SetParent(parent, false);
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.anchoredPosition = position;
        sliderRect.sizeDelta = new Vector2(350f, 36f);

        Image background = sliderObject.AddComponent<Image>();
        background.color = new Color32(30, 45, 49, 255);
        Slider slider = sliderObject.GetComponent<Slider>();
        slider.minValue = minimum;
        slider.maxValue = maximum;
        slider.wholeNumbers = false;
        slider.value = value;
        slider.targetGraphic = background;

        GameObject fillObject = new GameObject(
            "Sensitivity fill",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.SetParent(sliderObject.transform, false);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(4f, 4f);
        fillRect.offsetMax = new Vector2(-4f, -4f);
        fillObject.GetComponent<Image>().color = new Color32(105, 187, 165, 255);

        GameObject handleObject = new GameObject(
            "Sensitivity handle",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform handleRect = handleObject.GetComponent<RectTransform>();
        handleRect.SetParent(sliderObject.transform, false);
        handleRect.sizeDelta = new Vector2(28f, 42f);
        handleObject.GetComponent<Image>().color = Color.white;
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.direction = Slider.Direction.LeftToRight;
        slider.onValueChanged.AddListener(onValueChanged.Invoke);
        return slider;
    }

    private void BeginKeyRebind(int bindingIndex)
    {
        if (!isDesktopMode)
        {
            settingsStatusLabel.text = "キー配置の変更はUnityエディターのキーボードから行えます";
            return;
        }

        rebindingKey = (KeyCode)bindingIndex;
        rebindStartFrame = Time.frameCount;
        settingsStatusLabel.text = "割り当てるキーを押してください（Escでキャンセル）";
        UpdateKeyBindingLabels();
    }

    private void ToggleQuestControlLayout()
    {
        swapQuestControls = !swapQuestControls;
        SaveControlSettings();
        UpdateQuestControlLayoutLabel();
        settingsStatusLabel.text = "コントローラー操作設定を保存しました";
    }

    private void UpdateQuestControlLayoutLabel()
    {
        if (questLayoutButton == null)
        {
            return;
        }

        Text label = questLayoutButton.GetComponentInChildren<Text>();
        label.text = swapQuestControls
            ? "トリガー:取得 / グリップ:操作"
            : "グリップ:取得 / トリガー:操作";
    }

    private void CaptureKeyBinding()
    {
        if (Time.frameCount <= rebindStartFrame)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            rebindingKey = null;
            settingsStatusLabel.text = "キー割り当てをキャンセルしました";
            UpdateKeyBindingLabels();
            return;
        }

        foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
        {
            string keyName = key.ToString();
            if (key == KeyCode.None
                || key == KeyCode.Escape
                || keyName.StartsWith("Mouse", StringComparison.Ordinal)
                || keyName.StartsWith("Joystick", StringComparison.Ordinal)
                || keyName.StartsWith("JoystickButton", StringComparison.Ordinal)
                || !Input.GetKeyDown(key))
            {
                continue;
            }

            if (IsKeyAssigned(key, (int)rebindingKey.Value))
            {
                settingsStatusLabel.text = key + " はすでに別の操作に割り当てられています";
                return;
            }

            ApplyKeyBinding((int)rebindingKey.Value, key);
            rebindingKey = null;
            SaveControlSettings();
            settingsStatusLabel.text = "キー割り当てを保存しました";
            UpdateKeyBindingLabels();
            return;
        }
    }

    private bool IsKeyAssigned(KeyCode key, int exceptBinding)
    {
        KeyCode[] bindings =
        {
            moveForwardKey,
            moveBackwardKey,
            moveLeftKey,
            moveRightKey,
            grabKey,
            extinguisherKey
        };
        for (int i = 0; i < bindings.Length; i++)
        {
            if (i != exceptBinding && bindings[i] == key)
            {
                return true;
            }
        }

        return false;
    }

    private void ApplyKeyBinding(int bindingIndex, KeyCode key)
    {
        switch (bindingIndex)
        {
            case 0:
                moveForwardKey = key;
                break;
            case 1:
                moveBackwardKey = key;
                break;
            case 2:
                moveLeftKey = key;
                break;
            case 3:
                moveRightKey = key;
                break;
            case 4:
                grabKey = key;
                break;
            case 5:
                extinguisherKey = key;
                break;
        }
    }

    private void UpdateKeyBindingLabels()
    {
        KeyCode[] bindings =
        {
            moveForwardKey,
            moveBackwardKey,
            moveLeftKey,
            moveRightKey,
            grabKey,
            extinguisherKey
        };
        for (int i = 0; i < keyBindingLabels.Length; i++)
        {
            if (keyBindingLabels[i] == null)
            {
                continue;
            }

            keyBindingLabels[i].text = rebindingKey.HasValue && (int)rebindingKey.Value == i
                ? "キー入力待ち..."
                : bindings[i].ToString();
        }
    }

    private void ShowGame()
    {
        SetPauseMenuVisible(false);
    }

    private void ResetCurrentScene()
    {
        Time.timeScale = 1f;
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(activeScene.buildIndex);
        }
        else
        {
            SceneManager.LoadScene(activeScene.name);
        }
    }

    private static void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void UpdateDesktopLook()
    {
        if (playerCamera == null || !Input.GetMouseButton(1))
        {
            return;
        }

        transform.Rotate(
            Vector3.up,
            Input.GetAxis("Mouse X") * desktopLookSensitivity,
            Space.World);
        desktopPitch = Mathf.Clamp(
            desktopPitch - Input.GetAxis("Mouse Y") * desktopLookSensitivity,
            -80f,
            80f);
        playerCamera.transform.localRotation = Quaternion.Euler(desktopPitch, 0f, 0f);
    }

    private void UpdateDesktopHands()
    {
        if (playerCamera == null)
        {
            return;
        }

        Quaternion handRotation = playerCamera.transform.rotation;
        Vector3 handPosition = playerCamera.transform.position
            + playerCamera.transform.forward * 0.4f
            - playerCamera.transform.up * 0.18f;
        if (leftHand != null)
        {
            leftHand.SetPositionAndRotation(
                handPosition - playerCamera.transform.right * 0.18f,
                handRotation);
        }

        if (rightHand != null)
        {
            rightHand.SetPositionAndRotation(
                handPosition + playerCamera.transform.right * 0.18f,
                handRotation);
        }
    }

    private bool UpdateTrackedHand(
        InputDevice device,
        XRNode node,
        Transform hand,
        Vector3 shoulder,
        Transform upperArm,
        Transform forearm)
    {
        if (hand == null)
        {
            return false;
        }

        Vector3 trackedPosition = Vector3.zero;
        Quaternion trackedRotation = Quaternion.identity;
        bool hasPose = device.isValid
            && device.TryGetFeatureValue(CommonUsages.devicePosition, out trackedPosition)
            && device.TryGetFeatureValue(CommonUsages.deviceRotation, out trackedRotation);
        if (!hasPose)
        {
            hasPose = TryGetTrackedNodePose(node, out trackedPosition, out trackedRotation);
        }

        if (!hasPose)
        {
            hand.gameObject.SetActive(false);
            return false;
        }

        Vector3 handPosition = trackedPosition;
        hand.gameObject.SetActive(true);
        hand.SetPositionAndRotation(
            transform.TransformPoint(trackedPosition),
            transform.rotation * trackedRotation);

        if (upperArm == null || forearm == null)
        {
            return true;
        }

        if (upperArm == null || forearm == null)
        {
            return;
        }

        Vector3 elbow = Vector3.Lerp(shoulder, handPosition, 0.54f) + new Vector3(0f, -0.035f, 0.08f);
        SetCapsuleSegment(upperArm, shoulder, elbow);
        SetCapsuleSegment(forearm, elbow, handPosition);
        return true;
    }

    private bool TryGetTrackedNodePose(
        XRNode node,
        out Vector3 position,
        out Quaternion rotation)
    {
        foreach (XRNodeState nodeState in trackedNodeStates)
        {
            if (nodeState.nodeType == node
                && nodeState.tracked
                && nodeState.TryGetPosition(out position)
                && nodeState.TryGetRotation(out rotation))
            {
                return true;
            }
        }

        position = Vector3.zero;
        rotation = Quaternion.identity;
        return false;
    }

    private static void UpdateTrackedHandVelocity(
        Transform hand,
        bool isTracked,
        ref bool wasTracked,
        ref Vector3 previousPosition,
        ref Vector3 velocity)
    {
        if (!isTracked || hand == null)
        {
            wasTracked = false;
            velocity = Vector3.zero;
            return;
        }

        if (!wasTracked)
        {
            previousPosition = hand.position;
            velocity = Vector3.zero;
            wasTracked = true;
            return;
        }

        UpdateHandVelocity(hand, ref previousPosition, ref velocity);
    }

    private void UpdateMovement(Vector2 movementInput, Vector2 turnInput)
    {
        Vector3 forward = playerCamera == null
            ? transform.forward
            : Vector3.ProjectOnPlane(playerCamera.transform.forward, Vector3.up).normalized;
        Vector3 right = playerCamera == null
            ? transform.right
            : Vector3.ProjectOnPlane(playerCamera.transform.right, Vector3.up).normalized;
        Vector3 movement = forward * movementInput.y + right * movementInput.x;
        if (movement.sqrMagnitude > 1f)
        {
            movement.Normalize();
        }

        if (characterController.isGrounded && verticalSpeed < 0f)
        {
            verticalSpeed = -0.5f;
        }
        else
        {
            verticalSpeed += Physics.gravity.y * Time.deltaTime;
        }

        Vector3 velocity = movement * moveSpeed + Vector3.up * verticalSpeed;
        characterController.Move(velocity * Time.deltaTime);

        if (Mathf.Abs(turnInput.x) > 0.15f)
        {
            float angle = turnInput.x * smoothTurnSpeed * Time.deltaTime;
            Vector3 pivot = playerCamera == null ? transform.position : playerCamera.transform.position;
            transform.RotateAround(pivot, Vector3.up, angle);
        }
    }

    private void UpdateInteractions()
    {
        bool leftPressed = IsTriggerPressed(leftController);
        bool rightPressed = IsTriggerPressed(rightController);
        bool leftGripPressed = IsGripPressed(leftController);
        bool rightGripPressed = IsGripPressed(rightController);
        bool leftInteractionPressed = swapQuestControls ? leftGripPressed : leftPressed;
        bool rightInteractionPressed = swapQuestControls ? rightGripPressed : rightPressed;
        bool leftPickupPressed = swapQuestControls ? leftPressed : leftGripPressed;
        bool rightPickupPressed = swapQuestControls ? rightPressed : rightGripPressed;

        if (caramelCandyTutorial != null)
        {
            if (IsFireExtinguisher(leftHeldObject))
            {
                caramelCandyTutorial.UpdateFireExtinguisherSpray(
                    leftHeldObject,
                    leftHand,
                    leftInteractionPressed);
            }
            else if (IsFireExtinguisher(rightHeldObject))
            {
                caramelCandyTutorial.UpdateFireExtinguisherSpray(
                    rightHeldObject,
                    rightHand,
                    rightInteractionPressed);
            }
            else
            {
                caramelCandyTutorial.UpdateFireExtinguisherSpray(null, null, false);
            }
        }

        if (leftInteractionPressed && !leftTriggerWasPressed && !IsFireExtinguisher(leftHeldObject))
        {
            QuestGrabbable interactedObject = TryInteract(leftHand);
            if (interactedObject != null)
            {
                leftHeldObject = interactedObject;
            }
        }

        if (rightInteractionPressed && !rightTriggerWasPressed && !IsFireExtinguisher(rightHeldObject))
        {
            QuestGrabbable interactedObject = TryInteract(rightHand);
            if (interactedObject != null)
            {
                rightHeldObject = interactedObject;
            }
        }

        if (leftPickupPressed && !leftGripWasPressed)
        {
            if (leftHeldObject == null)
            {
                QuestGrabbable grabbedObject = TryGrabNearby(leftHand);
                if (grabbedObject != null)
                {
                    leftHeldObject = grabbedObject;
                }
            }
        }
        else if (!leftPickupPressed && leftGripWasPressed)
        {
            ReleaseHeldObject(ref leftHeldObject, leftHandVelocity);
        }

        if (rightPickupPressed && !rightGripWasPressed)
        {
            if (rightHeldObject == null)
            {
                QuestGrabbable grabbedObject = TryGrabNearby(rightHand);
                if (grabbedObject != null)
                {
                    rightHeldObject = grabbedObject;
                }
            }
        }
        else if (!rightPickupPressed && rightGripWasPressed)
        {
            ReleaseHeldObject(ref rightHeldObject, rightHandVelocity);
        }

        leftTriggerWasPressed = leftInteractionPressed;
        rightTriggerWasPressed = rightInteractionPressed;
        leftGripWasPressed = leftPickupPressed;
        rightGripWasPressed = rightPickupPressed;
    }

    private bool GetQuestInteractionPressed(InputDevice device)
    {
        return swapQuestControls ? IsGripPressed(device) : IsTriggerPressed(device);
    }

    private bool GetQuestPickupPressed(InputDevice device)
    {
        return swapQuestControls ? IsTriggerPressed(device) : IsGripPressed(device);
    }

    private void KeepCameraInsideCharacterController()
    {
        if (isThirdPerson || playerCamera == null || characterController == null)
        {
            return;
        }

        Vector3 cameraPosition = transform.InverseTransformPoint(playerCamera.transform.position);
        Vector3 capsuleCenter = characterController.center;
        float capsuleLineHalfLength = Mathf.Max(
            0f,
            characterController.height * 0.5f - characterController.radius);
        float lineY = capsuleCenter.y + Mathf.Clamp(
            cameraPosition.y - capsuleCenter.y,
            -capsuleLineHalfLength,
            capsuleLineHalfLength);
        Vector3 closestPointOnCapsuleLine = new Vector3(
            capsuleCenter.x,
            lineY,
            capsuleCenter.z);
        Vector3 offsetFromCapsuleLine = cameraPosition - closestPointOnCapsuleLine;
        float safeRadius = Mathf.Max(
            0f,
            characterController.radius - characterController.skinWidth);
        float safeRadiusSquared = safeRadius * safeRadius;

        if (offsetFromCapsuleLine.sqrMagnitude <= safeRadiusSquared)
        {
            return;
        }

        Vector3 safeCameraPosition =
            closestPointOnCapsuleLine + offsetFromCapsuleLine.normalized * safeRadius;
        playerCamera.transform.position = transform.TransformPoint(safeCameraPosition);
    }

    private void KeepCameraInsideCharacterController()
    {
        if (isThirdPerson || playerCamera == null || characterController == null)
        {
            return;
        }

        Vector3 cameraPosition = transform.InverseTransformPoint(playerCamera.transform.position);
        Vector3 capsuleCenter = characterController.center;
        float capsuleLineHalfLength = Mathf.Max(
            0f,
            characterController.height * 0.5f - characterController.radius);
        float lineY = capsuleCenter.y + Mathf.Clamp(
            cameraPosition.y - capsuleCenter.y,
            -capsuleLineHalfLength,
            capsuleLineHalfLength);
        Vector3 closestPointOnCapsuleLine = new Vector3(
            capsuleCenter.x,
            lineY,
            capsuleCenter.z);
        Vector3 offsetFromCapsuleLine = cameraPosition - closestPointOnCapsuleLine;
        float safeRadius = Mathf.Max(
            0f,
            characterController.radius - characterController.skinWidth);
        float safeRadiusSquared = safeRadius * safeRadius;

        if (offsetFromCapsuleLine.sqrMagnitude <= safeRadiusSquared)
        {
            return;
        }

        Vector3 safeCameraPosition =
            closestPointOnCapsuleLine + offsetFromCapsuleLine.normalized * safeRadius;
        playerCamera.transform.position = transform.TransformPoint(safeCameraPosition);
    }

    private static bool IsTriggerPressed(InputDevice device)
    {
        if (!device.isValid)
        {
            return false;
        }

        bool buttonPressed = device.TryGetFeatureValue(CommonUsages.triggerButton, out bool buttonValue)
            && buttonValue;
        bool axisPressed = device.TryGetFeatureValue(CommonUsages.trigger, out float triggerValue)
            && triggerValue > 0.65f;
        return buttonPressed || axisPressed;
    }

    private static bool IsGripPressed(InputDevice device)
    {
        if (!device.isValid)
        {
            return false;
        }

        bool buttonPressed = device.TryGetFeatureValue(CommonUsages.gripButton, out bool buttonValue)
            && buttonValue;
        bool axisPressed = device.TryGetFeatureValue(CommonUsages.grip, out float gripValue)
            && gripValue > 0.55f;
        return buttonPressed || axisPressed;
    }

    private QuestGrabbable TryInteract(Transform hand)
    {
        if (hand == null)
        {
            return null;
        }

        return TryInteract(new Ray(hand.position, hand.forward), hand);
    }

    private QuestGrabbable TryInteract(Ray ray, Transform hand)
    {
        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
        {
            return null;
        }

        CaramelCandyQuestTarget questTarget = hit.collider.GetComponentInParent<CaramelCandyQuestTarget>();
        if (questTarget != null)
        {
            QuestGrabbable grabbable = hit.collider.GetComponentInParent<QuestGrabbable>();
            bool pickedUp = false;
            if (hand != null && grabbable != null)
            {
                if (!grabbable.IsHeld)
                {
                    if (!grabbable.TryGrab(hand))
                    {
                        return null;
                    }

                    pickedUp = true;
                }

                if (grabbable.IsHeldBy(hand))
                {
                    grabbable.transform.localPosition = new Vector3(0f, -0.02f, 0.18f);
                    grabbable.transform.localRotation = Quaternion.identity;
                }
                else
                {
                    return null;
                }
            }

            if (pickedUp)
            {
                ShowPickupNotification(grabbable);
            }

            questTarget.Interact(hand);
            return grabbable != null && grabbable.IsHeldBy(hand) ? grabbable : null;
        }

        OperablePanel panel = hit.collider.GetComponentInParent<OperablePanel>();
        if (panel != null)
        {
            panel.Toggle();
        }

        return null;
    }

    private QuestGrabbable TryGrabNearby(Transform hand)
    {
        if (hand == null || !hand.gameObject.activeInHierarchy)
        {
            return null;
        }

        Collider[] nearbyColliders = Physics.OverlapSphere(
            hand.position,
            grabRadius,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        QuestGrabbable nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (Collider nearbyCollider in nearbyColliders)
        {
            if (nearbyCollider.transform.IsChildOf(transform))
            {
                continue;
            }

            QuestGrabbable candidate = nearbyCollider.GetComponentInParent<QuestGrabbable>();
            if (candidate == null || candidate.IsHeld)
            {
                continue;
            }

            float distance = (nearbyCollider.ClosestPoint(hand.position) - hand.position).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearest = candidate;
                nearestDistance = distance;
            }
        }

        if (nearest != null && nearest.TryGrab(hand))
        {
            nearest.transform.localPosition = new Vector3(0f, -0.02f, 0.18f);
            nearest.transform.localRotation = Quaternion.identity;
            ShowPickupNotification(nearest);
            CaramelCandyQuestTarget questTarget = nearest.GetComponent<CaramelCandyQuestTarget>();
            if (questTarget != null)
            {
                questTarget.Interact(hand);
            }

            return nearest;
        }

        return null;
    }

    private QuestGrabbable TryGrabFromRay(Ray ray, Transform hand)
    {
        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
        {
            return null;
        }

        QuestGrabbable grabbable = hit.collider.GetComponentInParent<QuestGrabbable>();
        if (grabbable == null || !grabbable.TryGrab(hand))
        {
            return null;
        }

        grabbable.transform.localPosition = new Vector3(0f, -0.02f, 0.18f);
        grabbable.transform.localRotation = Quaternion.identity;
        ShowPickupNotification(grabbable);
        CaramelCandyQuestTarget questTarget = grabbable.GetComponent<CaramelCandyQuestTarget>();
        if (questTarget != null)
        {
            questTarget.Interact(hand);
        }

        return grabbable;
    }

    private bool ShouldReleaseHeldObjectOnDesktopClick(Ray ray)
    {
        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
        {
            return true;
        }

        return hit.collider.GetComponentInParent<QuestGrabbable>() == null
            && hit.collider.GetComponentInParent<CaramelCandyQuestTarget>() == null
            && hit.collider.GetComponentInParent<OperablePanel>() == null;
    }

    private void CreateXrDebugOverlay()
    {
        GameObject canvasObject = new GameObject(
            "XR input debug HUD",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        xrDebugCanvas = canvasObject.GetComponent<Canvas>();
        xrDebugCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        xrDebugCanvas.worldCamera = playerCamera;
        xrDebugCanvas.planeDistance = 0.75f;
        xrDebugCanvas.sortingOrder = 200;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject(
            "XR input debug background",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform panelTransform = panel.GetComponent<RectTransform>();
        panelTransform.SetParent(canvasObject.transform, false);
        panelTransform.anchorMin = new Vector2(0f, 1f);
        panelTransform.anchorMax = new Vector2(0f, 1f);
        panelTransform.pivot = new Vector2(0f, 1f);
        panelTransform.anchoredPosition = new Vector2(20f, -20f);
        panelTransform.sizeDelta = new Vector2(960f, 460f);
        Image background = panel.GetComponent<Image>();
        background.color = new Color(0.015f, 0.025f, 0.035f, 0.88f);
        background.raycastTarget = false;

        GameObject labelObject = new GameObject(
            "XR input debug text",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        RectTransform labelTransform = labelObject.GetComponent<RectTransform>();
        labelTransform.SetParent(panelTransform, false);
        labelTransform.anchorMin = Vector2.zero;
        labelTransform.anchorMax = Vector2.one;
        labelTransform.offsetMin = new Vector2(16f, 12f);
        labelTransform.offsetMax = new Vector2(-16f, -12f);

        xrDebugLabel = labelObject.GetComponent<Text>();
        xrDebugLabel.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        xrDebugLabel.fontSize = 25;
        xrDebugLabel.alignment = TextAnchor.UpperLeft;
        xrDebugLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
        xrDebugLabel.verticalOverflow = VerticalWrapMode.Overflow;
        xrDebugLabel.color = Color.white;
        xrDebugLabel.raycastTarget = false;
        xrDebugModeEnabled = Debug.isDebugBuild;
        xrDebugCanvas.gameObject.SetActive(xrDebugModeEnabled);
    }

    private void UpdateDebugModeToggle()
    {
        if (isDesktopMode)
        {
            if (Input.GetKeyDown(KeyCode.F8))
            {
                ToggleXrDebugMode();
            }

            return;
        }

        bool bothThumbsticksPressed = IsDeviceButtonPressed(
                leftController, CommonUsages.primary2DAxisClick)
            && IsDeviceButtonPressed(rightController, CommonUsages.primary2DAxisClick);
        if (!bothThumbsticksPressed)
        {
            xrDebugToggleHeldFor = 0f;
            xrDebugToggleLatched = false;
            return;
        }

        if (xrDebugToggleLatched)
        {
            return;
        }

        xrDebugToggleHeldFor += Time.unscaledDeltaTime;
        if (xrDebugToggleHeldFor >= XrDebugToggleHoldDuration)
        {
            xrDebugToggleLatched = true;
            ToggleXrDebugMode();
        }
    }

    private void ToggleXrDebugMode()
    {
        xrDebugModeEnabled = !xrDebugModeEnabled;
        if (xrDebugCanvas == null)
        {
            return;
        }

        xrDebugCanvas.gameObject.SetActive(xrDebugModeEnabled);
        if (xrDebugModeEnabled)
        {
            nextXrDebugRefreshAt = 0f;
            nextXrDebugLogAt = 0f;
        }
    }

    private void UpdateXrDebugOverlay()
    {
        if (!xrDebugModeEnabled || xrDebugLabel == null
            || Time.unscaledTime < nextXrDebugRefreshAt)
        {
            return;
        }

        nextXrDebugRefreshAt = Time.unscaledTime + 0.25f;
        if (!IsControllerDevice(leftController) || !IsControllerDevice(rightController))
        {
            RefreshDevices();
        }

        InputTracking.GetNodeStates(trackedNodeStates);
        xrDebugText.Clear();
        xrDebugText.AppendLine("XR INPUT DEBUG  (both stick clicks: toggle)");
        xrDebugText.Append("Runtime: active=").Append(XRSettings.isDeviceActive)
            .Append(" name=").AppendLine(XRSettings.loadedDeviceName);
        xrDebugText.Append("Mode: desktop=").Append(isDesktopMode)
            .Append(" controlsSwapped=").AppendLine(swapQuestControls.ToString());
        AppendControllerDebugStatus("Left", leftController);
        AppendControllerDebugStatus("Right", rightController);
        AppendTrackedNodeDebugStatus("Left node", XRNode.LeftHand);
        AppendTrackedNodeDebugStatus("Right node", XRNode.RightHand);
        xrDebugText.Append("Hands visible: left=")
            .Append(leftHand != null && leftHand.gameObject.activeInHierarchy)
            .Append(" right=")
            .AppendLine((rightHand != null && rightHand.gameObject.activeInHierarchy).ToString());
        AppendHandCameraDebugStatus("Left hand camera", leftHand);
        AppendHandCameraDebugStatus("Right hand camera", rightHand);

        string status = xrDebugText.ToString();
        xrDebugLabel.text = status;
        if (Time.unscaledTime >= nextXrDebugLogAt)
        {
            nextXrDebugLogAt = Time.unscaledTime + 3f;
            Debug.Log("[XR Input Debug]\n" + status);
        }
    }

    private void AppendControllerDebugStatus(string side, InputDevice device)
    {
        xrDebugText.Append(side).Append(": ");
        if (!device.isValid)
        {
            xrDebugText.AppendLine("not detected");
            return;
        }

        bool hasTrigger = device.TryGetFeatureValue(CommonUsages.trigger, out float trigger);
        bool hasGrip = device.TryGetFeatureValue(CommonUsages.grip, out float grip);
        bool hasAxis = device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 axis);
        bool hasPosition = device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position);
        bool hasRotation = device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation);
        xrDebugText.Append("detected name=").Append(device.name)
            .Append(" chars=").Append(device.characteristics)
            .Append(" trigger=").Append(hasTrigger ? trigger.ToString("F2") : "n/a")
            .Append(" grip=").Append(hasGrip ? grip.ToString("F2") : "n/a")
            .Append(" axis=").Append(hasAxis ? axis.ToString("F2") : "n/a")
            .Append(" pose=").Append(hasPosition && hasRotation)
                .Append(" pos=").Append(hasPosition ? position.ToString("F2") : "n/a")
                .Append(" rot=").AppendLine(hasRotation ? rotation.eulerAngles.ToString("F0") : "n/a");
    }

    private void AppendTrackedNodeDebugStatus(string label, XRNode node)
    {
        foreach (XRNodeState nodeState in trackedNodeStates)
        {
            if (nodeState.nodeType != node)
            {
                continue;
            }

            bool hasPosition = nodeState.TryGetPosition(out Vector3 position);
            bool hasRotation = nodeState.TryGetRotation(out Quaternion rotation);
            xrDebugText.Append(label)
                .Append(": tracked=").Append(nodeState.tracked)
                .Append(" position=").Append(hasPosition ? position.ToString("F2") : "n/a")
                .Append(" rotation=").AppendLine(hasRotation ? rotation.eulerAngles.ToString("F0") : "n/a");
            return;
        }

        xrDebugText.Append(label).AppendLine(": unavailable");
    }

    private void AppendHandCameraDebugStatus(string label, Transform hand)
    {
        if (playerCamera == null || hand == null)
        {
            xrDebugText.Append(label).AppendLine(": unavailable");
            return;
        }

        Vector3 viewportPosition = playerCamera.WorldToViewportPoint(hand.position);
        bool inViewport = viewportPosition.z > 0f
            && viewportPosition.x >= 0f && viewportPosition.x <= 1f
            && viewportPosition.y >= 0f && viewportPosition.y <= 1f;
        bool withinClipPlanes = viewportPosition.z >= playerCamera.nearClipPlane
            && viewportPosition.z <= playerCamera.farClipPlane;
        float distanceFromNearClip = viewportPosition.z - playerCamera.nearClipPlane;
        xrDebugText.Append(label)
            .Append(": viewport(x,y,z)=").Append(viewportPosition.ToString("F2"))
            .Append(" inViewport=").Append(inViewport)
            .Append(" withinClip=").Append(withinClipPlanes)
            .Append(" nearGap=").AppendLine(distanceFromNearClip.ToString("F2"));
    }

    private void CreatePickupNotification()
    {
        GameObject canvasObject = new GameObject(
            "Pickup notification HUD",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = playerCamera;
        canvas.planeDistance = 0.75f;
        canvas.sortingOrder = 30;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject(
            "Pickup notification background",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup));
        RectTransform panelTransform = panel.GetComponent<RectTransform>();
        panelTransform.SetParent(canvasObject.transform, false);
        panelTransform.anchorMin = new Vector2(0.5f, 0f);
        panelTransform.anchorMax = new Vector2(0.5f, 0f);
        panelTransform.pivot = new Vector2(0.5f, 0f);
        panelTransform.anchoredPosition = new Vector2(0f, 72f);
        panelTransform.sizeDelta = new Vector2(500f, 72f);
        Image background = panel.GetComponent<Image>();
        background.color = new Color(0.055f, 0.11f, 0.105f, 0.92f);
        background.raycastTarget = false;

        pickupNotificationCanvasGroup = panel.GetComponent<CanvasGroup>();
        pickupNotificationCanvasGroup.alpha = 0f;
        pickupNotificationLabel = CreatePickupNotificationLabel(panelTransform);
    }

    private static Text CreatePickupNotificationLabel(Transform parent)
    {
        GameObject labelObject = new GameObject(
            "Pickup notification text",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        RectTransform labelTransform = labelObject.GetComponent<RectTransform>();
        labelTransform.SetParent(parent, false);
        labelTransform.anchorMin = Vector2.zero;
        labelTransform.anchorMax = Vector2.one;
        labelTransform.offsetMin = new Vector2(16f, 8f);
        labelTransform.offsetMax = new Vector2(-16f, -8f);

        Text label = labelObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 26;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    private void ShowPickupNotification(QuestGrabbable grabbable)
    {
        if (grabbable == null || pickupNotificationLabel == null)
        {
            return;
        }

        pickupNotificationLabel.text = "取得：" + GetDisplayItemName(grabbable.gameObject.name);
        pickupNotificationHideAt = Time.unscaledTime + PickupNotificationDuration;
        pickupNotificationCanvasGroup.alpha = 1f;
    }

    private void UpdatePickupNotification()
    {
        if (pickupNotificationCanvasGroup == null || pickupNotificationCanvasGroup.alpha <= 0f)
        {
            return;
        }

        float remaining = pickupNotificationHideAt - Time.unscaledTime;
        pickupNotificationCanvasGroup.alpha = remaining > 0.4f
            ? 1f
            : Mathf.Clamp01(remaining / 0.4f);
    }

    private static string GetDisplayItemName(string itemName)
    {
        switch (itemName)
        {
            case "Sodium bicarbonate jar":
                return "炭酸水素ナトリウム";
            case "Ladle":
                return "お玉";
            case "Sugar jar":
                return "砂糖";
            case "Water flask":
                return "水差し";
            case "Sugar and water pot":
                return "鍋";
            case "Graduated beaker":
                return "メスシリンダー";
            case "Round flask":
                return "丸底フラスコ";
            case "Amber sample bottle":
                return "褐色試薬瓶";
            case "Test tube":
                return "試験管";
            case "Fire extinguisher":
                return "消火器";
            default:
                return itemName;
        }
    }

    private static void ReleaseHeldObject(ref QuestGrabbable heldObject, Vector3 handVelocity)
    {
        if (heldObject != null)
        {
            heldObject.Release(handVelocity);
            heldObject = null;
        }
    }

    private static bool IsFireExtinguisher(QuestGrabbable grabbable)
    {
        return grabbable != null && grabbable.gameObject.name == "Fire extinguisher";
    }

    private static void UpdateHandVelocity(
        Transform hand,
        ref Vector3 previousPosition,
        ref Vector3 velocity)
    {
        if (hand == null)
        {
            velocity = Vector3.zero;
            return;
        }

        Vector3 currentPosition = hand.position;
        velocity = (currentPosition - previousPosition) / Mathf.Max(Time.deltaTime, 0.0001f);
        velocity = Vector3.ClampMagnitude(velocity, 8f);
        previousPosition = currentPosition;
    }

    private static void RegisterSceneGrabbables()
    {
        Transform[] sceneTransforms = FindObjectsOfType<Transform>();
        foreach (Transform item in sceneTransforms)
        {
            if (Array.IndexOf(GrabbableItemNames, item.name) < 0
                || item.GetComponent<QuestGrabbable>() != null)
            {
                continue;
            }

            if (item.GetComponent<Collider>() == null)
            {
                if (item.name == "Ladle")
                {
                    item.gameObject.AddComponent<BoxCollider>().size =
                        new Vector3(0.18f, 0.45f, 0.18f);
                }
                else
                {
                    item.gameObject.AddComponent<CapsuleCollider>();
                }
            }

            QuestGrabbable grabbable = item.gameObject.AddComponent<QuestGrabbable>();
            grabbable.Configure(item.name == "Fire extinguisher" ? 0.8f : 0.25f);
        }
    }

    private static void SetCapsuleSegment(Transform segment, Vector3 start, Vector3 end)
    {
        Vector3 direction = end - start;
        segment.localPosition = (start + end) * 0.5f;
        segment.localRotation = direction.sqrMagnitude > 0.0001f
            ? Quaternion.FromToRotation(Vector3.up, direction.normalized)
            : Quaternion.identity;
        segment.localScale = new Vector3(0.105f, Mathf.Max(direction.magnitude * 0.5f, 0.01f), 0.105f);
    }
}
