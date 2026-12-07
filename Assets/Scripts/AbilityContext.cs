using System;
using UnityEngine;

public sealed class AbilityContext
{
    public PlayerUnit Player { get; }
    public event Action<float> Tick;
    public event Func<float, float> IncomingDamage;
    public event Action<Projectile, float> ProjectileSpawned;
    public event Action<EnemyUnit, float, bool> DamageDealt;

    public AbilityContext(PlayerUnit player) => Player = player;

    public void PublishTick(float deltaTime) => Tick?.Invoke(deltaTime);
    public void PublishProjectile(Projectile projectile, float speedMultiplier)
        => ProjectileSpawned?.Invoke(projectile, speedMultiplier);
    public void PublishDamageDealt(EnemyUnit enemy, float damage, bool killed)
        => DamageDealt?.Invoke(enemy, damage, killed);

    public float ModifyIncomingDamage(float damage)
    {
        if (IncomingDamage != null)
        {
            foreach (Func<float, float> modifier in IncomingDamage.GetInvocationList())
                damage = modifier(damage);
        }
        return Mathf.Max(0f, damage);
    }
}
