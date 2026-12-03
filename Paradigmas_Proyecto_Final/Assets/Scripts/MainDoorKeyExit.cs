using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MainDoorKeyExit : MonoBehaviour
{
    public const string MissingKeyMessage = "No tienes la llave adecuada para abrir la puerta principal.";
    [SerializeField] private PlayerKeyInventory inventory;
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private ObjectInteraction interaction;
    [SerializeField] private CharacterController controller;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform lockPoint;
    [SerializeField] private Transform leftHinge;
    [SerializeField] private Transform rightHinge;
    [SerializeField] private GameObject hand;
    [SerializeField] private GameObject handKey;
    [SerializeField] private Text message;
    [SerializeField] private GameObject crosshair;
    private float messageUntil;
    private bool approached;
    private bool controlsSaved, movementEnabled, interactionEnabled, controllerEnabled, crosshairEnabled;
    public bool IsAnimating { get; private set; }
    public bool IsOpen { get; private set; }

    private void Start()
    {
        hand.SetActive(false);
        message.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (message.gameObject.activeSelf && Time.unscaledTime > messageUntil)
            message.gameObject.SetActive(false);
        if (IsAnimating || IsOpen) return;
        float distance = Vector3.Distance(playerCamera.transform.position, lockPoint.position);
        if (distance > 2.6f) approached = false;
        if (distance < 2f && Vector3.Dot(playerCamera.transform.forward,
            (lockPoint.position-playerCamera.transform.position).normalized) > .35f && !approached)
        {
            approached = true;
            TryUse();
        }
    }

    public static bool TryUseFromView(Camera camera)
    {
        RaycastHit hit;
        if (!Physics.Raycast(camera.transform.position, camera.transform.forward, out hit,
            3.5f, ~0, QueryTriggerInteraction.Ignore)) return false;
        var door = hit.collider.GetComponentInParent<MainDoorKeyExit>();
        return door != null && door.TryUse();
    }

    public bool TryUse()
    {
        if (!isActiveAndEnabled) return false;
        if (IsOpen || IsAnimating) return true;
        if (Vector3.Distance(playerCamera.transform.position, lockPoint.position) > 3.5f) return false;
        if (!inventory.HasKey)
        {
            message.text = MissingKeyMessage;
            message.gameObject.SetActive(true);
            messageUntil = Time.unscaledTime + 3.5f;
            return true;
        }
        StartCoroutine(UnlockSequence());
        return true;
    }

    private IEnumerator UnlockSequence()
    {
        IsAnimating = true;
        movementEnabled = movement.enabled;
        interactionEnabled = interaction.enabled;
        controllerEnabled = controller.enabled;
        crosshairEnabled = crosshair != null && crosshair.activeSelf;
        controlsSaved = true;
        interaction.ReleaseHeldObject();
        movement.enabled = false;
        interaction.enabled = false;
        controller.enabled = false;
        if (crosshair != null) crosshair.SetActive(false);
        message.gameObject.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        var actor = controller.transform;
        Vector3 start = actor.position;
        Quaternion startBody = actor.rotation, startView = playerCamera.transform.rotation;
        Vector3 stand = transform.TransformPoint(new Vector3(0,1.08f,2.1f));
        Quaternion facing = transform.rotation * Quaternion.Euler(0,180,0);
        try
        {
            yield return Tween(.5f,t=>
            {
                actor.SetPositionAndRotation(Vector3.Lerp(start,stand,t),Quaternion.Slerp(startBody,facing,t));
                var look=Quaternion.LookRotation(lockPoint.position-playerCamera.transform.position,Vector3.up);
                playerCamera.transform.rotation=Quaternion.Slerp(startView,look,t);
            });
            hand.SetActive(true);
            handKey.SetActive(false);
            hand.transform.localPosition=new Vector3(.34f,-.72f,.25f);
            // Roll the whole grip so the palm and key teeth point down into the vertical keyhole.
            hand.transform.localRotation=Quaternion.Euler(0,0,-102);
            yield return Tween(.3f,t=>hand.transform.localPosition=Vector3.Lerp(new Vector3(.34f,-.72f,.25f),new Vector3(.38f,-.58f,.3f),t));
            handKey.SetActive(true);
            yield return Tween(.8f,t=>hand.transform.localPosition=Vector3.Lerp(new Vector3(.38f,-.58f,.3f),new Vector3(.2f,-.16f,.55f),t));
            Vector3 hold=hand.transform.position;
            Quaternion holdRotation=hand.transform.rotation;
            Quaternion insertRotation=Quaternion.LookRotation(-transform.forward,Vector3.up)
                * Quaternion.AngleAxis(-90,Vector3.forward);
            Vector3 reach=lockPoint.position+transform.forward*.43f;
            yield return Tween(.9f,t=>hand.transform.SetPositionAndRotation(Vector3.Lerp(hold,reach,t),Quaternion.Slerp(holdRotation,insertRotation,t)));
            Vector3 inserted=lockPoint.position+transform.forward*.28f;
            yield return Tween(.35f,t=>hand.transform.position=Vector3.Lerp(reach,inserted,t));
            yield return Tween(.5f,t=>hand.transform.rotation=insertRotation*Quaternion.AngleAxis(75*t,Vector3.forward));
            yield return new WaitForSecondsRealtime(.2f);
            yield return Tween(.35f,t=>hand.transform.rotation=insertRotation*Quaternion.AngleAxis(75*(1-t),Vector3.forward));
            Vector3 pocket=playerCamera.transform.TransformPoint(new Vector3(.32f,-.65f,.3f));
            yield return Tween(.65f,t=>hand.transform.position=Vector3.Lerp(inserted,pocket,t));
            hand.SetActive(false);
            yield return Tween(1.2f,t=>
            {
                leftHinge.localRotation=Quaternion.Euler(0,105*t,0);
                rightHinge.localRotation=Quaternion.Euler(0,-105*t,0);
            });
            Physics.SyncTransforms();
            IsOpen = true;
        }
        finally
        {
            hand.SetActive(false);
            RestoreControls();
            IsAnimating = false;
        }
    }

    private IEnumerator Tween(float seconds,Action<float> apply)
    {
        float elapsed=0;
        while(elapsed<seconds)
        {
            apply(Mathf.SmoothStep(0,1,elapsed/seconds));
            yield return null;
            elapsed+=Time.unscaledDeltaTime;
        }
        apply(1);
    }

    private void RestoreControls()
    {
        if (!controlsSaved) return;
        controller.enabled=controllerEnabled;
        movement.SynchronizeCameraPitch();
        movement.enabled=movementEnabled;
        interaction.enabled=interactionEnabled;
        if (crosshair != null) crosshair.SetActive(crosshairEnabled);
        controlsSaved=false;
    }

    public void CancelForGameOver()
    {
        StopAllCoroutines();
        if (hand != null) hand.SetActive(false);
        if (message != null) message.gameObject.SetActive(false);
        RestoreControls();
        IsAnimating = false;
    }

    private void OnDisable()
    {
        if (!IsAnimating) return;
        StopAllCoroutines();
        if (hand != null) hand.SetActive(false);
        RestoreControls();
        IsAnimating=false;
    }
}
