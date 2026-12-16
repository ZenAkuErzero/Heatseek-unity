using System;

namespace HeatSeek.Resources
{
    /// <summary>Parámetros de la economía hídrica y del silo.</summary>
    [Serializable]
    public sealed class ResourceRules
    {
        public float initialWater = 130f;
        public float waterCapacity = 1000f;
        public float initialEnergy = 100f;
        public float energyCapacity = 1000f;
        public float initialSilo = 100f;
        public float siloCapacity = 100f;

        public float warningRatio = 0.6f;
        public float criticalRatio = 0.3f;

        public float passiveInterval = 10f;
        public float waterPerStation = 12f;
        public float dirtyLensFactor = 0.5f;
        public int cyclesUntilDirty = 3;

        public float refundRatio = 0.5f;
        public float consumptionPerSecond = 1.2f;
    }
}
