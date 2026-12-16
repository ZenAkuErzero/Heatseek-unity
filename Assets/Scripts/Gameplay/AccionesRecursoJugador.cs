using System;
using UnityEngine;

public class AccionesRecursoJugador : MonoBehaviour
{
    [Header("Sistema de recursos")]
    [SerializeField] private ResourceSystemController resourceController;

    [Header("Costes de construcción")]
    [SerializeField] private float costoAguaCamaraSBC = 15f;
    [SerializeField] private float costoEnergiaCamaraSBC = 10f;
    [SerializeField] private float costoAguaEstacionMovil = 25f;
    [SerializeField] private float costoEnergiaEstacionMovil = 20f;

    [Header("Costes operativos")]
    [SerializeField] private float costoAguaLimpiarLentes = 5f;
    [SerializeField] private float costoEnergiaLimpiarLentes = 5f;
    [SerializeField] private float costoAguaMicroaspersion = 12f;
    [SerializeField] private float costoEnergiaMicroaspersion = 4f;

    [Header("Panel / estado de derrota")]
    [SerializeField] private GameObject panelDerrotaSilo;
    private ResourceSystemController _controladorSuscrito;

    public event Action OnCamaraSBCConstruida;
    public event Action OnEstacionMovilConstruida;
    public event Action OnLentesLimpiados;
    public event Action OnMicroaspersionActivada;
    public event Action<float> OnEstacionReciclada;

    public bool SiloLleno => resourceController != null && resourceController.Manager != null &&
                             resourceController.Manager.Agua >= resourceController.Manager.AguaMaxima;
    public bool TieneEnergia => resourceController != null && resourceController.Manager != null &&
                                resourceController.Manager.Energia > 0f;

    private void Awake()
    {
        if (resourceController == null)
        {
            resourceController = FindFirstObjectByType<ResourceSystemController>();
        }
    }

    private void OnEnable()
    {
        ConectarEventoDerrota();
    }

    private void Start()
    {
        ConectarEventoDerrota();
        if (resourceController != null && resourceController.Manager != null && resourceController.Manager.EstaDerrotado)
            MostrarDerrota();
    }

    private void OnDisable()
    {
        if (_controladorSuscrito != null) _controladorSuscrito.OnDerrota -= MostrarDerrota;
        _controladorSuscrito = null;
    }

    public bool IntentarConstruirCamaraSBC()
    {
        if (!PuedeOperar()) return false;

        bool ok = resourceController.IntentarGastar(
            costoAguaCamaraSBC,
            costoEnergiaCamaraSBC,
            0f,
            "Sin saldo para Cámara SBC"
        );

        if (ok)
        {
            OnCamaraSBCConstruida?.Invoke();
        }
        return ok;
    }

    public bool IntentarConstruirEstacionMovil()
    {
        if (!PuedeOperar()) return false;

        bool ok = resourceController.IntentarGastar(
            costoAguaEstacionMovil,
            costoEnergiaEstacionMovil,
            0f,
            "Sin saldo para Estación Móvil"
        );

        if (ok)
        {
            OnEstacionMovilConstruida?.Invoke();
        }
        return ok;
    }

    public bool IntentarLimpiarLentes()
    {
        if (!PuedeOperar()) return false;

        bool ok = resourceController.IntentarGastar(
            costoAguaLimpiarLentes,
            costoEnergiaLimpiarLentes,
            0f,
            "Sin saldo para limpiar lentes"
        );

        if (ok)
        {
            OnLentesLimpiados?.Invoke();
        }
        return ok;
    }

    public bool IntentarActivarMicroaspersion()
    {
        if (!PuedeOperar()) return false;

        bool ok = resourceController.IntentarGastar(
            costoAguaMicroaspersion,
            costoEnergiaMicroaspersion,
            0f,
            "Sin agua/energía para microaspersión"
        );

        if (ok)
        {
            OnMicroaspersionActivada?.Invoke();
        }
        return ok;
    }

    public bool IntentarGastarCreditos(float agua, float energia, string motivo = "Créditos insuficientes")
    {
        if (!PuedeOperar()) return false;
        return resourceController.IntentarGastar(agua, energia, 0f, motivo);
    }

    public float AgregarCreditosAgua(float cantidad)
    {
        if (!PuedeOperar()) return 0f;
        return resourceController.AgregarCreditosAgua(cantidad);
    }

    public (float agua, float energia) ReembolsarCreditos(float agua, float energia)
    {
        if (!PuedeOperar()) return (0f, 0f);
        return resourceController.Manager.ReembolsarCreditos(agua, energia);
    }

    public float ReciclarEstacionConReembolso(float costoAguaInvertido, float costoEnergiaInvertido = 0f)
    {
        if (!PuedeOperar()) return 0f;

        float reembolso = resourceController.Reciclar(costoAguaInvertido, costoEnergiaInvertido);
        OnEstacionReciclada?.Invoke(reembolso);
        return reembolso;
    }

    // Útil para llamar desde un botón "Reciclar" con un coste fijo de prueba
    public void ReciclarPruebaConCoste(float costoAguaInvertido)
    {
        ReciclarEstacionConReembolso(costoAguaInvertido, 0f);
    }

    public float ObtenerReembolsoEstimado(float costoAguaInvertido)
    {
        if (resourceController == null || resourceController.Manager == null)
        {
            return Mathf.Max(0f, costoAguaInvertido) * 0.5f;
        }
        return resourceController.Manager.CalcularReembolsoReciclaje(costoAguaInvertido);
    }

    private bool PuedeOperar()
    {
        if (resourceController == null)
        {
            resourceController = FindFirstObjectByType<ResourceSystemController>();
        }

        if (resourceController == null || resourceController.Manager == null)
        {
            Debug.LogWarning("[AccionesRecursoJugador] Falta ResourceSystemController.");
            return false;
        }

        return !resourceController.Manager.EstaDerrotado;
    }

    private void ConectarEventoDerrota()
    {
        if (resourceController == null)
            resourceController = FindFirstObjectByType<ResourceSystemController>();
        if (resourceController == null || resourceController.Manager == null || _controladorSuscrito == resourceController)
            return;

        if (_controladorSuscrito != null) _controladorSuscrito.OnDerrota -= MostrarDerrota;
        _controladorSuscrito = resourceController;
        _controladorSuscrito.OnDerrota += MostrarDerrota;
    }

    private void MostrarDerrota()
    {
        if (panelDerrotaSilo != null)
        {
            panelDerrotaSilo.SetActive(true);
        }
    }
}
