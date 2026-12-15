using UnityEngine;

[CreateAssetMenu(fileName = "NuevaEstructura", menuName = "T2D/Estructura Data")]
public class EstructuraData : ScriptableObject
{
    public string nombreEstructura;
    public int costoAgua;
    public int costoEnergia;
    public GameObject prefab;

    public int ReembolsoAgua => Mathf.FloorToInt(costoAgua * 0.5f);
    public int ReembolsoEnergia => Mathf.FloorToInt(costoEnergia * 0.5f);
}