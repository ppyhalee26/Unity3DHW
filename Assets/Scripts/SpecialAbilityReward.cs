using UnityEngine;

[CreateAssetMenu(menuName = "Survivor/Rewards/Special Ability")]
public sealed class SpecialAbilityReward : UpgradeReward
{
    [SerializeField] private SpecialAbilityData ability;

    public override string Description => ability != null ? ability.Description : "尚未設定能力";

    public override bool CanApply(PlayerUpgradeStats stats)
    {
        return base.CanApply(stats) && stats != null && stats.Abilities != null
            && stats.Abilities.CanAcquire(ability);
    }

    public override bool TryApply(PlayerUpgradeStats stats)
    {
        return CanApply(stats) && stats.Abilities.TryAcquire(ability);
    }
}
