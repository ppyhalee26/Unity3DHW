using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class TitleMenu : MonoBehaviour
{
    [SerializeField] string gameplayScene = "LastSignal_v02";
    public void StartGame()
    {
        if (!Application.CanStreamedLevelBeLoaded(gameplayScene)) { Debug.LogError("Gameplay scene is missing from Build Profiles.", this); return; }
        GameFlowController.StartNextRun = true; Time.timeScale = 1;
        SceneManager.LoadScene(gameplayScene);
    }
}
