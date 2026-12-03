
using UnityEngine;
using UnityEngine.InputSystem;

public class ObjectInteraction : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private LayerMask interactableLayer;

    [Header("Interaccion")]
    [SerializeField] private float grabDistance = 4f;
    [SerializeField] private float maxPlacementDistance = 12f;

    [Header("Escalado")]
    [SerializeField] private float minScale = 0.25f;
    [SerializeField] private float maxScale = 5f;

    private Rigidbody heldRigidbody;
    private Collider heldCollider;
    private Transform heldObject;

    public bool IsHoldingObject => heldObject != null;
    public bool CanGrabObject => TryGetGrabbable(out _, out _);

    private bool TryGetGrabbable(out Rigidbody body, out Collider collider)
    {
        body = null;
        collider = null;
        if (playerCamera == null || !isActiveAndEnabled) return false;
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, grabDistance, ~0, QueryTriggerInteraction.Ignore)) return false;
        if ((interactableLayer.value & (1 << hit.collider.gameObject.layer)) == 0) return false;
        Rigidbody rb = hit.collider.attachedRigidbody;
        if (rb == null || !ObjectPassageFilter.CanReach(playerCamera.transform.position, rb)) return false;
        body = rb;
        collider = hit.collider;
        return true;
    }

    private Vector3 originalScale;
    private float initialDistance;
    private float originalRadius;

    private void Update()
    {
        if (Mouse.current == null || playerCamera == null)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (heldObject == null)
            {
                if (MainDoorKeyExit.TryUseFromView(playerCamera)) return;
                var inventory = GetComponent<PlayerKeyInventory>();
                if (inventory != null && inventory.TryPickUpKey()) return;
                GrabObject();
            }
            else
                DropObject();
        }
    }

    private void LateUpdate()
    {
        if (heldObject != null)
            UpdateHeldObject();
    }

    private void GrabObject()
    {
        if (!TryGetGrabbable(out Rigidbody rb, out Collider targetCollider)) return;
        heldRigidbody = rb;
        heldObject = rb.transform;
        heldCollider = targetCollider;

        originalScale = heldObject.localScale;

        initialDistance = Vector3.Distance(playerCamera.transform.position, heldObject.position);

        initialDistance = Mathf.Max(initialDistance, 0.1f);

        originalRadius = heldCollider.bounds.extents.magnitude;

        heldRigidbody.isKinematic = true;
        heldRigidbody.useGravity = false;

        // Evitar que el raycast choque con el objeto agarrado
        heldCollider.enabled = false;
    }

    private void UpdateHeldObject()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        float surfaceDistance = maxPlacementDistance;

        if (Physics.Raycast(ray, out RaycastHit hit, maxPlacementDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            surfaceDistance = hit.distance;
        }

        // Mantener el objeto delante de la superficie
        float targetDistance = surfaceDistance / (1f + originalRadius / initialDistance);

        targetDistance = Mathf.Clamp(targetDistance, 0.75f, maxPlacementDistance);

        // Escalar proporcionalmente a la distancia
        float scaleFactor = targetDistance / initialDistance;

        scaleFactor = Mathf.Clamp(scaleFactor, minScale, maxScale);

        heldObject.localScale = originalScale * scaleFactor;

        // Posicionar el objeto siguiendo la camara
        heldObject.position = ray.GetPoint(targetDistance);
    }

    // Permite retirar un objeto de tutorial sin dejar una referencia agarrada.
    public void ReleaseIfHolding(GameObject target)
    {
        if (target != null && heldObject == target.transform)
            DropObject();
    }

    public void ReleaseHeldObject()
    {
        if (heldObject != null) DropObject();
    }

    private void DropObject()
    {
        heldCollider.enabled = true;

        heldRigidbody.isKinematic = false;
        heldRigidbody.useGravity = true;

        heldObject = null;
        heldRigidbody = null;
        heldCollider = null;
    }
}

