using System;
using HeatSeek.Resources;
using UnityEngine;

public class ResourceSystemController : MonoBehaviour
{
    [Header("Valores iniciales")]
    [SerializeField] private float aguaInicial = 100f;
    [SerializeField] private float aguaMaxima = 200f;
    [SerializeField] private float energiaInicial = 100f;
    [SerializeField] private float energiaMaxima = 200f;
    [SerializeField] private float siloInicial = 100f;
    [SerializeField] private float siloMaximo = 100f;
    [Range(0f, 1f)] [SerializeField] private float umbralCriticoSilo = 0.3f;

    [Header("Economía hídrica")]
    [SerializeField] private ResourceSettings resourceSettings;
    [SerializeField] private ResourceEventChannel resourceEvents;
    [SerializeField] private float intervaloGeneracionSegundos = 10f;
    [SerializeField] private float aguaPorEstacionSolar = 5f;
    [SerializeField] private int estacionesSolaresActivas = 0;
    [SerializeField] private float consumoSiloPorSegundo = 1.2f;
    [Range(0f, 1f)] [SerializeField] private float reembolsoReciclaje = 0.5f;
    [SerializeField] private int ciclosHastaLenteSucia = 3;
    [Range(0f, 1f)] [SerializeField] private float factorProduccionLenteSucia = 0.5f;

    public ResourceManager Manager { get; private set; }
    public event Action OnDerrota;

    private void Awake()
    {
        ResourceRules rules = CrearReglas();
        Manager = new ResourceManager(
            rules.initialWater, rules.waterCapacity,
            rules.initialEnergy, rules.energyCapacity,
            rules.initialSilo, rules.siloCapacity,
            rules.criticalRatio, rules.passiveInterval, rules.waterPerStation,
            rules.consumptionPerSecond, rules.refundRatio,
            rules.cyclesUntilDirty, rules.dirtyLensFactor
        );
        Manager.OnDerrotaPorSilo += ManejarDerrota;
        Manager.OnResourcesUpdated += PublicarRecursos;
        Manager.OnSiloCriticalStateChanged += PublicarEstadoSilo;
        Manager.OnPassiveGeneration += PublicarGeneracionPasiva;
        Manager.OnRefund += PublicarReembolso;
        Manager.OnLensDirty += PublicarLenteSucia;
        Manager.OnHeatDamage += PublicarDanoCalor;
        Manager.OnSpendRejected += PublicarGastoRechazado;
        Manager.EstablecerEstacionesSolaresActivas(estacionesSolaresActivas);
    }

    private void OnDestroy()
    {
        if (Manager == null) return;
        Manager.OnDerrotaPorSilo -= ManejarDerrota;
        Manager.OnResourcesUpdated -= PublicarRecursos;
        Manager.OnSiloCriticalStateChanged -= PublicarEstadoSilo;
        Manager.OnPassiveGeneration -= PublicarGeneracionPasiva;
        Manager.OnRefund -= PublicarReembolso;
        Manager.OnLensDirty -= PublicarLenteSucia;
        Manager.OnHeatDamage -= PublicarDanoCalor;
        Manager.OnSpendRejected -= PublicarGastoRechazado;
    }

    private void Update()
    {
        if (Manager != null && !Manager.EstaDerrotado)
            Manager.AvanzarTiempo(Time.deltaTime);
    }

    public void EstablecerEstacionesSolaresActivas(int cantidad)
    {
        estacionesSolaresActivas = Mathf.Max(0, cantidad);
        Manager?.EstablecerEstacionesSolaresActivas(estacionesSolaresActivas);
    }

    public bool RegistrarEstacionSolar(string id) => Manager != null && Manager.Model.RegisterStation(id);
    public bool RetirarEstacionSolar(string id) => Manager != null && Manager.Model.UnregisterStation(id);
    public bool LimpiarLenteEstacionSolar(string id) => Manager != null && Manager.LimpiarLenteEstacion(id);
    public bool TieneLenteSucio(string id) => Manager != null && Manager.EstacionTieneLenteSucio(id);

    public bool IntentarGastar(float agua, float energia, float silo = 0f, string motivo = "Saldo insuficiente") =>
        Manager != null && Manager.TryConsumirRecursos(agua, energia, silo, motivo);

    public float Reciclar(float costoAguaInvertido, float costoEnergiaInvertido = 0f) =>
        Manager != null ? Manager.ReciclarEstacion(costoAguaInvertido, costoEnergiaInvertido) : 0f;

    public float AgregarCreditosAgua(float cantidad) => Manager != null ? Manager.AgregarCreditosAgua(cantidad) : 0f;
    public float AgregarCreditos(float cantidadAgua) => AgregarCreditosAgua(cantidadAgua);

    public float AplicarDanoCalor(float cantidad)
    {
        if (Manager == null) return 0f;
        float antes = Manager.Silo;
        Manager.AplicarDanoCalor(cantidad);
        return antes - Manager.Silo;
    }

    private ResourceRules CrearReglas()
    {
        ResourceRules source = resourceSettings != null && resourceSettings.rules != null
            ? resourceSettings.rules
            : null;

        return new ResourceRules
        {
            initialWater = source != null ? source.initialWater : aguaInicial,
            waterCapacity = source != null ? source.waterCapacity : aguaMaxima,
            initialEnergy = source != null ? source.initialEnergy : energiaInicial,
            energyCapacity = source != null ? source.energyCapacity : energiaMaxima,
            initialSilo = source != null ? source.initialSilo : siloInicial,
            siloCapacity = source != null ? source.siloCapacity : siloMaximo,
            criticalRatio = source != null ? source.criticalRatio : umbralCriticoSilo,
            warningRatio = source != null ? source.warningRatio : Mathf.Max(umbralCriticoSilo, 0.6f),
            passiveInterval = source != null ? source.passiveInterval : intervaloGeneracionSegundos,
            waterPerStation = source != null ? source.waterPerStation : aguaPorEstacionSolar,
            consumptionPerSecond = source != null ? source.consumptionPerSecond : consumoSiloPorSegundo,
            refundRatio = source != null ? source.refundRatio : reembolsoReciclaje,
            cyclesUntilDirty = source != null ? source.cyclesUntilDirty : ciclosHastaLenteSucia,
            dirtyLensFactor = source != null ? source.dirtyLensFactor : factorProduccionLenteSucia
        };
    }

    private void ManejarDerrota()
    {
        Debug.LogWarning("[ResourceSystemController] El silo central llegó a 0: derrota activada.");
        resourceEvents?.RaiseDefeat();
        OnDerrota?.Invoke();
    }

    private void Start()
    {
        if (resourceEvents == null || Manager == null) return;
        ResourceSnapshot snapshot = Manager.ObtenerSnapshot();
        resourceEvents.RaiseResourcesUpdated(snapshot.agua, snapshot.energia, snapshot.silo, snapshot.siloMaximo);
        resourceEvents.RaiseSiloCritical(Manager.Model.IsCritical, Manager.PorcentajeSilo());
        if (Manager.EstaDerrotado) resourceEvents.RaiseDefeat();
    }

    private void PublicarRecursos(ResourceSnapshot snapshot)
    {
        resourceEvents?.RaiseResourcesUpdated(snapshot.agua, snapshot.energia, snapshot.silo, snapshot.siloMaximo);
    }

    private void PublicarEstadoSilo(bool critical, float ratio) =>
        resourceEvents?.RaiseSiloCritical(critical, ratio);

    private void PublicarGeneracionPasiva(float amount, int stations) =>
        resourceEvents?.RaisePassiveGeneration(amount, stations);

    private void PublicarReembolso(float water, float energy) =>
        resourceEvents?.RaiseRefund(water, energy);

    private void PublicarLenteSucia(string id) => resourceEvents?.RaiseLensDirty(id);

    private void PublicarDanoCalor(float amount) => resourceEvents?.RaiseHeatDamage(amount);

    private void PublicarGastoRechazado(string reason, float missingWater, float missingEnergy) =>
        resourceEvents?.RaiseSpendRejected(reason, missingWater, missingEnergy);
}
