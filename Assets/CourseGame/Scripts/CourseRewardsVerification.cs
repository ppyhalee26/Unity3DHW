#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace CourseGame
{
    public sealed class CourseRewardsVerification : MonoBehaviour
    {
        const string Path = "CourseGameVerification/Rewards1130-results.txt";
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        int passed, failed;
        void Check(bool ok, string title) { if (ok) passed++; else failed++; File.AppendAllText(Path, (ok ? "PASS " : "FAIL ") + title + "\n"); }
        static void Set(object target, string name, object value) => target.GetType().GetField(name, Flags).SetValue(target, value);
        static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Flags).GetValue(target);
        IEnumerator Start()
        {
            File.WriteAllText(Path, "November 30 expandable reward verification\n" + DateTime.Now.ToString("s") + "\n");
            var s = CourseSession.Instance; s.VerificationRun = true;
            yield return null;
            var c = s.rewards; var stats = s.player.GetComponent<PlayerUpgradeStats>();
            var pool = c.RewardPool.Where(r => r is StatUpgradeReward || r is WeaponSlotUpgradeReward).ToList();
            Set(c, "rewards", pool); var slots = s.player.GetComponentInChildren<WeaponSlotController>();
            var cards = Get<UpgradeRewardCard[]>(c, "choiceCards");
            Check(pool.Count == 9 && pool.Distinct().Count() == 9, "Nine distinct ScriptableObject reward assets are connected");
            Check(pool.All(r => r.Icon && !string.IsNullOrWhiteSpace(r.Title) && !string.IsNullOrWhiteSpace(r.Description)), "Every reward has a title, description and icon");
            Check(cards.Length == 3 && cards.All(x => x.IsConfigured), "Three card roots have Button, Img_Icon and Text_Effort");
            Check(slots.SlotCount == 2 && slots.CanAddSlot, "Two initial slots and valid expansion prefab");
            s.StartRun(); s.spawner.enabled = false; foreach (var w in s.weapons) w.enabled = false;
            void Pool(params UpgradeReward[] values) => Set(c, "rewards", values.ToList());
            void Level() => s.player.AddExperience(s.player.RequiredExperience - s.player.CurrentExperience);
            StatUpgradeReward Stat(UpgradeStat stat) => pool.OfType<StatUpgradeReward>().Single(x => x.Stat == stat);
            Check(!Stat(UpgradeStat.Heal).CanApply(stats), "Full health excludes instant healing");
            Set(c, "rewards", pool); Level();
            Check(c.Choices.Count == 3 && c.Choices.Distinct().Count() == 3 && c.Choices.All(r => r.CanApply(stats)), "Random draw contains three distinct valid assets");
            Check(Time.timeScale == 0 && s.State == CourseSession.Phase.Playing, "Random selection pauses battle without changing phase");
            Check(cards.Select((card, i) => card.GetComponentInChildren<Text>().text == c.Choices[i].Title + "\n" + c.Choices[i].Description && Get<Image>(card, "iconImage").sprite == c.Choices[i].Icon).All(x => x), "Card labels bind the selected asset");
            c.Choose(0);
            Check(!c.IsChoosing && Time.timeScale == 1, "Successful selection consumes one reward and restores time");
            Check(!c.Choose(0), "A second click after completion grants nothing");
            Pool(Stat(UpgradeStat.Damage), Stat(UpgradeStat.Damage)); Level();
            Check(c.Choices.Count == 1 && cards.Count(x => x.gameObject.activeSelf) == 1, "Duplicate asset entries collapse and unused cards hide");
            float damage = stats.DamageBonus; cards[0].ChoiceButton.onClick.Invoke();
            Check(Mathf.Approximately(stats.DamageBonus, damage + 2), "Real button event applies the configured damage delta");
            Pool(Stat(UpgradeStat.Damage), Stat(UpgradeStat.MaxHealth)); Level();
            Check(c.Choices.Count == 2 && cards.Count(x => x.gameObject.activeSelf) == 2, "Two available rewards show exactly two cards"); c.Choose(0);
            Pool(); Level(); Check(!c.IsChoosing && c.PendingRewards == 0 && Time.timeScale == 1, "Empty reward pool skips safely and resumes battle");
            s.player.TakeDamage(45); float hp = s.player.CurrentHealth, max = s.player.MaxHealth;
            Check(Stat(UpgradeStat.Heal).TryApply(stats) && Mathf.Approximately(s.player.CurrentHealth, hp + 30), "Healing restores 30 current HP");
            hp = s.player.CurrentHealth;
            Check(Stat(UpgradeStat.MaxHealth).TryApply(stats) && Mathf.Approximately(s.player.MaxHealth, max + 20) && Mathf.Approximately(s.player.CurrentHealth, hp + 20), "Max-health reward preserves missing-health amount");
            s.player.Heal(10000); Pool(Stat(UpgradeStat.Heal)); Level();
            Check(!c.IsChoosing && Time.timeScale == 1, "A pool containing only full-health healing never locks the game");
            s.player.TakeDamage(10); Level(); s.player.Heal(10000); damage = stats.DamageBonus;
            Check(!c.Choose(0) && !c.IsChoosing && Time.timeScale == 1 && stats.DamageBonus == damage, "An invalidated choice rerolls and skips without granting effects");
            Pool(Stat(UpgradeStat.Damage)); Time.timeScale = .5f;
            s.player.AddExperience(s.player.RequiredExperience - s.player.CurrentExperience + Mathf.CeilToInt(s.player.RequiredExperience * 1.1f));
            Check(c.PendingRewards == 2 && Time.timeScale == 0, "Multi-level EXP queues two random choices"); c.Choose(0);
            Check(c.PendingRewards == 1 && Time.timeScale == 0, "Queued choices keep battle paused"); c.Choose(0);
            Check(Time.timeScale == .5f && c.PendingRewards == 0, "Last queued reward restores the prior half-speed time"); Time.timeScale = 1;
            Pool(Stat(UpgradeStat.Damage)); s.Pause(); Level();
            Check(!c.IsChoosing && c.PendingRewards == 1, "Manual pause defers random rewards"); s.Resume(); yield return null; c.Choose(0);
            float interval = stats.AttackIntervalMultiplier, speed = stats.ProjectileSpeedMultiplier, life = stats.ProjectileLifetimeMultiplier;
            Stat(UpgradeStat.AttackSpeed).TryApply(stats); Stat(UpgradeStat.AttackSpeed).TryApply(stats);
            Check(Mathf.Approximately(stats.AttackIntervalMultiplier, interval * .81f), "Two attack-speed rewards multiply by 0.9 twice");
            Stat(UpgradeStat.ProjectileSpeed).TryApply(stats); Stat(UpgradeStat.ProjectileSpeed).TryApply(stats);
            Stat(UpgradeStat.ProjectileLifetime).TryApply(stats); Stat(UpgradeStat.ProjectileLifetime).TryApply(stats);
            Check(Mathf.Approximately(stats.ProjectileSpeedMultiplier, speed * 1.44f) && Mathf.Approximately(stats.ProjectileLifetimeMultiplier, life * 1.44f), "Projectile speed and lifetime multiply by 1.2 twice");
            float range = stats.RangeBonus, movement = s.player.GetComponent<PlayerMovement>().MoveSpeed;
            Stat(UpgradeStat.AttackRange).TryApply(stats); Stat(UpgradeStat.MoveSpeed).TryApply(stats);
            Check(stats.RangeBonus == range + 1 && s.player.GetComponent<PlayerMovement>().MoveSpeed == movement + .5f, "Range and movement rewards add their fixed deltas");
            var weapon = s.weapons[0]; var template = Get<Projectile>(weapon, "projectileTemplate");
            float baseDamage = template.Damage, baseLife = template.Lifetime;
            Check(Mathf.Approximately(weapon.EffectiveAttackInterval, weapon.AttackInterval * stats.AttackIntervalMultiplier) && Mathf.Approximately(weapon.EffectiveAttackRange, Get<float>(weapon, "attackRange") + stats.RangeBonus), "Existing weapons read live attack-speed and range bonuses");
            var target = GameManager.Instance.GetEnemyPool().Spawn(new Vector3(0, 10, 3));
            target.GetComponent<EnemyMovement>().enabled = false;
            var bullets = GameManager.Instance.GetProjectilePool();
            var fire = typeof(WeaponSlot).GetMethod("Fire", Flags);
            bool projectileOK = true;
            for (int i = 0; i < 60; i++)
            {
                fire.Invoke(weapon, new object[] { target.transform });
                var shot = FindObjectsByType<Projectile>(FindObjectsInactive.Exclude).First(x => x.gameObject.activeSelf);
                projectileOK &= Mathf.Approximately(shot.Damage, baseDamage + stats.DamageBonus) && Mathf.Approximately(shot.Lifetime, baseLife * stats.ProjectileLifetimeMultiplier) && Mathf.Approximately(shot.GetComponent<Rigidbody>().linearVelocity.magnitude, weapon.EffectiveProjectileSpeed);
                bullets.Recycle(shot);
            }
            Check(projectileOK, "Repeated real firing resets pooled damage, speed and lifetime from base values");
            Check(template.Damage == baseDamage && template.Lifetime == baseLife, "Rewards leave projectile templates unchanged");
            target.transform.position = weapon.transform.position + Vector3.right * (weapon.EffectiveAttackRange - .25f);
            Physics.SyncTransforms();
            Check(typeof(WeaponSlot).GetMethod("FindNearestTarget", Flags).Invoke(weapon, null) != null, "Expanded range finds a real enemy beyond the original search radius");
            var inFlight = bullets.Spawn(template, new Vector3(0, 20, 0), Quaternion.identity);
            inFlight.SetDamage(baseDamage + stats.DamageBonus); inFlight.SetLifetime(baseLife * stats.ProjectileLifetimeMultiplier);
            float shotDamage = inFlight.Damage, shotLife = inFlight.Lifetime;
            Stat(UpgradeStat.Damage).TryApply(stats); Stat(UpgradeStat.ProjectileLifetime).TryApply(stats);
            Check(inFlight.Damage == shotDamage && inFlight.Lifetime == shotLife, "Later upgrades do not alter airborne projectiles"); bullets.Recycle(inFlight);
            var slotReward = pool.OfType<WeaponSlotUpgradeReward>().Single();
            Time.timeScale = 0;
            int added = 0; while (slotReward.TryApply(stats) && added < 10) added++;
            yield return null;
            foreach (var w in s.weapons) w.enabled = false;
            Check(added == 6 && slots.SlotCount == 8 && !slotReward.CanApply(stats) && !slots.TryAddSlot(), "Weapon expansion caps at eight including initial slots");
            Check(s.weapons.Length == 8 && s.weapons.All(w => Mathf.Approximately(w.EffectiveAttackRange, weapon.EffectiveAttackRange)), "New weapons join session tracking and inherit current bonuses");
            bool newShotsOK = true;
            foreach (var w in s.weapons.Skip(2))
            {
                var ownTemplate = Get<Projectile>(w, "projectileTemplate");
                fire.Invoke(w, new object[] { target.transform });
                var shot = FindObjectsByType<Projectile>(FindObjectsInactive.Exclude).Single(x => x.gameObject.activeSelf);
                newShotsOK &= Mathf.Approximately(shot.Damage, ownTemplate.Damage + stats.DamageBonus) && Mathf.Approximately(shot.Lifetime, ownTemplate.Lifetime * stats.ProjectileLifetimeMultiplier) && Mathf.Approximately(shot.GetComponent<Rigidbody>().linearVelocity.magnitude, w.EffectiveProjectileSpeed);
                bullets.Recycle(shot);
            }
            Check(newShotsOK, "All six new slots actually fire pooled projectiles with inherited damage, speed and lifetime");
            target.ReturnToPool(); Time.timeScale = 1;
            Check(slots.GetComponentsInChildren<WeaponSlot>().All(w => Mathf.Approximately(new Vector2(w.transform.localPosition.x, w.transform.localPosition.z).magnitude, Get<float>(slots, "radius"))), "Expanded slots retain the configured circular layout");
            Pool(slotReward); Level(); Check(!c.IsChoosing && Time.timeScale == 1, "Capped slot-only pool skips without pausing forever");
            var invalidSpeed = ScriptableObject.CreateInstance<StatUpgradeReward>(); Set(invalidSpeed, "stat", UpgradeStat.AttackSpeed); Set(invalidSpeed, "delta", 100f);
            Check(!invalidSpeed.CanApply(stats) && !invalidSpeed.TryApply(stats), "Attack-speed percentages at or above 100 are rejected");
            stats.IncreaseAttackSpeed(99.99f);
            Check(stats.AttackIntervalMultiplier == .01f && weapon.EffectiveAttackInterval >= .01f && !Stat(UpgradeStat.AttackSpeed).CanApply(stats), "Attack speed respects multiplier and interval floors");
            Destroy(invalidSpeed);
            Set(c, "rewards", pool); var seen = new HashSet<UpgradeReward>();
            for (int i = 0; i < 30; i++) { Level(); foreach (var r in c.Choices) seen.Add(r); c.Choose(0); }
            Check(seen.Count >= 5, "Repeated random draws offer different reward assets");
            Pool(Stat(UpgradeStat.Damage)); Level(); s.Finish(true);
            Check(!c.IsChoosing && c.PendingRewards == 0 && !c.Panel.activeSelf && Time.timeScale == 0 && !c.Choose(0), "Victory cancels random rewards and blocks late clicks");
            File.AppendAllText(Path, $"TOTAL {passed} PASS, {failed} FAIL\nCOMPLETE\n");
            s.Restart();
        }
    }
}
#endif
