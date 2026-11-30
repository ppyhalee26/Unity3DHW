using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public sealed class WeaponSlotController : MonoBehaviour
{
    [Header("Layout")]
    [SerializeField, Min(0f)]
    private float radius = 1.5f;

    [SerializeField]
    private float height = 0f;

    [SerializeField]
    private float startAngle = 0f;

    [SerializeField]
    private bool clockwise = true;

    [Header("Rotation")]
    [SerializeField]
    private bool rotateSlotsOutward = true;

    [Header("武器槽位升級")]
    [SerializeField, Tooltip("新增槽位時使用的武器 Prefab，須包含自己的投射物模板。")]
    private WeaponSlot slotPrefab;

    [SerializeField, Min(1), Tooltip("包含開場已有槽位在內的最大數量。")]
    private int maxSlots = 8;

    private readonly List<WeaponSlot> weaponSlots = new();

    public int SlotCount => weaponSlots.Count;
    public bool CanAddSlot => Application.isPlaying && isActiveAndEnabled &&
        slotPrefab != null && slotPrefab.gameObject.activeSelf && slotPrefab.enabled &&
        slotPrefab.HasValidTemplate && weaponSlots.Count < maxSlots;

    public bool TryAddSlot()
    {
        RefreshSlots();
        if (!CanAddSlot) return false;

        Instantiate(slotPrefab, transform, false);
        RefreshSlots();
        ApplyLayout();
        if (CourseGame.CourseSession.Instance) CourseGame.CourseSession.Instance.weapons = weaponSlots.ToArray();
        Debug.Log($"武器槽位增加，目前共有 {SlotCount} 個槽位。", this);
        return true;
    }

    private void Awake()
    {
        RefreshSlots();
        ApplyLayout();
    }

    private void OnEnable()
    {
        RefreshSlots();
        ApplyLayout();
    }

    private void OnTransformChildrenChanged()
    {
        RefreshSlots();
        ApplyLayout();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        RefreshSlots();
        ApplyLayout();
    }
#endif

    public void RefreshSlots()
    {
        weaponSlots.Clear();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);

            if (!child.TryGetComponent(out WeaponSlot weaponSlot))
            {
                continue;
            }

            weaponSlots.Add(weaponSlot);
        }
    }

    public void ApplyLayout()
    {
        int slotCount = weaponSlots.Count;

        if (slotCount == 0)
        {
            return;
        }

        float angleStep = 360f / slotCount;
        float direction = clockwise ? -1f : 1f;

        for (int i = 0; i < slotCount; i++)
        {
            WeaponSlot slot = weaponSlots[i];

            if (slot == null)
            {
                continue;
            }

            float angle = startAngle + angleStep * i * direction;
            float radians = angle * Mathf.Deg2Rad;

            Vector3 localPosition = new(
                Mathf.Sin(radians) * radius,
                height,
                Mathf.Cos(radians) * radius);

            slot.transform.localPosition = localPosition;

            ApplySlotRotation(slot.transform, localPosition);
        }
    }

    private void ApplySlotRotation(
        Transform slotTransform,
        Vector3 localPosition)
    {
        if (!rotateSlotsOutward)
        {
            slotTransform.localRotation = Quaternion.identity;
            return;
        }

        Vector3 outwardDirection = new(
            localPosition.x,
            0f,
            localPosition.z);

        if (outwardDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            slotTransform.localRotation = Quaternion.identity;
            return;
        }

        slotTransform.localRotation =
            Quaternion.LookRotation(outwardDirection.normalized, Vector3.up);
    }
}