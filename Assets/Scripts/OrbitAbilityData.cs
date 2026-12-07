using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Survivor/Abilities/Orbit", fileName = "OrbitAbility")]
public sealed class OrbitAbilityData : SpecialAbilityData
{
    [SerializeField, Min(.1f)] float radius = 2.4f;
    [SerializeField, Min(1)] float degreesPerSecond = 180;
    [SerializeField, Min(.01f)] float projectileLifetime = 3.2f;
    [SerializeField, Min(0)] float height = .85f;
    public override string Description => $"新子彈環繞玩家，半徑 {radius:0.#}，持續 {projectileLifetime:0.#} 秒";
    public override bool IsValid => radius > 0 && degreesPerSecond > 0 && projectileLifetime > 0;
    public override AbilityRuntime CreateRuntime() => new Runtime(this);

    sealed class Runtime : AbilityRuntime
    {
        readonly OrbitAbilityData data;
        readonly Dictionary<Projectile, OrbitProjectileMovement> active = new();
        readonly List<Projectile> expired = new();
        AbilityContext context;
        float nextAngle;
        public Runtime(OrbitAbilityData data) => this.data = data;
        public override void Activate(AbilityContext value)
        {
            context = value;
            context.ProjectileSpawned += OnProjectile;
            context.Tick += Tick;
        }
        void OnProjectile(Projectile projectile, float speedMultiplier)
        {
            var movement = new OrbitProjectileMovement(context.Player.transform, data.radius, data.height, data.degreesPerSecond * speedMultiplier, nextAngle);
            nextAngle = (nextAngle + 137.5f) % 360;
            projectile.SetMovement(movement);
            // Keep the ordinary lifetime reward multiplier; replace only the base lifetime.
            var stats = context.Player.GetComponent<PlayerUpgradeStats>();
            projectile.SetLifetime(data.projectileLifetime * (stats ? stats.ProjectileLifetimeMultiplier : 1));
            active[projectile] = movement;
        }
        void Tick(float deltaTime)
        {
            expired.Clear();
            foreach (var pair in active)
                if (!pair.Key || !pair.Key.gameObject.activeInHierarchy || pair.Key.Movement != pair.Value) expired.Add(pair.Key);
            foreach (var projectile in expired) active.Remove(projectile);
        }
        public override void Deactivate()
        {
            if (context != null) { context.ProjectileSpawned -= OnProjectile; context.Tick -= Tick; }
            var pool = GameManager.Instance ? GameManager.Instance.GetProjectilePool() : null;
            foreach (var pair in active)
                if (pair.Key && pair.Key.gameObject.activeInHierarchy && pair.Key.Movement == pair.Value && pool) pool.Recycle(pair.Key);
            active.Clear(); context = null;
        }
    }
}
