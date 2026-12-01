using System.Collections;
using System.Linq;
using NUnit.Framework;
using SpaceRunner.Combat;
using SpaceRunner.Core;
using SpaceRunner.Demo;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SpaceRunner.Tests
{
    public sealed class CombatIntegrationTests
    {
        private WatchPrototypeBootstrap prototype;
        private TriggerTower tower;
        private MeleeEnemy melee;
        private Rigidbody playerBody;
        private GameObject testWall;
        private int initialEnemyCount;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("WatchPrototype");
            yield return null;
            prototype = Object.FindFirstObjectByType<WatchPrototypeBootstrap>();
            prototype.Session.StartRun();
            initialEnemyCount = prototype.Combat.Encounter.GetComponentsInChildren<EnemyActor>().Length;
            tower = prototype.Combat.Encounter.GetComponentInChildren<TriggerTower>();
            melee = prototype.Combat.Encounter.GetComponentInChildren<MeleeEnemy>();
            tower.enabled = false;
            melee.gameObject.SetActive(false);
            // Keep the target still without pausing the simulation under test.
            prototype.Player.enabled = false;
            playerBody = prototype.Player.GetComponent<Rigidbody>();
            playerBody.isKinematic = true;
            yield return null;
        }
        [UnityTearDown]
        public IEnumerator Teardown()
        {
            if (prototype != null) prototype.Session.ReturnToMenu();
            if (testWall != null) Object.Destroy(testWall);
            yield return SceneManager.LoadSceneAsync("SampleScene");
            Time.timeScale = 1;
            yield return null;
        }
        private void MovePlayer(Vector3 position)
        {
            playerBody.position = position;
            prototype.Player.transform.position = position;
            Physics.SyncTransforms();
        }
        private void MoveTower(Vector3 position) { tower.transform.position = position; Physics.SyncTransforms(); }
        [UnityTest]
        public IEnumerator SceneLayoutControlsSpawnsAndGeometrySurvivesRestart()
        {
            var template = prototype.transform.Find("Enemy Layout - Move or Duplicate These/Tower 01");
            var wall = prototype.transform.Find("Octagonal Tunnel/Interior Walls - Move These/Wall 01");
            Assert.That(template, Is.Not.Null);
            Assert.That(wall, Is.Not.Null);
            Assert.That(prototype.transform.Find("Octagonal Tunnel/Eight Inner Surfaces").childCount, Is.EqualTo(8));
            var desiredSpawn = new Vector3(-3, 0, 11);
            template.position = desiredSpawn;
            wall.position += Vector3.right;
            var desiredWall = wall.position;
            prototype.Session.ReturnToMenu();
            playerBody.isKinematic = false;
            prototype.Session.StartRun();
            var spawned = prototype.Combat.Encounter.GetComponentsInChildren<TriggerTower>().First(enemy => enemy.name == "Tower 01");
            Assert.That(spawned.transform.position, Is.EqualTo(desiredSpawn));
            Assert.That(wall.position, Is.EqualTo(desiredWall));
            Assert.That(spawned.transform, Is.Not.SameAs(template));
            yield return null;
        }

        [UnityTest]
        public IEnumerator HealthHudDeathAndNextRunResetTogether()
        {
            var health = prototype.Combat.PlayerHealth;
            health.TakeDamage(25);
            Assert.That(health.Current, Is.EqualTo(75));
            var hud = Object.FindFirstObjectByType<HealthHudView>();
            Assert.That(hud.GetComponentInChildren<Text>().text, Does.StartWith("75 "));
            prototype.Watch.PauseGameplayWhileOpen = false;
            prototype.Watch.Toggle();
            yield return new WaitForSecondsRealtime(0.5f);
            health.Kill();
            Assert.That(prototype.Session.IsPlaying, Is.False);
            Assert.That(prototype.Session.LastEndReason, Is.EqualTo(RunEndReason.PlayerDied));
            Assert.That(prototype.Watch.State.Phase, Is.EqualTo(WatchPhase.Closed));
            Assert.That(prototype.Combat.Encounter, Is.Null);
            Assert.That(Object.FindFirstObjectByType<MainMenuView>().GetComponentsInChildren<Text>().Any(text => text.text == "YOU DIED"), Is.True);
            yield return null;
            playerBody.isKinematic = false;
            prototype.Session.StartRun();
            Assert.That(health.Current, Is.EqualTo(100));
            Assert.That(prototype.Combat.Encounter.GetComponentsInChildren<EnemyActor>().Length, Is.EqualTo(initialEnemyCount));
            Assert.That(prototype.Session.Timer.ElapsedSeconds, Is.Zero);
        }

        private IEnumerator WaitForPhase(LaserPhase phase, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (tower.Phase != phase && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(tower.Phase, Is.EqualTo(phase));
        }

        [UnityTest]
        public IEnumerator LaserTracksLocksAndHitsOnlyInRange()
        {
            MoveTower(new Vector3(0, 0, 5));
            MovePlayer(new Vector3(0, 2, 5 - tower.AttackRange - 6));
            tower.enabled = true;
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(tower.Phase, Is.EqualTo(LaserPhase.Idle), "Out of range: the tower must not aim.");
            MovePlayer(new Vector3(0, 2, 0));
            yield return WaitForPhase(LaserPhase.Tracking, 0.5f);
            Assert.That(prototype.Combat.PlayerHealth.Current, Is.EqualTo(100), "Tracking is only a warning.");
            yield return new WaitForSecondsRealtime(0.1f);
            var hud = Object.FindFirstObjectByType<ThreatIndicatorHud>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.VisibleMarkers, Is.GreaterThanOrEqualTo(1), "A charging turret must show on the threat ring.");
            var hitFrom = Vector3.zero;
            prototype.Combat.PlayerTarget.HitFrom += source => hitFrom = source;
            yield return WaitForPhase(LaserPhase.Locked, tower.ChargeTime + 0.3f);
            yield return WaitForPhase(LaserPhase.Cooldown, tower.LockTime + 0.3f);
            Assert.That(tower.ShotsFired, Is.EqualTo(1));
            Assert.That(prototype.Combat.PlayerHealth.Current, Is.EqualTo(100 - tower.Damage));
            Assert.That(Vector3.Distance(hitFrom, tower.Position), Is.LessThan(0.5f), "The hit must report the turret as its source.");
        }

        [UnityTest]
        public IEnumerator MovingDuringTheLockDodgesTheBeam()
        {
            MoveTower(new Vector3(0, 0, 5));
            MovePlayer(new Vector3(0, 2, -4));
            tower.enabled = true;
            yield return WaitForPhase(LaserPhase.Locked, tower.ChargeTime + 0.8f);
            MovePlayer(new Vector3(4.5f, 2, -4));
            yield return WaitForPhase(LaserPhase.Cooldown, tower.LockTime + 0.3f);
            Assert.That(tower.ShotsFired, Is.EqualTo(1));
            Assert.That(prototype.Combat.PlayerHealth.Current, Is.EqualTo(100), "Leaving the locked line must dodge the shot.");
        }

        [UnityTest]
        public IEnumerator SolidCoverBlocksTheLaserAndPauseFreezesIt()
        {
            MoveTower(new Vector3(0, 0, 5));
            MovePlayer(new Vector3(0, 2, 0));
            testWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            testWall.transform.position = new Vector3(0, 1.8f, 2.5f);
            testWall.transform.localScale = new Vector3(3, 4, 0.05f);
            testWall.layer = 7;
            Physics.SyncTransforms();
            tower.enabled = true;
            yield return new WaitForSecondsRealtime(tower.ChargeTime + tower.LockTime + 0.3f);
            Assert.That(tower.Phase, Is.EqualTo(LaserPhase.Idle), "No line of sight: the tower must not charge.");
            Assert.That(tower.FireNow(), Is.False, "A forced shot must stop at the wall.");
            Assert.That(prototype.Combat.PlayerHealth.Current, Is.EqualTo(100));
            testWall.SetActive(false);
            Physics.SyncTransforms();
            yield return WaitForPhase(LaserPhase.Tracking, 0.5f);
            prototype.Watch.Toggle();
            yield return new WaitForSecondsRealtime(tower.ChargeTime + tower.LockTime + 0.4f);
            Assert.That(tower.Phase, Is.EqualTo(LaserPhase.Tracking), "Opening the watch must freeze the tower.");
            Assert.That(prototype.Combat.PlayerHealth.Current, Is.EqualTo(100));
        }

        [UnityTest]
        public IEnumerator MeleeUsesNavigationAndStopsWhenWatchPauses()
        {
            MovePlayer(new Vector3(0, 2, 6));
            melee.gameObject.SetActive(true);
            var agent = melee.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(new Vector3(0, 0, 12)), Is.True);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(agent.pathStatus, Is.EqualTo(NavMeshPathStatus.PathComplete));
            Assert.That(agent.path.corners.Length, Is.GreaterThanOrEqualTo(3), "The beacon pedestal must cause a route around it.");
            Vector3 position = melee.transform.position;
            prototype.Watch.Toggle();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(Vector3.Distance(position, melee.transform.position), Is.LessThan(0.01f));
            prototype.Watch.PauseGameplayWhileOpen = false;
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(Vector3.Distance(position, melee.transform.position), Is.GreaterThan(1f), "Pursuers must close in quickly.");
            Assert.That(prototype.Session.IsPlaying, Is.True);
        }

        [UnityTest]
        public IEnumerator PursuerRunsDownAStationaryPlayer()
        {
            MovePlayer(new Vector3(0, 2, 6));
            melee.gameObject.SetActive(true);
            var agent = melee.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(new Vector3(0, 0, 12)), Is.True);
            float deadline = Time.realtimeSinceStartup + 4;
            while (!prototype.Combat.PlayerHealth.IsDead && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(prototype.Combat.PlayerHealth.IsDead, Is.True, "A pursuer must reach a player who stands still.");
        }

        [UnityTest]
        public IEnumerator MeleeContactKillsAtFullHealthButCannotReachThroughWall()
        {
            MovePlayer(new Vector3(2, 2, 0));
            melee.gameObject.SetActive(true);
            var agent = melee.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(new Vector3(2.95f, 0, 0)), Is.True);
            agent.enabled = false;
            testWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            testWall.transform.position = new Vector3(2.5f, 1.5f, 0);
            testWall.transform.localScale = new Vector3(0.05f, 3, 3);
            Physics.SyncTransforms();
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(prototype.Session.IsPlaying, Is.True);
            testWall.SetActive(false);
            Physics.SyncTransforms();
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(prototype.Combat.PlayerHealth.IsDead, Is.True);
            Assert.That(prototype.Session.LastEndReason, Is.EqualTo(RunEndReason.PlayerDied));
        }
    }
}
