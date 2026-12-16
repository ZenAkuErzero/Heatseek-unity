using System.Text;
using TMPro;
using UnityEngine;

/// <summary>Explica las causas atmosféricas del estrés y acciones sugeridas.</summary>
public sealed class CausasEstresUI : MonoBehaviour
{
    [SerializeField] private AtmosphericManager clima;
    [SerializeField] private TMP_Text textoCausas;

    private void Awake()
    {
        if (clima == null) clima = FindAnyObjectByType<AtmosphericManager>();
    }

    public void Configurar(AtmosphericManager manager, TMP_Text texto)
    {
        clima = manager;
        textoCausas = texto;
    }

    private void OnEnable() => Actualizar();

    private void Start()
    {
        if (clima != null) clima.OnClimaCambiado += ManejarClimaCambiado;
        Actualizar();
    }

    private void OnDisable()
    {
        if (clima != null) clima.OnClimaCambiado -= ManejarClimaCambiado;
    }

    private void ManejarClimaCambiado(PerfilAtmosfericoData perfil) => Actualizar();

    public void Actualizar()
    {
        if (clima == null || textoCausas == null) return;
        var causas = SensorEHC.ObtenerCausas(clima.Temperatura, clima.HumedadRelativa, clima.RadiacionSolar, clima.Viento);
        var texto = new StringBuilder();
        foreach (string causa in causas) texto.Append("• ").AppendLine(causa);
        textoCausas.text = texto.ToString();
    }
}
