using UnityEngine;

[CreateAssetMenu(menuName = "HeatSeek/Estaciones/Cámara SBC", fileName = "CamaraSBCConfig")]
public sealed class CamaraSBCConfig : ScriptableObject
{
    [Min(0f)] public float costoAgua = 10f;
    [Min(0f)] public float costoEnergia = 10f;
    [Min(0f)] public float costoLimpieza = 3f;
    [Min(0f)] public float radioCobertura = 5f;
    [Range(10f, 180f)] public float anguloCobertura = 75f;
    [Min(0.1f)] public float radioMinimo = 1f;
    [Min(0.1f)] public float intervaloEscaneo = 1f;
    [Range(0f, 1f)] public float umbralEstresCritico = 0.7f;
    [Range(0f, 0.6f)] public float errorMaximoPorOpacidad = 0.35f;
}
