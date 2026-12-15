using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class Planta : MonoBehaviour
{
    [SerializeField] private AtmosphericManager atmosphericManager;
    [SerializeField] private SpriteRenderer renderizadorFollaje;
    [SerializeField] private Color colorSaludable = new Color(0.2f, 0.8f, 0.25f, 1f);
    [SerializeField] private Color colorEstresCritico = new Color(0.85f, 0.15f, 0.15f, 1f);

    [Range(0f, 1f)]
    public float nivelDeEstres = 0f;

    private void Awake()
    {
        if (renderizadorFollaje == null)
            renderizadorFollaje = GetComponent<SpriteRenderer>();

        if (atmosphericManager == null)
            atmosphericManager = FindAnyObjectByType<AtmosphericManager>();
    }

    private void Update()
    {
        if (atmosphericManager == null) return;

        CalcularEstres();
        ActualizarColorFollaje();
        atmosphericManager.EvaluarEstadoGlobalEstres(nivelDeEstres);
    }

    public void CalcularEstres()
    {
        // Ejemplo base: temperaturas fuera de 12°C-30°C, humedad baja o radiación alta elevan el estrés
        float factorTemperatura = 0f;
        if (atmosphericManager.Temperatura > 30f)
            factorTemperatura = (atmosphericManager.Temperatura - 30f) / 15f;
        else if (atmosphericManager.Temperatura < 12f)
            factorTemperatura = (12f - atmosphericManager.Temperatura) / 15f;

        float factorHumedad = atmosphericManager.HumedadRelativa < 40f
            ? (40f - atmosphericManager.HumedadRelativa) / 40f
            : 0f;

        float factorRadiacion = atmosphericManager.RadiacionSolar > 700f
            ? (atmosphericManager.RadiacionSolar - 700f) / 500f
            : 0f;

        float factorViento = atmosphericManager.Viento > 25f
            ? (atmosphericManager.Viento - 25f) / 30f
            : 0f;

        float presionAmbiental = Mathf.Clamp01(
            (factorTemperatura * 0.4f) +
            (factorHumedad * 0.25f) +
            (factorRadiacion * 0.2f) +
            (factorViento * 0.15f)
        );

        float direccion = presionAmbiental > 0.25f ? 1f : -0.5f;
        float delta = direccion * atmosphericManager.VelocidadCambioEstres * Time.deltaTime;
        nivelDeEstres = Mathf.Clamp01(nivelDeEstres + delta);
    }

    private void ActualizarColorFollaje()
    {
        if (renderizadorFollaje == null) return;

        float umbral = atmosphericManager != null ? atmosphericManager.UmbralAlertaEstres : 0.7f;
        float factorRojo = nivelDeEstres <= umbral
            ? Mathf.InverseLerp(0f, umbral, nivelDeEstres) * 0.35f
            : Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(umbral, 1f, nivelDeEstres));

        renderizadorFollaje.color = Color.Lerp(colorSaludable, colorEstresCritico, factorRojo);
    }
}