using UnityEngine;

[RequireComponent(typeof(Casilla))]
[RequireComponent(typeof(Collider2D))]
public class DetectorClicCasilla : MonoBehaviour
{
    [SerializeField] private GestorDeConstruccion gestorDeConstruccion;

    private Casilla _casilla;

    private void Awake()
    {
        _casilla = GetComponent<Casilla>();

        if (gestorDeConstruccion == null)
        {
            gestorDeConstruccion = FindAnyObjectByType<GestorDeConstruccion>();
        }
    }

    private void OnMouseDown()
    {
        if (gestorDeConstruccion == null)
        {
            Debug.LogWarning("No se encontró GestorDeConstruccion en la escena.");
            return;
        }

        bool construida = gestorDeConstruccion.IntentarConstruirEnCasilla(_casilla);
        Debug.Log($"Clic en '{gameObject.name}' (Tipo: {_casilla.Tipo}, Estado: {_casilla.Estado}) -> Construida: {construida}");
    }
}