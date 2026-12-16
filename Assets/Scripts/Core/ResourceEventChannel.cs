using System;
using UnityEngine;

namespace HeatSeek.Resources
{
    /// <summary>Canal opcional para que HUD y efectos escuchen cambios sin depender del manager.</summary>
    [CreateAssetMenu(menuName = "HeatSeek/Resource Event Channel", fileName = "ResourceEvents")]
    public sealed class ResourceEventChannel : ScriptableObject
    {
        public event Action<float, float, float, float> OnResourcesUpdated;
        public event Action<bool, float> OnSiloCritical;
        public event Action<float, int> OnPassiveGeneration;
        public event Action<float, float> OnRefund;
        public event Action<string> OnLensDirty;
        public event Action<string, float, float> OnSpendRejected;
        public event Action<float> OnHeatDamage;
        public event Action OnDefeat;

        public void RaiseResourcesUpdated(float waterCredits, float energyCredits, float silo, float siloCapacity) =>
            OnResourcesUpdated?.Invoke(waterCredits, energyCredits, silo, siloCapacity);
        public void RaiseSiloCritical(bool critical, float ratio) => OnSiloCritical?.Invoke(critical, ratio);
        public void RaisePassiveGeneration(float waterAdded, int stations) => OnPassiveGeneration?.Invoke(waterAdded, stations);
        public void RaiseRefund(float water, float energy) => OnRefund?.Invoke(water, energy);
        public void RaiseLensDirty(string id) => OnLensDirty?.Invoke(id);
        public void RaiseSpendRejected(string reason, float missingWater, float missingEnergy) => OnSpendRejected?.Invoke(reason, missingWater, missingEnergy);
        public void RaiseHeatDamage(float amount) => OnHeatDamage?.Invoke(amount);
        public void RaiseDefeat() => OnDefeat?.Invoke();
    }
}
