using System;

namespace ProyectoHeatseek.Core
{
    public enum EstadoCentroProcesamiento
    {
        Operativo,
        SiloLleno,
        SinEnergia,
        Desmantelando
    }

    [Serializable]
    public struct CentroProcesamientoConfig
    {
        public float costoAgua;
        public float costoEnergia;
        public float creditosHidricosPorCiclo;
        public float intervaloSegundos;

        public static CentroProcesamientoConfig PorDefecto => new CentroProcesamientoConfig
        {
            costoAgua = 30f,
            costoEnergia = 15f,
            creditosHidricosPorCiclo = 5f,
            intervaloSegundos = 10f
        };
    }

    public class CentroProcesamientoManager
    {
        private CentroProcesamientoConfig _config;
        private float _tiempoAcumulado;
        private EstadoCentroProcesamiento _estadoActual;

        public CentroProcesamientoConfig Config => _config;
        public float IntervaloSegundos => Math.Max(0.1f, _config.intervaloSegundos);
        public float CreditosHidricosPorCiclo => Math.Max(0f, _config.creditosHidricosPorCiclo);
        public float TiempoAcumulado => _tiempoAcumulado;
        public float ProgresoNormalizado => Math.Min(1f, _tiempoAcumulado / IntervaloSegundos);
        public EstadoCentroProcesamiento EstadoActual => _estadoActual;
        public bool EstaDesmantelando => _estadoActual == EstadoCentroProcesamiento.Desmantelando;

        public event Action<float, float> OnProgresoCicloActualizado;
        public event Action<float> OnCreditosGenerados;
        public event Action<EstadoCentroProcesamiento> OnEstadoCambiado;
        public event Action<float, float> OnCentroDesmantelado;

        public CentroProcesamientoManager(CentroProcesamientoConfig config)
        {
            _config = config;
            if (_config.intervaloSegundos <= 0f)
            {
                _config.intervaloSegundos = 10f;
            }

            _estadoActual = EstadoCentroProcesamiento.Operativo;
            _tiempoAcumulado = 0f;
        }

        public void EstablecerEstado(EstadoCentroProcesamiento nuevoEstado)
        {
            if (_estadoActual == EstadoCentroProcesamiento.Desmantelando && nuevoEstado != EstadoCentroProcesamiento.Desmantelando)
            {
                return;
            }

            if (_estadoActual == nuevoEstado)
            {
                return;
            }

            _estadoActual = nuevoEstado;
            OnEstadoCambiado?.Invoke(_estadoActual);
        }

        public void ActualizarCiclo(float deltaTime, bool siloLleno = false, bool tieneEnergia = true)
        {
            if (deltaTime <= 0f || _estadoActual == EstadoCentroProcesamiento.Desmantelando)
            {
                return;
            }

            if (!tieneEnergia)
            {
                EstablecerEstado(EstadoCentroProcesamiento.SinEnergia);
                OnProgresoCicloActualizado?.Invoke(_tiempoAcumulado, ProgresoNormalizado);
                return;
            }

            if (siloLleno)
            {
                EstablecerEstado(EstadoCentroProcesamiento.SiloLleno);
                OnProgresoCicloActualizado?.Invoke(_tiempoAcumulado, ProgresoNormalizado);
                return;
            }

            EstablecerEstado(EstadoCentroProcesamiento.Operativo);

            _tiempoAcumulado += deltaTime;
            float intervalo = IntervaloSegundos;

            while (_tiempoAcumulado >= intervalo)
            {
                _tiempoAcumulado -= intervalo;
                OnCreditosGenerados?.Invoke(CreditosHidricosPorCiclo);
            }

            OnProgresoCicloActualizado?.Invoke(_tiempoAcumulado, ProgresoNormalizado);
        }

        public (float reembolsoAgua, float reembolsoEnergia) CalcularReembolsoMitad()
        {
            return (_config.costoAgua * 0.5f, _config.costoEnergia * 0.5f);
        }

        public void Desmantelar()
        {
            if (_estadoActual == EstadoCentroProcesamiento.Desmantelando)
            {
                return;
            }

            EstablecerEstado(EstadoCentroProcesamiento.Desmantelando);
            var reembolso = CalcularReembolsoMitad();
            OnCentroDesmantelado?.Invoke(reembolso.reembolsoAgua, reembolso.reembolsoEnergia);
        }
    }
}