using UnityEngine;

public enum PlayerUpgradeType { Health, Damage, MoveSpeed }

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerUnit))]
[RequireComponent(typeof(PlayerMovement))]
public sealed class PlayerUpgradeStats : MonoBehaviour
{
    [SerializeField, Tooltip("負責建立與排列玩家武器槽位的控制器。")]
    private WeaponSlotController weaponSlots;

    private PlayerUnit player;
    private PlayerMovement movement;

    // Retained for the November 23 API; new gameplay definitions live in reward assets.
    [SerializeField, Min(0)] private float healthDelta = 20f;
    [SerializeField, Min(0)] private float damageDelta = 2f;
    [SerializeField, Min(0)] private float moveSpeedDelta = .5f;
    public float HealthDelta => healthDelta;
    public float DamageDelta => damageDelta;
    public float MoveSpeedDelta => moveSpeedDelta;
    public bool IsAlive => player && !player.IsDead;
    public bool Apply(PlayerUpgradeType type)
    {
        if (!IsAlive) return false;
        switch(type) {
            case PlayerUpgradeType.Health: IncreaseMaxHealth(healthDelta); return true;
            case PlayerUpgradeType.Damage: IncreaseDamage(damageDelta); return true;
            case PlayerUpgradeType.MoveSpeed: IncreaseMoveSpeed(moveSpeedDelta); return true;
            default: return false;
        }
    }
    public PlayerAbilities Abilities => GetComponent<PlayerAbilities>();
    public float DamageBonus { get; private set; }
    public float RangeBonus { get; private set; }
    public float AttackIntervalMultiplier { get; private set; } = 1f;
    public float ProjectileSpeedMultiplier { get; private set; } = 1f;
    public float ProjectileLifetimeMultiplier { get; private set; } = 1f;
    public bool CanHeal => player != null && !player.IsDead && player.CurrentHealth < player.MaxHealth;
    public bool CanAddWeaponSlot => weaponSlots != null && weaponSlots.CanAddSlot;
    public bool CanIncreaseAttackSpeed => AttackIntervalMultiplier > 0.01f;

    private void Awake()
    {
        player = GetComponent<PlayerUnit>();
        movement = GetComponent<PlayerMovement>();
        if (weaponSlots == null)
        {
            weaponSlots = GetComponentInChildren<WeaponSlotController>(true);
        }
    }

    public void IncreaseMaxHealth(float delta)
    {
        player.SetMaxHealth(player.MaxHealth + delta);
        player.Heal(delta);
    }

    public void RestoreHealth(float delta) => player.Heal(delta);
    public void IncreaseDamage(float delta) => DamageBonus += delta;
    public void IncreaseMoveSpeed(float delta) => movement.SetMoveSpeed(movement.MoveSpeed + delta);
    public void IncreaseRange(float delta) => RangeBonus += delta;

    public void IncreaseAttackSpeed(float percent)
    {
        AttackIntervalMultiplier = Mathf.Max(0.01f,
            AttackIntervalMultiplier * (1f - percent / 100f));
    }

    public void IncreaseProjectileSpeed(float percent)
    {
        ProjectileSpeedMultiplier *= 1f + percent / 100f;
    }

    public void IncreaseProjectileLifetime(float percent)
    {
        ProjectileLifetimeMultiplier *= 1f + percent / 100f;
    }

    public bool TryAddWeaponSlot()
    {
        return weaponSlots != null && weaponSlots.TryAddSlot();
    }
}
