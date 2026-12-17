using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

/// <summary>Superpone lecturas IEC sobre el follaje sin reemplazar el color fisiológico de Planta.</summary>
[AutoStaticsCleanup]
public sealed partial class MapaCalorTermico : MonoBehaviour
{
    public static MapaCalorTermico Instancia { get; private set; }
    [SerializeField] private Gradient gradienteIEC;
    [SerializeField, Range(0f, 1f)] private float opacidadMapa = 0.45f;
    [SerializeField, Min(0.1f)] private float duracionLectura = 3f;
    [SerializeField] private int incrementoOrdenCapa = 1;

    private sealed class CapaPlanta { public SpriteRenderer Renderer; public float Expira; }
    private readonly Dictionary<Planta, CapaPlanta> _capas = new Dictionary<Planta, CapaPlanta>();

    private void Awake()
    {
        if (Instancia == null) Instancia = this;
        if (gradienteIEC == null)
        {
            gradienteIEC = new Gradient();
            gradienteIEC.SetKeys(
                new[] { new GradientColorKey(Color.green, 0f), new GradientColorKey(Color.yellow, 0.5f), new GradientColorKey(Color.red, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        }
    }

    public static MapaCalorTermico ObtenerInstancia()
    {
        if (Instancia != null) return Instancia;
        var objeto = new GameObject("Mapa de Calor Térmico");
        return objeto.AddComponent<MapaCalorTermico>();
    }

    public void AplicarLectura(Planta planta, float iec)
    {
        if (planta == null || planta.RenderizadorFollaje == null) return;
        if (!_capas.TryGetValue(planta, out CapaPlanta capa) || capa.Renderer == null)
        {
            var objeto = new GameObject("Capa Mapa de Calor");
            objeto.transform.SetParent(planta.transform, false);
            capa = new CapaPlanta { Renderer = objeto.AddComponent<SpriteRenderer>() };
            capa.Renderer.sprite = planta.RenderizadorFollaje.sprite;
            capa.Renderer.sortingLayerID = planta.RenderizadorFollaje.sortingLayerID;
            capa.Renderer.sortingOrder = planta.RenderizadorFollaje.sortingOrder + incrementoOrdenCapa;
            _capas[planta] = capa;
        }

        capa.Renderer.sprite = planta.RenderizadorFollaje.sprite;
        Color color = gradienteIEC.Evaluate(Mathf.Clamp01(iec));
        color.a = opacidadMapa;
        capa.Renderer.color = color;
        capa.Renderer.enabled = true;
        capa.Expira = Time.time + duracionLectura;
    }

    private void Update()
    {
        var eliminar = new List<Planta>();
        foreach (KeyValuePair<Planta, CapaPlanta> par in _capas)
        {
            if (par.Key == null || par.Value.Renderer == null)
            {
                eliminar.Add(par.Key);
                continue;
            }
            if (Time.time >= par.Value.Expira) par.Value.Renderer.enabled = false;
        }
        foreach (Planta planta in eliminar) _capas.Remove(planta);
    }
}
