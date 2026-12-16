using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>Presenta el estado de conexión y sincroniza el registro si se configura un endpoint.</summary>
public sealed class ManejoConexion : MonoBehaviour
{
    [SerializeField] private RegistroBD registro;
    [SerializeField] private string endpointSincronizacion;
    [SerializeField] private TMP_Text textoEstado;
    [SerializeField] private Button botonGuardarLocal;
    [SerializeField] private Button botonSincronizar;

    public bool HayConexion => Application.internetReachability != NetworkReachability.NotReachable;

    public void Configurar(RegistroBD fuente, string endpoint, TMP_Text estado)
    {
        registro = fuente;
        endpointSincronizacion = endpoint;
        textoEstado = estado;
        MostrarEstado();
    }

    public void Configurar(RegistroBD fuente, string endpoint, TMP_Text estado, Button guardar, Button sincronizar)
    {
        Configurar(fuente, endpoint, estado);
        if (botonGuardarLocal != null) botonGuardarLocal.onClick.RemoveListener(GuardarLocalmente);
        if (botonSincronizar != null) botonSincronizar.onClick.RemoveListener(IntentarSincronizar);
        botonGuardarLocal = guardar;
        botonSincronizar = sincronizar;
        if (botonGuardarLocal != null) botonGuardarLocal.onClick.AddListener(GuardarLocalmente);
        if (botonSincronizar != null) botonSincronizar.onClick.AddListener(IntentarSincronizar);
    }

    private void Awake()
    {
        if (registro == null) registro = FindFirstObjectByType<RegistroBD>();
        if (botonGuardarLocal != null) botonGuardarLocal.onClick.AddListener(GuardarLocalmente);
        if (botonSincronizar != null) botonSincronizar.onClick.AddListener(IntentarSincronizar);
    }

    private void OnDestroy()
    {
        if (botonGuardarLocal != null) botonGuardarLocal.onClick.RemoveListener(GuardarLocalmente);
        if (botonSincronizar != null) botonSincronizar.onClick.RemoveListener(IntentarSincronizar);
    }

    private void Start() => MostrarEstado();

    public void GuardarLocalmente()
    {
        if (textoEstado != null) textoEstado.text = "Sin conexión: lecturas guardadas localmente para sincronizar después.";
    }

    public void IntentarSincronizar()
    {
        if (!HayConexion || string.IsNullOrWhiteSpace(endpointSincronizacion) || registro == null)
        {
            GuardarLocalmente();
            return;
        }
        StartCoroutine(SincronizarPendientes());
    }

    private IEnumerator SincronizarPendientes()
    {
        List<LecturaEHCRegistro> pendientes = registro.ObtenerPendientes();
        if (pendientes.Count == 0)
        {
            if (textoEstado != null) textoEstado.text = "No hay lecturas pendientes.";
            yield break;
        }

        string json = JsonUtility.ToJson(new PaqueteSincronizacion { lecturas = pendientes }, false);
        using (var solicitud = new UnityWebRequest(endpointSincronizacion, UnityWebRequest.kHttpVerbPOST))
        {
            solicitud.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            solicitud.downloadHandler = new DownloadHandlerBuffer();
            solicitud.SetRequestHeader("Content-Type", "application/json");
            yield return solicitud.SendWebRequest();
            if (solicitud.result != UnityWebRequest.Result.Success)
            {
                GuardarLocalmente();
                yield break;
            }
        }

        registro.MarcarSincronizadas(pendientes.Select(x => x.id));
        if (textoEstado != null) textoEstado.text = "Lecturas sincronizadas.";
    }

    private void MostrarEstado()
    {
        if (textoEstado == null) return;
        textoEstado.text = HayConexion ? "Conexión disponible." : "Sin conexión: se puede guardar localmente.";
    }

    [System.Serializable]
    private sealed class PaqueteSincronizacion { public List<LecturaEHCRegistro> lecturas; }
}
