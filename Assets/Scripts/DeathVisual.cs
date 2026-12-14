using DG.Tweening;
using UnityEngine;

public sealed class DeathVisual : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float duration = 0.3f;
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private string colorProperty = "_BaseColor";
    private Material material;
    private Sequence animationSequence;

    public void Play()
    {
        animationSequence = DOTween.Sequence();
        animationSequence.Join(transform.DOScale(Vector3.zero, duration).SetEase(Ease.InQuad));
        if (targetRenderer != null && targetRenderer.sharedMaterial != null &&
            targetRenderer.sharedMaterial.HasProperty(colorProperty))
        {
            material = targetRenderer.material;
            Color transparent = material.GetColor(colorProperty);
            transparent.a = 0f;
            animationSequence.Join(material.DOColor(transparent, colorProperty, duration));
        }
        animationSequence.OnComplete(() => Destroy(gameObject));
    }

    private void OnDestroy()
    {
        animationSequence?.Kill();
        if (material != null) Destroy(material);
    }
}
