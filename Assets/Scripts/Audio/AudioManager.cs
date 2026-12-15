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
    }

    public void ReproducirAlertaEstres()
    {
        if (fuenteAudio == null || clipAlertaEstres == null) return;
        fuenteAudio.PlayOneShot(clipAlertaEstres);
    }
}