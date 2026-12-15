using TMPro;
using UnityEngine;

public class TextoFlotanteUI : MonoBehaviour
{
    [SerializeField] private TMP_Text texto;
    [SerializeField] private float velocidadSubida = 45f;
    [SerializeField] private float duracion = 1.4f;

    private float _tiempoTranscurrido;
    private Color _colorInicial;
    private RectTransform _rectTransform;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        if (texto == null)
        {
            texto = GetComponentInChildren<TMP_Text>();
        }
    }

    public void Inicializar(string mensaje, Color color)
    {
        if (texto != null)
        {
            texto.text = mensaje;
            texto.color = color;
            _colorInicial = color;
        }
        _tiempoTranscurrido = 0f;
    }

    private void Update()
    {
        _tiempoTranscurrido += Time.deltaTime;

        if (_rectTransform != null)
        {
            _rectTransform.anchoredPosition += Vector2.up * (velocidadSubida * Time.deltaTime);
        }

        if (texto != null && duracion > 0f)
        {
            float factor = Mathf.Clamp01(_tiempoTranscurrido / duracion);
            Color c = _colorInicial;
            c.a = Mathf.Lerp(_colorInicial.a, 0f, factor);
            texto.color = c;
        }

        if (_tiempoTranscurrido >= duracion)
        {
            Destroy(gameObject);
        }
    }
}