using UnityEngine;

/// <summary>Dibuja el contorno sectorial de cobertura de una cámara en el mapa.</summary>
[RequireComponent(typeof(LineRenderer))]
public sealed class ConoVision : MonoBehaviour
{
    [SerializeField, Min(3)] private int segmentos = 24;
    [SerializeField] private float grosor = 0.035f;
    private LineRenderer _linea;

    private void Awake()
    {
        _linea = GetComponent<LineRenderer>();
        Shader shader = Shader.Find("Sprites/Default");
        if (_linea.sharedMaterial == null && shader != null) _linea.sharedMaterial = new Material(shader);
        _linea.useWorldSpace = false;
        _linea.loop = false;
        _linea.positionCount = Mathf.Max(3, segmentos) + 2;
        _linea.startWidth = grosor;
        _linea.endWidth = grosor;
    }

    public void Configurar(float radio, float angulo, float opacidad)
    {
        if (_linea == null) _linea = GetComponent<LineRenderer>();
        if (_linea.sharedMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) _linea.sharedMaterial = new Material(shader);
        }
        int cantidad = Mathf.Max(3, segmentos);
        _linea.positionCount = cantidad + 2;
        _linea.SetPosition(0, Vector3.zero);
        float inicio = -Mathf.Clamp(angulo, 0f, 360f) * 0.5f;
        for (int i = 0; i <= cantidad; i++)
        {
            float grados = inicio + Mathf.Clamp(angulo, 0f, 360f) * i / cantidad;
            Vector3 direccion = Quaternion.Euler(0f, 0f, grados) * Vector3.up;
            _linea.SetPosition(i + 1, direccion * Mathf.Max(0f, radio));
        }
        _linea.SetPosition(cantidad + 1, Vector3.zero);
        Color color = _linea.startColor;
        color.a = Mathf.Clamp01(1f - opacidad);
        _linea.startColor = color;
        _linea.endColor = color;
        _linea.startWidth = grosor;
        _linea.endWidth = grosor;
    }
}
