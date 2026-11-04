using System;
using UnityEngine;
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

    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform cameraOffset;
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform rightHand;
    [SerializeField] private Transform leftUpperArm;
    [SerializeField] private Transform leftForearm;
    [SerializeField] private Transform rightUpperArm;
    [SerializeField] private Transform rightForearm;
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float snapTurnAngle = 35f;
    [SerializeField] private float interactionDistance = 3f;
    [SerializeField] private float desktopLookSensitivity = 2f;
    [SerializeField] private float grabRadius = 0.18f;

    private CharacterController characterController;
    private TrackedPoseDriver trackedPoseDriver;
    private CaramelCandyTutorial caramelCandyTutorial;
    private InputDevice leftController;
    private InputDevice rightController;
    private Vector3 leftShoulder;
    private Vector3 rightShoulder;
    private Vector3 firstPersonCameraOffset;
    private float verticalSpeed;
    private float snapTurnCooldown;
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
    private bool desktopCursorLocked;
    private Text pickupNotificationLabel;
    private CanvasGroup pickupNotificationCanvasGroup;
    private float pickupNotificationHideAt;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        leftShoulder = new Vector3(-0.22f, 1.34f, 0.08f);
        rightShoulder = new Vector3(0.22f, 1.34f, 0.08f);
        RefreshDevices();
    }

    private void OnEnable()
    {
        Application.onBeforeRender += KeepCameraInsideCharacterController;
    }

    private void OnDisable()
    {
        Application.onBeforeRender -= KeepCameraInsideCharacterController;
        SetDesktopCursorLocked(false);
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
        CreatePickupNotification();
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

            if (leftHeldObject == null && Input.GetKeyDown(KeyCode.E) && playerCamera != null)
            {
                leftHeldObject = TryGrabFromRay(
                    new Ray(playerCamera.transform.position, playerCamera.transform.forward),
                    leftHand);
            }

            if (Input.GetKeyUp(KeyCode.E) && !Input.GetMouseButton(0))
            {
                ReleaseHeldObject(ref leftHeldObject, leftHandVelocity);
            }

            UpdateMovement(
                new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")),
                Vector2.zero);
            return;
        }

        if (!leftController.isValid || !rightController.isValid)
        {
            RefreshDevices();
        }

        UpdateTrackedHand(leftController, leftHand, leftShoulder, leftUpperArm, leftForearm, true);
        UpdateTrackedHand(rightController, rightHand, rightShoulder, rightUpperArm, rightForearm, false);
        UpdateHandVelocity(leftHand, ref previousLeftHandPosition, ref leftHandVelocity);
        UpdateHandVelocity(rightHand, ref previousRightHandPosition, ref rightHandVelocity);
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
        leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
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

    private static void UpdateTrackedHand(
        InputDevice device,
        Transform hand,
        Vector3 shoulder,
        Transform upperArm,
        Transform forearm,
        bool isLeft)
    {
        if (hand == null)
        {
            return;
        }

        Vector3 handPosition = isLeft
            ? new Vector3(-0.38f, 1.13f, 0.32f)
            : new Vector3(0.38f, 1.13f, 0.32f);
        Quaternion handRotation = Quaternion.identity;

        if (device.isValid)
        {
            if (device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 trackedPosition))
            {
                handPosition = trackedPosition;
            }

            if (device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion trackedRotation))
            {
                handRotation = trackedRotation;
            }
        }

        hand.localPosition = handPosition;
        hand.localRotation = handRotation;

        if (upperArm == null || forearm == null)
        {
            return;
        }

        Vector3 elbow = Vector3.Lerp(shoulder, handPosition, 0.54f) + new Vector3(0f, -0.035f, 0.08f);
        SetCapsuleSegment(upperArm, shoulder, elbow);
        SetCapsuleSegment(forearm, elbow, handPosition);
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

        snapTurnCooldown -= Time.deltaTime;
        if (snapTurnCooldown <= 0f && Mathf.Abs(turnInput.x) > 0.7f)
        {
            float angle = Mathf.Sign(turnInput.x) * snapTurnAngle;
            Vector3 pivot = playerCamera == null ? transform.position : playerCamera.transform.position;
            transform.RotateAround(pivot, Vector3.up, angle);
            snapTurnCooldown = 0.25f;
        }
    }

    private void UpdateInteractions()
    {
        bool leftPressed = IsTriggerPressed(leftController);
        bool rightPressed = IsTriggerPressed(rightController);
        bool leftGripPressed = IsGripPressed(leftController);
        bool rightGripPressed = IsGripPressed(rightController);

        if (leftPressed && !leftTriggerWasPressed)
        {
            QuestGrabbable interactedObject = TryInteract(leftHand);
            if (interactedObject != null)
            {
                leftHeldObject = interactedObject;
            }
        }

        if (rightPressed && !rightTriggerWasPressed)
        {
            QuestGrabbable interactedObject = TryInteract(rightHand);
            if (interactedObject != null)
            {
                rightHeldObject = interactedObject;
            }
        }

        if (leftGripPressed && !leftGripWasPressed)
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
        else if (!leftGripPressed && leftGripWasPressed)
        {
            ReleaseHeldObject(ref leftHeldObject, leftHandVelocity);
        }

        if (rightGripPressed && !rightGripWasPressed)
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
        else if (!rightGripPressed && rightGripWasPressed)
        {
            ReleaseHeldObject(ref rightHeldObject, rightHandVelocity);
        }

        leftTriggerWasPressed = leftPressed;
        rightTriggerWasPressed = rightPressed;
        leftGripWasPressed = leftGripPressed;
        rightGripWasPressed = rightGripPressed;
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
        if (hand == null)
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

    private void CreatePickupNotification()
    {
        GameObject canvasObject = new GameObject(
            "Pickup notification HUD",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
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
