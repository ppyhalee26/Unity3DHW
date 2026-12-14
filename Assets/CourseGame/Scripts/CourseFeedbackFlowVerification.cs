#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CourseGame
{
    public sealed class CourseFeedbackFlowVerification : MonoBehaviour
    {
        const string Path = "CourseGameVerification/FeedbackFlow1214-results.txt";
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        int passed, failed;
        void Check(bool ok, string name) { if (ok) passed++; else failed++; File.AppendAllText(Path, (ok ? "PASS " : "FAIL ") + name + "\n"); }
        static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Flags).GetValue(target);
        static void Click(GameObject panel, string path) => panel.transform.Find(path).GetComponent<Button>().onClick.Invoke();
        static DamageNumber[] Numbers() => FindObjectsByType<DamageNumber>(FindObjectsInactive.Exclude);
        static DeathVisual[] Deaths() => FindObjectsByType<DeathVisual>(FindObjectsInactive.Exclude);
        static bool Near(Color a, Color b) => Vector4.Distance(a, b) < .002f;
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            File.WriteAllText(Path, "December 14 combat feedback and complete game-flow verification\n" + DateTime.Now.ToString("s") + "\n");
            yield return null;
            var s = CourseSession.Instance; var gm = GameManager.Instance; s.VerificationRun = true;
            var flow = s.flow;
            Check(flow && flow.enabled && !flow.PausePanel.activeSelf && !flow.ResultPanel.activeSelf, "Native flow controller starts with hidden pause and result panels");
            Check(SceneUtility.GetScenePathByBuildIndex(0).EndsWith("/Title.unity") && Application.CanStreamedLevelBeLoaded("Title") && Application.CanStreamedLevelBeLoaded("LastSignal_v02"), "Build Profiles starts with Title and includes the existing gameplay scene");
            float tweenProbe = 0; var probeTween = DOTween.To(() => tweenProbe, value => tweenProbe = value, 1f, .1f);
            Check(probeTween.IsActive(), "Official DOTween core creates an active tween successfully"); probeTween.Kill();
            s.StartRun(); s.spawner.enabled = false; foreach (var w in s.weapons) w.enabled = false;
            var pool = gm.GetEnemyPool(); var enemy = pool.Spawn(new Vector3(1, .05f, 3));
            enemy.GetComponent<EnemyMovement>().enabled = false; var unit = enemy.GetComponent<EnemyUnit>();
            var feedback = enemy.GetComponent<EnemyHitFeedback>(); var material = Get<Material>(feedback, "material");
            Color original = material.GetColor("_BaseColor");
            Check(feedback && Get<DamageNumber>(feedback, "damageNumberPrefab") && Get<DeathVisual>(feedback, "deathVisualPrefab"), "Pooled enemy is wired to real renderer, TMP damage-number and death-visual prefabs");
            var order = new List<string>(); float observed = 0; bool lethal = false;
            Action<float, bool> damageEvent = (amount, dead) => { order.Add("damage"); observed = amount; lethal = dead; };
            Action<EnemyUnit> deathEvent = _ => order.Add("death"); unit.Damaged += damageEvent; unit.Died += deathEvent;
            float hp = unit.CurrentHealth; int beforeNumbers = Numbers().Length, beforeDeaths = Deaths().Length;
            float actual = unit.TakeDamage(5);
            Check(actual == 5 && observed == 5 && !lethal && unit.CurrentHealth == hp - 5, "Nonlethal feedback reports the actual health loss");
            Check(Near(material.GetColor("_BaseColor"), Color.white), "Nonlethal hit immediately flashes the instance material white");
            Check(Numbers().Length == beforeNumbers + 1 && Deaths().Length == beforeDeaths, "Nonlethal hit creates one number and no death clone");
            var number = Numbers().Single(n => Get<TMP_Text>(n, "label").text == "5"); var label = Get<TMP_Text>(number, "label");
            float startY = number.transform.position.y;
            yield return new WaitForSeconds(.05f);
            Check(number && number.transform.position.y > startY && label.alpha < 1 && label.alpha > 0, "Damage number rises and fades using DOTween");
            Check(Quaternion.Angle(number.transform.rotation, Camera.main.transform.rotation) < .1f, "World-space number faces the active camera");
            unit.TakeDamage(4); Check(Near(material.GetColor("_BaseColor"), Color.white), "A repeated hit restarts the flash without stacking old tweens");
            yield return new WaitForSeconds(.16f);
            Check(Near(material.GetColor("_BaseColor"), original), "Flash returns exactly to its original color");
            hp = unit.CurrentHealth; beforeNumbers = Numbers().Length; unit.TakeDamage(0); unit.TakeDamage(-5);
            Check(unit.CurrentHealth == hp && Numbers().Length == beforeNumbers, "Zero and negative damage create no feedback");
            unit.TakeDamage(1); enemy.ReturnToPool();
            Check(Near(material.GetColor("_BaseColor"), original) && gm.KillCount == 0 && s.player.CurrentExperience == 0, "Pool recycle cancels flash and restores color without awarding a kill or EXP");
            unit.Damaged -= damageEvent; unit.Died -= deathEvent;
            bool resets = true;
            for (int i = 0; i < 60; i++)
            {
                var member = pool.Spawn(new Vector3(4, .05f, 2)); var f = member.GetComponent<EnemyHitFeedback>(); var m = Get<Material>(f, "material");
                Color color = Get<Color>(f, "originalColor"); resets &= Near(m.GetColor("_BaseColor"), color);
                member.GetComponent<EnemyUnit>().TakeDamage(1); member.ReturnToPool(); resets &= Near(m.GetColor("_BaseColor"), color);
            }
            Check(resets, "Sixty pooled enemy reuses retain original color and cancel hit tweens");
            yield return new WaitForSeconds(.75f);
            Check(Numbers().Length == 0, "Completed damage-number tweens destroy their temporary objects");
            enemy = pool.Spawn(new Vector3(1, .05f, 3)); enemy.GetComponent<EnemyMovement>().enabled = false; unit = enemy.GetComponent<EnemyUnit>();
            gm.RegisterEnemy(unit); order.Clear(); unit.Damaged += damageEvent; unit.Died += deathEvent;
            float remaining = unit.CurrentHealth; int kills = gm.KillCount, exp = s.player.CurrentExperience;
            unit.TakeDamage(99999);
            Check(observed == remaining && lethal && order.SequenceEqual(new[] { "damage", "death" }), "Lethal damage reports capped remaining HP before the death event");
            Check(enemy.IsAvailable && !enemy.gameObject.activeSelf && Deaths().Length == 1, "Enemy returns immediately to pool while an independent death visual remains active");
            Check(gm.KillCount == kills + 1 && s.Kills == gm.KillCount && s.player.CurrentExperience == exp + 1, "One authoritative kill count and one EXP reward are preserved");
            Check(Numbers().Any(n => Get<TMP_Text>(n, "label").text == remaining.ToString("0.##")), "Lethal floating number displays actual damage rather than overkill input");
            var death = Deaths().Single();
            Check(!death.GetComponentInChildren<EnemyUnit>() && death.GetComponentsInChildren<Collider>().Length == 0 && death.GetComponentsInChildren<Rigidbody>().Length == 0, "Death substitute contains no AI, combat unit, collision or physics body");
            var deathRenderer = Get<Renderer>(death, "targetRenderer");
            Check(deathRenderer.sharedMaterial.GetFloat("_Surface") == 1, "Optional death fade uses a transparent URP material");
            Vector3 initialScale = death.transform.localScale;
            yield return new WaitForSeconds(.07f);
            Check(death && death.transform.localScale.sqrMagnitude < initialScale.sqrMagnitude && Get<Material>(death, "material").GetColor("_BaseColor").a < 1, "Death clone shrinks and fades independently of the recycled enemy");
            ScreenCapture.CaptureScreenshot("CourseGameVerification/Feedback-preview-1214.png");
            yield return new WaitForEndOfFrame();
            flow.Pause(); yield return null; float elapsed = s.Elapsed; var frozenScale = death.transform.localScale; float alpha = Get<TMP_Text>(Numbers().First(), "label").alpha;
            yield return new WaitForSecondsRealtime(.12f);
            Check(s.State == CourseSession.Phase.Paused && flow.PausePanel.activeSelf && Time.timeScale == 0 && s.Elapsed == elapsed, "Native pause freezes the shared survival timer and battle phase");
            Check(death && death.transform.localScale == frozenScale && Get<TMP_Text>(Numbers().First(), "label").alpha == alpha, "Combat feedback tweens freeze during pause");
            Click(flow.PausePanel, "PauseCard/Resume"); yield return new WaitForSeconds(.8f);
            Check(s.State == CourseSession.Phase.Playing && !flow.PausePanel.activeSelf && Deaths().Length == 0 && Numbers().Length == 0, "Native Resume continues battle and temporary feedback completes cleanup");
            unit.Damaged -= damageEvent; unit.Died -= deathEvent;
            unit.TakeDamage(10); Check(gm.KillCount == kills + 1, "Repeated damage on an already dead enemy cannot award another kill");
            Time.timeScale = .5f; flow.Pause(); flow.Resume(); Check(Time.timeScale == .5f, "Native pause/resume preserves a non-default time scale"); Time.timeScale = 1;
            s.player.AddExperience(s.player.RequiredExperience - s.player.CurrentExperience); flow.Pause(); flow.Resume(); yield return null;
            Check(s.rewards.IsChoosing && Time.timeScale == 0 && !flow.PausePanel.activeSelf, "Native flow cannot bypass upgrade selection or overlap its pause panel");
            s.rewards.Choose(0); Check(Time.timeScale == 1, "Upgrade completion restores battle with native flow installed");
            float finalTime = s.Elapsed; int finalKills = gm.KillCount;
            s.player.TakeDamage(99999); yield return null;
            Check(s.State == CourseSession.Phase.Defeat && flow.ResultPanel.activeSelf && !flow.PausePanel.activeSelf && Time.timeScale == 0, "Death prioritizes native results over manual pause and upgrades");
            Check(flow.ResultText.text.Contains(SurvivalTimerUI.FormatSeconds(finalTime)) && flow.ResultText.text.Contains(finalKills.ToString()), "Native result text reports the shared survival time and authoritative kill count");
            flow.Resume(); yield return new WaitForSecondsRealtime(.08f);
            Check(s.Elapsed == finalTime && Time.timeScale == 0 && flow.ResultPanel.activeSelf, "Result time remains frozen and cannot be resumed");
            ScreenCapture.CaptureScreenshot("CourseGameVerification/Result-preview-1214.png"); yield return new WaitForEndOfFrame();
            Click(flow.ResultPanel, "ResultCard/Restart");
            yield return new WaitUntil(() => CourseSession.Instance && CourseSession.Instance != s && CourseSession.Instance.State == CourseSession.Phase.Playing);
            s = CourseSession.Instance; s.VerificationRun = true; s.spawner.enabled = false; flow = s.flow; gm = GameManager.Instance;
            Check(s.player.CurrentHealth == 100 && s.Level == 1 && s.player.CurrentExperience == 0 && gm.KillCount == 0 && s.player.GetComponent<PlayerUpgradeStats>().Abilities.ActiveCount == 0 && s.weapons.Length == 2, "Result Restart reloads a clean run and starts battle automatically");
            flow.Pause(); yield return null; Click(flow.PausePanel, "PauseCard/ReturnTitle");
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "Title"); yield return null;
            Check(!GameManager.Instance && !CourseSession.Instance && Time.timeScale == 1 && FindAnyObjectByType<TitleMenu>(), "Return to title unloads combat systems and restores time scale");
            var titleStart = GameObject.Find("TitleCanvas/StartGame").GetComponent<Button>();
            Check(titleStart.onClick.GetPersistentEventCount() == 1 && FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>(), "Title start button has one persistent callback and a real EventSystem");
            ScreenCapture.CaptureScreenshot("CourseGameVerification/Title-preview-1214.png"); yield return new WaitForEndOfFrame();
            titleStart.onClick.Invoke();
            yield return new WaitUntil(() => CourseSession.Instance && CourseSession.Instance.State == CourseSession.Phase.Playing);
            s = CourseSession.Instance; s.VerificationRun = true; s.spawner.enabled = false; flow = s.flow;
            Check(SceneManager.GetActiveScene().name == "LastSignal_v02" && Time.timeScale == 1 && s.survivalTimer.IsRunning, "Title Start Game loads the existing gameplay scene and starts the single survival timer");
            flow.Pause(); yield return null; Click(flow.PausePanel, "PauseCard/Restart");
            yield return new WaitUntil(() => CourseSession.Instance && CourseSession.Instance != s && CourseSession.Instance.State == CourseSession.Phase.Playing);
            s = CourseSession.Instance; s.VerificationRun = true; s.spawner.enabled = false; flow = s.flow;
            Check(GameManager.Instance.KillCount == 0 && !flow.PausePanel.activeSelf && Time.timeScale == 1, "Pause Restart creates a clean active run");
            s.Finish(true); yield return null;
            Check(flow.ResultPanel.activeSelf && flow.ResultText.text.Contains("撤離成功") && Time.timeScale == 0, "Victory uses the same native result panel and preserves the result pause");
            Click(flow.ResultPanel, "ResultCard/ReturnTitle");
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "Title");
            Check(!GameManager.Instance && !GameFlowController.StartNextRun, "Result Return Title leaves no stale game manager or auto-start request");
            File.AppendAllText(Path, $"TOTAL {passed} PASS, {failed} FAIL\nCOMPLETE\n"); Destroy(gameObject);
        }
    }
}
#endif
