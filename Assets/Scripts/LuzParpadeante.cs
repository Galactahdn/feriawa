using UnityEngine;
using System.Collections;

public class LuzParpadeante : MonoBehaviour
{
    private Light luz;
    private float siguienteIntento;

    [Tooltip("Probabilidad de parpadeo cada vez que se comprueba (cada 0,4-1,2 s)")]
    public float probabilidadParpadeo = 0.18f;

    void Start()
    {
        luz = GetComponent<Light>();
        siguienteIntento = Time.time + Random.Range(0.5f, 3f);
    }

    void Update()
    {
        if (luz == null || Time.time < siguienteIntento) return;

        siguienteIntento = Time.time + Random.Range(0.4f, 1.2f);
        if (luz.enabled && Random.value < probabilidadParpadeo)
            StartCoroutine(Parpadeo());
    }

    IEnumerator Parpadeo()
    {
        bool estadoOriginal = luz.enabled;
        int veces = Random.Range(1, 4);

        for (int i = 0; i < veces; i++)
        {
            luz.enabled = false;
            yield return new WaitForSeconds(Random.Range(0.03f, 0.16f));
            luz.enabled = true;
            yield return new WaitForSeconds(Random.Range(0.03f, 0.22f));
        }

        luz.enabled = estadoOriginal;
    }
}
