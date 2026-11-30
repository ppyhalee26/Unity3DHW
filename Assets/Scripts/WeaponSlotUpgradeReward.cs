using UnityEngine;

[CreateAssetMenu(menuName = "Survivor/Rewards/Weapon Slot", fileName = "WeaponSlotReward")]
public sealed class WeaponSlotUpgradeReward : UpgradeReward
{
    public override string Description => "武器槽位 +1";

    public override bool CanApply(PlayerUpgradeStats stats)
    {
        return base.CanApply(stats) && stats.CanAddWeaponSlot;
    }

    public override bool TryApply(PlayerUpgradeStats stats)
    {
        return CanApply(stats) && stats.TryAddWeaponSlot();
    }
}
