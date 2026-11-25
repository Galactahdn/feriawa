using UnityEngine;

public class HUDBackrooms : MonoBehaviour
{
    private BackroomsGame juego;
    private GUIStyle estiloTexto;
    private GUIStyle estiloTitulo;
    private Texture2D textoBlanco;

    public void Iniciar(BackroomsGame juegoJuego)
    {
        juego = juegoJuego;

        estiloTexto = new GUIStyle(GUI.skin.label);
        estiloTexto.fontSize = 17;
        estiloTexto.normal.textColor = new Color(0.93f, 0.93f, 0.82f);

        estiloTitulo = new GUIStyle(GUI.skin.label);
        estiloTitulo.fontSize = 34;
        estiloTitulo.fontStyle = FontStyle.Bold;
        estiloTitulo.alignment = TextAnchor.MiddleCenter;
        estiloTitulo.normal.textColor = Color.white;

        textoBlanco = UtilidadesBackrooms.TexturaSolida(Color.white);
    }

    void OnGUI()
    {
        if (juego == null || juego.Jugador == null) return;

        float ancho = Screen.width;
        float alto = Screen.height;

        // Punto de mira.
        GUI.DrawTexture(new Rect(ancho * 0.5f - 1f, alto * 0.5f - 1f, 2f, 2f), textoBlanco);

        // Objetivo.
        string objetivo = "CINTAS VHS  " + juego.Cintas + "/" + juego.CintasNecesarias
                        + "       FUSIBLES  " + juego.Fusibles + "/" + juego.FusiblesNecesarias;
        GUI.Label(new Rect(24f, 20f, 700f, 30f), objetivo, estiloTexto);

        float bateriaMax = 100f;
        DibujarBarra(new Rect(24f, alto - 78f, 230f, 18f),
            juego.Jugador.Estamina / Mathf.Max(1f, juego.Jugador.estaminaMaxima),
            new Color(0.88f, 0.75f, 0.26f), "ESTAMINA");
        DibujarBarra(new Rect(24f, alto - 42f, 230f, 18f),
            juego.Jugador.Bateria / bateriaMax,
            new Color(0.35f, 0.85f, 0.82f), "BATERIA");

        GUI.Label(new Rect(ancho - 430f, alto - 38f, 410f, 26f),
            "WASD mover  |  Shift correr  |  F linterna  |  E usar", estiloTexto);

        if (!string.IsNullOrEmpty(juego.PromptActual) && !juego.JuegoTerminado)
        {
            Rect caja = new Rect(ancho * 0.5f - 170f, alto * 0.5f + 42f, 340f, 34f);
            GUI.DrawTexture(caja, UtilidadesBackrooms.TexturaSolida(new Color(0f, 0f, 0f, 0.55f)));
            GUIStyle prompt = new GUIStyle(estiloTexto) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(caja, juego.PromptActual, prompt);
        }

        if (Time.time < juego.FinMensaje && !juego.JuegoTerminado)
        {
            Rect caja = new Rect(ancho * 0.5f - 300f, 74f, 600f, 40f);
            GUI.DrawTexture(caja, UtilidadesBackrooms.TexturaSolida(new Color(0f, 0f, 0f, 0.6f)));
            GUIStyle mensaje = new GUIStyle(estiloTexto) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(caja, juego.MensajeActual, mensaje);
        }

        if (juego.JuegoTerminado)
        {
            GUI.DrawTexture(new Rect(0f, 0f, ancho, alto),
                UtilidadesBackrooms.TexturaSolida(new Color(0f, 0f, 0f, 0.82f)));

            string titulo = juego.Ganado ? "HAS ESCAPADO" : "TE HA ENCONTRADO";
            Color colorTitulo = juego.Ganado ? new Color(0.4f, 1f, 0.55f) : new Color(1f, 0.25f, 0.2f);

            GUIStyle tituloEstilo = new GUIStyle(estiloTitulo);
            tituloEstilo.normal.textColor = colorTitulo;
            GUI.Label(new Rect(0f, alto * 0.5f - 80f, ancho, 60f), titulo, tituloEstilo);

            GUIStyle subtitulo = new GUIStyle(estiloTexto) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0f, alto * 0.5f - 10f, ancho, 34f),
                juego.Ganado
                    ? "Recogiste todo y abriste la puerta."
                    : "La sombra te alcanzo antes de llegar a la salida.", subtitulo);
            GUI.Label(new Rect(0f, alto * 0.5f + 32f, ancho, 34f),
                "Pulsa R para volver a intentarlo", subtitulo);
        }
    }

    private void DibujarBarra(Rect rect, float proporcion, Color color, string etiqueta)
    {
        proporcion = Mathf.Clamp01(proporcion);
        GUI.DrawTexture(rect, UtilidadesBackrooms.TexturaSolida(new Color(0.08f, 0.08f, 0.07f, 0.85f)));
        GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, (rect.width - 4f) * proporcion, rect.height - 4f),
            UtilidadesBackrooms.TexturaSolida(color));

        GUIStyle etiquetaEstilo = new GUIStyle(estiloTexto) { fontSize = 12 };
        GUI.Label(new Rect(rect.x, rect.y - 18f, rect.width, 18f), etiqueta, etiquetaEstilo);
    }
}
