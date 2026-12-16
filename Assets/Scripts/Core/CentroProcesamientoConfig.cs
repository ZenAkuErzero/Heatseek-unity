using UnityEngine;
using ProyectoHeatseek.Core;

[CreateAssetMenu(menuName = "HeatSeek/Estaciones/Centro de Procesamiento", fileName = "CentroProcesamientoConfig")]
public sealed class CentroProcesamientoConfig : ScriptableObject
{
    [Min(0f)] public float costoAgua = 30f;
    [Min(0f)] public float costoEnergia = 15f;
    [Min(0f)] public float creditosPorCiclo = 5f;
    [Min(0.1f)] public float intervaloSegundos = 10f;
    public Sprite sprite;

    public CentroProcesamientoParametros ObtenerParametros() => new CentroProcesamientoParametros
    {
        costoAgua = Mathf.Max(0f, costoAgua),
        costoEnergia = Mathf.Max(0f, costoEnergia),
        creditosHidricosPorCiclo = Mathf.Max(0f, creditosPorCiclo),
        intervaloSegundos = Mathf.Max(0.1f, intervaloSegundos)
    };
}
