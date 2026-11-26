using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

/// <summary>
/// Genera el nivel como piezas modulares encajadas en una cuadricula:
/// suelo, techo, paredes, esquinas, intersecciones y salas amplias surgen
/// de abrir o cerrar los lados de cada celda. Tambien coloca luces, objetos,
/// la puerta y expone busqueda de rutas para la entidad.
/// </summary>
public class GeneradorNivel : MonoBehaviour
{
    [System.Serializable]
    public class Celda
    {
        public Vector2Int coord;
        public bool[] abierta = new bool[4];
        public Vector3 Centro => new Vector3(coord.x * Tamano, 0f, coord.y * Tamano);
    }

    public const float Tamano = 6f;

    private static readonly Vector2Int[] Direcciones =
    {
        Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
    };

    private static readonly Vector3[] Direcciones3 =
    {
        Vector3.forward, Vector3.right, Vector3.back, Vector3.left
    };

    [System.NonSerialized] public Dictionary<Vector2Int, Celda> Celdas = new Dictionary<Vector2Int, Celda>();
    [SerializeField] private List<Celda> celdasSerializadas = new List<Celda>();
    public Vector2Int Inicio = Vector2Int.zero;
    public Vector2Int Salida;
    public Vector3 PuntoSalida;
    public Quaternion RotacionSalida = Quaternion.identity;

    public List<Vector3> PuntosCinta = new List<Vector3>();
    public List<Vector3> PuntosFusible = new List<Vector3>();
    public List<Vector3> PuntosPatrulla = new List<Vector3>();

    private BackroomsGame juego;
    private Transform raiz;

    public void Generar(BackroomsGame juegoJuego)
    {
        juego = juegoJuego;
        Random.InitState(juego.semilla == 0 ? Random.Range(1, 999999) : juego.semilla);

        ConstruirMapa();
        CalcularObjetivos();
        ConstruirGeometria();
        ColocarLuces();
        ColocarPuerta();
    }

    /// <summary>
    /// Recupera el diccionario de celdas despues de recargar la escena guardada.
    /// El editor serializa la lista; el diccionario se reconstruye aqui.
    /// </summary>
    public void ReconstruirDesdeSerializacion()
    {
        Celdas.Clear();
        foreach (Celda celda in celdasSerializadas)
        {
            if (celda != null) Celdas[celda.coord] = celda;
        }

        if (Celdas.Count == 0) return;
        if (!Celdas.ContainsKey(Inicio))
        {
            foreach (Celda celda in Celdas.Values)
            {
                Inicio = celda.coord;
                break;
            }
        }
    }

    private void ConstruirMapa()
    {
        Celdas.Clear();
        Celdas[Inicio] = new Celda { coord = Inicio };
        List<Vector2Int> lista = new List<Vector2Int> { Inicio };

        for (int i = 0; i < juego.pasosGeneracion; i++)
        {
            Vector2Int actual = lista[Random.Range(0, lista.Count)];
            int direccion = Random.Range(0, 4);
            Vector2Int vecino = actual + Direcciones[direccion];

            if (Mathf.Abs(vecino.x) > juego.radioMapa || Mathf.Abs(vecino.y) > juego.radioMapa)
                continue;

            Celdas[actual].abierta[direccion] = true;

            if (!Celdas.ContainsKey(vecino))
            {
                Celdas[vecino] = new Celda { coord = vecino };
                lista.Add(vecino);
            }

            Celdas[vecino].abierta[(direccion + 2) % 4] = true;
        }

        // Unos cuantos atajos para que no sea un laberinto puramente lineal.
        List<Vector2Int> copia = new List<Vector2Int>(Celdas.Keys);
        foreach (Vector2Int celda in copia)
        {
            for (int direccion = 0; direccion < 2; direccion++)
            {
                Vector2Int vecino = celda + Direcciones[direccion];
                if (Celdas.ContainsKey(vecino) && !Celdas[celda].abierta[direccion] && Random.value < 0.14f)
                {
                    Celdas[celda].abierta[direccion] = true;
                    Celdas[vecino].abierta[(direccion + 2) % 4] = true;
                }
            }
        }

        celdasSerializadas.Clear();
        foreach (Celda celda in Celdas.Values)
            celdasSerializadas.Add(celda);
    }

    private Dictionary<Vector2Int, int> DistanciasDesdeInicio()
    {
        Dictionary<Vector2Int, int> distancias = new Dictionary<Vector2Int, int>();
        Queue<Vector2Int> cola = new Queue<Vector2Int>();
        distancias[Inicio] = 0;
        cola.Enqueue(Inicio);

        while (cola.Count > 0)
        {
            Vector2Int celda = cola.Dequeue();
            for (int direccion = 0; direccion < 4; direccion++)
            {
                if (!Celdas[celda].abierta[direccion]) continue;
                Vector2Int vecino = celda + Direcciones[direccion];
                if (Celdas.ContainsKey(vecino) && !distancias.ContainsKey(vecino))
                {
                    distancias[vecino] = distancias[celda] + 1;
                    cola.Enqueue(vecino);
                }
            }
        }
        return distancias;
    }

    private void CalcularObjetivos()
    {
        Dictionary<Vector2Int, int> distancias = DistanciasDesdeInicio();

        Salida = Inicio;
        int mejorDistancia = -1;
        foreach (KeyValuePair<Vector2Int, int> par in distancias)
        {
            if (par.Value > mejorDistancia)
            {
                mejorDistancia = par.Value;
                Salida = par.Key;
            }
        }

        List<Vector2Int> candidatos = new List<Vector2Int>();
        foreach (KeyValuePair<Vector2Int, int> par in distancias)
        {
            if (par.Value >= 3 && par.Key != Salida)
                candidatos.Add(par.Key);
        }

        if (candidatos.Count == 0) candidatos.Add(Inicio);

        for (int i = candidatos.Count - 1; i > 0; i--)
        {
            int otro = Random.Range(0, i + 1);
            Vector2Int temporal = candidatos[i];
            candidatos[i] = candidatos[otro];
            candidatos[otro] = temporal;
        }

        PuntosCinta.Clear();
        PuntosFusible.Clear();
        int total = juego.cintasNecesarias + juego.fusiblesNecesarios;

        for (int i = 0; i < total; i++)
        {
            Vector2Int celda = candidatos[i % candidatos.Count];
            Vector3 punto = Celdas[celda].Centro + new Vector3(
                Random.Range(-1.6f, 1.6f), 0f, Random.Range(-1.6f, 1.6f));

            if (i < juego.cintasNecesarias)
                PuntosCinta.Add(punto);
            else
                PuntosFusible.Add(punto);
        }

        PuntosPatrulla.Clear();
        foreach (Celda celda in Celdas.Values)
            PuntosPatrulla.Add(celda.Centro);
    }

    private void ConstruirGeometria()
    {
        raiz = new GameObject("NivelGenerado").transform;
        HashSet<string> bordesYaCreados = new HashSet<string>();

        foreach (Celda celda in Celdas.Values)
        {
            Vector3 centro = celda.Centro;

            CrearBloque("Suelo", new Vector3(centro.x, -0.15f, centro.z),
                new Vector3(Tamano, 0.3f, Tamano), UtilidadesBackrooms.MatAlfombra);

            CrearBloque("Techo", new Vector3(centro.x, 3.15f, centro.z),
                new Vector3(Tamano, 0.3f, Tamano), UtilidadesBackrooms.MatTecho);

            for (int direccion = 0; direccion < 4; direccion++)
            {
                if (celda.abierta[direccion]) continue;

                Vector2Int vecino = celda.coord + Direcciones[direccion];
                string clave = ClaveBorde(celda.coord, vecino);
                if (!bordesYaCreados.Add(clave)) continue;

                Vector3 medio = (centro + new Vector3(vecino.x * Tamano, 0f, vecino.y * Tamano)) * 0.5f;
                bool esNorteSur = direccion == 0 || direccion == 2;

                Vector3 escalaPared = esNorteSur
                    ? new Vector3(Tamano, 3.2f, 0.22f)
                    : new Vector3(0.22f, 3.2f, Tamano);

                CrearBloque("Pared", new Vector3(medio.x, 1.5f, medio.z), escalaPared,
                    UtilidadesBackrooms.MatPared);

                Vector3 escalaZocalo = esNorteSur
                    ? new Vector3(Tamano, 0.34f, 0.26f)
                    : new Vector3(0.26f, 0.34f, Tamano);

                CrearBloque("Zocalo", new Vector3(medio.x, 0.17f, medio.z), escalaZocalo,
                    UtilidadesBackrooms.MatZocalo);
            }
        }
    }

    private void CrearBloque(string nombre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject bloque = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bloque.name = nombre;
        bloque.transform.SetParent(raiz);
        bloque.transform.position = posicion;
        bloque.transform.localScale = escala;
        bloque.GetComponent<Renderer>().sharedMaterial = material;
        bloque.isStatic = true;
    }

    private static string ClaveBorde(Vector2Int a, Vector2Int b)
    {
        if (a.x < b.x || (a.x == b.x && a.y <= b.y))
            return a.x + ":" + a.y + "-" + b.x + ":" + b.y;
        return b.x + ":" + b.y + "-" + a.x + ":" + a.y;
    }

    private void ColocarLuces()
    {
        foreach (Celda celda in Celdas.Values)
        {
            if (Random.value > 0.42f) continue;

            Vector3 posicion = celda.Centro + Vector3.up * 2.82f;

            GameObject soporte = new GameObject("Fluorescente");
            soporte.transform.SetParent(raiz);
            soporte.transform.position = posicion;

            Light luz = soporte.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.lightUnit = LightUnit.Candela;
            luz.color = new Color(0.99f, 0.97f, 0.72f);
            luz.intensity = Random.Range(7f, 11f);
            luz.range = Random.Range(7f, 10f);
            luz.shadows = Random.value < 0.25f ? LightShadows.Soft : LightShadows.None;

            if (Random.value < 0.5f)
            {
                LuzParpadeante parpadeo = soporte.AddComponent<LuzParpadeante>();
                parpadeo.probabilidadParpadeo = Random.Range(0.12f, 0.3f);
            }

            GameObject tubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tubo.name = "Tubo";
            tubo.transform.SetParent(raiz);
            tubo.transform.position = posicion - Vector3.up * 0.04f;
            tubo.transform.localScale = new Vector3(1.1f, 0.06f, 0.24f);
            tubo.GetComponent<Renderer>().sharedMaterial = UtilidadesBackrooms.MatLuz;
        }
    }

    private void ColocarPuerta()
    {
        Celda celda = Celdas[Salida];
        int direccionSalida = 0;
        for (int i = 0; i < 4; i++)
        {
            if (!celda.abierta[i])
            {
                direccionSalida = i;
                break;
            }
        }

        Vector3 direccion = Direcciones3[direccionSalida];
        PuntoSalida = celda.Centro + direccion * (Tamano * 0.42f) + Vector3.up * 1.2f;
        RotacionSalida = Quaternion.LookRotation(-direccion);

        GameObject puerta = GameObject.CreatePrimitive(PrimitiveType.Cube);
        puerta.name = "PuertaSalida";
        puerta.transform.SetParent(raiz);
        puerta.transform.position = PuntoSalida;
        puerta.transform.rotation = RotacionSalida;
        puerta.transform.localScale = new Vector3(1.7f, 2.4f, 0.28f);
        puerta.GetComponent<Renderer>().sharedMaterial = UtilidadesBackrooms.MatPuerta;
        puerta.AddComponent<PuertaSalida>();

        GameObject letrero = GameObject.CreatePrimitive(PrimitiveType.Cube);
        letrero.name = "LetreroSalida";
        letrero.transform.SetParent(raiz);
        letrero.transform.position = PuntoSalida + Vector3.up * 1.35f;
        letrero.transform.rotation = RotacionSalida;
        letrero.transform.localScale = new Vector3(1.85f, 0.14f, 0.32f);
        Material verde = UtilidadesBackrooms.CrearMaterial(
            "SalidaVerde", new Color(0.15f, 1f, 0.45f), null, true);
        letrero.GetComponent<Renderer>().sharedMaterial = verde;
    }

    public Vector2Int CeldaMasCercana(Vector3 posicion)
    {
        Vector2Int aproximada = new Vector2Int(
            Mathf.RoundToInt(posicion.x / Tamano),
            Mathf.RoundToInt(posicion.z / Tamano));

        if (Celdas.ContainsKey(aproximada)) return aproximada;

        Vector2Int mejor = Inicio;
        float mejorDistancia = float.MaxValue;
        foreach (Vector2Int celda in Celdas.Keys)
        {
            float distancia = (celda - aproximada).sqrMagnitude;
            if (distancia < mejorDistancia)
            {
                mejorDistancia = distancia;
                mejor = celda;
            }
        }
        return mejor;
    }

    /// <summary>Busqueda por amplitud sobre las celdas conectadas (equivalente a un NavMesh de cuadricula).</summary>
    public List<Vector3> Ruta(Vector2Int desde, Vector2Int hasta)
    {
        List<Vector3> resultado = new List<Vector3>();

        if (!Celdas.ContainsKey(desde)) desde = Inicio;
        if (!Celdas.ContainsKey(hasta)) hasta = desde;

        if (desde == hasta)
        {
            resultado.Add(Celdas[desde].Centro);
            return resultado;
        }

        Dictionary<Vector2Int, Vector2Int> anterior = new Dictionary<Vector2Int, Vector2Int>();
        Queue<Vector2Int> cola = new Queue<Vector2Int>();
        anterior[desde] = desde;
        cola.Enqueue(desde);
        bool encontrado = false;

        while (cola.Count > 0 && !encontrado)
        {
            Vector2Int celda = cola.Dequeue();
            for (int direccion = 0; direccion < 4; direccion++)
            {
                if (!Celdas[celda].abierta[direccion]) continue;
                Vector2Int vecino = celda + Direcciones[direccion];

                if (Celdas.ContainsKey(vecino) && !anterior.ContainsKey(vecino))
                {
                    anterior[vecino] = celda;
                    if (vecino == hasta)
                    {
                        encontrado = true;
                        break;
                    }
                    cola.Enqueue(vecino);
                }
            }
        }

        if (!encontrado)
        {
            resultado.Add(Celdas[desde].Centro);
            return resultado;
        }

        List<Vector2Int> camino = new List<Vector2Int>();
        Vector2Int actual = hasta;
        while (actual != desde)
        {
            camino.Add(actual);
            actual = anterior[actual];
        }
        camino.Reverse();

        foreach (Vector2Int celda in camino)
            resultado.Add(Celdas[celda].Centro);

        return resultado;
    }
}
