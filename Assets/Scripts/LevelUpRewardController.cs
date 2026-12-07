using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourseGame;

[DisallowMultipleComponent]
public sealed class LevelUpRewardController : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PlayerUnit player;
    [SerializeField] private PlayerUpgradeStats upgradeStats;
    [SerializeField] private CourseSession session;
    [SerializeField] private GameObject levelUpPanel;
    [SerializeField] private Button healthButton;
    [SerializeField] private Button damageButton;
    [SerializeField] private Button moveSpeedButton;
    [SerializeField] private Text pendingCountText;
    [SerializeField] UpgradeRewardCard[] choiceCards = new UpgradeRewardCard[3];
    [SerializeField] List<UpgradeReward> rewards = new();
    readonly List<UpgradeReward> candidates = new();
    readonly List<UpgradeReward> choices = new();
    readonly UnityEngine.Events.UnityAction[] listeners = new UnityEngine.Events.UnityAction[3];
    public IReadOnlyList<UpgradeReward> Choices => choices;
    public IReadOnlyList<UpgradeReward> RewardPool => rewards;
    bool choosing;
    int pendingRewards;
    bool pausedForReward;
    float previousTimeScale = 1f;
    public int PendingRewards => pendingRewards;
    public bool IsChoosing => pausedForReward;
    public GameObject Panel => levelUpPanel;

    void Start()
    {
        if (!gameManager) gameManager = GameManager.Instance;
        if (!player && gameManager) player = gameManager.Player;
        if (!upgradeStats && player) upgradeStats = player.GetComponent<PlayerUpgradeStats>();
        if (!session) session = CourseSession.Instance;
        if (!gameManager || !player || !upgradeStats || !session || !levelUpPanel || !healthButton || !damageButton || !moveSpeedButton)
        {
            Debug.LogError("Level-up reward references are incomplete.", this); enabled = false; return;
        }
        levelUpPanel.SetActive(false);
        var unique = new HashSet<UpgradeRewardCard>();
        if (choiceCards.Length != 3) { enabled=false; Debug.LogError("Configure three cards.", this); return; }
        for (int i=0; i<3; i++)
        {
            var card=choiceCards[i];
            if (!card || !card.IsConfigured || !unique.Add(card)) { enabled=false; Debug.LogError("Invalid reward card configuration.", this); return; }
            int index=i; listeners[i]=()=>Choose(index);
            card.ChoiceButton.onClick.AddListener(listeners[i]);
        }
        player.LevelChanged += HandleLevelChanged;
        gameManager.GameOverStarted += HandleGameOver;
    }
    void Update()
    {
        if (!gameManager || !session) return;
        if (gameManager.IsGameOver || player.IsDead) { HandleGameOver(); return; }
        TryOpen();
    }
    void HandleLevelChanged(int level)
    {
        if (gameManager.IsGameOver || player.IsDead) return;
        if (pendingRewards < int.MaxValue) pendingRewards++;
        UpdatePendingCount();
        TryOpen();
    }
    void TryOpen()
    {
        if (pausedForReward || pendingRewards == 0 || session.State != CourseSession.Phase.Playing) return;
        previousTimeScale = Time.timeScale;
        pausedForReward = true;
        Time.timeScale = 0;
        ShowChoices();
    }
    void ShowChoices()
    {
        candidates.Clear(); choices.Clear();
        foreach(var reward in rewards)
            if(reward && reward.Weight > 0 && reward.CanApply(upgradeStats) && !candidates.Contains(reward)) candidates.Add(reward);
        if(candidates.Count==0) { Cancel(true); return; }
        int count=Mathf.Min(3,candidates.Count);
        for(int i=0;i<count;i++)
        {
            int index=RewardWeightedPicker.PickIndex(candidates);
            choices.Add(candidates[index]); candidates.RemoveAt(index);
        }
        for(int i=0;i<3;i++)
        {
            choiceCards[i].Bind(i<count?choices[i]:null);
            choiceCards[i].gameObject.SetActive(i<count);
        }
        UpdatePendingCount();
        levelUpPanel.SetActive(true); levelUpPanel.transform.SetAsLastSibling();
    }
    public bool Choose(int index)
    {
        if(!pausedForReward || choosing || pendingRewards<=0 || gameManager.IsGameOver || player.IsDead || session.State!=CourseSession.Phase.Playing || index<0 || index>=choices.Count) return false;
        choosing=true;
        try
        {
            var reward=choices[index];
            if(!reward || !reward.TryApply(upgradeStats)) { ShowChoices(); return false; }
            session.NotifyRewardChosen(reward.Title);
            if(gameManager.IsGameOver || player.IsDead || session.State!=CourseSession.Phase.Playing) { HandleGameOver(); return true; }
            pendingRewards--;
            if(pendingRewards>0) ShowChoices(); else Cancel(true);
            return true;
        }
        finally { choosing=false; }
    }
    // Prior API selects only an asset currently offered by the random draw.
    public bool Choose(PlayerUpgradeType type)
    {
        UpgradeStat stat=type==PlayerUpgradeType.Health?UpgradeStat.MaxHealth:type==PlayerUpgradeType.Damage?UpgradeStat.Damage:UpgradeStat.MoveSpeed;
        for(int i=0;i<choices.Count;i++)
            if(choices[i] is StatUpgradeReward r && r.Stat==stat) return Choose(i);
        return false;
    }
    public void ChooseHealth()=>Choose(PlayerUpgradeType.Health);
    public void ChooseDamage()=>Choose(PlayerUpgradeType.Damage);
    public void ChooseMoveSpeed()=>Choose(PlayerUpgradeType.MoveSpeed);
    void UpdatePendingCount() { if(pendingCountText) pendingCountText.text = "剩餘升級選擇：" + pendingRewards; }
    public void Cancel(bool restoreTime)
    {
        bool wasPaused = pausedForReward;
        pendingRewards = 0; pausedForReward = false; choices.Clear(); UpdatePendingCount();
        if (levelUpPanel) levelUpPanel.SetActive(false);
        if (restoreTime && wasPaused && gameManager && !gameManager.IsGameOver) Time.timeScale = previousTimeScale;
    }
    void HandleGameOver() => Cancel(false);
    void OnDestroy()
    {
        if (player) player.LevelChanged -= HandleLevelChanged;
        if (gameManager) gameManager.GameOverStarted -= HandleGameOver;
        for(int i=0;i<Mathf.Min(3,choiceCards.Length);i++)
            if(choiceCards[i] && choiceCards[i].ChoiceButton && listeners[i]!=null) choiceCards[i].ChoiceButton.onClick.RemoveListener(listeners[i]);
        Cancel(true);
    }
}
