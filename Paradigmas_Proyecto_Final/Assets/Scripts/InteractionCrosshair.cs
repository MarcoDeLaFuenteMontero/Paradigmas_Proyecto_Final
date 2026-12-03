using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class InteractionCrosshair : MonoBehaviour
{
    [SerializeField] private ObjectInteraction interaction;
    [SerializeField] private PlayerKeyInventory inventory;
    [SerializeField] private Sprite openHand;
    [SerializeField] private Sprite grabbedHand;
    [SerializeField] private Vector2 handSize = new Vector2(36, 42);
    [SerializeField] private Color handTint = new Color(.94f, .92f, .87f, .85f);
    private Image icon;
    private Sprite normalSprite;
    private Color normalColor;
    private Vector2 normalSize;
    private int state = -1;

    private void Awake()
    {
        icon = GetComponent<Image>();
        normalSprite = icon.sprite;
        normalColor = icon.color;
        normalSize = icon.rectTransform.sizeDelta;
        icon.raycastTarget = false;
    }

    private void LateUpdate()
    {
        int next = 0;
        if (interaction != null && interaction.isActiveAndEnabled)
        {
            if (interaction.IsHoldingObject) next = 2;
            else if (interaction.CanGrabObject || (inventory != null && inventory.CanPickUpKey)) next = 1;
        }
        if (next == state) return;
        state = next;
        icon.sprite = state == 2 ? grabbedHand : state == 1 ? openHand : normalSprite;
        icon.color = state == 0 ? normalColor : handTint;
        icon.rectTransform.sizeDelta = state == 0 ? normalSize : handSize;
        icon.preserveAspect = state != 0;
    }
}
