using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

/// <summary>Reutiliza sistemas de partículas para que las ráfagas no creen objetos cada vez.</summary>
[AutoStaticsCleanup]
public sealed partial class PoolParticulasAgua : MonoBehaviour
{
    public static PoolParticulasAgua Instancia { get; private set; }
    private static Material _materialParticulas;
    [SerializeField] private ParticleSystem prefabParticulas;
    [SerializeField, Min(1)] private int cantidadInicial = 4;
    [SerializeField] private bool ampliarSiHaceFalta = true;

    private readonly Queue<ParticleSystem> _disponibles = new Queue<ParticleSystem>();
    private readonly List<ParticleSystem> _enUso = new List<ParticleSystem>();

    private void Awake()
    {
        if (Instancia == null) Instancia = this;
        for (int i = 0; i < Mathf.Max(1, cantidadInicial); i++) CrearParticula();
    }

    public static PoolParticulasAgua ObtenerInstancia()
    {
        if (Instancia != null) return Instancia;
        var objeto = new GameObject("Pool Partículas de Agua");
        return objeto.AddComponent<PoolParticulasAgua>();
    }

    public bool ReproducirEn(Vector3 posicion)
    {
        ParticleSystem particulas = _disponibles.Count > 0 ? _disponibles.Dequeue() : null;
        if (particulas == null && ampliarSiHaceFalta) particulas = CrearParticula();
        if (particulas == null) return false;

        particulas.transform.position = posicion;
        particulas.gameObject.SetActive(true);
        particulas.Clear(true);
        particulas.Play(true);
        _enUso.Add(particulas);
        return true;
    }

    private void Update()
    {
        for (int i = _enUso.Count - 1; i >= 0; i--)
        {
            ParticleSystem particulas = _enUso[i];
            if (particulas != null && particulas.IsAlive(true)) continue;
            if (particulas != null)
            {
                particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particulas.gameObject.SetActive(false);
                _disponibles.Enqueue(particulas);
            }
            _enUso.RemoveAt(i);
        }
    }

    private ParticleSystem CrearParticula()
    {
        ParticleSystem particulas;
        if (prefabParticulas != null) particulas = Instantiate(prefabParticulas, transform);
        else particulas = CrearParticulaPredeterminada();
        if (particulas == null) return null;
        particulas.gameObject.SetActive(false);
        _disponibles.Enqueue(particulas);
        return particulas;
    }

    private ParticleSystem CrearParticulaPredeterminada()
    {
        var objeto = new GameObject("Ráfaga de agua");
        objeto.transform.SetParent(transform, false);
        ParticleSystem sistema = objeto.AddComponent<ParticleSystem>();
        sistema.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = sistema.main;
        main.playOnAwake = false;
        main.duration = 0.35f;
        main.loop = false;
        main.startLifetime = 0.45f;
        main.startSpeed = 1.4f;
        main.startSize = 0.08f;
        main.startColor = new Color(0.55f, 0.85f, 1f, 0.9f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = sistema.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 10, 14) });
        var shape = sistema.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.12f;
        var renderer = sistema.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
        if (shader != null)
        {
            if (_materialParticulas == null) _materialParticulas = new Material(shader);
            renderer.sharedMaterial = _materialParticulas;
        }
        return sistema;
    }
}
