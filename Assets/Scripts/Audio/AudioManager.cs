using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    [SerializeField] private AudioSource fuenteAudio;
    [SerializeField] private AudioClip clipAlertaEstres;

    private void Awake()
    {
        if (fuenteAudio == null)
            fuenteAudio = GetComponent<AudioSource>();
        fuenteAudio.spatialBlend = 0f;
        if (clipAlertaEstres == null) clipAlertaEstres = CrearTonoDeAlerta();
    }

    public void ReproducirAlertaEstres()
    {
        if (fuenteAudio == null || clipAlertaEstres == null) return;
        fuenteAudio.PlayOneShot(clipAlertaEstres);
    }
    private AudioClip CrearTonoDeAlerta()
    {
        const int frecuenciaMuestreo = 22050;
        const float duracion = 0.28f;
        int muestras = Mathf.CeilToInt(frecuenciaMuestreo * duracion);
        var datos = new float[muestras];
        for (int i = 0; i < muestras; i++)
        {
            float t = (float)i / frecuenciaMuestreo;
            float envolvente = Mathf.Clamp01(Mathf.Min(t * 18f, (duracion - t) * 10f));
            datos[i] = Mathf.Sin(2f * Mathf.PI * 880f * t) * envolvente * 0.22f;
        }
        AudioClip clip = AudioClip.Create("Alerta de estrés Heatseek", muestras, 1, frecuenciaMuestreo, false);
        clip.SetData(datos, 0);
        return clip;
    }
}

