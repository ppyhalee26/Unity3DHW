using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerUnit))]
public sealed class PlayerAbilities : MonoBehaviour
{
    private readonly Dictionary<Type, AbilityRuntime> runtimes = new();
    public AbilityContext Context { get; private set; }

    private void Awake() => Context = new AbilityContext(GetComponent<PlayerUnit>());

    public bool CanAcquire(SpecialAbilityData data) => isActiveAndEnabled
        && Context != null && (!GameManager.Instance || !GameManager.Instance.IsGameOver) && !Context.Player.IsDead && data != null
        && data.IsValid && !runtimes.ContainsKey(data.GetType());

    public bool TryAcquire(SpecialAbilityData data)
    {
        if (!CanAcquire(data)) return false;
        AbilityRuntime runtime = data.CreateRuntime();
        if (runtime == null) return false;
        runtime.Activate(Context);
        runtimes.Add(data.GetType(), runtime);
        Debug.Log($"已取得特殊能力：{data.name}", this);
        return true;
    }

    public int ActiveCount => runtimes.Count;
    private GameManager gameManager;
    private void OnEnable() { if (Context != null) Context.Player.Died += OnPlayerDied; BindGameOver(); }
    private void Start() => BindGameOver();
    private void BindGameOver()
    {
        gameManager = GameManager.Instance;
        if (gameManager) { gameManager.GameOverStarted -= Clear; gameManager.GameOverStarted += Clear; }
    }
    private void OnPlayerDied(PlayerUnit player) => Clear();
    private void Update()
    {
        if (!Context.Player.IsDead && (!gameManager || !gameManager.IsGameOver) && Time.deltaTime > 0f)
            Context.PublishTick(Time.deltaTime);
    }

    public float ModifyDamage(float damage) => Context.ModifyIncomingDamage(damage);

    private void OnDisable()
    {
        if (Context != null) Context.Player.Died -= OnPlayerDied;
        if (gameManager) gameManager.GameOverStarted -= Clear;
        Clear();
    }
    private void Clear()
    {
        foreach (AbilityRuntime runtime in runtimes.Values) runtime.Deactivate();
        runtimes.Clear();
    }
}
