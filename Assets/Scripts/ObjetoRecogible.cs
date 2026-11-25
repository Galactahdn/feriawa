using UnityEngine;

public class ObjetoRecogible : Interactuable
{
    public enum TipoItem { Cinta, Fusible }

    public TipoItem tipo;
    private Vector3 posicionInicial;
    private float fase;

    public void Configurar(TipoItem tipoItem)
    {
        tipo = tipoItem;
    }

    void Start()
    {
        posicionInicial = transform.position;
        fase = Random.value * 6.28f;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, 75f * Time.deltaTime, Space.World);
        transform.position = posicionInicial + Vector3.up * (0.11f * Mathf.Sin(Time.time * 2.2f + fase));
    }

    public override string Prompto()
    {
        return tipo == TipoItem.Cinta ? "[E] Recoger cinta VHS" : "[E] Recoger fusible";
    }

    public override void AlInteractuar()
    {
        if (BackroomsGame.Instance == null) return;

        if (tipo == TipoItem.Cinta)
            BackroomsGame.Instance.RecogerCinta();
        else
            BackroomsGame.Instance.RecogerFusible();

        Destroy(gameObject);
    }
}
