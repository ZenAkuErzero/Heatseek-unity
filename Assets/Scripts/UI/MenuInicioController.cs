using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuInicioController : MonoBehaviour
{
    [Header("Escena de Juego")]
    [SerializeField] private string nombreEscenaJuego = "SampleScene";

    [Header("Botones UI")]
    [SerializeField] private Button botonJugar;
    [SerializeField] private Button botonConfiguracion;
    [SerializeField] private Button botonSalir;

    [Header("Paneles")]
    [SerializeField] private GameObject panelInicio;
    [SerializeField] private GameObject panelConfiguracion;

    private void Awake()
    {
        if (botonJugar != null)
        {
            botonJugar.onClick.RemoveAllListeners();
            botonJugar.onClick.AddListener(IniciarJuego);
        }

        if (botonConfiguracion != null)
        {
            botonConfiguracion.onClick.RemoveAllListeners();
            botonConfiguracion.onClick.AddListener(AbrirConfiguracion);
        }

        if (botonSalir != null)
        {
            botonSalir.onClick.RemoveAllListeners();
            botonSalir.onClick.AddListener(SalirDelJuego);
        }

        MostrarMenuPrincipal();
    }

    public void MostrarMenuPrincipal()
    {
        Time.timeScale = 0f;
        if (panelInicio != null) panelInicio.SetActive(true);
        if (panelConfiguracion != null) panelConfiguracion.SetActive(false);
    }

    public void IniciarJuego()
    {
        Time.timeScale = 1f;
        if (!string.IsNullOrWhiteSpace(nombreEscenaJuego) && SceneManager.GetActiveScene().name != nombreEscenaJuego)
        {
            SceneManager.LoadScene(nombreEscenaJuego);
            return;
        }

        if (panelInicio != null) panelInicio.SetActive(false);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    public void AbrirConfiguracion()
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.AbrirConfiguracion();
        }
        else if (panelConfiguracion != null)
        {
            panelConfiguracion.SetActive(true);
        }
    }

    public void CerrarConfiguracion()
    {
        if (panelConfiguracion != null) panelConfiguracion.SetActive(false);
    }

    public void SalirDelJuego()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}