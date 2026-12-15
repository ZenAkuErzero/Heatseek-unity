using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProyectoHeatseek.Core
{
    [Serializable]
    public class EstacionMovilizadaConfig
    {
        public float radioEscaneo = 2.5f;
        public float umbralEstresDeteccion = 0.5f;
        public bool microaspersionAutomaticaAlDetectar = true;
        public float cooldownRafagaSegundos = 1.5f;
        public float costoAguaInicial = 25f;
        public float costoEnergiaInicial = 20f;
    }

    public class EstacionMovilizadaManager
    {
        public EstacionMovilizadaConfig Config { get; private set; }
        public bool ModoEscaneoActivo { get; private set; }
        public bool EstaDesmantelada { get; private set; }
        public Vector2 PosicionVisor { get; private set; }
        public float TemporizadorCooldown { get; private set; }

        private readonly HashSet<int> _focosDetectadosIds = new HashSet<int>();

        public event Action<bool> OnModoEscaneoCambiado;
        public event Action<Vector2> OnVisorMovido;
        public event Action<int, Vector2, float> OnFocoEstresDetectado;
        public event Action<Vector2, List<int>> OnRafagaMicroaspersionDisparada;
        public event Action OnEstacionDesmantelada;

        public EstacionMovilizadaManager(EstacionMovilizadaConfig config = null)
        {
            Config = config ?? new EstacionMovilizadaConfig();
        }

        public void Configurar(EstacionMovilizadaConfig config)
        {
            if (config != null)
            {
                Config = config;
            }
        }

        public void ActualizarTiempo(float deltaTime)
        {
            if (EstaDesmantelada) return;
            if (TemporizadorCooldown > 0f)
            {
                TemporizadorCooldown = Mathf.Max(0f, TemporizadorCooldown - deltaTime);
            }
        }

        public void EstablecerModoEscaneo(bool activo)
        {
            if (EstaDesmantelada) return;
            bool nuevoEstado = activo;
            if (ModoEscaneoActivo == nuevoEstado) return;

            ModoEscaneoActivo = nuevoEstado;
            if (!ModoEscaneoActivo)
            {
                _focosDetectadosIds.Clear();
            }

            OnModoEscaneoCambiado?.Invoke(ModoEscaneoActivo);
        }

        public void AlternarModoEscaneo()
        {
            EstablecerModoEscaneo(!ModoEscaneoActivo);
        }

        public void MoverVisorA(Vector2 nuevaPosicion)
        {
            if (EstaDesmantelada) return;
            PosicionVisor = nuevaPosicion;
            OnVisorMovido?.Invoke(PosicionVisor);
        }

        public void DesplazarVisor(Vector2 delta)
        {
            if (EstaDesmantelada) return;
            MoverVisorA(PosicionVisor + delta);
        }

        /// <summary>
        /// Evalúa un candidato escaneable dentro del área del visor.
        /// Retorna true si corresponde a un foco de estrés válido.
        /// </summary>
        public bool EvaluarCandidatoEscaneo(int idObjetivo, Vector2 posicionObjetivo, float nivelEstres)
        {
            if (EstaDesmantelada || !ModoEscaneoActivo) return false;

            float distancia = Vector2.Distance(PosicionVisor, posicionObjetivo);
            if (distancia > Config.radioEscaneo) return false;
            if (nivelEstres < Config.umbralEstresDeteccion) return false;

            bool esNuevo = _focosDetectadosIds.Add(idObjetivo);
            if (esNuevo)
            {
                OnFocoEstresDetectado?.Invoke(idObjetivo, posicionObjetivo, nivelEstres);
            }
            return true;
        }

        public void LimpiarMemoriaFocos()
        {
            _focosDetectadosIds.Clear();
        }

        public bool PuedeDispararRafaga()
        {
            return !EstaDesmantelada && TemporizadorCooldown <= 0f;
        }

        public bool IntentarDispararRafaga(Vector2 posicionObjetivo, List<int> objetivosAfectados)
        {
            if (!PuedeDispararRafaga()) return false;

            TemporizadorCooldown = Mathf.Max(0.1f, Config.cooldownRafagaSegundos);
            OnRafagaMicroaspersionDisparada?.Invoke(posicionObjetivo, objetivosAfectados);
            return true;
        }

        public void Desmantelar()
        {
            if (EstaDesmantelada) return;

            EstaDesmantelada = true;
            ModoEscaneoActivo = false;
            _focosDetectadosIds.Clear();
            OnModoEscaneoCambiado?.Invoke(false);
            OnEstacionDesmantelada?.Invoke();
        }
    }
}