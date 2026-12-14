using DG.Tweening;
using UnityEngine;

[RequireComponent(typeof(EnemyUnit))]
public sealed class EnemyHitFeedback : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private DamageNumber damageNumberPrefab;
    [SerializeField] private DeathVisual deathVisualPrefab;
    [SerializeField] private Vector3 numberOffset = Vector3.up * 1.5f;
    [SerializeField, Min(0.01f)] private float flashDuration = 0.12f;
    [SerializeField] private string colorProperty = "_BaseColor";

    private EnemyUnit enemy;
    private Material material;
    private Color originalColor;
    private Tween flash;

    private void Awake()
    {
        enemy = GetComponent<EnemyUnit>();
        if (targetRenderer == null || targetRenderer.sharedMaterial == null || !targetRenderer.sharedMaterial.HasProperty(colorProperty))
        {
            Debug.LogWarning("請指定支援色彩屬性的敵人 Renderer。", this);
            return;
        }

        material = targetRenderer.material;
        originalColor = material.GetColor(colorProperty);
    }

    private void OnEnable() => enemy.Damaged += HandleDamage;

    private void OnDisable()
    {
        enemy.Damaged -= HandleDamage;
        ResetFlash();
    }

    private void OnDestroy()
    {
        if (material != null) Destroy(material);
    }

    private void HandleDamage(float amount, bool lethal)
    {
        if (damageNumberPrefab != null)
            Instantiate(damageNumberPrefab, transform.position + numberOffset, Quaternion.identity).Play(amount);

        if (lethal)
        {
            if (deathVisualPrefab != null)
                Instantiate(deathVisualPrefab, transform.position, transform.rotation).Play();
            return;
        }

        ResetFlash();
        if (material == null) return;
        material.SetColor(colorProperty, Color.white);
        flash = material.DOColor(originalColor, colorProperty, flashDuration);
    }

    private void ResetFlash()
    {
        flash?.Kill();
        flash = null;
        if (material != null) material.SetColor(colorProperty, originalColor);
    }
}
