using System;
using System.Collections.Generic;

/// <summary>Punto 2D simple para mantener el cálculo del escáner fuera de Unity.</summary>
public readonly struct Punto2D
{
    public readonly float X;
    public readonly float Y;
    public Punto2D(float x, float y) { X = x; Y = y; }
}

public readonly struct LecturaPlantaMovil
{
    public readonly string Id;
    public readonly Punto2D Posicion;
    public readonly float Estres;
    public LecturaPlantaMovil(string id, Punto2D posicion, float estres)
    { Id = id; Posicion = posicion; Estres = estres; }
}

public sealed class FocoEstresMovil
{
    public string Id { get; }
    public Punto2D Posicion { get; }
    public float Estres { get; }
    public FocoEstresMovil(string id, Punto2D posicion, float estres)
    { Id = id; Posicion = posicion; Estres = estres; }
}

/// <summary>Encuentra plantas críticas dentro del radio del visor; no depende de Unity.</summary>
public sealed class EscanerMovil
{
    public float Radio { get; private set; }
    public float UmbralEstres { get; private set; }

    public EscanerMovil(float radio, float umbralEstres)
    {
        Configurar(radio, umbralEstres);
    }

    public void Configurar(float radio, float umbralEstres)
    {
        Radio = Math.Max(0f, radio);
        UmbralEstres = Math.Max(0f, Math.Min(1f, umbralEstres));
    }

    public List<FocoEstresMovil> RevelarFocos(Punto2D centro, IEnumerable<LecturaPlantaMovil> plantas)
    {
        var focos = new List<FocoEstresMovil>();
        if (plantas == null) return focos;
        float radioCuadrado = Radio * Radio;
        foreach (LecturaPlantaMovil planta in plantas)
        {
            float dx = planta.Posicion.X - centro.X;
            float dy = planta.Posicion.Y - centro.Y;
            float estres = Math.Max(0f, Math.Min(1f, planta.Estres));
            if (dx * dx + dy * dy <= radioCuadrado && estres >= UmbralEstres)
                focos.Add(new FocoEstresMovil(planta.Id, planta.Posicion, estres));
        }
        return focos;
    }
}
