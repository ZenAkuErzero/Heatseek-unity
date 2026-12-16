using System;
using UnityEngine;

/// <summary>Adaptador para que la construcción y el HUD usen la economía hídrica central.</summary>
public class GestorDeRecursos : MonoBehaviour
{
    [Header("Compatibilidad de escena (solo si no hay ResourceSystemController)")]
    [SerializeField] private int creditosAgua = 120;
    [SerializeField] private int creditosEnergia = 75;
    [SerializeField] private ResourceSystemController resourceController;

    private bool _suscrito;
    private int _ultimaAgua = int.MinValue;
    private int _ultimaEnergia = int.MinValue;

    public int CreditosAgua => resourceController != null && resourceController.Manager != null
        ? Mathf.RoundToInt(resourceController.Manager.Agua) : creditosAgua;
    public int CreditosEnergia => resourceController != null && resourceController.Manager != null
        ? Mathf.RoundToInt(resourceController.Manager.Energia) : creditosEnergia;

    public event Action<int, int> OnRecursosCambiados;

    private void Awake() => ResolverControlador();

    private void OnEnable()
    {
        ResolverControlador();
        ConectarEventos();
    }

    private void Start()
    {
        // Start ocurre después de todos los Awake; el manager de recursos ya está creado.
        ResolverControlador();
        ConectarEventos();
        NotificarSiCambio(force: true);
    }

    private void OnDisable()
    {
        if (_suscrito && resourceController != null && resourceController.Manager != null)
            resourceController.Manager.OnResourcesUpdated -= ManejarRecursosActualizados;
        _suscrito = false;
    }

    public bool TieneRecursosSuficientes(int costoAgua, int costoEnergia)
    {
        if (costoAgua < 0 || costoEnergia < 0) return false;
        if (ObtenerManager() is ResourceManager manager)
            return manager.TieneSaldoSuficiente(costoAgua, costoEnergia);
        return creditosAgua >= costoAgua && creditosEnergia >= costoEnergia;
    }

    public bool IntentarDescontarCreditos(int costoAgua, int costoEnergia)
    {
        if (costoAgua < 0 || costoEnergia < 0) return false;
        if (ObtenerManager() is ResourceManager manager)
            return manager.TryConsumirRecursos(costoAgua, costoEnergia, 0f, "Créditos insuficientes");

        if (!TieneRecursosSuficientes(costoAgua, costoEnergia)) return false;
        creditosAgua -= costoAgua;
        creditosEnergia -= costoEnergia;
        NotificarSiCambio();
        return true;
    }

    public void ReembolsarReciclaje(EstructuraData estructura)
    {
        if (estructura == null) return;
        if (ObtenerManager() is ResourceManager manager)
        {
            manager.ReciclarEstacion(estructura.costoAgua, estructura.costoEnergia);
            return;
        }

        creditosAgua += estructura.ReembolsoAgua;
        creditosEnergia += estructura.ReembolsoEnergia;
        NotificarSiCambio();
    }

    private ResourceManager ObtenerManager() =>
        resourceController != null ? resourceController.Manager : null;

    private void ResolverControlador()
    {
        if (resourceController == null)
            resourceController = FindFirstObjectByType<ResourceSystemController>();
    }

    private void ConectarEventos()
    {
        ResourceManager manager = ObtenerManager();
        if (_suscrito || manager == null) return;
        manager.OnResourcesUpdated += ManejarRecursosActualizados;
        _suscrito = true;
    }

    private void ManejarRecursosActualizados(ResourceSnapshot snapshot) => NotificarSiCambio();

    private void NotificarSiCambio(bool force = false)
    {
        int agua = CreditosAgua;
        int energia = CreditosEnergia;
        if (!force && agua == _ultimaAgua && energia == _ultimaEnergia) return;
        _ultimaAgua = agua;
        _ultimaEnergia = energia;
        OnRecursosCambiados?.Invoke(agua, energia);
    }
}
