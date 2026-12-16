using System;
using HeatSeek.Resources;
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

/// <summary>Fachada compatible con el juego actual sobre el modelo de créditos HeatSeek.</summary>
public sealed class ResourceManager
{
    private readonly ResourceModel _model;
    private bool _alertaCriticaEmitida;

    public ResourceModel Model => _model;
    public float Agua => _model.Water;
    public float AguaMaxima => _model.Rules.waterCapacity;
    public float Energia => _model.Energy;
    public float EnergiaMaxima => _model.Rules.energyCapacity;
    public float Silo => _model.Silo;
    public float SiloMaximo => _model.Rules.siloCapacity;
    public bool EstaDerrotado => _model.IsDefeated;

    public event Action<ResourceSnapshot> OnResourcesUpdated;
    public event Action<string> OnSaldoInsuficiente;
    public event Action<string, float, float> OnSpendRejected;
    public event Action<float> OnAguaGenerada;
    public event Action<float> OnReembolsoAplicado;
    public event Action OnSiloCritico;
    public event Action<bool, float> OnSiloCriticalStateChanged;
    public event Action OnDerrotaPorSilo;
    public event Action<float, int> OnPassiveGeneration;
    public event Action<float, float> OnRefund;
    public event Action<string> OnLensDirty;
    public event Action<float> OnHeatDamage;

    public ResourceManager(float aguaInicial, float aguaMaxima, float energiaInicial, float energiaMaxima,
        float siloInicial, float siloMaximo, float umbralCriticoSilo = 0.3f,
        float intervaloGeneracion = 10f, float aguaPorEstacion = 5f, float consumoSiloPorSegundo = 1.2f,
        float refundRatio = 0.5f, int ciclosHastaLenteSucia = 3, float factorLenteSucio = 0.5f)
    {
        var rules = new ResourceRules
        {
            initialWater = aguaInicial,
            waterCapacity = aguaMaxima,
            initialEnergy = energiaInicial,
            energyCapacity = energiaMaxima,
            initialSilo = siloInicial,
            siloCapacity = siloMaximo,
            criticalRatio = umbralCriticoSilo,
            passiveInterval = intervaloGeneracion,
            waterPerStation = aguaPorEstacion,
            consumptionPerSecond = consumoSiloPorSegundo,
            refundRatio = refundRatio,
            cyclesUntilDirty = ciclosHastaLenteSucia,
            dirtyLensFactor = factorLenteSucio
        };
        _model = new ResourceModel(rules);
        _alertaCriticaEmitida = _model.IsCritical;
    }

    public ResourceSnapshot ObtenerSnapshot() => new ResourceSnapshot
    {
        agua = Agua,
        aguaMaxima = AguaMaxima,
        energia = Energia,
        energiaMaxima = EnergiaMaxima,
        silo = Silo,
        siloMaximo = SiloMaximo
    };

    public void ConfigurarEstado(float agua, float energia, float silo, bool notificar = true)
    {
        bool estabaDerrotado = EstaDerrotado;
        _model.ConfigureBalances(agua, energia, silo);
        _alertaCriticaEmitida = _model.IsCritical;
        if (!estabaDerrotado && EstaDerrotado) OnDerrotaPorSilo?.Invoke();
        if (notificar) NotificarActualizacion();
    }

    public float PorcentajeSilo() => _model.SiloRatio;

    public bool TieneSaldoSuficiente(float costoAgua, float costoEnergia, float costoSilo = 0f) =>
        _model.CanAfford(Mathf.Max(0f, costoAgua), Mathf.Max(0f, costoEnergia)) &&
        costoSilo >= 0f && Silo >= costoSilo;

    public bool TryConsumirRecursos(float costoAgua, float costoEnergia, float costoSilo = 0f,
        string motivoRechazo = "Recursos insuficientes")
    {
        if (!TieneSaldoSuficiente(costoAgua, costoEnergia, costoSilo))
        {
            OnSaldoInsuficiente?.Invoke(motivoRechazo);
            OnSpendRejected?.Invoke(motivoRechazo, Mathf.Max(0f, costoAgua - Agua), Mathf.Max(0f, costoEnergia - Energia));
            return false;
        }

        SpendResult result = _model.Spend(Mathf.Max(0f, costoAgua), Mathf.Max(0f, costoEnergia), out _, out _);
        if (result != SpendResult.Ok)
        {
            OnSaldoInsuficiente?.Invoke(motivoRechazo);
            OnSpendRejected?.Invoke(motivoRechazo, Mathf.Max(0f, costoAgua - Agua), Mathf.Max(0f, costoEnergia - Energia));
            return false;
        }

        if (costoSilo > 0f) _model.Drain(costoSilo);
        EvaluarEstadoSilo();
        NotificarActualizacion();
        return true;
    }

    /// <summary>Genera créditos hídricos sin modificar la reserva de supervivencia del silo.</summary>
    public float GenerarAguaPasiva(float cantidadPorEstacion, int cantidadEstacionesSolares)
    {
        if (EstaDerrotado || cantidadPorEstacion <= 0f || cantidadEstacionesSolares <= 0) return 0f;
        float generada = _model.AddWater(cantidadPorEstacion * cantidadEstacionesSolares);
        if (generada > 0f)
        {
            OnAguaGenerada?.Invoke(generada);
            NotificarActualizacion();
        }
        return generada;
    }

    public float AgregarCreditosAgua(float cantidad)
    {
        float agregada = _model.AddWater(cantidad);
        if (agregada > 0f)
        {
            OnAguaGenerada?.Invoke(agregada);
            NotificarActualizacion();
        }
        return agregada;
    }

    public float AgregarCreditos(float cantidadAgua) => AgregarCreditosAgua(cantidadAgua);

    public float CalcularReembolsoReciclaje(float costoInicialInvertido) =>
        Mathf.Max(0f, costoInicialInvertido) * _model.Rules.refundRatio;

    public (float agua, float energia) ObtenerEstimacionReembolso(float costoAgua, float costoEnergia) =>
        _model.RefundFor(costoAgua, costoEnergia);

    public (float agua, float energia) ReembolsarCreditos(float agua, float energia)
    {
        if (EstaDerrotado) return (0f, 0f);
        float aguaAplicada = _model.AddWater(Mathf.Max(0f, agua));
        float energiaAplicada = _model.AddEnergy(Mathf.Max(0f, energia));
        NotificarActualizacion();
        return (aguaAplicada, energiaAplicada);
    }

    public float ReciclarEstacion(float costoAguaInvertido, float costoEnergiaInvertido = 0f)
    {
        if (EstaDerrotado) return 0f;
        var refund = _model.ApplyRefund(costoAguaInvertido, costoEnergiaInvertido);
        OnRefund?.Invoke(refund.water, refund.energy);
        if (refund.water > 0f) OnReembolsoAplicado?.Invoke(refund.water);
        NotificarActualizacion();
        return refund.water;
    }

    public void ReducirSilo(float cantidad)
    {
        if (EstaDerrotado || cantidad <= 0f) return;
        bool estabaDerrotado = EstaDerrotado;
        _model.Drain(cantidad);
        EvaluarEstadoSilo();
        if (!estabaDerrotado && EstaDerrotado) OnDerrotaPorSilo?.Invoke();
        NotificarActualizacion();
    }

    public void AvanzarTiempo(float deltaTime)
    {
        if (EstaDerrotado || deltaTime <= 0f) return;
        if (_model.Rules.consumptionPerSecond > 0f)
            ReducirSilo(_model.Rules.consumptionPerSecond * deltaTime);
        if (EstaDerrotado) return;

        PassiveTick tick = _model.TickPassive(deltaTime);
        if (tick.Cycles <= 0) return;
        foreach (string id in tick.NewlyDirty) OnLensDirty?.Invoke(id);
        OnPassiveGeneration?.Invoke(tick.WaterAdded, _model.StationCount);
        if (tick.WaterAdded > 0f) OnAguaGenerada?.Invoke(tick.WaterAdded);
        NotificarActualizacion();
    }

    public void EstablecerEstacionesSolaresActivas(int cantidad)
    {
        int objetivo = Mathf.Max(0, cantidad);
        for (int i = 0; i < objetivo; i++) _model.RegisterStation($"solar-{i}");
        for (int i = _model.StationCount - 1; i >= objetivo; i--) _model.UnregisterStation($"solar-{i}");
    }

    public bool LimpiarLenteEstacion(string id) => _model.CleanLens(id);
    public bool EstacionTieneLenteSucio(string id) => _model.IsDirty(id);

    public void AplicarDanoCalor(float cantidad)
    {
        if (cantidad <= 0f || EstaDerrotado) return;
        OnHeatDamage?.Invoke(cantidad);
        ReducirSilo(cantidad);
    }

    private void EvaluarEstadoSilo()
    {
        bool critical = _model.IsCritical;
        if (critical != _alertaCriticaEmitida)
        {
            _alertaCriticaEmitida = critical;
            OnSiloCriticalStateChanged?.Invoke(critical, _model.SiloRatio);
            if (critical) OnSiloCritico?.Invoke();
        }
    }

    private void NotificarActualizacion() => OnResourcesUpdated?.Invoke(ObtenerSnapshot());
}
