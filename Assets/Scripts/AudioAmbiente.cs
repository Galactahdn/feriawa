using UnityEngine;

/// <summary>
/// Zumbido de fluorescentes, pasos, golpes lejanos, grunidos y latidos.
/// Todos los clips se sintetizan en UtilidadesBackrooms.
/// </summary>
public class AudioAmbiente : MonoBehaviour
{
    private BackroomsGame juego;
    private MovimientoBackrooms jugador;
    private AudioSource zumbido;
    private AudioSource corazon;

    private AudioClip clipPaso;
    private AudioClip clipGolpe;
    private AudioClip clipRecoger;
    private AudioClip clipPuerta;
    private AudioClip clipGrunido;

    private float siguienteGolpe;

    public void Iniciar(BackroomsGame juegoJuego, MovimientoBackrooms jugadorJugador)
    {
        juego = juegoJuego;
        jugador = jugadorJugador;

        clipPaso = UtilidadesBackrooms.ClipPaso();
        clipGolpe = UtilidadesBackrooms.ClipGolpe();
        clipRecoger = UtilidadesBackrooms.ClipRecoger();
        clipPuerta = UtilidadesBackrooms.ClipPuerta();
        clipGrunido = UtilidadesBackrooms.ClipGrunido();

        zumbido = gameObject.AddComponent<AudioSource>();
        zumbido.clip = UtilidadesBackrooms.ClipHum();
        zumbido.loop = true;
        zumbido.playOnAwake = false;
        zumbido.spatialBlend = 0f;
        zumbido.volume = 0.24f;
        zumbido.Play();

        corazon = gameObject.AddComponent<AudioSource>();
        corazon.clip = UtilidadesBackrooms.ClipLatido();
        corazon.loop = true;
        corazon.playOnAwake = false;
        corazon.spatialBlend = 0f;
        corazon.volume = 0f;
        corazon.Play();

        siguienteGolpe = Random.Range(6f, 12f);
    }

    void Update()
    {
        if (jugador == null) return;

        siguienteGolpe -= Time.deltaTime;
        if (siguienteGolpe <= 0f)
        {
            siguienteGolpe = Random.Range(9f, 19f);
            Vector3 origen = jugador.transform.position + new Vector3(
                Random.Range(-22f, 22f), 0f, Random.Range(-22f, 22f));
            AudioSource.PlayClipAtPoint(clipGolpe, origen, 0.75f);
        }

        float distancia = 100f;
        if (juego != null && juego.Enemigo != null)
            distancia = Vector3.Distance(juego.Enemigo.transform.position, jugador.transform.position);

        corazon.volume = Mathf.Clamp01(1f - distancia / 15f) * 0.55f;
    }

    public void Paso(Vector3 posicion)
    {
        AudioSource.PlayClipAtPoint(clipPaso, posicion, 0.45f);
    }

    public void Recoger()
    {
        AudioSource.PlayClipAtPoint(clipRecoger, jugador != null ? jugador.transform.position : Vector3.zero, 0.6f);
    }

    public void AbrirPuerta()
    {
        AudioSource.PlayClipAtPoint(clipPuerta, jugador != null ? jugador.transform.position : Vector3.zero, 0.8f);
    }

    public void Grunido(Vector3 posicion)
    {
        if (clipGrunido != null)
            AudioSource.PlayClipAtPoint(clipGrunido, posicion, 0.7f);
    }
}
