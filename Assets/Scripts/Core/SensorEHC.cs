using System.Collections.Generic;

public enum SeveridadEHC { Saludable, Alerta, Critico }

/// <summary>Lógica de dominio para clasificar el estrés hídrico del cultivo.</summary>
public static class SensorEHC
{
    public static SeveridadEHC Clasificar(float valor, float umbralAlerta = 0.45f, float umbralCritico = 0.7f)
    {
        valor = Limitar(valor);
        if (valor >= umbralCritico) return SeveridadEHC.Critico;
        if (valor >= umbralAlerta) return SeveridadEHC.Alerta;
        return SeveridadEHC.Saludable;
    }

    public static List<string> ObtenerCausas(float temperatura, float humedad, float radiacion, float viento)
    {
        var causas = new List<string>();
        if (temperatura > 30f) causas.Add("Temperatura alta: aplicar sombra o ventilación.");
        else if (temperatura < 12f) causas.Add("Temperatura baja: proteger el cultivo del frío.");
        if (humedad < 40f) causas.Add("Humedad baja: revisar riego y humedad del sustrato.");
        if (radiacion > 700f) causas.Add("Radiación intensa: reducir exposición directa.");
        if (viento > 25f) causas.Add("Viento fuerte: instalar una barrera cortaviento.");
        if (causas.Count == 0) causas.Add("No hay una causa atmosférica dominante.");
        return causas;
    }

    private static float Limitar(float valor) => valor < 0f ? 0f : valor > 1f ? 1f : valor;
}
