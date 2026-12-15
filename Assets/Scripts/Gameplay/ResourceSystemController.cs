using System;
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
    [Range(0f, 1f)]
    [SerializeField] private float umbralCriticoSilo = 0.3f;

    [Header("Generación pasiva SBC Solar")]
    [SerializeField] private float intervaloGeneracionSegundos = 10f;
    [SerializeField] private float aguaPorEstacionSolar = 5f;
    [SerializeField] private int estacionesSolaresActivas = 0;

    public ResourceManager Manager { get; private set; }
    public event Action OnDerrota;

    private float _temporizadorGeneracion;

    private void Awake()
    {
        Manager = new ResourceManager(
            aguaInicial,
            aguaMaxima,
            energiaInicial,
            energiaMaxima,
            siloInicial,
            siloMaximo,
            umbralCriticoSilo
        );

        Manager.OnDerrotaPorSilo += ManejarDerrota;
    }

    private void OnDestroy()
    {
        if (Manager != null)
        {
            Manager.OnDerrotaPorSilo -= ManejarDerrota;
        }
    }

    private void Update()
    {
        if (Manager == null || Manager.EstaDerrotado) return;

        if (estacionesSolaresActivas > 0 && intervaloGeneracionSegundos > 0f)
        {
            _temporizadorGeneracion += Time.deltaTime;
            if (_temporizadorGeneracion >= intervaloGeneracionSegundos)
            {
                _temporizadorGeneracion -= intervaloGeneracionSegundos;
                Manager.GenerarAguaPasiva(aguaPorEstacionSolar, estacionesSolaresActivas);
            }
        }
    }

    public void EstablecerEstacionesSolaresActivas(int cantidad)
    {
        estacionesSolaresActivas = Mathf.Max(0, cantidad);
    }

    public bool IntentarGastar(float agua, float energia, float silo = 0f, string motivo = "Saldo insuficiente")
    {
        return Manager != null && Manager.TryConsumirRecursos(agua, energia, silo, motivo);
    }

    public float Reciclar(float costoAguaInvertido, float costoEnergiaInvertido = 0f)
    {
        return Manager != null ? Manager.ReciclarEstacion(costoAguaInvertido, costoEnergiaInvertido) : 0f;
    }

    private void ManejarDerrota()
    {
        Debug.LogWarning("[ResourceSystemController] El silo central llegó a 0: derrota activada.");
        OnDerrota?.Invoke();
    }
}