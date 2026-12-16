using UnityEngine;

[CreateAssetMenu(menuName = "HeatSeek/Estaciones/Configuración móvil", fileName = "ConfiguracionMovil")]
public sealed class ConfiguracionMovil : ScriptableObject
{
    [Min(0.1f)] public float radioVisor = 2.5f;
    [Min(0.1f)] public float velocidadMovimiento = 6f;
    [Range(0f, 1f)] public float umbralEstres = 0.5f;
    [Range(0f, 1f)] public float intensidadMicroaspersion = 0.4f;
    [Min(0f)] public float costoAgua = 25f;
    [Min(0f)] public float costoEnergia = 20f;
    [Min(0.1f)] public float intervaloRafaga = 1.5f;
    public Sprite sprite;
}
