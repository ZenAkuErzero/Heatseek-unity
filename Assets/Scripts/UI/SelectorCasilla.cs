using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>Expone la casilla elegida por el controlador de reciclaje para el menú de estaciones.</summary>
public sealed class SelectorCasilla : MonoBehaviour
{
    [SerializeField] private ReciclajeController selectorEscena;
    public Casilla CasillaActual { get; private set; }
    public event Action<Casilla> OnCasillaCambiada;

    private void Awake()
    {
        if (selectorEscena == null) selectorEscena = FindFirstObjectByType<ReciclajeController>();
    }

    private void OnEnable()
    {
        if (selectorEscena != null) selectorEscena.OnSeleccionReciclajeCambiada += ActualizarDesdeEscena;
        ActualizarDesdeEscena(false, 0f);
    }

    private void OnDisable()
    {
        if (selectorEscena != null) selectorEscena.OnSeleccionReciclajeCambiada -= ActualizarDesdeEscena;
    }

    private void Update()
    {
        // La selección debe poder apuntar a suelo libre para iniciar una construcción.
        Vector2 posicion = Vector2.zero;
        bool clic = false;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            posicion = Mouse.current.position.ReadValue();
            clic = true;
        }
        else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            posicion = Touchscreen.current.primaryTouch.position.ReadValue();
            clic = true;
        }
        if (!clic || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())) return;
        Camera camara = Camera.main;
        if (camara == null) return;
        Vector3 mundo = camara.ScreenToWorldPoint(new Vector3(posicion.x, posicion.y,
            Mathf.Abs(camara.transform.position.z)));
        Collider2D hit = Physics2D.OverlapPoint(new Vector2(mundo.x, mundo.y));
        Casilla nueva = hit != null ? hit.GetComponent<Casilla>() ?? hit.GetComponentInParent<Casilla>() : null;
        if (nueva == CasillaActual) return;
        CasillaActual = nueva;
        OnCasillaCambiada?.Invoke(CasillaActual);
    }

    private void ActualizarDesdeEscena(bool tieneSeleccion, float reembolso)
    {
        GameObject objeto = selectorEscena != null ? selectorEscena.CasillaSeleccionada : null;
        Casilla nueva = objeto != null ? objeto.GetComponent<Casilla>() : null;
        if (nueva == CasillaActual) return;
        CasillaActual = nueva;
        OnCasillaCambiada?.Invoke(CasillaActual);
    }
}
