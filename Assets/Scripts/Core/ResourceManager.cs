using System;
using UnityEngine;

[Serializable]
public struct ResourceSnapshot
{
    public float agua;
    public float aguaMaxima;
    public float energia;
    public float energiaMaxima;
    public float silo;
    public float siloMaximo;

    public float PorcentajeSilo => siloMaximo > 0f ? Mathf.Clamp01(silo / siloMaximo) : 0f;
}

public class ResourceManager
{
    public float Agua { get; private set; }
    public float AguaMaxima { get; private set; }
    public float Energia { get; private set; }
    public float EnergiaMaxima { get; private set; }
    public float Silo { get; private set; }
    public float SiloMaximo { get; private set; }
    public bool EstaDerrotado { get; private set; }

    public event Action<ResourceSnapshot> OnResourcesUpdated;
    public event Action<string> OnSaldoInsuficiente;
    public event Action<float> OnAguaGenerada;
    public event Action<float> OnReembolsoAplicado;
    public event Action OnSiloCritico;
    public event Action OnDerrotaPorSilo;

    private readonly float _umbralCriticoSilo;
    private bool _alertaCriticaEmitida;

    public ResourceManager(
        float aguaInicial,
        float aguaMaxima,
        float energiaInicial,
        float energiaMaxima,
        float siloInicial,
        float siloMaximo,
        float umbralCriticoSilo = 0.3f)
    {
        AguaMaxima = Mathf.Max(0f, aguaMaxima);
        EnergiaMaxima = Mathf.Max(0f, energiaMaxima);
        SiloMaximo = Mathf.Max(0f, siloMaximo);
        _umbralCriticoSilo = Mathf.Clamp01(umbralCriticoSilo);

        ConfigurarEstado(aguaInicial, energiaInicial, siloInicial, notificar: false);
    }

    public ResourceSnapshot ObtenerSnapshot()
    {
        return new ResourceSnapshot
        {
            agua = Agua,
            aguaMaxima = AguaMaxima,
            energia = Energia,
            energiaMaxima = EnergiaMaxima,
            silo = Silo,
            siloMaximo = SiloMaximo
        };
    }

    public void ConfigurarEstado(float agua, float energia, float silo, bool notificar = true)
    {
        Agua = Mathf.Clamp(agua, 0f, AguaMaxima);
        Energia = Mathf.Clamp(energia, 0f, EnergiaMaxima);
        Silo = Mathf.Clamp(silo, 0f, SiloMaximo);
        EstaDerrotado = Silo <= 0f;
        _alertaCriticaEmitida = PorcentajeSilo() < _umbralCriticoSilo;

        if (notificar)
        {
            NotificarActualizacion();
        }
    }

    public float PorcentajeSilo()
    {
        return SiloMaximo > 0f ? Mathf.Clamp01(Silo / SiloMaximo) : 0f;
    }

    public bool TieneSaldoSuficiente(float costoAgua, float costoEnergia, float costoSilo = 0f)
    {
        return !EstaDerrotado &&
               Agua >= Mathf.Max(0f, costoAgua) &&
               Energia >= Mathf.Max(0f, costoEnergia) &&
               Silo >= Mathf.Max(0f, costoSilo);
    }

    public bool TryConsumirRecursos(
        float costoAgua,
        float costoEnergia,
        float costoSilo = 0f,
        string motivoRechazo = "Recursos insuficientes")
    {
        if (!TieneSaldoSuficiente(costoAgua, costoEnergia, costoSilo))
        {
            OnSaldoInsuficiente?.Invoke(motivoRechazo);
            return false;
        }

        Agua = Mathf.Max(0f, Agua - Mathf.Max(0f, costoAgua));
        Energia = Mathf.Max(0f, Energia - Mathf.Max(0f, costoEnergia));

        if (costoSilo > 0f)
        {
            ReducirSilo(costoSilo);
        }

        NotificarActualizacion();
        return true;
    }

    public float GenerarAguaPasiva(float cantidadPorEstacion, int cantidadEstacionesSolares)
    {
        if (EstaDerrotado || cantidadPorEstacion <= 0f || cantidadEstacionesSolares <= 0)
            return 0f;

        float totalSolicitado = cantidadPorEstacion * cantidadEstacionesSolares;
        float espacioDisponibleSilo = Mathf.Max(0f, SiloMaximo - Silo);
        float aguaRealGenerada = Mathf.Min(totalSolicitado, espacioDisponibleSilo);

        if (aguaRealGenerada > 0f)
        {
            Silo = Mathf.Clamp(Silo + aguaRealGenerada, 0f, SiloMaximo);
            Agua = Mathf.Clamp(Agua + aguaRealGenerada, 0f, AguaMaxima);
            OnAguaGenerada?.Invoke(aguaRealGenerada);
            NotificarActualizacion();
        }

        return aguaRealGenerada;
    }

    public float CalcularReembolsoReciclaje(float costoInicialInvertido)
    {
        return Mathf.Max(0f, costoInicialInvertido) * 0.5f;
    }

    public float ReciclarEstacion(float costoInicialInvertido, float reembolsoEnergia = 0f)
    {
        if (EstaDerrotado) return 0f;

        float reembolsoAgua = CalcularReembolsoReciclaje(costoInicialInvertido);
        float reembolsoEnergiaExacto = Mathf.Max(0f, reembolsoEnergia) * 0.5f;

        Agua = Mathf.Clamp(Agua + reembolsoAgua, 0f, AguaMaxima);
        Energia = Mathf.Clamp(Energia + reembolsoEnergiaExacto, 0f, EnergiaMaxima);
        Silo = Mathf.Clamp(Silo + reembolsoAgua, 0f, SiloMaximo);

        OnReembolsoAplicado?.Invoke(reembolsoAgua);
        NotificarActualizacion();
        return reembolsoAgua;
    }

    public void ReducirSilo(float cantidad)
    {
        if (EstaDerrotado || cantidad <= 0f) return;

        Silo = Mathf.Max(0f, Silo - cantidad);
        EvaluarEstadoSilo();
        NotificarActualizacion();
    }

    private void EvaluarEstadoSilo()
    {
        if (Silo <= 0f && !EstaDerrotado)
        {
            EstaDerrotado = true;
            OnDerrotaPorSilo?.Invoke();
            return;
        }

        if (PorcentajeSilo() < _umbralCriticoSilo && !_alertaCriticaEmitida)
        {
            _alertaCriticaEmitida = true;
            OnSiloCritico?.Invoke();
        }
        else if (PorcentajeSilo() >= _umbralCriticoSilo)
        {
            _alertaCriticaEmitida = false;
        }
    }

    private void NotificarActualizacion()
    {
        OnResourcesUpdated?.Invoke(ObtenerSnapshot());
    }
}