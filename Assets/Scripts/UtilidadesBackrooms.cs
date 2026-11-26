using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Genera en tiempo de ejecucion todos los recursos visuales y de audio.
/// Asi el juego no depende de descargas externas ni de archivos binarios.
/// </summary>
public static class UtilidadesBackrooms
{
    private static Texture2D texPared;
    private static Texture2D texAlfombra;
    private static Texture2D texTecho;
    private static readonly Dictionary<string, Texture2D> texturasSolidas = new Dictionary<string, Texture2D>();
    private static readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
    private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    public static Texture2D TexturaPared()
    {
        if (texPared != null) return texPared;

        const int tam = 128;
        texPared = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        Color[] pixeles = new Color[tam * tam];
        System.Random rng = new System.Random(1337);

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float franja = (x % 32 < 2 || y % 64 < 1) ? 0.78f : 1f;
                float ruido = (float)(rng.NextDouble() * 0.14 - 0.07);
                float mancha = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.12f;
                float v = Mathf.Clamp01(franja + ruido - mancha);
                pixeles[y * tam + x] = new Color(0.76f * v, 0.71f * v, 0.43f * v, 1f);
            }
        }

        texPared.SetPixels(pixeles);
        texPared.Apply();
        texPared.wrapMode = TextureWrapMode.Repeat;
        texPared.filterMode = FilterMode.Bilinear;
        return texPared;
    }

    public static Texture2D TexturaAlfombra()
    {
        if (texAlfombra != null) return texAlfombra;

        const int tam = 128;
        texAlfombra = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        Color[] pixeles = new Color[tam * tam];
        System.Random rng = new System.Random(2024);

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float ruido = (float)rng.NextDouble();
                float dibujo = ((x / 4 + y / 4) % 2 == 0) ? 0.06f : 0f;
                float v = Mathf.Clamp01(0.72f + ruido * 0.18f - dibujo);
                pixeles[y * tam + x] = new Color(0.34f * v, 0.36f * v, 0.25f * v, 1f);
            }
        }

        texAlfombra.SetPixels(pixeles);
        texAlfombra.Apply();
        texAlfombra.wrapMode = TextureWrapMode.Repeat;
        texAlfombra.filterMode = FilterMode.Bilinear;
        return texAlfombra;
    }

    public static Texture2D TexturaTecho()
    {
        if (texTecho != null) return texTecho;

        const int tam = 128;
        texTecho = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        Color[] pixeles = new Color[tam * tam];
        System.Random rng = new System.Random(77);

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                bool rejilla = x % 64 < 2 || y % 64 < 2;
                float ruido = (float)(rng.NextDouble() * 0.1 - 0.05);
                float v = rejilla ? 0.45f : 0.82f + ruido;
                pixeles[y * tam + x] = new Color(0.72f * v, 0.7f * v, 0.55f * v, 1f);
            }
        }

        texTecho.SetPixels(pixeles);
        texTecho.Apply();
        texTecho.wrapMode = TextureWrapMode.Repeat;
        texTecho.filterMode = FilterMode.Bilinear;
        return texTecho;
    }

    public static Texture2D TexturaSolida(Color color)
    {
        string clave = color.ToString();
        if (texturasSolidas.TryGetValue(clave, out Texture2D existente)) return existente;

        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        texturasSolidas[clave] = tex;
        return tex;
    }

    public static Material CrearMaterial(string nombre, Color color, Texture2D textura = null, bool emisivo = false)
    {
        // Si la herramienta de editor ya creo el asset, se usa siempre ese,
        // aunque hubiera un material provisional en la cache.
        Material recurso = Resources.Load<Material>("Backrooms/Materials/" + nombre);
        if (recurso != null)
        {
            materiales[nombre] = recurso;
            return recurso;
        }

        if (materiales.TryGetValue(nombre, out Material yaCreado)) return yaCreado;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader) { name = nombre };
        mat.color = color;
        if (textura != null)
        {
            mat.mainTexture = textura;
            mat.SetTexture("_BaseMap", textura);
        }
        if (emisivo)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 2.5f);
        }

        materiales[nombre] = mat;
        return mat;
    }

    public static Material MatPared => CrearMaterial("ParedAmarilla", Color.white, TexturaPared());
    public static Material MatAlfombra => CrearMaterial("Alfombra", Color.white, TexturaAlfombra());
    public static Material MatTecho => CrearMaterial("Techo", Color.white, TexturaTecho());
    public static Material MatZocalo => CrearMaterial("Zocalo", new Color(0.13f, 0.12f, 0.09f));
    public static Material MatLuz => CrearMaterial("TuboFluorescente", new Color(1f, 0.98f, 0.75f), null, true);
    public static Material MatVHS => CrearMaterial("CintaVHS", new Color(0.75f, 0.1f, 0.35f), null, true);
    public static Material MatFusible => CrearMaterial("Fusible", new Color(0.95f, 0.65f, 0.15f), null, true);
    public static Material MatPuerta => CrearMaterial("PuertaSalida", new Color(0.16f, 0.3f, 0.22f));
    public static Material MatMonstruo => CrearMaterial("Sombra", new Color(0.015f, 0.015f, 0.02f));
    public static Material MatOjos => CrearMaterial("OjosSombra", new Color(1f, 0.12f, 0.08f), null, true);

    private static AudioClip CrearClip(string nombre, float duracion, float[] datos, int frecuencia = 22050)
    {
        if (clips.TryGetValue(nombre, out AudioClip existente)) return existente;
        AudioClip clip = AudioClip.Create(nombre, datos.Length, 1, frecuencia, false);
        clip.SetData(datos, 0);
        clips[nombre] = clip;
        return clip;
    }

    public static AudioClip ClipHum()
    {
        const int sr = 22050;
        int n = sr * 2;
        float[] datos = new float[n];
        System.Random rng = new System.Random(9);
        float filtro = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float senal = Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.45f
                        + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.2f
                        + Mathf.Sin(2f * Mathf.PI * 180f * t) * 0.08f;
            filtro = Mathf.Lerp(filtro, (float)(rng.NextDouble() * 2.0 - 1.0), 0.05f);
            senal += filtro * 0.12f;
            senal *= 0.92f + 0.08f * Mathf.Sin(2f * Mathf.PI * 3f * t);
            datos[i] = Mathf.Clamp(senal * 0.35f, -1f, 1f);
        }
        return CrearClip("ZumbidoFluorescente", 2f, datos, sr);
    }

    public static AudioClip ClipPaso()
    {
        const int sr = 22050;
        int n = Mathf.CeilToInt(sr * 0.14f);
        float[] datos = new float[n];
        System.Random rng = new System.Random(31);
        float filtro = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            filtro = Mathf.Lerp(filtro, (float)(rng.NextDouble() * 2.0 - 1.0), 0.3f);
            float envolvente = Mathf.Exp(-t * 26f);
            datos[i] = Mathf.Clamp((filtro * 0.85f + Mathf.Sin(2f * Mathf.PI * 90f * t) * 0.25f) * envolvente * 0.6f, -1f, 1f);
        }
        return CrearClip("Paso", 0.14f, datos, sr);
    }

    public static AudioClip ClipGolpe()
    {
        const int sr = 22050;
        int n = Mathf.CeilToInt(sr * 0.45f);
        float[] datos = new float[n];
        System.Random rng = new System.Random(57);

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float envolvente = Mathf.Exp(-t * 9f);
            float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
            float tono = Mathf.Sin(2f * Mathf.PI * 62f * t);
            float golpe = t < 0.02f ? 1f : 0.35f;
            datos[i] = Mathf.Clamp((tono * 0.7f + ruido * 0.3f * golpe) * envolvente * 0.8f, -1f, 1f);
        }
        return CrearClip("GolpeLejano", 0.45f, datos, sr);
    }

    public static AudioClip ClipRecoger()
    {
        const int sr = 22050;
        int n = Mathf.CeilToInt(sr * 0.28f);
        float[] datos = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float frecuencia = t < 0.13f ? 880f : 1320f;
            float envolvente = Mathf.Exp(-t * 7f);
            datos[i] = Mathf.Sin(2f * Mathf.PI * frecuencia * t) * envolvente * 0.35f;
        }
        return CrearClip("Recoger", 0.28f, datos, sr);
    }

    public static AudioClip ClipPuerta()
    {
        const int sr = 22050;
        int n = Mathf.CeilToInt(sr * 0.9f);
        float[] datos = new float[n];
        System.Random rng = new System.Random(88);
        float filtro = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float suavizado = 0.02f + 0.2f * (1f - t / 0.9f);
            filtro = Mathf.Lerp(filtro, (float)(rng.NextDouble() * 2.0 - 1.0), suavizado);
            float chirrido = Mathf.Sin(2f * Mathf.PI * (220f + 380f * t) * t) * 0.25f;
            datos[i] = Mathf.Clamp((filtro * 0.5f + chirrido) * (1f - t / 0.9f) * 0.6f, -1f, 1f);
        }
        return CrearClip("Puerta", 0.9f, datos, sr);
    }

    public static AudioClip ClipGrunido()
    {
        const int sr = 22050;
        int n = Mathf.CeilToInt(sr * 1.1f);
        float[] datos = new float[n];
        System.Random rng = new System.Random(404);
        float filtro = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            filtro = Mathf.Lerp(filtro, (float)(rng.NextDouble() * 2.0 - 1.0), 0.03f);
            float modulacion = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 5f * t);
            float tono = Mathf.Sin(2f * Mathf.PI * 48f * t) * 0.6f;
            float envolvente = Mathf.Sin(Mathf.PI * t / 1.1f);
            datos[i] = Mathf.Clamp((tono + filtro * 0.5f) * modulacion * envolvente * 0.75f, -1f, 1f);
        }
        return CrearClip("Grunido", 1.1f, datos, sr);
    }

    public static AudioClip ClipLatido()
    {
        const int sr = 22050;
        int n = Mathf.CeilToInt(sr * 1.2f);
        float[] datos = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float primerLatido = Mathf.Exp(-Mathf.Max(0f, t - 0.05f) * 24f);
            float segundoLatido = Mathf.Exp(-Mathf.Max(0f, t - 0.28f) * 24f);
            float envolvente = Mathf.Max(primerLatido, segundoLatido * 0.75f);
            datos[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * 55f * t) * envolvente * 0.6f, -1f, 1f);
        }
        return CrearClip("Latido", 1.2f, datos, sr);
    }
}
