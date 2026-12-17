using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ProyectoHeatseek.Core;

/// <summary>Genera un código local de vinculación para iniciar el modo móvil.</summary>
public sealed class ModoMovilBoton : MonoBehaviour
{
    [SerializeField] private Button boton;
    [SerializeField] private TMP_Text textoCodigo;
    private RawImage imagenQR;
    private Texture2D texturaQR;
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

    public void Configurar(Button button, TMP_Text texto, RawImage destinoQR)
    {
        boton = button;
        textoCodigo = texto;
        imagenQR = destinoQR;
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
        if (textoCodigo != null) textoCodigo.text = $"Código móvil: {codigo} · escanéalo para vincular";
        MostrarCodigoQR(codigo);
        OnCodigoVinculacionGenerado?.Invoke(codigo);
    }
    private void OnDestroy()
    {
        if (texturaQR != null) Destroy(texturaQR);
    }

    private void MostrarCodigoQR(string codigo)
    {
        if (imagenQR == null)
        {
            var objeto = new GameObject("QR de vinculación", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            objeto.transform.SetParent(boton != null ? boton.transform : transform, false);
            RectTransform rect = objeto.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -12f);
            rect.sizeDelta = new Vector2(144f, 144f);
            imagenQR = objeto.GetComponent<RawImage>();
            imagenQR.raycastTarget = false;
        }
        bool[,] matriz = GeneradorQRLocal.Crear("HEATSEEK-" + codigo);
        const int modulo = 7, silencio = 4;
        int lado = (21 + silencio * 2) * modulo;
        if (texturaQR != null) Destroy(texturaQR);
        texturaQR = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
        texturaQR.filterMode = FilterMode.Point;
        var pixeles = new Color32[lado * lado];
        for (int py = 0; py < lado; py++)
        for (int px = 0; px < lado; px++)
        {
            int mx = px / modulo - silencio;
            int my = 20 - (py / modulo - silencio);
            bool negro = mx >= 0 && mx < 21 && my >= 0 && my < 21 && matriz[mx, my];
            pixeles[py * lado + px] = negro ? new Color32(18, 28, 31, 255) : Color.white;
        }
        texturaQR.SetPixels32(pixeles);
        texturaQR.Apply(false, true);
        imagenQR.texture = texturaQR;
        imagenQR.gameObject.SetActive(true);
    }
}



