using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Entidad simple: patrulla puntos del nivel y persigue al jugador si lo ve
/// o si oye sus pasos. La ruta se calcula con BFS sobre la cuadricula del
/// generador, evitando paredes igual que un NavMesh.
/// </summary>
public class EnemigoBackrooms : MonoBehaviour
{
    private enum Estado { Patrulla, Persecucion }

    public float velocidadPatrulla = 1.5f;
    public float velocidadPersecucion = 3.7f;
    public float rangoVision = 13f;
    public float rangoAudicion = 17f;
    public float anguloVision = 110f;

    private BackroomsGame juego;
    private Transform jugador;
    private CharacterController controller;

    private Estado estado = Estado.Patrulla;
    private List<Vector3> ruta = new List<Vector3>();
    private int indiceRuta;
    private float tiempoRuta;
    private float tiempoSinVer;
    private Vector3 objetivo;
    private Vector3 puntoPatrulla;
    private float siguienteGrunido;
    private bool persiguiendo;

    public void Iniciar(BackroomsGame juegoJuego, Transform jugadorJugador)
    {
        juego = juegoJuego;
        jugador = jugadorJugador;

        controller = GetComponent<CharacterController>();
        if (controller == null) controller = gameObject.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.45f;
        controller.center = Vector3.zero;

        puntoPatrulla = transform.position;
        objetivo = transform.position;
        siguienteGrunido = Random.Range(1.5f, 3.5f);
        ElegirPatrulla();
    }

    public void Escuchar(Vector3 posicion, float volumen)
    {
        if (juego == null || juego.JuegoTerminado) return;

        float radio = rangoAudicion * Mathf.Clamp01(volumen);
        if (Vector3.Distance(transform.position, posicion) > radio) return;

        objetivo = posicion;
        estado = Estado.Persecucion;
        tiempoSinVer = 0f;
        tiempoRuta = 0f;
    }

    void Update()
    {
        if (juego == null || juego.JuegoTerminado || jugador == null) return;

        bool ve = DetectarJugador();
        if (ve)
        {
            objetivo = jugador.position;
            estado = Estado.Persecucion;
            tiempoSinVer = 0f;

            if (!persiguiendo)
            {
                persiguiendo = true;
                juego.MostrarMensaje("ALGO TE HA VISTO", 2.5f);
                juego.Audio?.Grunido(transform.position);
            }
        }
        else
        {
            tiempoSinVer += Time.deltaTime;
            if (estado == Estado.Persecucion && tiempoSinVer > 9f)
            {
                estado = Estado.Patrulla;
                persiguiendo = false;
                ElegirPatrulla();
            }
        }

        tiempoRuta -= Time.deltaTime;
        if (tiempoRuta <= 0f)
        {
            tiempoRuta = estado == Estado.Persecucion ? 0.45f : 1.5f;
            Vector3 destino = estado == Estado.Persecucion ? objetivo : puntoPatrulla;

            ruta = juego.Generador.Ruta(
                juego.Generador.CeldaMasCercana(transform.position),
                juego.Generador.CeldaMasCercana(destino));
            indiceRuta = 0;
        }

        if (ruta.Count > 0 && indiceRuta < ruta.Count)
        {
            Vector3 destino = ruta[indiceRuta];
            Vector3 direccion = destino - transform.position;
            direccion.y = 0f;

            if (direccion.magnitude < 0.7f)
            {
                indiceRuta++;
            }
            else
            {
                direccion.Normalize();
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, Quaternion.LookRotation(direccion), Time.deltaTime * 4f);

                float velocidad = estado == Estado.Persecucion
                    ? velocidadPersecucion
                    : velocidadPatrulla;

                controller.Move(direccion * velocidad * Time.deltaTime + Vector3.down * 3f * Time.deltaTime);
            }
        }

        if (estado == Estado.Patrulla && Vector3.Distance(transform.position, puntoPatrulla) < 1.3f)
        {
            ElegirPatrulla();
            tiempoRuta = 0f;
        }

        if (estado == Estado.Persecucion)
        {
            siguienteGrunido -= Time.deltaTime;
            if (siguienteGrunido <= 0f)
            {
                siguienteGrunido = Random.Range(2f, 4f);
                juego.Audio?.Grunido(transform.position);
            }
        }

        if (Vector3.Distance(transform.position, jugador.position) < 1.4f)
            juego.Terminar(false);
    }

    private bool DetectarJugador()
    {
        Vector3 ojos = transform.position + Vector3.up * 1.5f + transform.forward * 0.6f;
        Vector3 objetivoOjos = jugador.position + Vector3.up * 1.4f;
        Vector3 direccion = objetivoOjos - ojos;
        float distancia = direccion.magnitude;

        if (distancia > rangoVision) return false;
        direccion.Normalize();

        if (distancia > 4f && Vector3.Angle(transform.forward, direccion) > anguloVision * 0.5f)
            return false;

        if (Physics.Raycast(ojos, direccion, out RaycastHit impacto, distancia + 0.5f))
            return impacto.collider.GetComponentInParent<MovimientoBackrooms>() != null;

        return true;
    }

    private void ElegirPatrulla()
    {
        if (juego == null || juego.Generador == null || juego.Generador.PuntosPatrulla.Count == 0)
        {
            puntoPatrulla = transform.position;
            return;
        }

        List<Vector3> puntos = juego.Generador.PuntosPatrulla;
        puntoPatrulla = puntos[Random.Range(0, puntos.Count)];
    }
}
