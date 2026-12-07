#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CourseGame
{
    public sealed class CourseAbilitiesVerification : MonoBehaviour
    {
        const string Path = "CourseGameVerification/Abilities1207-results.txt";
        const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance;
        int passed, failed;
        void Check(bool ok, string name) { if (ok) passed++; else failed++; File.AppendAllText(Path, (ok ? "PASS " : "FAIL ") + name + "\n"); }
        static void Set(object o, string field, object value)
        {
            Type type = o.GetType(); FieldInfo info = null;
            while (type != null && info == null) { info = type.GetField(field, Flags); type = type.BaseType; }
            info.SetValue(o, value);
        }
        IEnumerator Start()
        {
            File.WriteAllText(Path, "December 7 abilities, projectile strategies and weighted rewards\n" + DateTime.Now.ToString("s") + "\n");
            var s = CourseSession.Instance; s.VerificationRun = true;
            yield return null;
            var player = s.player; var stats = player.GetComponent<PlayerUpgradeStats>(); var abilities = stats.Abilities;
            var controller = s.rewards; var rewards = controller.RewardPool.ToList();
            var orbitAsset = rewards.OfType<OrbitAbilityData>().Single();
            Check(abilities && abilities.Context.Player == player && abilities.ActiveCount == 0, "Player has the generic ability manager and no acquired ability on start");
            Check(rewards.Count == 10 && rewards.Count(r => r is StatUpgradeReward) == 8 && rewards.Any(r => r is WeaponSlotUpgradeReward), "Existing nine rewards and one orbit reward share the connected pool");
            Check(rewards.Where(r => r != orbitAsset).All(r => r.Weight == 10) && orbitAsset.Weight == 1, "Migrated ordinary rewards use weight 10 and orbit uses weight 1");
            Check(typeof(SpecialAbilityData).BaseType == typeof(UpgradeReward) && orbitAsset.Icon, "Latest standalone SpecialAbilityData is a direct reward with an icon");
            s.StartRun(); s.spawner.enabled = false; foreach (var w in s.weapons) w.enabled = false;
            void Pool(params UpgradeReward[] value) => Set(controller, "rewards", value.ToList());
            void Level() => player.AddExperience(player.RequiredExperience - player.CurrentExperience);
            var temps = new List<UnityEngine.Object>();
            StatUpgradeReward Reward(string name, int weight)
            {
                var value = ScriptableObject.CreateInstance<StatUpgradeReward>(); value.name = name;
                Set(value, "weight", weight); Set(value, "stat", UpgradeStat.Damage); Set(value, "delta", 1f); temps.Add(value); return value;
            }
            var a = Reward("A", 6); var b = Reward("B", 3); var c = Reward("C", 1); var zero = Reward("Zero", 0);
            Check(RewardWeightedPicker.PickIndex(null) == -1 && RewardWeightedPicker.PickIndex(Array.Empty<UpgradeReward>()) == -1 && RewardWeightedPicker.PickIndex(new UpgradeReward[] { zero, null }) == -1, "Picker rejects null, empty and zero-weight-only candidate sets");
            Set(zero, "weight", -8); Check(zero.Weight == 0, "Negative serialized weights are read as zero"); Set(zero, "weight", 0);
            var randomState = UnityEngine.Random.state; UnityEngine.Random.InitState(1207);
            int[] counts = new int[3]; for (int i = 0; i < 15000; i++) counts[RewardWeightedPicker.PickIndex(new UpgradeReward[] { a, b, c })]++;
            Check(Mathf.Abs(counts[0] / 15000f - .6f) < .02f && Mathf.Abs(counts[1] / 15000f - .3f) < .02f && Mathf.Abs(counts[2] / 15000f - .1f) < .02f, "Seeded 15000 first draws follow the configured 6:3:1 weight trend");
            File.AppendAllText(Path, $"OBSERVATION seed=1207 n=15000 weights=6,3,1 counts={counts[0]},{counts[1]},{counts[2]} (first draw, not three-card appearance probability)\n");
            Set(a, "weight", int.MaxValue); Set(b, "weight", int.MaxValue);
            Check(Enumerable.Range(0, 50).All(_ => RewardWeightedPicker.PickIndex(new UpgradeReward[] { a, b }) >= 0), "Large integer weights do not overflow the total"); Set(a, "weight", 6); Set(b, "weight", 3);
            Set(a, "weight", 1); Set(b, "weight", 1); Set(c, "weight", 1); counts = new int[3];
            for (int i = 0; i < 9000; i++) counts[RewardWeightedPicker.PickIndex(new UpgradeReward[] { a, b, c })]++;
            Check(counts.All(n => Mathf.Abs(n / 9000f - 1f / 3) < .025f), "Equal weights retain equal first-draw frequency"); UnityEngine.Random.state = randomState;
            Pool(a, b, c, a, zero); Level();
            Check(controller.Choices.Count == 3 && controller.Choices.Distinct().Count() == 3 && !controller.Choices.Contains(zero), "Weighted cards exclude zero weight and duplicate assets without replacement");
            Check(controller.Choices.OfType<StatUpgradeReward>().All(r => r.Stat == UpgradeStat.Damage), "Distinct assets with the same stat remain independent candidates"); controller.Choose(0);
            Pool(zero); Time.timeScale = .5f; Level();
            Check(!controller.IsChoosing && controller.PendingRewards == 0 && Time.timeScale == .5f, "All-zero rewards skip and restore the prior time scale"); Time.timeScale = 1;
            var hiddenOrbit = Instantiate(orbitAsset); temps.Add(hiddenOrbit); Set(hiddenOrbit, "weight", 0);
            Pool(hiddenOrbit, a); Level();
            Check(controller.Choices.Count == 1 && controller.Choices[0] == a, "Orbit reward with zero weight never appears despite valid ability parameters"); controller.Choose(0);
            Pool(orbitAsset); Level();
            Check(controller.Choices.Count == 1 && controller.Panel.activeSelf && Time.timeScale == 0, "A sole eligible special ability displays exactly one card"); controller.Cancel(true);
            var probeA = ScriptableObject.CreateInstance<AbilityProbeA>(); var probeB = ScriptableObject.CreateInstance<AbilityProbeB>();
            var sameType = ScriptableObject.CreateInstance<AbilityProbeA>(); var nullRuntime = ScriptableObject.CreateInstance<AbilityProbeNull>();
            temps.AddRange(new UnityEngine.Object[] { probeA, probeB, sameType, nullRuntime });
            Check(!abilities.TryAcquire(null) && !abilities.TryAcquire(nullRuntime) && abilities.ActiveCount == 0, "Null or missing runtime abilities cannot be acquired");
            probeA.Valid = false; Check(!probeA.CanApply(stats), "Invalid ability parameters are excluded"); probeA.Valid = true;
            Check(probeA.TryApply(stats) && abilities.ActiveCount == 1 && probeA.Activated == 1, "Direct ability reward creates and activates its runtime");
            Check(!probeA.TryApply(stats) && !sameType.TryApply(stats) && abilities.ActiveCount == 1, "Acquired ability classes cannot be acquired twice through another asset");
            var wrapper = ScriptableObject.CreateInstance<SpecialAbilityReward>(); Set(wrapper, "ability", probeB); temps.Add(wrapper);
            Check(wrapper.TryApply(stats) && probeB.Activated == 1 && abilities.ActiveCount == 2, "Legacy wrapper rewards still acquire a different ability type");
            Pool(probeA, a); Level(); Check(controller.Choices.Count == 1 && controller.Choices[0] == a, "Already acquired ability is filtered from weighted choices"); controller.Choose(0);
            yield return new WaitForSeconds(.08f); int ticks = probeA.Ticks;
            Check(ticks > 0, "Ability runtimes receive scaled gameplay ticks");
            s.Pause(); yield return new WaitForSecondsRealtime(.08f);
            Check(probeA.Ticks == ticks, "Manual pause freezes ability ticks"); s.Resume();
            Pool(a); Level(); ticks = probeA.Ticks; yield return new WaitForSecondsRealtime(.08f);
            Check(probeA.Ticks == ticks, "Upgrade selection freezes ability ticks"); controller.Choose(0);
            Func<float, float> half = x => x * .5f, subtract = x => x - 2, block = x => -100;
            abilities.Context.IncomingDamage += half; abilities.Context.IncomingDamage += subtract;
            float hp = player.CurrentHealth;
            Check(player.TakeDamage(10) == 3 && player.CurrentHealth == hp - 3, "Incoming damage modifiers apply in subscription order before actual HP loss");
            abilities.Context.IncomingDamage += block; hp = player.CurrentHealth;
            Check(player.TakeDamage(10) == 0 && player.CurrentHealth == hp, "Incoming damage is clamped to zero after all modifiers");
            abilities.Context.IncomingDamage -= half; abilities.Context.IncomingDamage -= subtract; abilities.Context.IncomingDamage -= block;
            abilities.enabled = false;
            Check(abilities.ActiveCount == 0 && probeA.Deactivated == 1 && probeB.Deactivated == 1, "Disabling manager deactivates all runtime instances");
            int oldTicks = probeA.Ticks; abilities.Context.PublishTick(.1f); Check(probeA.Ticks == oldTicks, "Deactivated runtimes unsubscribe their event handlers");
            abilities.enabled = true; Check(probeA.TryApply(stats) && probeA.Activated == 2, "Re-enabled manager can acquire abilities again");
            abilities.enabled = false; abilities.enabled = true;
            var bullets = GameManager.Instance.GetProjectilePool(); var weapon = s.weapons[0];
            var template = (Projectile)typeof(WeaponSlot).GetField("projectileTemplate", Flags).GetValue(weapon);
            var shot = bullets.Spawn(template, new Vector3(0, 20, 0), Quaternion.identity);
            var movementA = new MovementProbe(); var movementB = new MovementProbe();
            shot.SetMovement(movementA); shot.SetMovement(movementB); shot.BindOwner(abilities.Context);
            Check(movementA.Begins == 1 && movementA.Ends == 1 && movementB.Begins == 1, "Replacing movement ends old strategy before beginning new strategy");
            yield return new WaitForFixedUpdate(); Check(movementB.Steps > 0, "Projectile delegates physics steps to its strategy"); bullets.Recycle(shot);
            Check(movementB.Ends == 1 && shot.Movement == null && typeof(Projectile).GetField("ownerContext", Flags).GetValue(shot) == null, "Pool recycling ends movement and clears both strategy and owner context");
            bool cleanReuse = true;
            for (int i = 0; i < 60; i++) { var reused = bullets.Spawn(template, new Vector3(0, 20, 0), Quaternion.identity); cleanReuse &= reused.Movement == null && typeof(Projectile).GetField("ownerContext", Flags).GetValue(reused) == null; reused.SetMovement(new LinearProjectileMovement(Vector3.forward * 18)); reused.BindOwner(abilities.Context); bullets.Recycle(reused); }
            Check(cleanReuse, "Sixty pool reuses never retain an old owner or movement strategy");
            var enemyPool = GameManager.Instance.GetEnemyPool(); var enemy = enemyPool.Spawn(player.transform.position + Vector3.right * 4);
            enemy.GetComponent<EnemyMovement>().enabled = false;
            int spawns = 0, hits = 0; float reportedDamage = 0, speedMultiplier = 0; bool reportedKill = false;
            Action<Projectile, float> onSpawn = (p, speed) => { spawns++; speedMultiplier = speed; };
            Action<EnemyUnit, float, bool> onDamage = (e, damage, killed) => { hits++; reportedDamage = damage; reportedKill = killed; };
            abilities.Context.ProjectileSpawned += onSpawn; abilities.Context.DamageDealt += onDamage;
            stats.IncreaseProjectileSpeed(20);
            var fire = typeof(WeaponSlot).GetMethod("Fire", Flags); fire.Invoke(weapon, new object[] { enemy.transform });
            shot = FindObjectsByType<Projectile>(FindObjectsInactive.Exclude).Single(p => p.gameObject.activeSelf);
            Check(spawns == 1 && speedMultiplier == stats.ProjectileSpeedMultiplier && shot.Movement is LinearProjectileMovement, "Actual weapon firing publishes player-source projectile with speed multiplier and default linear strategy");
            float expected = enemy.GetComponent<EnemyUnit>().CurrentHealth; shot.SetDamage(99999);
            typeof(Projectile).GetMethod("TryHit", Flags).Invoke(shot, new object[] { enemy.GetComponent<Collider>() });
            Check(hits == 1 && reportedDamage == expected && reportedKill && !shot.gameObject.activeSelf, "Player projectile publishes actual capped damage and kill flag then returns to pool");
            var unownedEnemy = enemyPool.Spawn(player.transform.position + Vector3.right * 5);
            var unownedShot = bullets.Spawn(template, new Vector3(0, 20, 0), Quaternion.identity);
            typeof(Projectile).GetMethod("TryHit", Flags).Invoke(unownedShot, new object[] { unownedEnemy.GetComponent<Collider>() });
            Check(hits == 1, "Unowned projectile hits do not publish player ability events"); unownedEnemy.ReturnToPool();
            Pool(orbitAsset); Level(); controller.Choose(0);
            Check(abilities.ActiveCount == 1 && !orbitAsset.CanApply(stats), "Orbit is acquired through weighted reward selection and excludes its own class afterward");
            var orbitTarget = enemyPool.Spawn(player.transform.position + Vector3.forward * 7); orbitTarget.GetComponent<EnemyMovement>().enabled = false;
            fire.Invoke(weapon, new object[] { orbitTarget.transform });
            shot = FindObjectsByType<Projectile>(FindObjectsInactive.Exclude).Single(p => p.gameObject.activeSelf);
            Check(shot.Movement is OrbitProjectileMovement && Mathf.Approximately(shot.Lifetime, 3.2f * stats.ProjectileLifetimeMultiplier), "Orbit runtime replaces movement through the generic event and keeps lifetime upgrades");
            Vector3 initialPosition = shot.GetComponent<Rigidbody>().position;
            yield return new WaitForSeconds(.1f);
            var body = shot.GetComponent<Rigidbody>(); var relative = body.position - player.transform.position;
            Check(shot.gameObject.activeSelf && Vector3.Distance(initialPosition, body.position) > .1f && Mathf.Abs(new Vector2(relative.x, relative.z).magnitude - 2.4f) < .2f, "Orbit projectile actually travels around the player at its configured radius");
            s.Pause(); Vector3 frozen = body.position; yield return new WaitForSecondsRealtime(.1f);
            Check(Vector3.Distance(frozen, body.position) < .001f, "Orbit physics freezes during manual pause"); s.Resume();
            player.GetComponent<PlayerMovement>().enabled = false; player.GetComponent<CharacterController>().enabled = false; player.transform.position += Vector3.right * 2;
            yield return new WaitForSeconds(.1f); relative = body.position - player.transform.position;
            Check(Mathf.Abs(new Vector2(relative.x, relative.z).magnitude - 2.4f) < .2f, "Orbit center follows player movement");
            bullets.Recycle(shot); orbitTarget.ReturnToPool();
            var hitTarget = enemyPool.Spawn(player.transform.position + new Vector3(0, 0, 2.4f)); hitTarget.GetComponent<EnemyMovement>().enabled = false;
            var orbitShot = bullets.Spawn(template, hitTarget.transform.position + Vector3.up * .85f, Quaternion.identity);
            orbitShot.SetDamage(5); orbitShot.BindOwner(abilities.Context);
            orbitShot.SetMovement(new OrbitProjectileMovement(player.transform, 2.4f, .85f, 180, 0));
            float targetHP = hitTarget.GetComponent<EnemyUnit>().CurrentHealth; yield return new WaitForSeconds(.1f);
            Check(!orbitShot.gameObject.activeSelf && hitTarget.GetComponent<EnemyUnit>().CurrentHealth < targetHP, "Orbit motion retains real enemy collision, damage and pool return"); hitTarget.ReturnToPool();
            var obstacle = FindObjectsByType<GroundObstacleNode>(FindObjectsInactive.Exclude).SelectMany(n => n.GetComponentsInChildren<Collider>()).First(x => x.gameObject.layer == LayerMask.NameToLayer("CourseObstacle"));
            var obstacleShot = bullets.Spawn(template, new Vector3(0, 20, 0), Quaternion.identity); obstacleShot.SetMovement(new LinearProjectileMovement(Vector3.forward));
            typeof(Projectile).GetMethod("TryHit", Flags).Invoke(obstacleShot, new object[] { obstacle });
            Check(!obstacleShot.gameObject.activeSelf && obstacleShot.Movement == null, "Obstacle impact still returns projectiles and clears custom movement");
            fire.Invoke(weapon, new object[] { player.transform });
            abilities.enabled = false;
            Check(abilities.ActiveCount == 0 && !FindObjectsByType<Projectile>(FindObjectsInactive.Exclude).Any(p => p.gameObject.activeSelf && p.Movement is OrbitProjectileMovement), "Disabling orbit unsubscribes and recycles its active shots");
            abilities.enabled = true;
            fire.Invoke(weapon, new object[] { player.transform });
            shot = FindObjectsByType<Projectile>(FindObjectsInactive.Exclude).FirstOrDefault(p => p.gameObject.activeSelf);
            Check(!shot || shot.Movement is LinearProjectileMovement, "Firing after ability cleanup returns to the normal linear strategy"); if (shot) bullets.Recycle(shot);
            orbitAsset.TryApply(stats); s.Finish(true);
            Check(abilities.ActiveCount == 0 && !orbitAsset.TryApply(stats) && Time.timeScale == 0, "Victory deactivates ability runtimes and blocks further acquisition");
            abilities.Context.ProjectileSpawned -= onSpawn; abilities.Context.DamageDealt -= onDamage;
            foreach (var temp in temps) Destroy(temp);
            File.AppendAllText(Path, $"TOTAL {passed} PASS, {failed} FAIL\n");
            SessionState.SetBool("Course1207RestartCheck", true); s.Restart();
        }
    }
    public sealed class MovementProbe : IProjectileMovement
    {
        public int Begins, Steps, Ends;
        public void Begin(Rigidbody body) { Begins++; body.linearVelocity = Vector3.zero; }
        public void Step(Rigidbody body, float deltaTime) => Steps++;
        public void End(Rigidbody body) => Ends++;
    }
    public abstract class AbilityProbeBase : SpecialAbilityData
    {
        public bool Valid = true; public int Activated, Deactivated, Ticks;
        public override string Description => "Verification-only runtime";
        public override bool IsValid => Valid;
        public override AbilityRuntime CreateRuntime() => new ProbeRuntime(this);
        sealed class ProbeRuntime : AbilityRuntime
        {
            readonly AbilityProbeBase data; AbilityContext context;
            public ProbeRuntime(AbilityProbeBase data) => this.data = data;
            public override void Activate(AbilityContext value) { context = value; context.Tick += Tick; data.Activated++; }
            void Tick(float delta) => data.Ticks++;
            public override void Deactivate() { context.Tick -= Tick; data.Deactivated++; }
        }
    }
    public sealed class AbilityProbeA : AbilityProbeBase { }
    public sealed class AbilityProbeB : AbilityProbeBase { }
    public sealed class AbilityProbeNull : SpecialAbilityData
    {
        public override string Description => "No runtime";
        public override bool IsValid => true;
        public override AbilityRuntime CreateRuntime() => null;
    }
}
#endif
