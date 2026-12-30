using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Syntera.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Syntera.Tests
{
    // The campaign smoke test completes objectives directly. These tests check that a person can
    // actually get there: every marker must be visible and reachable on foot from the chapter start.
    public class ReachabilityTests
    {
        private string saveDir;

        [SetUp]
        public void UseTemporarySaves()
        {
            saveDir = Path.Combine(Path.GetTempPath(), "syntera-reach-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(saveDir);
            SynteraGame.SaveDirectoryOverride = saveDir;
        }

        [TearDown]
        public void Cleanup()
        {
            SynteraGame.SaveDirectoryOverride = null;
            try { Directory.Delete(saveDir, true); } catch (IOException) { }
        }

        [UnityTest]
        public IEnumerator EveryObjectiveMarkerCanBeReachedOnFoot()
        {
            SceneManager.LoadScene("City");
            yield return null;
            yield return null;
            var pieces = SynteraGame.Instance.GetComponent<SynteraSetPieces>();
            var player = Object.FindFirstObjectByType<CharacterController>();
            player.enabled = false; // do not collide with ourselves
            foreach (var t in Object.FindObjectsByType<SynteraTraffic>(FindObjectsSortMode.None)) t.gameObject.SetActive(false);
            foreach (var w in Object.FindObjectsByType<SynteraWanderer>(FindObjectsSortMode.None)) w.gameObject.SetActive(false);
            Physics.SyncTransforms();

            var problems = ReachabilityProbe.Problems(SynteraGame.Instance.Director.Library.Chapters, pieces);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [UnityTest]
        public IEnumerator LeavingTheEmotoAlwaysReturnsControlAndTheWholeBody()
        {
            SceneManager.LoadScene("City");
            yield return null;
            yield return null;
            var pod = Object.FindFirstObjectByType<SynteraDrivePod>();
            var player = Object.FindFirstObjectByType<CharacterController>();
            int visible = Visible(player);
            Assert.Greater(visible, 1, "the player's limbs should exist by now");
            player.enabled = false;
            player.transform.position = pod.transform.position + new Vector3(3, .4f, 0);
            player.enabled = true;

            pod.ToggleDriver();
            Assert.IsTrue(pod.IsDriving, "should be riding");
            Assert.AreEqual(0, Visible(player), "no part of the player may stay at the roadside");
            pod.ForceExit();
            Assert.IsFalse(pod.IsDriving);
            Assert.IsTrue(player.enabled, "walking must work again");
            Assert.AreEqual(visible, Visible(player));
        }

        private static int Visible(CharacterController player)
        {
            int n = 0;
            foreach (var r in player.GetComponentsInChildren<Renderer>()) if (r.enabled) n++;
            return n;
        }
    }

    // Flood fill of the ground a player can walk on: half-metre steps, small ledges and slopes only.
    public static class ReachabilityProbe
    {
        private const float Cell = .5f, Half = 1.125f, Radius = .38f, MaxRise = .5f, Reach = 45f;

        public static List<string> Problems(IEnumerable<ChapterScript> chapters, SynteraSetPieces pieces)
        {
            var problems = new List<string>();
            foreach (var chapter in chapters)
            {
                Vector3 place = SynteraWorld.PlacePosition(SynteraGame.ChapterPlace(chapter));
                List<Vector3> walkable = null;
                int sequence = 0;
                foreach (var objective in chapter.Objectives)
                {
                    int step = sequence++;
                    if (objective.Kind == ObjectiveKind.Drive) continue;
                    if (walkable == null) walkable = Walk(place + new Vector3(2, 0, -6));
                    Vector3 marker;
                    if (!pieces.TryMarker(objective.Id, out marker)) marker = SynteraMissionObjectives.DefaultPosition(place, step);
                    bool reached = false;
                    foreach (var p in walkable) if (SynteraMissionObjectives.CanInteract(p, marker)) { reached = true; break; }
                    if (!reached) problems.Add(objective.Id + " cannot be reached on foot");
                    // The rescue lever is its own solid prop; every other marker must stand in the open.
                    if (objective.Kind != ObjectiveKind.Rescue && Physics.CheckSphere(marker, .4f, ~0, QueryTriggerInteraction.Ignore))
                        problems.Add(objective.Id + " marker is inside something solid");
                }
            }
            return problems;
        }

        private static List<Vector3> Walk(Vector3 start)
        {
            var seen = new HashSet<Vector3Int>();
            var queue = new Queue<Vector3>();
            var result = new List<Vector3>();
            Step(start, 0, 0, start, seen, queue, result);
            while (queue.Count > 0)
            {
                Vector3 p = queue.Dequeue();
                Step(p, Cell, 0, start, seen, queue, result);
                Step(p, -Cell, 0, start, seen, queue, result);
                Step(p, 0, Cell, start, seen, queue, result);
                Step(p, 0, -Cell, start, seen, queue, result);
            }
            return result;
        }

        private static void Step(Vector3 from, float dx, float dz, Vector3 start, HashSet<Vector3Int> seen, Queue<Vector3> queue, List<Vector3> result)
        {
            float x = from.x + dx, z = from.z + dz;
            if (Mathf.Abs(x - start.x) > Reach || Mathf.Abs(z - start.z) > Reach) return;
            // Look for the floor from just above the highest ledge the player could step onto.
            var origin = new Vector3(x, from.y - Half + MaxRise + .05f, z);
            RaycastHit hit;
            if (!Physics.Raycast(origin, Vector3.down, out hit, 30f, ~0, QueryTriggerInteraction.Ignore)) return;
            var centre = new Vector3(x, hit.point.y + Half, z);
            var key = new Vector3Int(Mathf.RoundToInt(x / Cell), Mathf.RoundToInt(centre.y / Cell), Mathf.RoundToInt(z / Cell));
            if (!seen.Add(key)) return;
            // Body clearance, starting above step height so slopes and kerbs do not count as walls.
            if (Physics.CheckCapsule(hit.point + Vector3.up * (.5f + Radius), hit.point + Vector3.up * (2f * Half - Radius), Radius, ~0, QueryTriggerInteraction.Ignore)) return;
            result.Add(centre);
            queue.Enqueue(centre);
        }
    }
}
