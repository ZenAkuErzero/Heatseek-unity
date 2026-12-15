using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ProyectoHeatseek.Core;

public class CentroProcesamientoHUDController : MonoBehaviour
{
    [Header("Prefab y colocación de prueba")]
    [SerializeField] private CentroProcesamientoController centroPrefab;
    [SerializeField] private Transform casillaObjetivoPrueba;
    [SerializeField] private Transform contenedorCentros;

    [Header("Botón en barra de construcción")]
    [SerializeField] private Button botonConstruirCentro;
    [SerializeField] private TMP_Text textoBotonConstruir;
    [SerializeField] private string formatoBoton = "Centro de Procesamiento\n({0:0} Agua / {1:0} Energía)";

    [Header("Indicador junto al contador de agua")]
    [SerializeField] private TMP_Text textoGeneracionPorCiclo;
    [SerializeField] private string formatoGeneracion = "+{0:0}/10s";
    [SerializeField] private TMP_Text textoCantidadCentros;
    [SerializeField] private string formatoCantidadCentros = "Centros: {0}";

    [Header("Costos mostrados (sincronizados con prefab)")]
    [SerializeField] private float costoAguaVisible = 30f;
    [SerializeField] private float costoEnergiaVisible = 15f;

    private float _temporizadorRefresco;

    private void Awake()
    {
        if (botonConstruirCentro != null)
        {
            botonConstruirCentro.onClick.AddListener(OnClickConstruirCentro);
        }
    }

    private void Start()
    {
        ActualizarTextoBoton();
        RefrescarIndicadoresHUD();
    }

    private void OnDestroy()
    {
        if (botonConstruirCentro != null)
        {
            botonConstruirCentro.onClick.RemoveListener(OnClickConstruirCentro);
        }
    }

    private void Update()
    {
        _temporizadorRefresco += Time.deltaTime;
        if (_temporizadorRefresco >= 0.25f)
        {
            _temporizadorRefresco = 0f;
            RefrescarIndicadoresHUD();
        }
    }

    public void OnClickConstruirCentro()
    {
        if (centroPrefab == null)
        {
            Debug.LogWarning("[CentroProcesamientoHUD] Falta asignar el prefab de CentroProcesamientoController.");
            return;
        }

        Vector3 posDestino = casillaObjetivoPrueba != null ? casillaObjetivoPrueba.position : Vector3.zero;
        GameObject casillaObj = casillaObjetivoPrueba != null ? casillaObjetivoPrueba.gameObject : null;

        CentroProcesamientoController instancia = Instantiate(
            centroPrefab,
            posDestino,
            Quaternion.identity,
            contenedorCentros
        );

        bool colocado = instancia.IntentarColocarEnCasilla(posDestino, casillaObj);
        if (!colocado)
        {
            Destroy(instancia.gameObject);
            return;
        }

        RefrescarIndicadoresHUD();
    }

    public void ActualizarTextoBoton()
    {
        if (textoBotonConstruir == null) return;
        textoBotonConstruir.text = string.Format(formatoBoton, costoAguaVisible, costoEnergiaVisible);
    }

    public void RefrescarIndicadoresHUD()
    {
        CentroProcesamientoController[] centros = FindObjectsByType<CentroProcesamientoController>(FindObjectsSortMode.None);

        int centrosOperativos = 0;
        float totalCreditosPorCiclo = 0f;

        foreach (CentroProcesamientoController centro in centros)
        {
            if (centro == null || !centro.isActiveAndEnabled || !centro.EstaColocado) continue;
            if (centro.EstadoActual == EstadoCentroProcesamiento.Desmantelando) continue;

            centrosOperativos++;
            if (centro.EstadoActual == EstadoCentroProcesamiento.Operativo)
            {
                totalCreditosPorCiclo += centro.CreditosHidricosPorCiclo;
            }
        }

        if (textoGeneracionPorCiclo != null)
        {
            textoGeneracionPorCiclo.text = string.Format(formatoGeneracion, totalCreditosPorCiclo);
        }

        if (textoCantidadCentros != null)
        {
            textoCantidadCentros.text = string.Format(formatoCantidadCentros, centrosOperativos);
        }
    }
}