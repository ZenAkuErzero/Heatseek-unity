using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

[Serializable]
public sealed class LecturaEHCRegistro
{
    public string id;
    public string casilla;
    public string planta;
    public float ehc;
    public long utcTicks;
    public bool sincronizada;
}

[Serializable]
internal sealed class ArchivoLecturasEHC
{
    public List<LecturaEHCRegistro> lecturas = new List<LecturaEHCRegistro>();
    public List<EventoSistemaEHC> eventos = new List<EventoSistemaEHC>();
}

[Serializable]
public sealed class EventoSistemaEHC
{
    public string id;
    public string tipo;
    public string detalle;
    public string casilla;
    public float valor;
    public long utcTicks;
}

/// <summary>Registro local durable; permite operar sin conexión y encolar lecturas para sincronizar.</summary>
public sealed class RegistroBD : MonoBehaviour
{
    [SerializeField] private string nombreArchivo = "heatseek_registro_ehc.json";
    private readonly List<LecturaEHCRegistro> _lecturas = new List<LecturaEHCRegistro>();
    private readonly List<EventoSistemaEHC> _eventos = new List<EventoSistemaEHC>();
    private string RutaArchivo => Path.Combine(Application.persistentDataPath, nombreArchivo);

    private void Awake() => Cargar();

    public LecturaEHCRegistro RegistrarLectura(string casilla, string planta, float ehc)
    {
        var registro = new LecturaEHCRegistro
        {
            id = Guid.NewGuid().ToString("N"),
            casilla = casilla ?? string.Empty,
            planta = planta ?? string.Empty,
            ehc = Mathf.Clamp01(ehc),
            utcTicks = DateTime.UtcNow.Ticks,
            sincronizada = false
        };
        _lecturas.Add(registro);
        RecortarAntiguas();
        Guardar();
        return registro;
    }

    public List<LecturaEHCRegistro> ObtenerUltimas24Horas(string casilla)
    {
        long limite = DateTime.UtcNow.AddHours(-24).Ticks;
        return _lecturas.Where(x => x.casilla == (casilla ?? string.Empty) && x.utcTicks >= limite)
            .OrderBy(x => x.utcTicks).ToList();
    }

    public List<LecturaEHCRegistro> ObtenerPendientes() => _lecturas.Where(x => !x.sincronizada).ToList();

    public void RegistrarVinculacionMovil(string codigo) => RegistrarEvento("Vinculación móvil", codigo, string.Empty, 0f);

    public void RegistrarAlerta(string casilla, float ehc) => RegistrarEvento("Alerta EHC crítica", "Umbral crítico superado", casilla, Mathf.Clamp01(ehc));

    public IReadOnlyList<EventoSistemaEHC> ObtenerEventos() => _eventos.AsReadOnly();

    private void RegistrarEvento(string tipo, string detalle, string casilla, float valor)
    {
        _eventos.Add(new EventoSistemaEHC { id = Guid.NewGuid().ToString("N"), tipo = tipo, detalle = detalle ?? string.Empty,
            casilla = casilla ?? string.Empty, valor = valor, utcTicks = DateTime.UtcNow.Ticks });
        Guardar();
    }

    public void MarcarSincronizadas(IEnumerable<string> ids)
    {
        if (ids == null) return;
        var conjunto = new HashSet<string>(ids);
        foreach (LecturaEHCRegistro lectura in _lecturas)
            if (conjunto.Contains(lectura.id)) lectura.sincronizada = true;
        Guardar();
    }

    private void Cargar()
    {
        try
        {
            if (!File.Exists(RutaArchivo)) return;
            ArchivoLecturasEHC archivo = JsonUtility.FromJson<ArchivoLecturasEHC>(File.ReadAllText(RutaArchivo));
            if (archivo?.lecturas != null) _lecturas.AddRange(archivo.lecturas);
            if (archivo?.eventos != null) _eventos.AddRange(archivo.eventos);
            RecortarAntiguas();
        }
        catch (Exception error)
        {
            Debug.LogWarning($"No se pudo leer el registro local EHC: {error.Message}", this);
        }
    }

    private void Guardar()
    {
        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
        File.WriteAllText(RutaArchivo, JsonUtility.ToJson(new ArchivoLecturasEHC { lecturas = _lecturas, eventos = _eventos }, true));
        }
        catch (Exception error)
        {
            Debug.LogError($"No se pudo guardar el registro local EHC: {error.Message}", this);
        }
    }

    private void RecortarAntiguas()
    {
        long limite = DateTime.UtcNow.AddDays(-7).Ticks;
        _lecturas.RemoveAll(x => x == null || x.utcTicks < limite);
    }
}
