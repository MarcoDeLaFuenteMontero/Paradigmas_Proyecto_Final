using UnityEngine;

public class HouseKeyPickup : MonoBehaviour
{
    [SerializeField] private GameObject returnStairs;
    private bool collected;

    private void Start() { returnStairs.SetActive(false); }

    public bool Collect(PlayerKeyInventory inventory)
    {
        if (collected || !isActiveAndEnabled || inventory == null || !inventory.RegisterKey()) return false;
        collected = true;
        returnStairs.SetActive(true);
        gameObject.SetActive(false);
        return true;
    }
}
