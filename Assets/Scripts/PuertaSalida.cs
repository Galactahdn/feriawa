using UnityEngine;

public class PuertaSalida : Interactuable
{
    public override string Prompto()
    {
        return "[E] Abrir puerta de salida";
    }

    public override void AlInteractuar()
    {
        if (BackroomsGame.Instance != null)
            BackroomsGame.Instance.IntentarSalir();
    }
}
