using System;
using System.Collections.Generic;
using UnityEngine;

public class AtmosphericManager : MonoBehaviour
{
    [SerializeField] private PerfilAtmosfericoData perfilInicial;

    [Header("Variación Dinámica de Clima")]
    [SerializeField] private bool rotarClimasAutomaticamente = true;
    [SerializeField] private float duracionPorClima = 25f;
    [SerializeField] private float velocidadTransicion = 1.5f;
    [SerializeField] private List<PerfilAtmosfericoData> perfilesRotacion = new List<PerfilAtmosfericoData>();

    public float Temperatura { get; private set; }
    public float HumedadRelativa { get; private set; }
    public float RadiacionSolar { get; private set; }
    public float Viento { get; private set; }
    public float UmbralAlertaEstres { get; private set; } = 0.7f;
    public float VelocidadCambioEstres { get; private set; } = 0.1f;
    public float DegradacionOpacidadPorSegundo { get; private set; } = 0.05f;
    public float ReduccionRadioPorSegundo { get; private set; } = 0.15f;

    public event Action<float> OnAlertaEstresActivada;
    public event Action OnAlertaEstresDesactivada;
    public event Action<PerfilAtmosfericoData> OnClimaCambiado;

    private bool _alertaActiva;
    private float _temporizadorClima;
    private int _indiceClimaActual;
    private PerfilAtmosfericoData _perfilObjetivo;
    private readonly HashSet<Planta> _plantas = new HashSet<Planta>();

    private void Awake()
    {
        if (perfilInicial != null)
        {
            AplicarPerfil(perfilInicial);
            _perfilObjetivo = perfilInicial;
        }
    }

    private void Update()
    {
        if (rotarClimasAutomaticamente && perfilesRotacion != null && perfilesRotacion.Count > 1)
        {
            _temporizadorClima += Time.deltaTime;
            if (_temporizadorClima >= duracionPorClima)
            {
                _temporizadorClima = 0f;
                SiguienteClima();
            }
        }

        if (_perfilObjetivo != null && velocidadTransicion > 0f)
        {
            float t = velocidadTransicion * Time.deltaTime;
            Temperatura = Mathf.Lerp(Temperatura, _perfilObjetivo.temperatura, t);
            HumedadRelativa = Mathf.Lerp(HumedadRelativa, _perfilObjetivo.humedadRelativa, t);
            RadiacionSolar = Mathf.Lerp(RadiacionSolar, _perfilObjetivo.radiacionSolar, t);
            Viento = Mathf.Lerp(Viento, _perfilObjetivo.viento, t);
        }
    }

    private void LateUpdate()
    {
        float maximo = 0f;
        foreach (Planta planta in _plantas)
        {
            if (planta != null && planta.isActiveAndEnabled)
                maximo = Mathf.Max(maximo, planta.nivelDeEstres);
        }
        EvaluarEstadoGlobalEstres(maximo);
    }

    public void RegistrarPlanta(Planta planta)
    {
        if (planta != null) _plantas.Add(planta);
    }

    public void RetirarPlanta(Planta planta)
    {
        if (planta != null) _plantas.Remove(planta);
    }

    public void SiguienteClima()
    {
        if (perfilesRotacion == null || perfilesRotacion.Count == 0) return;

        _indiceClimaActual = (_indiceClimaActual + 1) % perfilesRotacion.Count;
        EstablecerPerfilObjetivo(perfilesRotacion[_indiceClimaActual], instantaneo: false);
    }

    public void EstablecerPerfilObjetivo(PerfilAtmosfericoData perfil, bool instantaneo = true)
    {
        if (perfil == null) return;

        _perfilObjetivo = perfil;
        UmbralAlertaEstres = perfil.umbralAlertaEstres;
        VelocidadCambioEstres = perfil.velocidadCambioEstres;
        DegradacionOpacidadPorSegundo = perfil.degradacionOpacidadPorSegundo;
        ReduccionRadioPorSegundo = perfil.reduccionRadioPorSegundo;

        if (instantaneo)
        {
            AplicarPerfil(perfil);
        }

        OnClimaCambiado?.Invoke(perfil);
    }

    public void AplicarPerfil(PerfilAtmosfericoData perfil)
    {
        if (perfil == null) return;

        _perfilObjetivo = perfil;
        Temperatura = perfil.temperatura;
        HumedadRelativa = perfil.humedadRelativa;
        RadiacionSolar = perfil.radiacionSolar;
        Viento = perfil.viento;
        UmbralAlertaEstres = perfil.umbralAlertaEstres;
        VelocidadCambioEstres = perfil.velocidadCambioEstres;
        DegradacionOpacidadPorSegundo = perfil.degradacionOpacidadPorSegundo;
        ReduccionRadioPorSegundo = perfil.reduccionRadioPorSegundo;
    }

    public void ConfigurarCondiciones(float temperatura, float humedad, float radiacion, float viento)
    {
        _perfilObjetivo = null;
        Temperatura = temperatura;
        HumedadRelativa = humedad;
        RadiacionSolar = radiacion;
        Viento = viento;
    }

    public void EvaluarEstadoGlobalEstres(float estresMaximoActual)
    {
        bool superaUmbral = estresMaximoActual > UmbralAlertaEstres;

        if (superaUmbral && !_alertaActiva)
        {
            _alertaActiva = true;
            OnAlertaEstresActivada?.Invoke(estresMaximoActual);
        }
        else if (!superaUmbral && _alertaActiva)
        {
            _alertaActiva = false;
            OnAlertaEstresDesactivada?.Invoke();
        }
    }
}




