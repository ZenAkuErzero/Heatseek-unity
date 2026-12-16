using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Genera un código local de vinculación para iniciar el modo móvil.</summary>
public sealed class ModoMovilBoton : MonoBehaviour
{
    [SerializeField] private Button boton;
    [SerializeField] private TMP_Text textoCodigo;
    public event Action<string> OnCodigoVinculacionGenerado;

    private void Awake()
    {
        if (boton == null) boton = GetComponent<Button>();
    }

    private void OnEnable()
    {
        Conectar();
    }

    private void OnDisable()
    {
        if (boton != null) boton.onClick.RemoveListener(GenerarCodigo);
    }

    public void Configurar(Button button, TMP_Text texto)
    {
        boton = button;
        textoCodigo = texto;
        if (isActiveAndEnabled) Conectar();
    }

    private void Conectar()
    {
        if (boton != null)
        {
            boton.onClick.RemoveListener(GenerarCodigo);
            boton.onClick.AddListener(GenerarCodigo);
        }
    }

    public void GenerarCodigo()
    {
        string codigo = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        if (textoCodigo != null) textoCodigo.text = $"Vincula tu teléfono con el código {codigo}";
        OnCodigoVinculacionGenerado?.Invoke(codigo);
    }
}
