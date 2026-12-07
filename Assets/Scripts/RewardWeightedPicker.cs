using System.Collections.Generic;
using UnityEngine;

public static class RewardWeightedPicker
{
    public static int PickIndex(IReadOnlyList<UpgradeReward> candidates)
    {
        if (candidates == null) return -1;
        double total = 0;
        foreach (var reward in candidates) if (reward) total += reward.Weight;
        if (total <= 0) return -1;
        double roll = Random.value * total;
        int lastValid = -1;
        for (int i = 0; i < candidates.Count; i++)
        {
            int weight = candidates[i] ? candidates[i].Weight : 0;
            if (weight <= 0) continue;
            lastValid = i; roll -= weight;
            if (roll < 0) return i;
        }
        return lastValid;
    }
}
