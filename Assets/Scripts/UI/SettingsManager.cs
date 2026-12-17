using System;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using Unity.Scripting.LifecycleManagement;

[AutoStaticsCleanup]
public sealed partial class SettingsManager : MonoBehaviour
{
    private const string KeyMusica = "Config_VolumenMusica";
    private const string KeyEfectos = "Config_VolumenEfectos";
    private const string KeyPantallaCompleta = "Config_PantallaCompleta";

    [Header("AudioMixer (Opcional)")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private string parametroMusica = "MusicaVolumen";
    [SerializeField] private string parametroEfectos = "EfectosVolumen";

    [Header("UI de Configuración")]
    [SerializeField] private GameObject panelConfiguracion;
    [SerializeField] private Slider sliderMusica;
    [SerializeField] private Slider sliderEfectos;
    [SerializeField] private Toggle togglePantallaCompleta;
    [SerializeField] private Button botonGuardarYCerrar;

    private float _volumenMusica = 0.8f;
    private float _volumenEfectos = 0.8f;
    private bool _pantallaCompleta = true;
    private bool _sincronizandoUI;
    private bool _panelEstabaAbierto;

    public static SettingsManager Instance { get; private set; }

    public float VolumenMusica => _volumenMusica;
    public float VolumenEfectos => _volumenEfectos;
    public bool PantallaCompleta => _pantallaCompleta;

    public event Action<float, float, bool> OnConfiguracionActualizada;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        CargarConfiguracion();
        SincronizarControlesUI();
        ConectarEventosUI();
        AplicarTodo();

        if (panelConfiguracion != null)
        {
            _panelEstabaAbierto = panelConfiguracion.activeSelf;
            panelConfiguracion.SetActive(false);
            _panelEstabaAbierto = false;
        }
    }

    private void OnEnable()
    {
        SincronizarControlesUI();
    }

    private void Update()
    {
        if (panelConfiguracion == null) return;

        bool estaAbierto = panelConfiguracion.activeSelf;
        if (_panelEstabaAbierto && !estaAbierto)
        {
            GuardarConfiguracion();
        }
        _panelEstabaAbierto = estaAbierto;
    }

    private void ConectarEventosUI()
    {
        if (sliderMusica != null)
        {
            sliderMusica.onValueChanged.RemoveListener(CambiarVolumenMusica);
            sliderMusica.onValueChanged.AddListener(CambiarVolumenMusica);
        }

        if (sliderEfectos != null)
        {
            sliderEfectos.onValueChanged.RemoveListener(CambiarVolumenEfectos);
            sliderEfectos.onValueChanged.AddListener(CambiarVolumenEfectos);
        }

        if (togglePantallaCompleta != null)
        {
            togglePantallaCompleta.onValueChanged.RemoveListener(CambiarPantallaCompleta);
            togglePantallaCompleta.onValueChanged.AddListener(CambiarPantallaCompleta);
        }

        if (botonGuardarYCerrar != null)
        {
            botonGuardarYCerrar.onClick.RemoveListener(GuardarYCerrar);
            botonGuardarYCerrar.onClick.AddListener(GuardarYCerrar);
        }
    }

    private void SincronizarControlesUI()
    {
        _sincronizandoUI = true;

        if (sliderMusica != null)
        {
            sliderMusica.minValue = 0f;
            sliderMusica.maxValue = 1f;
            sliderMusica.value = _volumenMusica;
        }

        if (sliderEfectos != null)
        {
            sliderEfectos.minValue = 0f;
            sliderEfectos.maxValue = 1f;
            sliderEfectos.value = _volumenEfectos;
        }

        if (togglePantallaCompleta != null)
        {
            togglePantallaCompleta.isOn = _pantallaCompleta;
        }

        _sincronizandoUI = false;
    }

    public void AbrirConfiguracion()
    {
        SincronizarControlesUI();
        if (panelConfiguracion != null)
        {
            panelConfiguracion.SetActive(true);
            _panelEstabaAbierto = true;
        }
    }

    public void CerrarConfiguracion()
    {
        GuardarConfiguracion();
        if (panelConfiguracion != null)
        {
            panelConfiguracion.SetActive(false);
            _panelEstabaAbierto = false;
        }
    }

    public void GuardarYCerrar()
    {
        CerrarConfiguracion();
    }

    public void CambiarVolumenMusica(float valorLineal)
    {
        _volumenMusica = Mathf.Clamp01(valorLineal);
        AplicarVolumenMusica(_volumenMusica);

        if (!_sincronizandoUI)
        {
            OnConfiguracionActualizada?.Invoke(_volumenMusica, _volumenEfectos, _pantallaCompleta);
        }
    }

    public void CambiarVolumenEfectos(float valorLineal)
    {
        _volumenEfectos = Mathf.Clamp01(valorLineal);
        AplicarVolumenEfectos(_volumenEfectos);

        if (!_sincronizandoUI)
        {
            OnConfiguracionActualizada?.Invoke(_volumenMusica, _volumenEfectos, _pantallaCompleta);
        }
    }

    public void CambiarPantallaCompleta(bool esPantallaCompleta)
    {
        _pantallaCompleta = esPantallaCompleta;
        AplicarPantallaCompleta(_pantallaCompleta);

        if (!_sincronizandoUI)
        {
            OnConfiguracionActualizada?.Invoke(_volumenMusica, _volumenEfectos, _pantallaCompleta);
        }
    }

    private void AplicarTodo()
    {
        AplicarVolumenMusica(_volumenMusica);
        AplicarVolumenEfectos(_volumenEfectos);
        AplicarPantallaCompleta(_pantallaCompleta);
    }

    private void AplicarVolumenMusica(float valorLineal)
    {
        if (audioMixer != null && !string.IsNullOrWhiteSpace(parametroMusica))
        {
            float db = valorLineal <= 0.0001f ? -80f : Mathf.Log10(valorLineal) * 20f;
            audioMixer.SetFloat(parametroMusica, db);
        }
    }

    private void AplicarVolumenEfectos(float valorLineal)
    {
        if (audioMixer != null && !string.IsNullOrWhiteSpace(parametroEfectos))
        {
            float db = valorLineal <= 0.0001f ? -80f : Mathf.Log10(valorLineal) * 20f;
            audioMixer.SetFloat(parametroEfectos, db);
        }
    }

    private void AplicarPantallaCompleta(bool esPantallaCompleta)
    {
        Screen.fullScreen = esPantallaCompleta;
    }

    public void GuardarConfiguracion()
    {
        PlayerPrefs.SetFloat(KeyMusica, _volumenMusica);
        PlayerPrefs.SetFloat(KeyEfectos, _volumenEfectos);
        PlayerPrefs.SetInt(KeyPantallaCompleta, _pantallaCompleta ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void CargarConfiguracion()
    {
        _volumenMusica = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusica, 0.8f));
        _volumenEfectos = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyEfectos, 0.8f));
        _pantallaCompleta = PlayerPrefs.GetInt(KeyPantallaCompleta, Screen.fullScreen ? 1 : 0) == 1;
    }

    private void OnApplicationQuit()
    {
        GuardarConfiguracion();
    }
}
