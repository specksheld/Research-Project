using UnityEngine;
using UnityEngine.SpatialTracking;
using UnityEngine.XR;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class QuestPlayerController : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform cameraOffset;
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform rightHand;
    [SerializeField] private Transform leftUpperArm;
    [SerializeField] private Transform leftForearm;
    [SerializeField] private Transform rightUpperArm;
    [SerializeField] private Transform rightForearm;
    [SerializeField] private float moveSpeed = 1.5f;
    [SerializeField] private float snapTurnAngle = 35f;
    [SerializeField] private float interactionDistance = 3f;
    [SerializeField] private float desktopLookSensitivity = 2f;

    private CharacterController characterController;
    private TrackedPoseDriver trackedPoseDriver;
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
    private GrabbableObject leftGrabbedObject;
    private GrabbableObject rightGrabbedObject;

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
    }

    private void Update()
    {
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
            UpdateDesktopLook();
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
        Vector2 movementInput = Vector2.zero;
        Vector2 turnInput = Vector2.zero;
        leftController.TryGetFeatureValue(CommonUsages.primary2DAxis, out movementInput);
        rightController.TryGetFeatureValue(CommonUsages.primary2DAxis, out turnInput);
        UpdateMovement(movementInput, turnInput);
        UpdateGrabState(leftController, leftHand, ref leftTriggerWasPressed, ref leftGrabbedObject);
        UpdateGrabState(rightController, rightHand, ref rightTriggerWasPressed, ref rightGrabbedObject);

        if (leftGrabbedObject != null || rightGrabbedObject != null)
        {
            return;
        }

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
            device.TryGetFeatureValue(CommonUsages.devicePosition, out handPosition);
            device.TryGetFeatureValue(CommonUsages.deviceRotation, out handRotation);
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

    private void UpdateGrabState(
        InputDevice device,
        Transform hand,
        ref bool triggerWasPressed,
        ref GrabbableObject grabbedObject)
    {
        bool triggerPressed = IsTriggerPressed(device);

        if (grabbedObject != null)
        {
            if (!triggerPressed)
            {
                Vector3 releaseVelocity = Vector3.zero;
                Vector3 releaseAngularVelocity = Vector3.zero;
                if (device.TryGetFeatureValue(CommonUsages.deviceVelocity, out Vector3 controllerVelocity))
                {
                    releaseVelocity = controllerVelocity * 2.4f;
                }
                if (device.TryGetFeatureValue(CommonUsages.deviceAngularVelocity, out Vector3 controllerAngularVelocity))
                {
                    releaseAngularVelocity = controllerAngularVelocity * 2.2f;
                }

                grabbedObject.Release(releaseVelocity, releaseAngularVelocity);
                grabbedObject = null;
            }
            else
            {
                grabbedObject.SetHeldBy(hand);
            }

            triggerWasPressed = triggerPressed;
            return;
        }

        if (triggerPressed && !triggerWasPressed && TryGrabObject(hand, out GrabbableObject newGrab))
        {
            grabbedObject = newGrab;
        }

        triggerWasPressed = triggerPressed;
    }

    private bool TryGrabObject(Transform hand, out GrabbableObject grabbedObject)
    {
        grabbedObject = null;
        if (hand == null)
        {
            return false;
        }

        if (!Physics.Raycast(hand.position, hand.forward, out RaycastHit hit, interactionDistance))
        {
            return false;
        }

        GrabbableObject candidate = hit.collider.GetComponentInParent<GrabbableObject>();
        if (candidate == null || candidate.IsHeld)
        {
            return false;
        }

        candidate.Grab(hand);
        grabbedObject = candidate;
        return true;
    }

    private void UpdateInteractions()
    {
        bool leftPressed = IsTriggerPressed(leftController);
        bool rightPressed = IsTriggerPressed(rightController);

        if (leftPressed && !leftTriggerWasPressed)
        {
            TryInteract(leftHand);
        }

        if (rightPressed && !rightTriggerWasPressed)
        {
            TryInteract(rightHand);
        }

        leftTriggerWasPressed = leftPressed;
        rightTriggerWasPressed = rightPressed;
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

    private void TryInteract(Transform hand)
    {
        if (hand == null || !Physics.Raycast(hand.position, hand.forward, out RaycastHit hit, interactionDistance))
        {
            return;
        }

        OperablePanel panel = hit.collider.GetComponentInParent<OperablePanel>();
        if (panel != null)
        {
            panel.Toggle();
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
