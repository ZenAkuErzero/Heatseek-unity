using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Permite arrastrar el visor en pantalla y proyectarlo sobre el mapa.</summary>
public sealed class VisorMovilUI : MonoBehaviour, IBeginDragHandler, IDragHandler
{
    [SerializeField] private RectTransform areaMapa;
    [SerializeField] private RectTransform marcoVisor;
    [SerializeField] private Transform visorEnMundo;
    [SerializeField] private EstacionMovilizadaController estacion;
    [SerializeField] private Camera camaraEscena;

    private void Awake()
    {
        if (marcoVisor == null) marcoVisor = transform as RectTransform;
        if (estacion == null) estacion = FindAnyObjectByType<EstacionMovilizadaController>();
        if (camaraEscena == null) camaraEscena = Camera.main;
    }

    private void LateUpdate()
    {
        if (areaMapa == null || marcoVisor == null || visorEnMundo == null || camaraEscena == null) return;
        Vector3 pantalla = camaraEscena.WorldToScreenPoint(visorEnMundo.position);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(areaMapa, pantalla, null, out Vector2 local)) return;

        Rect mapaLocal = areaMapa.rect;
        Vector2 mitadMarco = marcoVisor.rect.size * 0.5f;
        local.x = Mathf.Clamp(local.x, mapaLocal.xMin + mitadMarco.x, mapaLocal.xMax - mitadMarco.x);
        local.y = Mathf.Clamp(local.y, mapaLocal.yMin + mitadMarco.y, mapaLocal.yMax - mitadMarco.y);
        marcoVisor.anchoredPosition = local;
    }

    public void Configurar(RectTransform mapa, RectTransform marco, Transform visor, EstacionMovilizadaController unidad, Camera camara)
    {
        areaMapa = mapa;
        marcoVisor = marco;
        visorEnMundo = visor;
        estacion = unidad;
        camaraEscena = camara;
    }

    public void OnBeginDrag(PointerEventData eventData) => OnDrag(eventData);

    public void OnDrag(PointerEventData eventData)
    {
        if (areaMapa == null || marcoVisor == null || visorEnMundo == null || camaraEscena == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(areaMapa, eventData.position,
                eventData.pressEventCamera, out Vector2 local)) return;

        Rect mapaLocal = areaMapa.rect;
        Vector2 mitadMarco = marcoVisor.rect.size * 0.5f;
        local.x = Mathf.Clamp(local.x, mapaLocal.xMin + mitadMarco.x, mapaLocal.xMax - mitadMarco.x);
        local.y = Mathf.Clamp(local.y, mapaLocal.yMin + mitadMarco.y, mapaLocal.yMax - mitadMarco.y);
        marcoVisor.anchoredPosition = local;
        Vector3 pantalla = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera,
            areaMapa.TransformPoint(local));
        Vector3 mundo = camaraEscena.ScreenToWorldPoint(new Vector3(pantalla.x, pantalla.y,
            Mathf.Abs(camaraEscena.transform.position.z - visorEnMundo.position.z)));
        visorEnMundo.position = new Vector3(mundo.x, mundo.y, visorEnMundo.position.z);
        estacion?.MoverVisorA(new Vector2(mundo.x, mundo.y));
    }
}
