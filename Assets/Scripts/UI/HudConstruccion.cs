using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HudConstruccion : MonoBehaviour
{
    [System.Serializable]
    public class BotonEstructura
    {
        public EstructuraData estructura;
        public Button boton;
        public CanvasGroup grupoVisual;
    }

    [SerializeField] private GestorDeConstruccion gestorDeConstruccion;
    [SerializeField] private GestorDeRecursos gestorDeRecursos;
    [SerializeField] private List<BotonEstructura> botones = new List<BotonEstructura>();

    [Header("Apariencia cuando no hay recursos suficientes")]
    [SerializeField] private float alphaSinRecursos = 0.45f;

    private void Awake()
    {
        if (gestorDeConstruccion == null)
            gestorDeConstruccion = FindAnyObjectByType<GestorDeConstruccion>();

        if (gestorDeRecursos == null)
            gestorDeRecursos = FindAnyObjectByType<GestorDeRecursos>();
    }

    private void OnEnable()
    {
        if (gestorDeRecursos != null)
            gestorDeRecursos.OnRecursosCambiados += ActualizarBotones;

        ConfigurarListeners();
        ActualizarBotones(0, 0);
    }

    private void OnDisable()
    {
        if (gestorDeRecursos != null)
            gestorDeRecursos.OnRecursosCambiados -= ActualizarBotones;
    }

    private void ConfigurarListeners()
    {
        foreach (BotonEstructura item in botones)
        {
            if (item.boton == null || item.estructura == null) continue;

            EstructuraData capturada = item.estructura;
            item.boton.onClick.RemoveAllListeners();
            item.boton.onClick.AddListener(() => SeleccionarSiHayRecursos(capturada));
        }
    }

    private void SeleccionarSiHayRecursos(EstructuraData estructura)
    {
        if (gestorDeConstruccion == null || gestorDeRecursos == null || estructura == null)
            return;

        if (!gestorDeRecursos.TieneRecursosSuficientes(estructura.costoAgua, estructura.costoEnergia))
            return;

        gestorDeConstruccion.SeleccionarEstructura(estructura);
    }

    private void ActualizarBotones(int aguaActual, int energiaActual)
    {
        if (gestorDeRecursos == null) return;

        foreach (BotonEstructura item in botones)
        {
            if (item.boton == null) continue;

            bool disponible = item.estructura != null &&
                              gestorDeRecursos.TieneRecursosSuficientes(
                                  item.estructura.costoAgua,
                                  item.estructura.costoEnergia
                              );

            item.boton.interactable = disponible;

            if (item.grupoVisual != null)
            {
                item.grupoVisual.alpha = disponible ? 1f : alphaSinRecursos;
            }
        }
    }
}