using System.Collections;
using UnityEngine;

public class HouseExteriorEnding : MonoBehaviour
{
    [SerializeField] private HouseEscapeFlow flow;
    [SerializeField] private Transform player;
    [SerializeField] private Transform mainDoor;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform exterior;
    [SerializeField] private GameObject victoryMessage;
    [SerializeField] private ParticleSystem[] fireworks;
    private Renderer[] interiorRenderers;
    private bool[] originalVisibility;
    private bool outside, celebrated, visibilityInitialized, exteriorShown;
    private Renderer[] exteriorRenderers;
    private Collider[] exteriorColliders;
    private bool[] exteriorVisibility, exteriorCollision;
    private CameraClearFlags oldClear;
    private Color oldBackground;
    private void Start()
    {
        var list = new System.Collections.Generic.List<Renderer>();
        // Keep the actual entrance hall visible through the open front door.
        Transform entranceHall = mainDoor.parent;
        Transform entranceApproach = entranceHall.parent.Find("07_Sala_Cuna_Queso");
        foreach (Renderer r in GameObject.Find("Casa").GetComponentsInChildren<Renderer>(true))
            if (!r.transform.IsChildOf(exterior) && !r.transform.IsChildOf(entranceHall)
                && (entranceApproach == null || !r.transform.IsChildOf(entranceApproach))) list.Add(r);
        exteriorRenderers = exterior.GetComponentsInChildren<Renderer>(true);
        exteriorColliders = exterior.GetComponentsInChildren<Collider>(true);
        exteriorVisibility = new bool[exteriorRenderers.Length];
        exteriorCollision = new bool[exteriorColliders.Length];
        for (int i=0;i<exteriorRenderers.Length;i++) exteriorVisibility[i]=exteriorRenderers[i].enabled;
        for (int i=0;i<exteriorColliders.Length;i++) exteriorCollision[i]=exteriorColliders[i].enabled;
        interiorRenderers = list.ToArray();
        originalVisibility = new bool[interiorRenderers.Length];
        for (int i=0;i<interiorRenderers.Length;i++) originalVisibility[i]=interiorRenderers[i].enabled;
        oldClear=playerCamera.clearFlags; oldBackground=playerCamera.backgroundColor;
        victoryMessage.SetActive(false);
        RefreshOutside();
        // Starting outside is an exterior preview; a normal run still requires the keyed exit.
        if(outside && !flow.HasStarted) Celebrate();
    }
    private void Update()
    {
        RefreshOutside();
        if(flow.HasEscaped && !celebrated) Celebrate();
    }
    private void RefreshOutside()
    {
        Vector3 localPlayer = mainDoor.InverseTransformPoint(player.position);
        bool now = localPlayer.z < -.5f;
        // Prepare the landscape throughout the entrance hall, before the door opens.
        bool inEntranceHall = localPlayer.z >= -.5f && localPlayer.z <= 8.5f
            && Mathf.Abs(localPlayer.x) <= 5.4f && localPlayer.y >= -.5f && localPlayer.y <= 6;
        bool showExterior = now || inEntranceHall;
        if(visibilityInitialized && now==outside && showExterior==exteriorShown)return;
        visibilityInitialized=true;
        outside=now;
        exteriorShown=showExterior;
        // The deeper exterior shell and backdrop cannot cut through or obstruct indoor rooms.
        for(int i=0;i<exteriorRenderers.Length;i++)
            if(exteriorRenderers[i]!=null) exteriorRenderers[i].enabled=showExterior && exteriorVisibility[i];
        for(int i=0;i<exteriorColliders.Length;i++)
            if(exteriorColliders[i]!=null) exteriorColliders[i].enabled=outside && exteriorCollision[i];
        for(int i=0;i<interiorRenderers.Length;i++)
            if(interiorRenderers[i]!=null) interiorRenderers[i].enabled=outside?false:originalVisibility[i];
        playerCamera.clearFlags=showExterior?CameraClearFlags.SolidColor:oldClear;
        playerCamera.backgroundColor=showExterior?new Color(.38f,.69f,.91f):oldBackground;
    }
    private void Celebrate()
    {
        celebrated=true;
        victoryMessage.SetActive(true);
        StartCoroutine(Celebration());
    }
    private IEnumerator Celebration()
    {
        for(int round=0;round<7;round++)
        {
            foreach(var system in fireworks)
            {
                system.Emit(85);
                yield return new WaitForSeconds(.55f);
            }
        }
    }
}
