using System;
using System.Collections.Generic;

namespace HeatSeek.Resources
{
    public enum SpendResult { Ok, Insufficient, InvalidAmount, GameOver }

    public sealed class PassiveTick
    {
        public float WaterAdded;
        public int Cycles;
        public readonly List<string> NewlyDirty = new List<string>();
    }

    /// <summary>Modelo puro de agua, energía, silo y producción de estaciones.</summary>
    public sealed class ResourceModel
    {
        private sealed class Station { public int Cycles; public bool Dirty; }
        private readonly Dictionary<string, Station> _stations = new Dictionary<string, Station>();
        private float _clock;

        public ResourceRules Rules { get; }
        public float Water { get; private set; }
        public float Energy { get; private set; }
        public float Silo { get; private set; }
        public bool IsDefeated { get; private set; }
        public int StationCount => _stations.Count;
        public float SiloRatio => Rules.siloCapacity > 0f ? Clamp01(Silo / Rules.siloCapacity) : 0f;
        public bool IsCritical => !IsDefeated && SiloRatio < Clamp01(Rules.criticalRatio);
        public float SecondsToNextCycle => Rules.passiveInterval > 0f ? Math.Max(0f, Rules.passiveInterval - _clock) : 0f;

        public ResourceModel(ResourceRules rules)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            SanitizeRules();
            Reset();
        }

        public void Reset()
        {
            Water = Clamp(Rules.initialWater, 0f, Rules.waterCapacity);
            Energy = Clamp(Rules.initialEnergy, 0f, Rules.energyCapacity);
            Silo = Clamp(Rules.initialSilo, 0f, Rules.siloCapacity);
            _stations.Clear();
            _clock = 0f;
            IsDefeated = Silo <= 0f;
        }

        public void ConfigureBalances(float water, float energy, float silo)
        {
            Water = Clamp(water, 0f, Rules.waterCapacity);
            Energy = Clamp(energy, 0f, Rules.energyCapacity);
            Silo = Clamp(silo, 0f, Rules.siloCapacity);
            IsDefeated = Silo <= 0f;
        }

        public bool CanAfford(float water, float energy) =>
            !IsDefeated && IsFiniteNonNegative(water) && IsFiniteNonNegative(energy) && Water >= water && Energy >= energy;

        public SpendResult Spend(float water, float energy, out float missingWater, out float missingEnergy)
        {
            missingWater = 0f;
            missingEnergy = 0f;
            if (!IsFiniteNonNegative(water) || !IsFiniteNonNegative(energy)) return SpendResult.InvalidAmount;
            if (IsDefeated) return SpendResult.GameOver;
            if (!CanAfford(water, energy))
            {
                missingWater = Math.Max(0f, water - Water);
                missingEnergy = Math.Max(0f, energy - Energy);
                return SpendResult.Insufficient;
            }

            Water -= water;
            Energy -= energy;
            return SpendResult.Ok;
        }

        public float AddWater(float amount)
        {
            if (amount <= 0f || IsDefeated || float.IsNaN(amount) || float.IsInfinity(amount)) return 0f;
            float before = Water;
            Water = Math.Min(Rules.waterCapacity, Water + amount);
            return Water - before;
        }

        public float AddEnergy(float amount)
        {
            if (amount <= 0f || IsDefeated || float.IsNaN(amount) || float.IsInfinity(amount)) return 0f;
            float before = Energy;
            Energy = Math.Min(Rules.energyCapacity, Energy + amount);
            return Energy - before;
        }

        public (float water, float energy) RefundFor(float costWater, float costEnergy)
        {
            // Regla global del juego: el reciclaje reembolsa siempre la mitad exacta.
            const float ratio = 0.5f;
            return (Math.Max(0f, costWater) * ratio, Math.Max(0f, costEnergy) * ratio);
        }

        public (float water, float energy) ApplyRefund(float costWater, float costEnergy)
        {
            var refund = RefundFor(costWater, costEnergy);
            return (AddWater(refund.water), AddEnergy(refund.energy));
        }

        public void Drain(float amount)
        {
            if (amount <= 0f || IsDefeated || float.IsNaN(amount) || float.IsInfinity(amount)) return;
            Silo = Math.Max(0f, Silo - amount);
            if (Silo <= 0f) IsDefeated = true;
        }

        public bool RegisterStation(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || _stations.ContainsKey(id)) return false;
            _stations.Add(id, new Station());
            return true;
        }

        public bool UnregisterStation(string id) => !string.IsNullOrWhiteSpace(id) && _stations.Remove(id);

        public bool CleanLens(string id)
        {
            if (!_stations.TryGetValue(id, out Station station)) return false;
            station.Cycles = 0;
            station.Dirty = false;
            return true;
        }

        public bool IsDirty(string id) => _stations.TryGetValue(id, out Station station) && station.Dirty;

        public float StationOutput(string id) => _stations.TryGetValue(id, out Station station) ? Output(station) : 0f;

        public float OutputPerCycle()
        {
            float total = 0f;
            foreach (Station station in _stations.Values) total += Output(station);
            return total;
        }

        public PassiveTick TickPassive(float deltaTime)
        {
            var result = new PassiveTick();
            if (IsDefeated || deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || Rules.passiveInterval <= 0f)
                return result;

            _clock += deltaTime;
            while (_clock >= Rules.passiveInterval)
            {
                _clock -= Rules.passiveInterval;
                result.Cycles++;
                float produced = 0f;
                foreach (KeyValuePair<string, Station> pair in _stations)
                {
                    produced += Output(pair.Value);
                    pair.Value.Cycles++;
                    if (!pair.Value.Dirty && pair.Value.Cycles >= Rules.cyclesUntilDirty)
                    {
                        pair.Value.Dirty = true;
                        result.NewlyDirty.Add(pair.Key);
                    }
                }
                result.WaterAdded += AddWater(produced);
            }
            return result;
        }

        private float Output(Station station) => Rules.waterPerStation * (station.Dirty ? Rules.dirtyLensFactor : 1f);

        private void SanitizeRules()
        {
            Rules.waterCapacity = Math.Max(0f, FiniteOrZero(Rules.waterCapacity));
            Rules.energyCapacity = Math.Max(0f, FiniteOrZero(Rules.energyCapacity));
            Rules.siloCapacity = Math.Max(0f, FiniteOrZero(Rules.siloCapacity));
            Rules.initialWater = Clamp(FiniteOrZero(Rules.initialWater), 0f, Rules.waterCapacity);
            Rules.initialEnergy = Clamp(FiniteOrZero(Rules.initialEnergy), 0f, Rules.energyCapacity);
            Rules.initialSilo = Clamp(FiniteOrZero(Rules.initialSilo), 0f, Rules.siloCapacity);
            Rules.passiveInterval = Math.Max(0.1f, FiniteOrZero(Rules.passiveInterval));
            Rules.waterPerStation = Math.Max(0f, FiniteOrZero(Rules.waterPerStation));
            Rules.dirtyLensFactor = Clamp01(Rules.dirtyLensFactor);
            Rules.cyclesUntilDirty = Math.Max(1, Rules.cyclesUntilDirty);
            Rules.refundRatio = 0.5f;
            Rules.criticalRatio = Clamp01(Rules.criticalRatio);
            Rules.warningRatio = Clamp01(Rules.warningRatio);
            Rules.consumptionPerSecond = Math.Max(0f, FiniteOrZero(Rules.consumptionPerSecond));
        }

        private static bool IsFiniteNonNegative(float value) => value >= 0f && !float.IsNaN(value) && !float.IsInfinity(value);
        private static float FiniteOrZero(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        private static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
        private static float Clamp01(float value) => Clamp(FiniteOrZero(value), 0f, 1f);
    }
}
