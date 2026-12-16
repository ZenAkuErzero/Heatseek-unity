using UnityEngine;

namespace HeatSeek.Resources
{
    [CreateAssetMenu(menuName = "HeatSeek/Resource Settings", fileName = "ResourceSettings")]
    public sealed class ResourceSettings : ScriptableObject
    {
        public ResourceRules rules = new ResourceRules();

        private void OnValidate()
        {
            if (rules == null) rules = new ResourceRules();
            rules.waterCapacity = Mathf.Max(0f, rules.waterCapacity);
            rules.energyCapacity = Mathf.Max(0f, rules.energyCapacity);
            rules.siloCapacity = Mathf.Max(0f, rules.siloCapacity);
            rules.initialWater = Mathf.Clamp(rules.initialWater, 0f, rules.waterCapacity);
            rules.initialEnergy = Mathf.Clamp(rules.initialEnergy, 0f, rules.energyCapacity);
            rules.initialSilo = Mathf.Clamp(rules.initialSilo, 0f, rules.siloCapacity);
            rules.passiveInterval = Mathf.Max(0.1f, rules.passiveInterval);
            rules.waterPerStation = Mathf.Max(0f, rules.waterPerStation);
            rules.cyclesUntilDirty = Mathf.Max(1, rules.cyclesUntilDirty);
            rules.consumptionPerSecond = Mathf.Max(0f, rules.consumptionPerSecond);
        }
    }
}
