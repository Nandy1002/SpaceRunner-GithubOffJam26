using System.Collections;
using System.Linq;
using NUnit.Framework;
using SpaceRunner.Campaign;
using SpaceRunner.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpaceRunner.Tests
{
    // The training sector must introduce every control exactly once, each lesson sign standing
    // just before the segment that exercises it.
    public sealed class TrainingLessonTests
    {
        static readonly (string lesson, string segment)[] Lessons =
        {
            ("MOVE AND LOOK", "MOVE / STEER"),
            ("JUMP", "TRANSFER / JUMP"),
            ("SPRINT", "SPRINT JUMP"),
            ("DASH", "LONG TRANSFER / DASH"),
            ("SLIDE", "SLIDE GATE"),
            ("WALL RUN", "WALL-RUN SPINE"),
            ("WALL JUMP", "WALL CHAIN"),
            ("GRAVITY", "GRAVITY FLIP"),
            ("CEILING", "OVERHEAD TRANSIT"),
            ("LASER TURRET", "SECURITY YARD"),
            ("PURSUER", "MAINTENANCE"),
        };

        [UnityTearDown] public IEnumerator Teardown()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene"); yield return null;
            if (Audio.GameAudio.Instance != null) Object.Destroy(Audio.GameAudio.Instance.gameObject);
            Time.timeScale = 1;
        }

        [UnityTest] public IEnumerator TrainingIntroducesEveryControlInOrder()
        {
            yield return SceneManager.LoadSceneAsync("TutorialGreybox"); yield return null; yield return null;
            var level = Object.FindAnyObjectByType<CampaignLevel>();
            Assert.That(level, Is.Not.Null);
            Assert.That(level.Session.IsPlaying, Is.True);
            var signs = Object.FindObjectsByType<HintZone>(FindObjectsSortMode.None)
                .Where(t => t.name.StartsWith("Lesson ")).OrderBy(t => t.transform.position.z).ToArray();
            Assert.That(signs.Select(t => t.title.ToUpperInvariant()), Is.EqualTo(Lessons.Select(l => l.lesson)),
                "One lesson per control, in order.");
            Assert.That(Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None).Where(t => t.text.Contains("  /  ")), Is.Empty,
                "Instructions are hint placards now, not text in the world.");
            var segments = level.transform.Find("Gameplay Geometry - Editable").Cast<Transform>().ToArray();
            for (int i = 0; i < Lessons.Length; i++)
            {
                var segment = segments.FirstOrDefault(s => s.name.Contains(Lessons[i].segment) && s.position.z >= signs[i].transform.position.z - 4);
                Assert.That(segment, Is.Not.Null, Lessons[i].lesson + " has no " + Lessons[i].segment + " after its sign");
                float next = i + 1 < signs.Length ? signs[i + 1].transform.position.z : float.MaxValue;
                Assert.That(segment.position.z, Is.LessThan(next), Lessons[i].lesson + " must be practised before the next lesson");
            }
            Assert.That(level.prototype.Combat.Encounter.GetComponentsInChildren<TriggerTower>().Length, Is.EqualTo(1), "One turret to learn on.");
            Assert.That(level.prototype.Combat.Encounter.GetComponentsInChildren<MeleeEnemy>().Length, Is.EqualTo(1), "One pursuer to learn on.");
            Assert.That(level.portals.Length, Is.GreaterThanOrEqualTo(5), "Checkpoints between lesson groups plus extraction.");
        }

        [UnityTest] public IEnumerator EnteringALessonShowsItsPlacardAndDeathShowsTheCause()
        {
            HintMemory.ResetAll();
            yield return SceneManager.LoadSceneAsync("TutorialGreybox"); yield return null; yield return null;
            var level = Object.FindAnyObjectByType<CampaignLevel>();
            var first = Object.FindObjectsByType<HintZone>(FindObjectsSortMode.None).OrderBy(z => z.transform.position.z).First();
            // Step into the zone: the trigger fires on the first physics step that sees the overlap.
            level.Player.ResetForRun(first.transform.position + Vector3.down * 4.4f, Quaternion.identity);
            Physics.SyncTransforms();
            float deadline = Time.realtimeSinceStartup + 2;
            while (!level.Interface.hint.IsShowing && Time.realtimeSinceStartup < deadline) yield return new WaitForFixedUpdate();
            Assert.That(level.Interface.hint.CurrentTitle, Is.EqualTo(first.title), "Walking into a lesson zone shows its placard.");
            level.prototype.Combat.PlayerHealth.TakeDamage(500, "Hit by turret fire.");
            yield return null;
            Assert.That(level.Interface.result.activeSelf, Is.True);
            Assert.That(level.Interface.resultTitle.text, Is.EqualTo("Signal lost"));
            Assert.That(level.Interface.resultCause.text, Does.StartWith("Hit by turret fire."));
            Assert.That(level.Interface.statCheckpoints.text, Is.EqualTo("0 of " + (level.portals.Length - 1)));
        }
    }
}
