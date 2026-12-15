using System;
using UnityEngine;

public class Casilla : MonoBehaviour
{
    [SerializeField] private TipoCasilla tipoCasilla = TipoCasilla.SueloEdificable;
    [SerializeField] private Transform puntoAnclaje;

    public TipoCasilla Tipo => tipoCasilla;
    public EstadoOcupacion Estado { get; private set; } = EstadoOcupacion.Libre;
    public EstructuraData EstructuraInstalada { get; private set; }

    private GameObject _instanciaActual;

    public event Action<Casilla> OnEstadoCambiado;

    public bool EsConstruible => tipoCasilla == TipoCasilla.SueloEdificable && Estado == EstadoOcupacion.Libre;

    public void Ocupar(EstructuraData datos, GameObject instancia)
    {
        Estado = EstadoOcupacion.Ocupada;
        EstructuraInstalada = datos;
        _instanciaActual = instancia;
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
        Estado = EstadoOcupacion.Libre;
        OnEstadoCambiado?.Invoke(this);

        return devuelta;
    }
}