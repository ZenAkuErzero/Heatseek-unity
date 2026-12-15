using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ReciclajeHUDController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private ReciclajeController reciclajeController;
    [SerializeField] private Button botonReciclar;
    [SerializeField] private TMP_Text textoBotonTMP;
    [SerializeField] private Text textoBotonLegacy;
    [SerializeField] private string formatoBoton = "Reciclar (+{0:0})";

    private void Awake()
    {
        if (reciclajeController == null)
        {
            reciclajeController = FindFirstObjectByType<ReciclajeController>();
        }

        if (botonReciclar != null)
        {
            botonReciclar.onClick.AddListener(OnClickReciclar);
            botonReciclar.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (reciclajeController != null)
        {
            reciclajeController.OnSeleccionReciclajeCambiada += HandleSeleccionCambiada;
        }
        RefrescarBoton();
    }

    private void OnDisable()
    {
        if (reciclajeController != null)
        {
            reciclajeController.OnSeleccionReciclajeCambiada -= HandleSeleccionCambiada;
        }
    }

    private void OnDestroy()
    {
        if (botonReciclar != null)
        {
            botonReciclar.onClick.RemoveListener(OnClickReciclar);
        }
    }

    private void OnClickReciclar()
    {
        if (reciclajeController != null)
        {
            reciclajeController.EjecutarReciclaje();
        }
    }

    private void HandleSeleccionCambiada(bool mostrarBoton, float montoReembolso)
    {
        if (botonReciclar == null) return;

        botonReciclar.gameObject.SetActive(mostrarBoton);
        if (!mostrarBoton) return;

        string etiqueta = string.Format(formatoBoton, montoReembolso);
        if (textoBotonTMP != null)
        {
            textoBotonTMP.text = etiqueta;
        }
        else if (textoBotonLegacy != null)
        {
            textoBotonLegacy.text = etiqueta;
        }
        else
        {
            TMP_Text tmp = botonReciclar.GetComponentInChildren<TMP_Text>();
            if (tmp != null)
            {
                tmp.text = etiqueta;
            }
            else
            {
                Text leg = botonReciclar.GetComponentInChildren<Text>();
                if (leg != null) leg.text = etiqueta;
            }
        }
    }

    public void RefrescarBoton()
    {
        if (reciclajeController == null)
        {
            if (botonReciclar != null) botonReciclar.gameObject.SetActive(false);
            return;
        }

        HandleSeleccionCambiada(
            reciclajeController.TieneEstacionSeleccionada,
            reciclajeController.MontoReembolsoSeleccionado
        );
    }
}