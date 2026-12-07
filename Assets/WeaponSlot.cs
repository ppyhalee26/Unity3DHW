using UnityEngine;

public sealed class WeaponSlot : MonoBehaviour
{
    [Header("Projectile")]
    [SerializeField]
    private Projectile projectileTemplate;

    [SerializeField]
    private Transform firePoint;

    [SerializeField, Min(0.1f)]
    private float projectileSpeed = 10f;

    [Header("Targeting")]
    [SerializeField, Min(0f)]
    private float attackRange = 10f;

    [SerializeField]
    private string enemyTag = "Enemy";

    [Header("Attack")]
    [SerializeField, Min(0.01f)]
    private float attackInterval = 0.5f;

    private float nextAttackTime;
    private ProjectilePool projectilePool;
    private PlayerUpgradeStats playerUpgradeStats;
    private readonly Collider[] targetBuffer = new Collider[128];
    public int ShotsFired { get; private set; }
    public bool HasValidTemplate => projectileTemplate && projectileTemplate.GetComponent<Rigidbody>();
    public float EffectiveAttackInterval => Mathf.Max(.01f, attackInterval * (playerUpgradeStats ? playerUpgradeStats.AttackIntervalMultiplier : 1));
    public float EffectiveAttackRange => attackRange + (playerUpgradeStats ? playerUpgradeStats.RangeBonus : 0);
    public float EffectiveProjectileSpeed => projectileSpeed * (playerUpgradeStats ? playerUpgradeStats.ProjectileSpeedMultiplier : 1);
    public float AttackInterval => attackInterval;
    public void SetAttackInterval(float value) => attackInterval = Mathf.Max(0.01f, value);

    private void Awake()
    {
        playerUpgradeStats = GetComponentInParent<PlayerUpgradeStats>();
        if (!ValidateConfiguration())
        {
            enabled = false;
        }
    }

    private void Start()
    {
        if (!enabled)
        {
            return;
        }

        GameManager gameManager = GameManager.Instance;

        if (gameManager == null)
        {
            Debug.LogError("WeaponSlot 找不到 GameManager。", this);
            enabled = false;
            return;
        }

        projectilePool = gameManager.GetProjectilePool();

        if (projectilePool == null)
        {
            Debug.LogError("WeaponSlot 無法取得投射物池，請設定 GameManager 的 ProjectilePool。", this);
            enabled = false;
            return;
        }

        if (!projectilePool.Prepare(projectileTemplate))
        {
            Debug.LogError("WeaponSlot 無法準備投射物池。", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f || (GameManager.Instance != null && GameManager.Instance.IsGameOver))
            return;
        if (Time.time < nextAttackTime)
        {
            return;
        }

        Transform target = FindNearestTarget();

        if (target == null)
        {
            return;
        }

        Fire(target);
        nextAttackTime = Time.time + EffectiveAttackInterval;
    }

    private Transform FindNearestTarget()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, EffectiveAttackRange, targetBuffer);
        Transform nearestTarget = null;
        float nearestDistanceSqr = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collider targetCollider = targetBuffer[i];
            if (!targetCollider.CompareTag(enemyTag))
            {
                continue;
            }

            EnemyUnit unit = targetCollider.GetComponentInParent<EnemyUnit>();
            if (unit == null || unit.IsDead) continue;

            Vector3 offset = targetCollider.transform.position - transform.position;
            float distanceSqr = offset.sqrMagnitude;

            if (distanceSqr >= nearestDistanceSqr)
            {
                continue;
            }

            nearestDistanceSqr = distanceSqr;
            nearestTarget = targetCollider.transform;
        }

        return nearestTarget;
    }

    private void Fire(Transform target)
    {
        if (projectilePool == null || projectileTemplate == null)
        {
            return;
        }

        Vector3 spawnPosition = GetSpawnPosition();
        Collider targetCollider = target.GetComponent<Collider>();
        Vector3 direction = (targetCollider != null ? targetCollider.bounds.center : target.position) - spawnPosition;

        if (direction.sqrMagnitude <= Mathf.Epsilon)
        {
            return;
        }

        direction.Normalize();
        Quaternion spawnRotation = Quaternion.LookRotation(direction, Vector3.up);
        Projectile projectile = projectilePool.Spawn(projectileTemplate, spawnPosition, spawnRotation);

        if (projectile == null)
        {
            return;
        }

        projectile.SetLifetime(projectileTemplate.Lifetime * (playerUpgradeStats ? playerUpgradeStats.ProjectileLifetimeMultiplier : 1));
        projectile.SetDamage(projectileTemplate.Damage + (playerUpgradeStats != null ? playerUpgradeStats.DamageBonus : 0f));

        if (!projectile.TryGetComponent(out Rigidbody projectileRigidbody))
        {
            Debug.LogError("投射物缺少 Rigidbody。", projectile);
            projectilePool.Recycle(projectile);
            return;
        }

        projectile.SetMovement(new LinearProjectileMovement(direction * EffectiveProjectileSpeed));
        var abilities = playerUpgradeStats ? playerUpgradeStats.Abilities : null;
        if (abilities && abilities.isActiveAndEnabled)
        {
            projectile.BindOwner(abilities.Context);
            abilities.Context.PublishProjectile(projectile, playerUpgradeStats.ProjectileSpeedMultiplier);
        }
        ShotsFired++;
    }

    private Vector3 GetSpawnPosition()
    {
        if (firePoint != null)
        {
            return firePoint.position;
        }

        return projectileTemplate.transform.position;
    }

    private bool ValidateConfiguration()
    {
        if (projectileTemplate == null)
        {
            Debug.LogError("WeaponSlot 尚未設定 Projectile Template。", this);
            return false;
        }

        if (!projectileTemplate.transform.IsChildOf(transform))
        {
            Debug.LogWarning("Projectile Template 建議掛載在 WeaponSlot 物件底下。", this);
        }

        projectileTemplate.gameObject.SetActive(false);

        if (!projectileTemplate.TryGetComponent(out Rigidbody projectileRigidbody))
        {
            Debug.LogError("Projectile Template 缺少 Rigidbody。", projectileTemplate);
            return false;
        }

        return true;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
#endif
}
