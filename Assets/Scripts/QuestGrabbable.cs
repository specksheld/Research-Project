using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public sealed class QuestGrabbable : MonoBehaviour
{
    private Rigidbody body;
    private Transform originalParent;
    private Transform grabHand;
    private bool originalIsKinematic;
    private bool originalUsesGravity;

    public bool IsHeld => grabHand != null;

    public bool IsHeldBy(Transform hand)
    {
        return hand != null && grabHand == hand;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    public bool TryGrab(Transform hand)
    {
        if (hand == null || IsHeld)
        {
            return false;
        }

        originalParent = transform.parent;
        originalIsKinematic = body.isKinematic;
        originalUsesGravity = body.useGravity;
        grabHand = hand;
        if (!body.isKinematic)
        {
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        body.useGravity = false;
        body.isKinematic = true;
        transform.SetParent(hand, true);
        return true;
    }

    public void Configure(float objectMass)
    {
        if (body == null)
        {
            body = GetComponent<Rigidbody>();
        }

        body.mass = Mathf.Max(objectMass, 0.01f);
    }

    public void Release(Vector3 handVelocity)
    {
        if (!IsHeld)
        {
            return;
        }

        if (transform.parent == grabHand)
        {
            transform.SetParent(originalParent, true);
        }

        grabHand = null;
        body.isKinematic = originalIsKinematic;
        body.useGravity = originalUsesGravity;
        if (!body.isKinematic)
        {
            body.velocity = handVelocity;
        }

        originalParent = null;
    }
}
