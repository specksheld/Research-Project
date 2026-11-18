using UnityEngine;

[DisallowMultipleComponent]
public sealed class OperablePanel : MonoBehaviour
{
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float animationDuration = 0.65f;
    [SerializeField] private bool startsOpen;

    private Quaternion closedRotation;
    private Quaternion targetRotation;
    private bool isOpen;

    private void Awake()
    {
        closedRotation = transform.localRotation;
        isOpen = startsOpen;
        targetRotation = isOpen
            ? closedRotation * Quaternion.Euler(0f, openAngle, 0f)
            : closedRotation;
        transform.localRotation = targetRotation;
    }

    private void OnMouseDown()
    {
        Toggle();
    }

    public void Toggle()
    {
        isOpen = !isOpen;
        targetRotation = isOpen
            ? closedRotation * Quaternion.Euler(0f, openAngle, 0f)
            : closedRotation;
    }

    private void Update()
    {
        float degreesPerSecond = Mathf.Abs(openAngle) / Mathf.Max(animationDuration, 0.01f);
        transform.localRotation = Quaternion.RotateTowards(
            transform.localRotation,
            targetRotation,
            degreesPerSecond * Time.deltaTime);
    }

    public void Configure(float angle, float duration, bool initiallyOpen = false)
    {
        openAngle = angle;
        animationDuration = duration;
        startsOpen = initiallyOpen;
        isOpen = initiallyOpen;
        targetRotation = isOpen
            ? closedRotation * Quaternion.Euler(0f, openAngle, 0f)
            : closedRotation;
        transform.localRotation = targetRotation;
    }
}