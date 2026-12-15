using UnityEngine;

public class AlertaEstresHUD : MonoBehaviour
{
    [SerializeField] private AtmosphericManager atmosphericManager;
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private GameObject indicadorAlertaUI;

    private void Awake()
    {
        if (atmosphericManager == null)
            atmosphericManager = FindAnyObjectByType<AtmosphericManager>();

        if (audioManager == null)
            audioManager = FindAnyObjectByType<AudioManager>();

        if (indicadorAlertaUI != null)
            indicadorAlertaUI.SetActive(false);
    }

    private void OnEnable()
    {
        if (atmosphericManager != null)
        {
            atmosphericManager.OnAlertaEstresActivada += MostrarAlerta;
            atmosphericManager.OnAlertaEstresDesactivada += OcultarAlerta;
        }
    }

    private void OnDisable()
    {
        if (atmosphericManager != null)
        {
            atmosphericManager.OnAlertaEstresActivada -= MostrarAlerta;
            atmosphericManager.OnAlertaEstresDesactivada -= OcultarAlerta;
        }
    }

    private void MostrarAlerta(float estres)
    {
        if (indicadorAlertaUI != null)
            indicadorAlertaUI.SetActive(true);

        if (audioManager != null)
            audioManager.ReproducirAlertaEstres();
    }

    private void OcultarAlerta()
    {
        if (indicadorAlertaUI != null)
            indicadorAlertaUI.SetActive(false);
    }
}