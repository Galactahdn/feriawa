using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Se crea solo al entrar en NivelBackrooms. Monta el nivel modular, la
/// atmosfera, el audio, el HUD, los objetivos y la entidad perseguidora.
/// </summary>
public class BackroomsGame : MonoBehaviour
{
    public static BackroomsGame Instance { get; private set; }

    [Header("Generacion")]
    public int semilla = 0;
    public int pasosGeneracion = 110;
    public int radioMapa = 7;
    public bool limpiarEscenaBase = true;

    [Header("Objetivo")]
    public int cintasNecesarias = 5;
    public int fusiblesNecesarios = 3;
    public bool crearEnemigo = true;

    private int cintasRecogidas;
    private int fusiblesRecogidos;

    public int Cintas => cintasRecogidas;
    public int Fusibles => fusiblesRecogidos;
    public int CintasNecesarias => cintasNecesarias;
    public int FusiblesNecesarias => fusiblesNecesarios;

    public MovimientoBackrooms Jugador { get; private set; }
    public GeneradorNivel Generador { get; private set; }
    public AudioAmbiente Audio { get; private set; }
    public EnemigoBackrooms Enemigo { get; private set; }

    public bool JuegoTerminado { get; private set; }
    public bool Ganado { get; private set; }
    public string PromptActual { get; private set; } = "";
    public string MensajeActual { get; private set; } = "";
    public float FinMensaje { get; private set; }

    private Transform camara;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        ComprobarEscena();
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (escena.name == "NivelBackrooms")
            ComprobarEscena();
    }

    private static void ComprobarEscena()
    {
        if (SceneManager.GetActiveScene().name != "NivelBackrooms") return;
        if (FindAnyObjectByType<BackroomsGame>() != null) return;

        GameObject gestor = new GameObject("__BackroomsGame");
        gestor.AddComponent<BackroomsGame>();
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        PrepararJugador();
        PrepararEntorno();

        Audio = gameObject.AddComponent<AudioAmbiente>();
        Audio.Iniciar(this, Jugador);

        Generador = gameObject.AddComponent<GeneradorNivel>();
        Generador.Generar(this);

        ColocarJugador();
        ColocarObjetos();
        if (crearEnemigo) CrearEnemigo();

        HUDBackrooms hud = gameObject.AddComponent<HUDBackrooms>();
        hud.Iniciar(this);

        Jugador.OnPaso += AlPaso;
        Jugador.OnRuido += AlRuido;

        MostrarMensaje("Recoge 5 cintas VHS y 3 fusibles. Despues abre la puerta de salida.", 7f);
    }

    private void PrepararJugador()
    {
        Jugador = FindAnyObjectByType<MovimientoBackrooms>();
        if (Jugador == null) CrearJugador();

        Camera cam = Camera.main;
        if (cam == null) cam = Jugador.GetComponentInChildren<Camera>();
        if (cam == null)
        {
            GameObject camaraGo = new GameObject("Main Camera");
            camaraGo.tag = "MainCamera";
            camaraGo.transform.SetParent(Jugador.transform);
            camaraGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            cam = camaraGo.AddComponent<Camera>();
            camaraGo.AddComponent<AudioListener>();
        }

        camara = cam.transform;
        Jugador.camaraJugador = camara;

        if (Jugador.linterna == null)
        {
            GameObject linternaGo = new GameObject("LinternaJugador");
            linternaGo.transform.SetParent(camara);
            linternaGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Light luz = linternaGo.AddComponent<Light>();
            luz.type = LightType.Spot;
            luz.lightUnit = LightUnit.Candela;
            luz.color = new Color(1f, 0.98f, 0.86f);
            luz.intensity = 8f;
            luz.range = 22f;
            luz.spotAngle = 55f;
            Jugador.linterna = luz;
        }
        Jugador.linterna.lightUnit = LightUnit.Candela;

        // El jugador es en primera persona: no debe verse su propio cuerpo
        // ni tener dos colisionadores compitiendo.
        foreach (CapsuleCollider col in Jugador.GetComponents<CapsuleCollider>())
            col.enabled = false;
        foreach (MeshRenderer rendererMalla in Jugador.GetComponentsInChildren<MeshRenderer>())
            rendererMalla.enabled = false;
    }

    private void CrearJugador()
    {
        GameObject go = new GameObject("Jugador");
        CharacterController controlador = go.AddComponent<CharacterController>();
        controlador.height = 2f;
        controlador.radius = 0.45f;
        controlador.center = Vector3.zero;

        Jugador = go.AddComponent<MovimientoBackrooms>();

        GameObject camaraGo = new GameObject("Main Camera");
        camaraGo.tag = "MainCamera";
        camaraGo.transform.SetParent(go.transform);
        camaraGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        camaraGo.AddComponent<Camera>();
        camaraGo.AddComponent<AudioListener>();

        GameObject linternaGo = new GameObject("LinternaJugador");
        linternaGo.transform.SetParent(camaraGo.transform);
        linternaGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Light luz = linternaGo.AddComponent<Light>();
        luz.type = LightType.Spot;
        luz.intensity = 8f;
        luz.range = 22f;
        luz.spotAngle = 55f;

        Jugador.camaraJugador = camaraGo.transform;
        Jugador.linterna = luz;
    }

    private void PrepararEntorno()
    {
        if (limpiarEscenaBase)
        {
            string[] placeholders = { "Cube", "Cube (1)", "Plane", "Directional Light" };
            foreach (string nombre in placeholders)
            {
                GameObject objeto = GameObject.Find(nombre);
                if (objeto != null) objeto.SetActive(false);
            }
        }

        RenderSettings.skybox = null;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.055f;
        RenderSettings.fogColor = new Color(0.15f, 0.16f, 0.11f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.035f, 0.035f, 0.028f);

        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.015f);
            cam.farClipPlane = 120f;

            UniversalAdditionalCameraData datosCamara = cam.GetUniversalAdditionalCameraData();
            datosCamara.renderPostProcessing = true;
            datosCamara.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        }

        ConfigurarVolumen();
    }

    private void ConfigurarVolumen()
    {
        GameObject objetoVolumen = GameObject.Find("Global Volume");
        if (objetoVolumen == null) objetoVolumen = new GameObject("Global Volume");

        Volume volumen = objetoVolumen.GetComponent<Volume>();
        if (volumen == null) volumen = objetoVolumen.AddComponent<Volume>();
        volumen.isGlobal = true;
        volumen.priority = 10f;

        VolumeProfile perfil = ScriptableObject.CreateInstance<VolumeProfile>();

        FilmGrain grano = perfil.Add<FilmGrain>(true);
        grano.type.Override(FilmGrainLookup.Medium1);
        grano.intensity.Override(0.45f);
        grano.response.Override(0.7f);

        ChromaticAberration aberracion = perfil.Add<ChromaticAberration>(true);
        aberracion.intensity.Override(0.32f);

        Vignette vineta = perfil.Add<Vignette>(true);
        vineta.intensity.Override(0.34f);
        vineta.smoothness.Override(0.45f);

        ColorAdjustments color = perfil.Add<ColorAdjustments>(true);
        color.postExposure.Override(-0.25f);
        color.contrast.Override(12f);
        color.saturation.Override(-18f);
        color.colorFilter.Override(new Color(0.96f, 0.98f, 0.88f));

        Bloom bloom = perfil.Add<Bloom>(true);
        bloom.intensity.Override(0.35f);
        bloom.threshold.Override(1.1f);
        bloom.scatter.Override(0.6f);

        Tonemapping tono = perfil.Add<Tonemapping>(true);
        tono.mode.Override(TonemappingMode.ACES);

        volumen.profile = perfil;
    }

    private void ColocarJugador()
    {
        Vector3 inicio = Generador.Celdas[Generador.Inicio].Centro + Vector3.up * 1.05f;
        Vector3 direccion = Vector3.forward;
        Vector3[] direcciones = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };

        for (int i = 0; i < 4; i++)
        {
            if (Generador.Celdas[Generador.Inicio].abierta[i])
            {
                direccion = direcciones[i];
                break;
            }
        }

        CharacterController controlador = Jugador.GetComponent<CharacterController>();
        controlador.enabled = false;
        Jugador.transform.position = inicio;
        Jugador.transform.rotation = Quaternion.LookRotation(direccion);
        controlador.enabled = true;
    }

    private void ColocarObjetos()
    {
        foreach (Vector3 punto in Generador.PuntosCinta)
            CrearObjeto(punto, ObjetoRecogible.TipoItem.Cinta);
        foreach (Vector3 punto in Generador.PuntosFusible)
            CrearObjeto(punto, ObjetoRecogible.TipoItem.Fusible);
    }

    private void CrearObjeto(Vector3 punto, ObjetoRecogible.TipoItem tipo)
    {
        GameObject objeto = GameObject.CreatePrimitive(PrimitiveType.Cube);
        objeto.name = tipo == ObjetoRecogible.TipoItem.Cinta ? "CintaVHS" : "Fusible";
        objeto.transform.position = punto + Vector3.up * 1.45f;
        objeto.transform.localScale = tipo == ObjetoRecogible.TipoItem.Cinta
            ? new Vector3(0.44f, 0.27f, 0.3f)
            : new Vector3(0.24f, 0.36f, 0.24f);
        objeto.GetComponent<Renderer>().sharedMaterial = tipo == ObjetoRecogible.TipoItem.Cinta
            ? UtilidadesBackrooms.MatVHS
            : UtilidadesBackrooms.MatFusible;
        objeto.AddComponent<ObjetoRecogible>().Configurar(tipo);
    }

    private void CrearEnemigo()
    {
        Vector3 spawn = Generador.Celdas[Generador.Salida].Centro + Vector3.up * 1.05f;

        GameObject sombra = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        sombra.name = "LaSombra";
        sombra.transform.position = spawn;
        sombra.GetComponent<Renderer>().sharedMaterial = UtilidadesBackrooms.MatMonstruo;
        Destroy(sombra.GetComponent<CapsuleCollider>());

        CharacterController controlador = sombra.AddComponent<CharacterController>();
        controlador.height = 2f;
        controlador.radius = 0.45f;
        controlador.center = Vector3.zero;

        for (int i = 0; i < 2; i++)
        {
            GameObject ojo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ojo.name = "Ojo";
            ojo.transform.SetParent(sombra.transform);
            ojo.transform.localPosition = new Vector3(i == 0 ? -0.16f : 0.16f, 0.45f, 0.42f);
            ojo.transform.localScale = Vector3.one * 0.09f;
            ojo.GetComponent<Renderer>().sharedMaterial = UtilidadesBackrooms.MatOjos;
            Destroy(ojo.GetComponent<SphereCollider>());
        }

        Enemigo = sombra.AddComponent<EnemigoBackrooms>();
        Enemigo.Iniciar(this, Jugador.transform);
    }

    void Update()
    {
        if (JuegoTerminado)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                Reiniciar();
            return;
        }

        if (Keyboard.current == null || camara == null) return;
        PromptActual = "";

        if (Physics.Raycast(camara.position, camara.forward, out RaycastHit impacto, 3.4f))
        {
            Interactuable interactuable = impacto.collider.GetComponentInParent<Interactuable>();
            if (interactuable != null)
            {
                PromptActual = interactuable.Prompto();
                if (Keyboard.current.eKey.wasPressedThisFrame)
                {
                    interactuable.AlInteractuar();
                    PromptActual = "";
                }
            }
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
            && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void AlPaso()
    {
        if (Jugador == null) return;
        Audio?.Paso(Jugador.transform.position);
        Enemigo?.Escuchar(Jugador.transform.position, Jugador.EstaCorriendo ? 1f : 0.45f);
    }

    private void AlRuido(float volumen)
    {
        if (Jugador == null) return;
        Enemigo?.Escuchar(Jugador.transform.position, volumen);
    }

    public void RecogerCinta()
    {
        cintasRecogidas++;
        Audio?.Recoger();
        MostrarMensaje("Cinta VHS recogida  (" + cintasRecogidas + "/" + cintasNecesarias + ")", 2.5f);
        ComprobarObjetivoCompleto();
    }

    public void RecogerFusible()
    {
        fusiblesRecogidos++;
        Audio?.Recoger();
        MostrarMensaje("Fusible recogido  (" + fusiblesRecogidos + "/" + fusiblesNecesarios + ")", 2.5f);
        ComprobarObjetivoCompleto();
    }

    private void ComprobarObjetivoCompleto()
    {
        if (cintasRecogidas >= cintasNecesarias && fusiblesRecogidos >= fusiblesNecesarios)
            MostrarMensaje("Todo listo. Busca la puerta verde y abre la salida.", 5f);
    }

    public void IntentarSalir()
    {
        if (cintasRecogidas >= cintasNecesarias && fusiblesRecogidos >= fusiblesNecesarios)
        {
            Audio?.AbrirPuerta();
            Terminar(true);
            return;
        }

        int faltanCintas = Mathf.Max(0, cintasNecesarias - cintasRecogidas);
        int faltanFusibles = Mathf.Max(0, fusiblesNecesarios - fusiblesRecogidos);
        MostrarMensaje("La puerta no abre. Faltan " + faltanCintas + " cintas y " + faltanFusibles + " fusibles.", 3.5f);
    }

    public void Terminar(bool gana)
    {
        if (JuegoTerminado) return;
        JuegoTerminado = true;
        Ganado = gana;
        PromptActual = "";
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (!gana && Jugador != null)
            Audio?.Grunido(Jugador.transform.position);
    }

    public void MostrarMensaje(string mensaje, float duracion)
    {
        MensajeActual = mensaje;
        FinMensaje = Time.time + duracion;
    }

    private void Reiniciar()
    {
        SceneManager.LoadScene("NivelBackrooms");
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
