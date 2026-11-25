using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuSelector : MonoBehaviour
{
    public TextMeshProUGUI textoDescripcion;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SeleccionarPersonaje(0);
    }

    public void SeleccionarPersonaje(int indice)
    {
        GameData.personajeSeleccionado = indice;

        if (indice == 0)
            textoDescripcion.text = "EXPLORADOR: Velocidad equilibrada y batería estándar.";
        else if (indice == 1)
            textoDescripcion.text = "TÉCNICO: Más lento, pero su linterna es más potente y dura el doble.";
        else if (indice == 2)
            textoDescripcion.text = "ATLETA: Corre a gran velocidad, pero su linterna se agota muy rápido.";
    }

    public void Jugar()
    {
        SceneManager.LoadScene("NivelBackrooms");
    }
}