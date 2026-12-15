using System.Collections.Generic;
using UnityEngine;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [Header("Configuración de Cuadrícula")]
    [SerializeField] private float toleranciaPosicion = 0.25f;
    [SerializeField] private string tagSueloEdificable = "SueloEdificable";
    [SerializeField] private string tagRutaEstres = "RutaEstres";

    private readonly Dictionary<GameObject, EstacionBase> _estacionesPorCasilla = new Dictionary<GameObject, EstacionBase>();
    private readonly Dictionary<Vector2Int, GameObject> _casillasPorCoord = new Dictionary<Vector2Int, GameObject>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public Vector2Int MundoACoordenada(Vector2 posicionMundo)
    {
        return new Vector2Int(Mathf.RoundToInt(posicionMundo.x), Mathf.RoundToInt(posicionMundo.y));
    }

    public void RegistrarCasilla(GameObject casilla)
    {
        if (casilla == null) return;
        Vector2Int coord = MundoACoordenada(casilla.transform.position);
        _casillasPorCoord[coord] = casilla;
    }

    public GameObject ObtenerCasillaEnPosicion(Vector2 posicionMundo)
    {
        Vector2Int coord = MundoACoordenada(posicionMundo);
        if (_casillasPorCoord.TryGetValue(coord, out GameObject casillaRegistrada) && casillaRegistrada != null)
        {
            return casillaRegistrada;
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(posicionMundo, toleranciaPosicion);
        foreach (Collider2D hit in hits)
        {
            if (hit == null) continue;
            if (hit.GetComponent<EstacionBase>() == null &&
                hit.GetComponent<CentroProcesamientoController>() == null &&
                hit.GetComponent<EstacionMovilizadaController>() == null)
            {
                return hit.gameObject;
            }
        }

        return null;
    }

    public bool EstaCasillaOcupada(GameObject casilla)
    {
        if (casilla == null) return false;
        return _estacionesPorCasilla.ContainsKey(casilla) && _estacionesPorCasilla[casilla] != null;
    }

    public void OcuparCasilla(GameObject casilla, EstacionBase estacion = null)
    {
        if (casilla == null) return;
        _estacionesPorCasilla[casilla] = estacion;
        ActualizarEstadoVisualYLogicoCasilla(casilla, true);
    }

    public void LiberarCasilla(GameObject casilla)
    {
        if (casilla == null) return;

        if (_estacionesPorCasilla.ContainsKey(casilla))
        {
            _estacionesPorCasilla.Remove(casilla);
        }

        ActualizarEstadoVisualYLogicoCasilla(casilla, false);
    }

    public void LiberarCasilla(Vector2 posicionMundo)
    {
        GameObject casilla = ObtenerCasillaEnPosicion(posicionMundo);
        if (casilla != null)
        {
            LiberarCasilla(casilla);
        }
    }

    public EstacionBase ObtenerEstacionEnCasilla(GameObject casilla)
    {
        if (casilla == null) return null;
        _estacionesPorCasilla.TryGetValue(casilla, out EstacionBase estacion);
        return estacion;
    }

    private void ActualizarEstadoVisualYLogicoCasilla(GameObject casilla, bool ocupada)
    {
        MonoBehaviour[] componentes = casilla.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour comp in componentes)
        {
            if (comp == null) continue;
            var tipo = comp.GetType();

            var prop = tipo.GetProperty("EstaOcupada") ?? tipo.GetProperty("Ocupada");
            if (prop != null && prop.PropertyType == typeof(bool) && prop.CanWrite)
            {
                prop.SetValue(comp, ocupada);
            }

            var campo = tipo.GetField("estaOcupada") ?? tipo.GetField("ocupada");
            if (campo != null && campo.FieldType == typeof(bool))
            {
                campo.SetValue(comp, ocupada);
            }
        }
    }
}