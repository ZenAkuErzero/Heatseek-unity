using UnityEngine;
using UnityEngine.UI;

/// <summary>Botón para alternar el escaneo móvil desde el HUD.</summary>
public sealed class BotonModoMovil : MonoBehaviour
{
    [SerializeField] private Button boton;
    [SerializeField] private EstacionMovilizadaController estacion;
    [SerializeField] private GameObject visorUI;

    private void Awake()
    {
        if (boton == null) boton = GetComponent<Button>();
        if (estacion == null) estacion = FindFirstObjectByType<EstacionMovilizadaController>();
    }

    private void OnEnable()
    {
        Conectar();
    }

    private void OnDisable()
    {
        if (boton != null) boton.onClick.RemoveListener(AlternarModo);
    }

    public void Configurar(Button button, EstacionMovilizadaController unidad)
    {
        boton = button;
        estacion = unidad;
        if (isActiveAndEnabled) Conectar();
    }

    public void ConfigurarVisor(GameObject visor) => visorUI = visor;

    private void Conectar()
    {
        if (boton == null) return;
        boton.onClick.RemoveListener(AlternarModo);
        boton.onClick.AddListener(AlternarModo);
    }

    public void AlternarModo()
    {
        if (estacion == null) return;
        if (estacion.ModoEscaneoActivo) estacion.DesactivarEscaneo();
        else estacion.ActivarEscaneo();
        if (visorUI != null) visorUI.SetActive(estacion.ModoEscaneoActivo);
    }
}
