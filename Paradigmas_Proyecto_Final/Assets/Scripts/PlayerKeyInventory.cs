using UnityEngine;

public class PlayerKeyInventory : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private float pickupDistance = 3.5f;
    public bool HasKey { get; private set; }

    private void Awake()
    {
        HasKey = false;
        if (inventoryPanel != null) inventoryPanel.SetActive(false);
    }

    public bool CanPickUpKey => FindKeyInView() != null;

    private HouseKeyPickup FindKeyInView()
    {
        if (HasKey || playerCamera == null || !isActiveAndEnabled) return null;
        if (!Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward,
            out RaycastHit hit, pickupDistance, ~0, QueryTriggerInteraction.Ignore)) return null;
        var key = hit.collider.GetComponentInParent<HouseKeyPickup>();
        return key != null && key.isActiveAndEnabled ? key : null;
    }

    public bool TryPickUpKey()
    {
        var key = FindKeyInView();
        return key != null && key.Collect(this);
    }

    public bool RegisterKey()
    {
        if (HasKey) return false;
        HasKey = true;
        inventoryPanel.SetActive(true);
        return true;
    }
}
