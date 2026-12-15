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

    public event Action OnCamaraSBCConstruida;
    public event Action OnEstacionMovilConstruida;
    public event Action OnLentesLimpiados;
    public event Action OnMicroaspersionActivada;
    public event Action<float> OnEstacionReciclada;

    private void Awake()
    {
        if (resourceController == null)
        {
            resourceController = FindFirstObjectByType<ResourceSystemController>();
        }
    }

    private void OnEnable()
    {
        if (resourceController != null)
        {
            resourceController.OnDerrota += MostrarDerrota;
        }
    }

    private void OnDisable()
    {
        if (resourceController != null)
        {
            resourceController.OnDerrota -= MostrarDerrota;
        }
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

    private void MostrarDerrota()
    {
        if (panelDerrotaSilo != null)
        {
            panelDerrotaSilo.SetActive(true);
        }
    }
}