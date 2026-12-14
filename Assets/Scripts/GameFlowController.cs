using CourseGame;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// CourseSession remains the single owner of phase, timer and time scale.
[DisallowMultipleComponent, DefaultExecutionOrder(10)]
public sealed class GameFlowController : MonoBehaviour
{
    [SerializeField] GameManager gameManager;
    [SerializeField] CourseSession session;
    [SerializeField] GameObject pausePanel, resultPanel, levelUpPanel;
    [SerializeField] Text resultText;
    [SerializeField] string titleScene = "Title";
    public static bool StartNextRun { get; set; }
    public GameObject PausePanel => pausePanel;
    public GameObject ResultPanel => resultPanel;
    public Text ResultText => resultText;
    void Start()
    {
        if (!gameManager) gameManager = GameManager.Instance;
        if (!session) session = CourseSession.Instance;
        if (!session || !gameManager || !pausePanel || !resultPanel || !levelUpPanel || !resultText)
        { Debug.LogError("Game flow references are incomplete.", this); enabled = false; return; }
        DG.Tweening.DOTween.Init(false, true, DG.Tweening.LogBehaviour.ErrorsOnly);
        gameManager.GameOverStarted += ShowResult;
        if (StartNextRun) { StartNextRun = false; session.StartRun(); }
        Refresh();
        if (gameManager.IsGameOver) ShowResult();
    }
    void Update() => Refresh();
    public void Refresh()
    {
        if (!session || !pausePanel || !resultPanel) return;
        bool result = session.State == CourseSession.Phase.Defeat || session.State == CourseSession.Phase.Victory;
        pausePanel.SetActive(session.State == CourseSession.Phase.Paused && !result && !session.IsChoosingReward);
        resultPanel.SetActive(result);
        if (result)
        {
            resultText.text = $"{(session.State == CourseSession.Phase.Victory ? "撤離成功" : "演練結束")}\n\n存活時間：{SurvivalTimerUI.FormatSeconds(session.Elapsed)}\n擊殺數：{gameManager.KillCount}\n等級：{session.Level}";
            resultPanel.transform.SetAsLastSibling();
        }
    }
    public void Pause() { if (!gameManager.IsGameOver && !levelUpPanel.activeInHierarchy) session.Pause(); Refresh(); }
    public void Resume() { if (!gameManager.IsGameOver && !levelUpPanel.activeInHierarchy) session.Resume(); Refresh(); }
    void ShowResult()
    {
        if (session.State != CourseSession.Phase.Victory && session.State != CourseSession.Phase.Defeat) session.Finish(false);
        Refresh();
    }
    public void Restart()
    {
        if (session.State != CourseSession.Phase.Paused && session.State != CourseSession.Phase.Defeat && session.State != CourseSession.Phase.Victory) return;
        StartNextRun = true; session.Restart();
    }
    public void ReturnToTitle()
    {
        if (!Application.CanStreamedLevelBeLoaded(titleScene)) { Debug.LogError("Title scene is missing from Build Profiles.", this); return; }
        session.rewards.Cancel(false); StartNextRun = false; Time.timeScale = 1;
        SceneManager.LoadScene(titleScene);
    }
    void OnDestroy() { if (gameManager) gameManager.GameOverStarted -= ShowResult; }
}
