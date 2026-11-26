#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

/// <summary>
/// Herramientas para modelar el nivel dentro del Editor.
/// Genera una copia persistente del nivel procedural en la escena; el juego
/// detecta esa copia al dar Play y la respeta en lugar de generar otra.
/// </summary>
public static class BackroomsEditorTools
{
    private const string RaizRecursos = "Assets/Resources/Backrooms";
    private const string NombreVistaPrevia = "__NivelEditado";

    [MenuItem("Herramientas/Backrooms/1. Preparar recursos")]
    public static void PrepararRecursos()
    {
        AsegurarCarpetas();

        Texture2D pared = GuardarTextura("TexturaPared", UtilidadesBackrooms.TexturaPared());
        Texture2D alfombra = GuardarTextura("TexturaAlfombra", UtilidadesBackrooms.TexturaAlfombra());
        Texture2D techo = GuardarTextura("TexturaTecho", UtilidadesBackrooms.TexturaTecho());

        CrearMaterial("ParedAmarilla", Color.white, pared, false);
        CrearMaterial("Alfombra", Color.white, alfombra, false);
        CrearMaterial("Techo", Color.white, techo, false);
        CrearMaterial("Zocalo", new Color(0.13f, 0.12f, 0.09f), null, false);
        CrearMaterial("TuboFluorescente", new Color(1f, 0.98f, 0.75f), null, true);
        CrearMaterial("CintaVHS", new Color(0.75f, 0.1f, 0.35f), null, true);
        CrearMaterial("Fusible", new Color(0.95f, 0.65f, 0.15f), null, true);
        CrearMaterial("PuertaSalida", new Color(0.16f, 0.3f, 0.22f), null, false);
        CrearMaterial("Sombra", new Color(0.015f, 0.015f, 0.02f), null, false);
        CrearMaterial("OjosSombra", new Color(1f, 0.12f, 0.08f), null, true);
        CrearMaterial("SalidaVerde", new Color(0.15f, 1f, 0.45f), null, true);

        string rutaPerfil = RaizRecursos + "/PerfilBackrooms.asset";
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(rutaPerfil) == null)
            AssetDatabase.CreateAsset(BackroomsGame.CrearPerfilBackrooms(), rutaPerfil);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Recursos de Backrooms listos en " + RaizRecursos);
    }

    [MenuItem("Herramientas/Backrooms/2. Generar vista previa en la escena")]
    public static void GenerarVistaPrevia()
    {
        Scene escena = SceneManager.GetActiveScene();
        if (escena.name != "NivelBackrooms")
        {
            Debug.LogWarning("Abre la escena NivelBackrooms antes de generar la vista previa.");
            return;
        }

        PrepararRecursos();
        BorrarVistaPrevia(false);

        BackroomsGame config = UnityEngine.Object.FindAnyObjectByType<BackroomsGame>();
        if (config == null)
        {
            GameObject configGo = new GameObject("__ConfigBackrooms");
            config = configGo.AddComponent<BackroomsGame>();
        }

        config.PrepararEntorno();

        GeneradorNivel generador = config.GetComponent<GeneradorNivel>();
        if (generador == null) generador = config.gameObject.AddComponent<GeneradorNivel>();
        generador.Generar(config);

        GameObject nivel = GameObject.Find("NivelGenerado");
        if (nivel != null)
        {
            nivel.name = NombreVistaPrevia;
            nivel.transform.SetParent(config.transform, true);

            // La rejilla viaja dentro del objeto editado: asi el juego puede
            // reconstruir la ruta aunque se borre el objeto de configuracion.
            GeneradorNivel guardado = nivel.AddComponent<GeneradorNivel>();
            EditorUtility.CopySerialized(generador, guardado);
            UnityEngine.Object.DestroyImmediate(generador);

            // Objetos y entidad tambien quedan en la escena guardada para
            // poder recolocarlos o cambiar sus parametros en el Inspector.
            config.ColocarObjetos(nivel.transform);
            if (config.crearEnemigo) config.CrearEnemigo(nivel.transform);
        }

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        Selection.activeGameObject = nivel;
        if (SceneView.lastActiveSceneView != null && nivel != null)
            SceneView.lastActiveSceneView.FrameSelected();

        Debug.Log("Vista previa generada en '" + NombreVistaPrevia +
            "'. Ya puedes mover paredes, luces, cintas, fusibles, puerta y monstruo. " +
            "Para editar niebla/post-procesado usa Herramientas > Backrooms > 4. Abrir perfil del Global Volume.");
    }

    [MenuItem("Herramientas/Backrooms/3. Borrar vista previa")]
    public static void BorrarVistaPreviaMenu()
    {
        BorrarVistaPrevia(true);
    }

    [MenuItem("Herramientas/Backrooms/4. Abrir perfil del Global Volume")]
    public static void AbrirPerfilGlobalVolume()
    {
        PrepararRecursos();

        string rutaPerfil = RaizRecursos + "/PerfilBackrooms.asset";
        VolumeProfile perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(rutaPerfil);
        if (perfil == null)
        {
            perfil = BackroomsGame.CrearPerfilBackrooms();
            AssetDatabase.CreateAsset(perfil, rutaPerfil);
            AssetDatabase.SaveAssets();
        }

        GameObject objetoVolumen = GameObject.Find("Global Volume");
        if (objetoVolumen != null)
        {
            Volume volumen = objetoVolumen.GetComponent<Volume>();
            if (volumen == null) volumen = objetoVolumen.AddComponent<Volume>();
            volumen.isGlobal = true;
            volumen.priority = 10f;
            volumen.profile = perfil;

            EditorSceneManager.MarkSceneDirty(objetoVolumen.scene);
            EditorSceneManager.SaveScene(objetoVolumen.scene);
        }

        Selection.activeObject = perfil;
        Debug.Log("Perfil de post-procesado seleccionado: " + rutaPerfil);
    }

    private static void BorrarVistaPrevia(bool guardar)
    {
        GameObject raiz = GameObject.Find(NombreVistaPrevia);
        if (raiz != null) UnityEngine.Object.DestroyImmediate(raiz);

        BackroomsGame config = UnityEngine.Object.FindAnyObjectByType<BackroomsGame>();
        if (config != null)
        {
            GeneradorNivel generador = config.GetComponent<GeneradorNivel>();
            if (generador != null) UnityEngine.Object.DestroyImmediate(generador);
        }

        if (guardar)
        {
            Scene escena = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Debug.Log("Vista previa borrada.");
        }
    }

    private static void AsegurarCarpetas()
    {
        CrearCarpeta("Assets", "Resources");
        CrearCarpeta("Assets/Resources", "Backrooms");
        CrearCarpeta(RaizRecursos, "Materials");
        CrearCarpeta(RaizRecursos, "Textures");
    }

    private static void CrearCarpeta(string padre, string nombre)
    {
        string ruta = padre + "/" + nombre;
        if (!AssetDatabase.IsValidFolder(ruta))
            AssetDatabase.CreateFolder(padre, nombre);
    }

    private static Texture2D GuardarTextura(string nombre, Texture2D origen)
    {
        string ruta = RaizRecursos + "/Textures/" + nombre + ".asset";
        Texture2D guardada = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        if (guardada != null) return guardada;

        Texture2D copia = new Texture2D(origen.width, origen.height, TextureFormat.RGBA32, false);
        copia.SetPixels(origen.GetPixels());
        copia.wrapMode = origen.wrapMode;
        copia.filterMode = origen.filterMode;
        copia.Apply();
        copia.name = nombre;
        AssetDatabase.CreateAsset(copia, ruta);
        return copia;
    }

    private static void CrearMaterial(string nombre, Color color, Texture2D textura, bool emisivo)
    {
        string ruta = RaizRecursos + "/Materials/" + nombre + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(ruta) != null) return;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material material = new Material(shader) { name = nombre };
        material.color = color;
        if (textura != null)
        {
            material.mainTexture = textura;
            material.SetTexture("_BaseMap", textura);
        }
        if (emisivo)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 2.5f);
        }

        AssetDatabase.CreateAsset(material, ruta);
    }
}
#endif
