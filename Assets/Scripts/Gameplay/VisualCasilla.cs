using UnityEngine;

[RequireComponent(typeof(Casilla))]
[RequireComponent(typeof(SpriteRenderer))]
public class VisualCasilla : MonoBehaviour
{
    [Header("Colores base por tipo y estado")]
    [SerializeField] private Color colorSueloLibre = new Color(0.35f, 0.8f, 0.45f, 1f);
    [SerializeField] private Color colorViaEstres = new Color(0.95f, 0.45f, 0.15f, 1f);
    [SerializeField] private Color colorOcupada = new Color(0.3f, 0.3f, 0.35f, 1f);

    [Header("Colores de validación al hover / toque")]
    [SerializeField] private Color colorValida = new Color(0.2f, 1f, 0.4f, 1f);
    [SerializeField] private Color colorInvalida = new Color(1f, 0.25f, 0.25f, 1f);

    [Header("Indicador opcional de rechazo (ej. ícono X)")]
    [SerializeField] private GameObject indicadorRechazo;

    private Casilla _casilla;
    private SpriteRenderer _spriteRenderer;
    private GestorDeConstruccion _gestorConstruccion;

    private void Awake()
    {
        _casilla = GetComponent<Casilla>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _gestorConstruccion = FindAnyObjectByType<GestorDeConstruccion>();

        if (indicadorRechazo != null)
        {
            indicadorRechazo.SetActive(false);
        }
    }

    private void OnEnable()
    {
        _casilla.OnEstadoCambiado += ManejarEstadoCambiado;
        if (_gestorConstruccion != null)
        {
            _gestorConstruccion.OnValidacionEvaluada += ManejarValidacionEvaluada;
        }
        AplicarColorBase();
    }

    private void OnDisable()
    {
        _casilla.OnEstadoCambiado -= ManejarEstadoCambiado;
        if (_gestorConstruccion != null)
        {
            _gestorConstruccion.OnValidacionEvaluada -= ManejarValidacionEvaluada;
        }
    }

    private void ManejarEstadoCambiado(Casilla casilla)
    {
        if (casilla != _casilla) return;
        AplicarColorBase();
    }

    private void ManejarValidacionEvaluada(Casilla casilla, ResultadoValidacion resultado)
    {
        if (casilla != _casilla) return;

        bool esValida = resultado == ResultadoValidacion.Valida;
        _spriteRenderer.color = esValida ? colorValida : colorInvalida;

        if (indicadorRechazo != null)
        {
            indicadorRechazo.SetActive(!esValida);
        }
    }

    private void OnMouseEnter()
    {
        if (_gestorConstruccion == null) return;

        ResultadoValidacion resultado = _gestorConstruccion.EvaluarDisponibilidad(
            _casilla,
            _gestorConstruccion.EstructuraSeleccionada
        );

        _spriteRenderer.color = resultado == ResultadoValidacion.Valida ? colorValida : colorInvalida;
    }

    private void OnMouseExit()
    {
        AplicarColorBase();

        if (indicadorRechazo != null)
        {
            indicadorRechazo.SetActive(false);
        }
    }

    private void AplicarColorBase()
    {
        if (_casilla.Estado == EstadoOcupacion.Ocupada)
        {
            _spriteRenderer.color = colorOcupada;
            return;
        }

        _spriteRenderer.color = _casilla.Tipo == TipoCasilla.ViaDeEstres
            ? colorViaEstres
            : colorSueloLibre;
    }
}