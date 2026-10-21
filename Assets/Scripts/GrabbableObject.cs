using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class GrabbableObject : MonoBehaviour
{
    [SerializeField] private bool keepOriginalRotation = true;

    private Rigidbody cachedRigidbody;
    private Transform grabbedBy;

    public bool IsHeld => grabbedBy != null;

    private void Awake()
    {
        cachedRigidbody = GetComponent<Rigidbody>();
        if (cachedRigidbody == null)
        {
            cachedRigidbody = gameObject.AddComponent<Rigidbody>();
        }

        cachedRigidbody.useGravity = true;
        cachedRigidbody.drag = 2f;
        cachedRigidbody.angularDrag = 3f;
        cachedRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        cachedRigidbody.collisionDetectionMode = CollisionDetectionMode.Discrete;
    }

    public void Grab(Transform hand)
    {
        if (hand == null || grabbedBy != null)
        {
            return;
        }

        grabbedBy = hand;

        if (cachedRigidbody != null)
        {
            cachedRigidbody.isKinematic = true;
            cachedRigidbody.useGravity = false;
            cachedRigidbody.velocity = Vector3.zero;
            cachedRigidbody.angularVelocity = Vector3.zero;
        }

        transform.SetParent(hand, true);
        if (keepOriginalRotation)
        {
            transform.localRotation = Quaternion.identity;
        }
    }

    public void Release(Vector3 throwVelocity, Vector3 throwAngularVelocity)
    {
        if (grabbedBy == null)
        {
            return;
        }

        Transform releaseParent = grabbedBy;
        grabbedBy = null;

        if (transform.parent == releaseParent)
        {
            transform.SetParent(null, true);
        }

        if (cachedRigidbody != null)
        {
            cachedRigidbody.isKinematic = false;
            cachedRigidbody.useGravity = true;
            cachedRigidbody.velocity = throwVelocity;
            cachedRigidbody.angularVelocity = throwAngularVelocity;
        }
    }

    public void SetHeldBy(Transform hand)
    {
        if (hand == null)
        {
            return;
        }

        if (grabbedBy != hand)
        {
            grabbedBy = hand;
        }

        transform.SetParent(hand, true);
        if (keepOriginalRotation)
        {
            transform.localRotation = Quaternion.identity;
        }
    }
}
