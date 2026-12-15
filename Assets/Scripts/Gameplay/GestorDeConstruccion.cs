using System;
using UnityEngine;

public enum ResultadoValidacion
{
    Valida,
    NoEsSueloEdificable,
    CasillaOcupada,
    RecursosInsuficientes
}

public class GestorDeConstruccion : MonoBehaviour
{
    [SerializeField] private GestorDeRecursos gestorDeRecursos;
    [SerializeField] private EstructuraData estructuraSeleccionada;

    public EstructuraData EstructuraSeleccionada => estructuraSeleccionada;

    public event Action<Casilla, ResultadoValidacion> OnValidacionEvaluada;
    public event Action<EstructuraData> OnEstructuraSeleccionadaCambiada;

    public void SeleccionarEstructura(EstructuraData nuevaEstructura)
    {
        estructuraSeleccionada = nuevaEstructura;
        OnEstructuraSeleccionadaCambiada?.Invoke(estructuraSeleccionada);
    }

    public ResultadoValidacion EvaluarDisponibilidad(Casilla casilla, EstructuraData estructura)
    {
        if (casilla == null || estructura == null)
            return ResultadoValidacion.NoEsSueloEdificable;

        if (casilla.Tipo != TipoCasilla.SueloEdificable)
            return ResultadoValidacion.NoEsSueloEdificable;

        if (casilla.Estado == EstadoOcupacion.Ocupada)
            return ResultadoValidacion.CasillaOcupada;

        if (!gestorDeRecursos.TieneRecursosSuficientes(estructura.costoAgua, estructura.costoEnergia))
            return ResultadoValidacion.RecursosInsuficientes;

        return ResultadoValidacion.Valida;
    }

    public bool IntentarConstruirEnCasilla(Casilla casilla)
    {
        ResultadoValidacion resultado = EvaluarDisponibilidad(casilla, estructuraSeleccionada);
        OnValidacionEvaluada?.Invoke(casilla, resultado);

        if (resultado != ResultadoValidacion.Valida)
            return false;

        if (!gestorDeRecursos.IntentarDescontarCreditos(estructuraSeleccionada.costoAgua, estructuraSeleccionada.costoEnergia))
            return false;

        ColocarInfraestructura(casilla, estructuraSeleccionada);
        return true;
    }

    private void ColocarInfraestructura(Casilla casilla, EstructuraData estructura)
    {
        GameObject instancia = estructura.prefab != null
            ? Instantiate(estructura.prefab, casilla.transform.position, Quaternion.identity, casilla.transform)
            : null;

        casilla.Ocupar(estructura, instancia);
    }

    public bool ReciclarCasilla(Casilla casilla)
    {
        if (casilla == null || casilla.Estado != EstadoOcupacion.Ocupada)
            return false;

        EstructuraData estructuraRemovida = casilla.Liberar();
        gestorDeRecursos.ReembolsarReciclaje(estructuraRemovida);
        return true;
    }
}