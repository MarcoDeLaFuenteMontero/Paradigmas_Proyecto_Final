using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Scene-local tutorial, escape clock and full-run restart.
public class HouseEscapeFlow : MonoBehaviour
{
    [Header("Tiempo de escape (editable durante la partida)")]
    [SerializeField, Min(.016667f)] private float minutosParaEscapar = 10;
    [SerializeField, Min(0)] private float segundosDelAviso = 20;
    [SerializeField, Min(.1f)] private float segundosDeGameOver = 5;

    [Header("Mensajes del tutorial")]
    [SerializeField, TextArea(3, 5)] private string mensajeEscala =
        "Left-click the pawn to pick it up. Click again to put it down.\n" +
        "While holding it, move closer or farther away while looking at a surface to change its size.\n" +
        "Make it bigger and use it to reach the exit.";
    [SerializeField, TextArea(3, 5)] private string mensajeProyeccion =
        "Find the viewpoint where the painted pieces line up to form a cube.\n" +
        "Move and look around until they line up. The object will become real.\n" +
        "Then you can pick it up, resize it and use it to move on.";
    [SerializeField, TextArea(2, 4)] private string mensajeEncierro =
        "You are locked inside this house.\n" +
        "You have {tiempo} to escape. If time runs out, you will be trapped here forever.";

    [Header("Zonas")]
    [SerializeField] private BoxCollider habitacionPeon;
    [SerializeField] private BoxCollider habitacionCubo;
    [SerializeField] private BoxCollider habitacionCajaHerramientas;
    [SerializeField] private BoxCollider salidaExterior;
    [SerializeField] private Transform inicioTutorial;

    [Header("Jugador y puerta principal")]
    [SerializeField] private CharacterController jugador;
    [SerializeField] private Camera camaraJugador;
    [SerializeField] private PlayerMovement movimiento;
    [SerializeField] private ObjectInteraction interaccion;
    [SerializeField] private MainDoorKeyExit puertaPrincipal;

    [Header("Interfaz")]
    [SerializeField] private GameObject panelMensajes;
    [SerializeField] private Text mensajeInferior;
    [SerializeField] private Text mensajePuerta;
    [SerializeField] private GameObject panelContador;
    [SerializeField] private Text contador;
    [SerializeField] private GameObject panelGameOver;
    [SerializeField] private GameObject mira;

    public bool HasStarted { get; private set; }
    public bool HasEscaped { get; private set; }
    public bool IsGameOver { get; private set; }
    public float RemainingSeconds { get; private set; }
    public bool IsCounting => HasStarted && !HasEscaped && !IsGameOver;

    private static bool reiniciarEnTutorial;
    private float limiteAplicado, avisoHasta;
    private string ultimoContador;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void NuevaSesion() { reiniciarEnTutorial = false; }

    private void Awake()
    {
        RemainingSeconds = limiteAplicado = SegundosConfigurados;
        GameObject digits = new GameObject("Seven_Segment_Digits", typeof(RectTransform));
        RectTransform digitsRect = (RectTransform)digits.transform;
        digitsRect.SetParent(contador.transform, false);
        digitsRect.anchorMin = Vector2.zero;
        digitsRect.anchorMax = Vector2.one;
        digitsRect.offsetMin = digitsRect.offsetMax = Vector2.zero;
        DigitalClockDisplay display = digits.AddComponent<DigitalClockDisplay>();
        display.Initialize(contador);
        panelContador.SetActive(false);
        panelGameOver.SetActive(false);
        panelMensajes.SetActive(false);
        if (reiniciarEnTutorial)
        {
            reiniciarEnTutorial = false;
            Time.timeScale = 1;
            jugador.enabled = false;
            jugador.transform.SetPositionAndRotation(inicioTutorial.position, inicioTutorial.rotation);
            camaraJugador.transform.localPosition = new Vector3(0, .65f, 0);
            camaraJugador.transform.localRotation = Quaternion.identity;
            jugador.enabled = true;
            movimiento.SynchronizeCameraPitch();
            Physics.SyncTransforms();
        }
    }

    private float SegundosConfigurados => Mathf.Max(1, minutosParaEscapar * 60);

    private static bool Dentro(BoxCollider zona, Vector3 posicion)
    {
        if (zona == null) return false;
        Vector3 p = zona.transform.InverseTransformPoint(posicion) - zona.center;
        Vector3 half = zona.size * .5f;
        return Mathf.Abs(p.x) <= half.x && Mathf.Abs(p.y) <= half.y && Mathf.Abs(p.z) <= half.z;
    }

    private void Update()
    {
        if (IsGameOver) return;
        // Editing the Inspector limit preserves elapsed time instead of restarting the clock.
        float limite = SegundosConfigurados;
        if (!Mathf.Approximately(limite, limiteAplicado))
        {
            RemainingSeconds = HasStarted ? Mathf.Max(0, RemainingSeconds + limite - limiteAplicado) : limite;
            limiteAplicado = limite;
        }

        bool empiezaAhora = false;
        if (!HasStarted && Dentro(habitacionCajaHerramientas, jugador.transform.position))
        {
            empiezaAhora = true;
            HasStarted = true;
            RemainingSeconds = limiteAplicado = limite;
            avisoHasta = Time.unscaledTime + segundosDelAviso;
            panelContador.SetActive(true);
        }

        // Opening the lock is not enough: the player must actually cross outside.
        if (IsCounting && puertaPrincipal.IsOpen && Dentro(salidaExterior, jugador.transform.position))
            HasEscaped = true;

        if (IsCounting && !empiezaAhora)
        {
            RemainingSeconds = Mathf.Max(0, RemainingSeconds - Time.unscaledDeltaTime);
            if (RemainingSeconds <= 0) { Perder(); return; }
        }

        string valor = FormatearTiempo(RemainingSeconds);
        if (valor != ultimoContador) { contador.text = valor; ultimoContador = valor; }
        ActualizarMensaje();
    }

    private void ActualizarMensaje()
    {
        string texto = null;
        if (HasStarted && !HasEscaped && Time.unscaledTime < avisoHasta)
            texto = mensajeEncierro.Replace("{tiempo}", DuracionEnPalabras(limiteAplicado));
        else if (Dentro(habitacionCubo, jugador.transform.position)) texto = mensajeProyeccion;
        else if (Dentro(habitacionPeon, jugador.transform.position)) texto = mensajeEscala;
        bool mostrar = !string.IsNullOrEmpty(texto)
            && (mensajePuerta == null || !mensajePuerta.gameObject.activeInHierarchy);
        if (mostrar && mensajeInferior.text != texto) mensajeInferior.text = texto;
        if (panelMensajes.activeSelf != mostrar) panelMensajes.SetActive(mostrar);
    }

    public static string FormatearTiempo(float segundos)
    {
        int total = Mathf.CeilToInt(Mathf.Max(0, segundos));
        return string.Format("{0:00}:{1:00}", total / 60, total % 60);
    }

    private static string DuracionEnPalabras(float segundos)
    {
        int total = Mathf.CeilToInt(segundos), min = total / 60, seg = total % 60;
        string m = min > 0 ? min + (min == 1 ? " minute" : " minutes") : "";
        string s = seg > 0 ? seg + (seg == 1 ? " second" : " seconds") : "";
        return m + (min > 0 && seg > 0 ? " and " : "") + s;
    }

    private void Perder()
    {
        IsGameOver = true;
        RemainingSeconds = 0;
        contador.text = "00:00";
        // Cancel the hand cinematic first, so its cleanup cannot re-enable controls later.
        puertaPrincipal.CancelForGameOver();
        puertaPrincipal.enabled = false;
        interaccion.ReleaseHeldObject();
        movimiento.enabled = false;
        interaccion.enabled = false;
        jugador.enabled = false;
        if (mira != null) mira.SetActive(false);
        panelMensajes.SetActive(false);
        panelContador.SetActive(false);
        panelGameOver.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0;
        StartCoroutine(Reiniciar());
    }

    private IEnumerator Reiniciar()
    {
        yield return new WaitForSecondsRealtime(segundosDeGameOver);
        reiniciarEnTutorial = true;
        Time.timeScale = 1;
        SceneManager.LoadScene(gameObject.scene.name);
    }

    private void OnDestroy()
    {
        if (IsGameOver) Time.timeScale = 1;
    }
}
