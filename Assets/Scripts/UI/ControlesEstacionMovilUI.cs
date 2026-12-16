using UnityEngine;
using UnityEngine.UI;

/// <summary>Conecta los botones activar, desactivar y desmantelar a la estación móvil.</summary>
public sealed class ControlesEstacionMovilUI : MonoBehaviour
{
    [SerializeField] private EstacionMovilizadaController estacion;
    [SerializeField] private Button botonActivar;
    [SerializeField] private Button botonDesactivar;
    [SerializeField] private Button botonDesmantelar;

    private void Awake()
    {
        if (estacion == null) estacion = FindFirstObjectByType<EstacionMovilizadaController>();
    }

    public void Configurar(EstacionMovilizadaController unidad, Button activar, Button desactivar, Button desmantelar)
    {
        estacion = unidad; botonActivar = activar; botonDesactivar = desactivar; botonDesmantelar = desmantelar;
        Conectar();
    }

    private void OnEnable()
    {
        Conectar();
    }

    private void OnDisable()
    {
        if (botonActivar != null) botonActivar.onClick.RemoveListener(Activar);
        if (botonDesactivar != null) botonDesactivar.onClick.RemoveListener(Desactivar);
        if (botonDesmantelar != null) botonDesmantelar.onClick.RemoveListener(Desmantelar);
    }

    public void Activar() => estacion?.ActivarEscaneo();
    public void Desactivar() => estacion?.DesactivarEscaneo();
    public void Desmantelar() => estacion?.DesmantelarUnidad();

    private void Conectar()
    {
        if (botonActivar != null) { botonActivar.onClick.RemoveListener(Activar); botonActivar.onClick.AddListener(Activar); }
        if (botonDesactivar != null) { botonDesactivar.onClick.RemoveListener(Desactivar); botonDesactivar.onClick.AddListener(Desactivar); }
        if (botonDesmantelar != null) { botonDesmantelar.onClick.RemoveListener(Desmantelar); botonDesmantelar.onClick.AddListener(Desmantelar); }
    }
}
