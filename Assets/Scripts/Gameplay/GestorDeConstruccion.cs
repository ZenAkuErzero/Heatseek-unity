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
    [SerializeField] private GridManager gridManager;

    public EstructuraData EstructuraSeleccionada => estructuraSeleccionada;

    private void Awake()
    {
        if (gestorDeRecursos == null) gestorDeRecursos = FindFirstObjectByType<GestorDeRecursos>();
        if (gridManager == null) gridManager = GridManager.Instance != null ? GridManager.Instance : FindFirstObjectByType<GridManager>();
    }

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

        if (gridManager != null && !gridManager.ValidarColocacion(casilla, out _))
            return casilla.Tipo == TipoCasilla.ViaDeEstres ? ResultadoValidacion.NoEsSueloEdificable : ResultadoValidacion.CasillaOcupada;

        if (gestorDeRecursos == null || !gestorDeRecursos.TieneRecursosSuficientes(estructura.costoAgua, estructura.costoEnergia))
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

        EstacionBase estacion = instancia != null ? instancia.GetComponent<EstacionBase>() : null;
        if (estacion != null)
            estacion.InicializarEstacion(estructura.costoAgua, casilla.gameObject, estructura.costoEnergia);

        casilla.Ocupar(estructura, instancia);
        if (estacion != null) estacion.AlColocarEnCasilla(casilla);
        if (gridManager != null) gridManager.OcuparCasilla(casilla.gameObject, estacion);
    }

    public bool ReciclarCasilla(Casilla casilla)
    {
        if (casilla == null || casilla.Estado != EstadoOcupacion.Ocupada)
            return false;

        EstructuraData estructuraRemovida = casilla.Liberar();
        if (gridManager != null) gridManager.LiberarCasilla(casilla.gameObject);
        if (gestorDeRecursos != null) gestorDeRecursos.ReembolsarReciclaje(estructuraRemovida);
        return true;
    }
}
