using TMPro;
using UnityEngine;

/// <summary>Muestra los créditos hídricos disponibles en la barra superior.</summary>
public sealed class IndicadorPuntosUI : MonoBehaviour
{
    [SerializeField] private GestorDeRecursos recursos;
    [SerializeField] private TMP_Text texto;
    [SerializeField] private string formato = "Ptos - {0}";

    private void Awake()
    {
        if (recursos == null) recursos = FindFirstObjectByType<GestorDeRecursos>();
        if (texto == null) texto = GetComponent<TMP_Text>();
    }

    public void Configurar(GestorDeRecursos gestor, TMP_Text etiqueta)
    {
        if (recursos != null) recursos.OnRecursosCambiados -= Actualizar;
        recursos = gestor;
        texto = etiqueta;
        if (isActiveAndEnabled && recursos != null)
        {
            recursos.OnRecursosCambiados -= Actualizar;
            recursos.OnRecursosCambiados += Actualizar;
            Actualizar(recursos.CreditosAgua, recursos.CreditosEnergia);
        }
    }

    private void OnEnable()
    {
        if (recursos != null) recursos.OnRecursosCambiados += Actualizar;
        if (recursos != null) Actualizar(recursos.CreditosAgua, recursos.CreditosEnergia);
    }

    private void OnDisable()
    {
        if (recursos != null) recursos.OnRecursosCambiados -= Actualizar;
    }

    private void Actualizar(int agua, int energia)
    {
        if (texto != null) texto.text = string.Format(formato, agua);
    }
}
