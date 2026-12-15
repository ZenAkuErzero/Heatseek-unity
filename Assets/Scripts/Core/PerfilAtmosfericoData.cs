using UnityEngine;

[CreateAssetMenu(fileName = "PerfilAtmosferico", menuName = "T2D/Perfil Atmosferico Data")]
public class PerfilAtmosfericoData : ScriptableObject
{
    [Header("Variables ambientales")]
    public float temperatura = 24f;
    public float humedadRelativa = 60f;
    public float radiacionSolar = 500f;
    public float viento = 10f;

    [Header("Umbrales y tasas")]
    [Range(0f, 1f)]
    public float umbralAlertaEstres = 0.7f;
    public float velocidadCambioEstres = 0.1f;
    public float degradacionOpacidadPorSegundo = 0.05f;
    public float reduccionRadioPorSegundo = 0.15f;
}