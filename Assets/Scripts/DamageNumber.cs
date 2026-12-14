using DG.Tweening;
using TMPro;
using UnityEngine;

public sealed class DamageNumber : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField, Min(0.01f)] private float duration = 0.65f;
    [SerializeField, Min(0f)] private float rise = 1f;
    private Sequence animationSequence;
    private Camera viewCamera;

    public void Play(float amount)
    {
        if (label == null)
        {
            Debug.LogError("傷害數字尚未指定文字元件。", this);
            Destroy(gameObject);
            return;
        }
        viewCamera = Camera.main;
        label.text = amount.ToString("0.##");
        label.alpha = 1f;
        animationSequence = DOTween.Sequence();
        animationSequence.Join(transform.DOMoveY(transform.position.y + rise, duration));
        animationSequence.Join(DOTween.To(() => label.alpha, value => label.alpha = value, 0f, duration));
        animationSequence.OnComplete(() => Destroy(gameObject));
    }

    private void LateUpdate()
    {
        if (viewCamera != null) transform.rotation = viewCamera.transform.rotation;
    }

    private void OnDestroy() => animationSequence?.Kill();
}
