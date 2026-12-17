using System;
using UnityEngine;

public enum EstadoCasilla { Edificable, RutaDeEstres, Ocupada }

public class Casilla : MonoBehaviour
{
    [SerializeField] private TipoCasilla tipoCasilla = TipoCasilla.SueloEdificable;
    [SerializeField] private Transform puntoAnclaje;

    public TipoCasilla Tipo => tipoCasilla;
    public EstadoOcupacion Estado { get; private set; } = EstadoOcupacion.Libre;
    public EstadoCasilla EstadoActual => Estado == EstadoOcupacion.Ocupada ? EstadoCasilla.Ocupada :
        tipoCasilla == TipoCasilla.ViaDeEstres ? EstadoCasilla.RutaDeEstres : EstadoCasilla.Edificable;
    public EstructuraData EstructuraInstalada { get; private set; }
    public EstacionBase EstacionInstalada { get; private set; }

    private GameObject _instanciaActual;

    public event Action<Casilla> OnEstadoCambiado;

    public bool EsConstruible => tipoCasilla == TipoCasilla.SueloEdificable && Estado == EstadoOcupacion.Libre;

    /// <summary>Configura la naturaleza del suelo que representa esta casilla.</summary>
    public void ConfigurarTipo(TipoCasilla tipo) => tipoCasilla = tipo;

    public void Ocupar(EstructuraData datos, GameObject instancia)
    {
        Estado = EstadoOcupacion.Ocupada;
        EstructuraInstalada = datos;
        _instanciaActual = instancia;
        EstacionInstalada = instancia != null ? instancia.GetComponent<EstacionBase>() : null;
        OnEstadoCambiado?.Invoke(this);
    }

    public void Ocupar(EstacionBase estacion, GameObject instancia = null)
    {
        Estado = EstadoOcupacion.Ocupada;
        EstacionInstalada = estacion;
        EstructuraInstalada = null;
        _instanciaActual = instancia != null ? instancia : estacion != null ? estacion.gameObject : null;
        OnEstadoCambiado?.Invoke(this);
    }

    public EstructuraData Liberar()
    {
        EstructuraData devuelta = EstructuraInstalada;

        if (_instanciaActual != null)
        {
            Destroy(_instanciaActual);
            _instanciaActual = null;
        }

        EstructuraInstalada = null;
        EstacionInstalada = null;
        Estado = EstadoOcupacion.Libre;
        OnEstadoCambiado?.Invoke(this);

        return devuelta;
    }

    public EstacionBase LiberarEstacion()
    {
        EstacionBase devuelta = EstacionInstalada;
        Liberar();
        return devuelta;
    }
}



