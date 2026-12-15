using System;

namespace ProyectoHeatseek.Core
{
    public class ReciclajeManager
    {
        public float CalcularReembolso(float costoInicial)
        {
            if (costoInicial <= 0f) return 0f;
            return costoInicial * 0.5f;
        }

        public (float reembolsoAgua, float reembolsoEnergia) CalcularReembolsoDual(float costoAguaInicial, float costoEnergiaInicial)
        {
            return (CalcularReembolso(costoAguaInicial), CalcularReembolso(costoEnergiaInicial));
        }
    }
}
