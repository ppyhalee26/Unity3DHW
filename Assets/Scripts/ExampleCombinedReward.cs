using UnityEngine;

// 課堂擴充範例，不加入預設九種獎勵。
[CreateAssetMenu(menuName = "Survivor/Rewards/Example Combined", fileName = "CombinedReward")]
public sealed class ExampleCombinedReward : UpgradeReward
{
    [SerializeField, Min(0f)] private float damageDelta = 1f;
    [SerializeField, Min(0f)] private float moveSpeedDelta = 0.2f;

    public override string Description =>
        $"傷害 +{damageDelta:0.##}，移動速度 +{moveSpeedDelta:0.##}";

    public override bool CanApply(PlayerUpgradeStats stats)
    {
        return base.CanApply(stats) && (damageDelta > 0f || moveSpeedDelta > 0f);
    }

    public override bool TryApply(PlayerUpgradeStats stats)
    {
        if (!CanApply(stats)) return false;
        stats.IncreaseDamage(damageDelta);
        stats.IncreaseMoveSpeed(moveSpeedDelta);
        return true;
    }
}
