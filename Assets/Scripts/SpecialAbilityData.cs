public abstract class SpecialAbilityData : UpgradeReward
{
    public abstract bool IsValid { get; }
    public abstract AbilityRuntime CreateRuntime();

    public sealed override bool CanApply(PlayerUpgradeStats stats)
    {
        return base.CanApply(stats)
            && stats.Abilities != null
            && stats.Abilities.CanAcquire(this);
    }

    public sealed override bool TryApply(PlayerUpgradeStats stats)
    {
        return CanApply(stats) && stats.Abilities.TryAcquire(this);
    }
}
