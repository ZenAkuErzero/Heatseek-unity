using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Gráfica sencilla con puntos y segmentos, pensada para lecturas EHC.</summary>
public sealed class GraficaTendenciaUI : MonoBehaviour
{
    [SerializeField] private RectTransform areaGrafica;
    [SerializeField] private Image prefabPunto;
    [SerializeField] private Image prefabSegmento;
    [SerializeField] private Color colorLinea = new Color(0.95f, 0.32f, 0.2f, 1f);
    [SerializeField] private float grosorLinea = 3f;
    private readonly List<GameObject> _elementos = new List<GameObject>();

    public void Configurar(RectTransform area) => areaGrafica = area;

    public void Dibujar(IReadOnlyList<float> valores)
    {
        if (areaGrafica == null) return;
        Limpiar();
        if (valores == null || valores.Count == 0) return;

        Rect rect = areaGrafica.rect;
        Vector2[] puntos = new Vector2[valores.Count];
        for (int i = 0; i < valores.Count; i++)
        {
            float x = valores.Count == 1 ? rect.width * 0.5f : i * rect.width / (valores.Count - 1f);
            float y = Mathf.Clamp01(valores[i]) * rect.height;
            puntos[i] = new Vector2(x - rect.width * 0.5f, y - rect.height * 0.5f);
            CrearMarca(prefabPunto, "Punto EHC", puntos[i], 8f, colorLinea);
            if (i > 0) CrearSegmento(puntos[i - 1], puntos[i]);
        }
    }

    private void CrearSegmento(Vector2 desde, Vector2 hasta)
    {
        Vector2 delta = hasta - desde;
        Image imagen = prefabSegmento != null ? Instantiate(prefabSegmento, areaGrafica) : CrearImagen("Línea EHC");
        RectTransform rt = imagen.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = (desde + hasta) * 0.5f;
        rt.sizeDelta = new Vector2(delta.magnitude, grosorLinea);
        rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        imagen.color = colorLinea;
        _elementos.Add(imagen.gameObject);
    }

    private void CrearMarca(Image prefab, string nombre, Vector2 posicion, float tamano, Color color)
    {
        Image imagen = prefab != null ? Instantiate(prefab, areaGrafica) : CrearImagen(nombre);
        RectTransform rt = imagen.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = posicion;
        rt.sizeDelta = Vector2.one * tamano;
        imagen.color = color;
        _elementos.Add(imagen.gameObject);
    }

    private Image CrearImagen(string nombre)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        objeto.transform.SetParent(areaGrafica, false);
        return objeto.GetComponent<Image>();
    }

    private void Limpiar()
    {
        foreach (GameObject elemento in _elementos)
            if (elemento != null) Destroy(elemento);
        _elementos.Clear();
    }
}
