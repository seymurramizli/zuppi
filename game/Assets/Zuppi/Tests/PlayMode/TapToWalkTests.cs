using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Zuppi.Exploration.Tests
{
    public class TapToWalkTests : ForestPlay
    {
        static readonly Vector2 River = new Vector2(0, 12.75f);

        [UnityTest]
        public IEnumerator TheWholeMissionWorksWithTapsAlone()
        {
            yield return ChooseTap();
            yield return Tap("Explore");
            yield return GoTo("Covered planks", "Uncover");
            yield return Tap("Interact");
            yield return Message();
            yield return Tap("Back");
            yield return GoTo("RiverKeeper", "Talk");
            yield return Tap("Interact");
            yield return Tap("Answer");
            yield return Tap("Back");
            yield return GoTo("Work board", "Plan");
            yield return Tap("Interact");
            foreach (var choice in new[] { "Plan 1", "Answer 2", "Check", "Build", "Back" }) yield return Tap(choice);
            Assert.That(Deck(), Is.EqualTo(6));

            yield return GoTo(new Vector3(0, 0, 20.5f));
            Assert.That(player.position.z, Is.GreaterThan(20), "Crossed the new bridge");
            yield return GoTo(new Vector3(0, 0, 9));
            Assert.That(player.position.z, Is.LessThan(10), "And came back");
        }

        [UnityTest]
        public IEnumerator TapsDoNothingUntilChosenAndTheChoiceIsKept()
        {
            yield return Tap("Explore");
            for (var i = 0; i < 20; i++) yield return null;
            var start = player.position;
            yield return TapGround(new Vector3(0, 0, 0));
            for (var i = 0; i < 10; i++) yield return null;
            Assert.That(Marker(), Is.Null);
            Assert.That(player.position, Is.EqualTo(start));

            yield return ChooseTap();
            Assert.That(Saved().Preferences.TapToWalk);
            yield return Launch();
            yield return Tap("Explore");
            for (var i = 0; i < 20; i++) yield return null;
            yield return TapGround(new Vector3(0, 0, 0));
            var ring = Marker().transform.position;
            Assert.That(Vector3.Distance(ring, Vector3.zero), Is.LessThan(0.3f));
            yield return Arrive();
            Assert.That(Vector3.Distance(player.position, ring), Is.LessThan(0.12f));
            Assert.That(Marker(), Is.Null, "The ring goes once the explorer is there");

            yield return TapGround(new Vector3(0, 0, 4));
            var end = Marker().transform.position;
            while (Marker())
            {
                Assert.That(Vector3.Distance(player.position, end), Is.GreaterThan(0.6f), "The ring never covers the boots");
                yield return null;
            }
            yield return Arrive();
            Assert.That(Vector3.Distance(player.position, end), Is.LessThan(0.12f));
        }

        [UnityTest]
        public IEnumerator ANewTapTheStickAndPauseAllTakeOver()
        {
            yield return Begin();
            yield return TapGround(new Vector3(0, 0, 3));
            var first = Marker().transform.position;
            yield return TapGround(new Vector3(1, 0, 0));
            var second = Marker().transform.position;
            Assert.That(Vector3.Distance(second, first), Is.GreaterThan(1), "The last tap counts");
            yield return Arrive();
            Assert.That(Vector3.Distance(player.position, second), Is.LessThan(0.12f));

            yield return TapGround(new Vector3(0, 0, 6));
            pad = InputSystem.AddDevice<Gamepad>();
            Aim(Vector2.down);
            yield return null;
            yield return null;
            Assert.That(Marker(), Is.Null, "Walking by hand cancels the tap");
            Move(Vector2.zero);
            yield return null;
            yield return null;
            yield return StaysPut();

            for (var i = 0; i < 45; i++) yield return null;
            yield return TapGround(player.position + camera.GetComponent<TrailCamera>().View * Vector3.forward * 3);
            Assert.That(Marker(), Is.Not.Null);
            yield return Tap("Pause");
            Assert.That(Marker(), Is.Null);
            yield return Tap("Resume");
            yield return StaysPut();
        }

        [UnityTest]
        public IEnumerator WaterTreesAndSkyLeadSomewhereSafe()
        {
            yield return Begin();
            StandAt(new Vector3(0, 0, 9));
            yield return null;
            foreach (var place in new[] { new Vector3(0, 0, 15), new Vector3(3, 0, 16), new Vector3(-4, 0, 17), new Vector3(0, 0, 21) })
            {
                yield return TapGround(place);
                Assert.That(Marker(), Is.Not.Null);
                Assert.That(Marker().transform.position.z, Is.LessThan(River.y));
                yield return Arrive();
                Assert.That(player.position.z, Is.LessThan(River.y));
                Assert.That(player.position.y, Is.EqualTo(0).Within(0.05f));
                StandAt(new Vector3(0, 0, 9));
                yield return null;
            }
            foreach (var spot in new[] { new Vector2(0.3f, 0.97f), new Vector2(0.6f, 0.9f), new Vector2(0.02f, 0.6f), new Vector2(0.97f, 0.5f) })
            {
                yield return TapAt(new Vector2(Screen.width * spot.x, Screen.height * spot.y));
                yield return Arrive();
                Assert.That(player.position.z, Is.LessThan(River.y));
                Assert.That(player.position.y, Is.EqualTo(0).Within(0.05f));
            }
        }

        [UnityTest]
        public IEnumerator AnUnsteadyFingerStillTapsAndADragStillTurnsTheView()
        {
            yield return Begin();
            screen ??= InputSystem.AddDevice<Touchscreen>();
            var place = new Vector3(0.6f, 0, 0);
            foreach (var id in new[] { 5, 6 })
            {
                var at = OnScreen(place);
                var heading = camera.transform.rotation;
                Touch(id, TouchPhase.Began, at);
                yield return null;
                // Hold for two seconds and tremble. Neither spoils the tap.
                for (var i = 0; i < 60; i++)
                {
                    Touch(id, TouchPhase.Moved, at + new Vector2(i % 2 == 0 ? 1 : -1, i % 3 - 1) * (Screen.height * 0.02f));
                    yield return null;
                }
                Assert.That(Quaternion.Angle(heading, camera.transform.rotation), Is.LessThan(0.1f));
                Touch(id, TouchPhase.Ended, at);
                yield return null;
                yield return null;
                Assert.That(Marker(), Is.Not.Null);
                yield return Arrive();
                place = new Vector3(-0.6f, 0, 2.5f);
            }

            // A real drag on the right turns the view. A drag on the left moves the stick.
            foreach (var side in new[] { 0.7f, 0.25f })
            {
                var from = new Vector2(Screen.width * side, Screen.height * 0.3f);
                var before = camera.transform.rotation;
                var stood = player.position;
                Touch(7, TouchPhase.Began, from);
                yield return null;
                for (var i = 1; i <= 6; i++)
                {
                    Touch(7, TouchPhase.Moved, from + Vector2.right * (Screen.height * 0.04f * i));
                    yield return null;
                }
                if (side > 0.5f)
                {
                    Assert.That(Quaternion.Angle(before, camera.transform.rotation), Is.GreaterThan(5));
                    Assert.That(player.position, Is.EqualTo(stood));
                }
                else Assert.That(Vector3.Distance(player.position, stood), Is.GreaterThan(0.1f));
                Touch(7, TouchPhase.Ended, from + Vector2.right * (Screen.height * 0.24f));
                yield return null;
                yield return null;
                Assert.That(Marker(), Is.Null, "A drag is not a tap");
            }

            var cancelled = OnScreen(player.position + player.forward * 2);
            Touch(8, TouchPhase.Began, cancelled);
            yield return null;
            Touch(8, TouchPhase.Canceled, cancelled);
            yield return null;
            yield return null;
            Assert.That(Marker(), Is.Null, "The phone took the touch away");
        }

        [UnityTest]
        public IEnumerator TheViewMakesRoomWhenATapEndsInFrontOfATree()
        {
            yield return Begin();
            var rig = camera.GetComponent<TrailCamera>();
            // A trunk stands right behind this spot, so the view looks steeply down.
            StandAt(new Vector3(-3.57f, 0, 4.52f));
            yield return null;
            Assert.That(Away(), Is.LessThan(2));
            yield return TapGround(player.position + Vector3.forward * 0.3f);
            yield return Arrive();
            var stood = player.position;
            for (var i = 0; i < 60; i++) yield return null;
            Assert.That(Away(), Is.GreaterThan(3), "Still looking down on the explorer");
            Assert.That(player.position, Is.EqualTo(stood));

            // An open view, or one the child has just turned, stays as it is.
            var settled = rig.View;
            rig.MakeRoom(player.position, 180);
            for (var i = 0; i < 10; i++) yield return null;
            Assert.That(Quaternion.Angle(settled, rig.View), Is.LessThan(0.1f));
            StandAt(new Vector3(-3.57f, 0, 4.52f));
            rig.Turn(5);
            var chosen = rig.View;
            rig.MakeRoom(player.position, 180);
            for (var i = 0; i < 10; i++) yield return null;
            Assert.That(Quaternion.Angle(chosen, rig.View), Is.LessThan(0.1f));

            float Away() => Vector3.ProjectOnPlane(camera.transform.position - player.position, Vector3.up).magnitude;
        }

        // Each of these walks ends beside a trunk that is just behind the view.
        [UnityTest]
        public IEnumerator WalkingUpToATreeEndsWithAClearView()
        {
            yield return Begin();
            var guide = Object.FindAnyObjectByType<TrailGuide>();
            foreach (var (yaw, across) in new[] { (90, 0.75f), (120, 0.4f), (210, 0.25f) })
            {
                StandAt(new Vector3(-6.5f, 0, 5));
                player.GetComponent<TrailWalker>().Place(player.position, yaw);
                camera.GetComponent<TrailCamera>().SnapTo(player);
                yield return null;
                guide.Go(new Vector2(Screen.width * across, Screen.height * 0.45f), camera);
                Assert.That(guide.Leading);
                yield return Arrive();
                for (var i = 0; i < 45; i++) yield return null;
                var away = Vector3.ProjectOnPlane(camera.transform.position - player.position, Vector3.up).magnitude;
                Assert.That(away, Is.GreaterThan(2.3f), $"Looking down at {player.position} after facing {yaw}");
            }
        }

        [UnityTest]
        public IEnumerator TheRingStopsShowingThroughBeforeItCanCoverAnyone()
        {
            yield return Begin();
            StandAt(Vector3.zero);
            yield return null;
            yield return TapGround(new Vector3(0, 0, 4));
            var ring = Marker().GetComponent<Renderer>();
            var companion = Object.FindAnyObjectByType<TrailCompanion>().transform;
            var look = new MaterialPropertyBlock();
            var place = ring.transform.position;
            var far = 0f;
            while (Marker())
            {
                ring.GetPropertyBlock(look);
                var reach = look.GetFloat("_Reach");
                foreach (var body in new[] { player.position, companion.position })
                    // The ring's radius and a body's width.
                    Assert.That(reach, Is.LessThanOrEqualTo(Mathf.Max(0, new Vector2(body.x - place.x, body.z - place.z).magnitude - 0.98f)));
                far = Mathf.Max(far, reach);
                yield return null;
            }
            Assert.That(far, Is.EqualTo(1), "From afar it shows through plants");
        }

        [UnityTest]
        public IEnumerator ADoubleTapOnBackDoesNotSendTheExplorerAway()
        {
            yield return Begin();
            StandAt(GameObject.Find("RiverKeeper").transform.position - Vector3.forward * 1.8f);
            yield return null;
            yield return Tap("Interact");
            var back = Center("Back");
            yield return Tap("Back");
            yield return TapAt(back);
            Assert.That(GameObject.Find("Discovery"), Is.Null);
            Assert.That(Marker(), Is.Null);
            yield return StaysPut();
        }

        [Test]
        public void ARouteGoesAroundAWallWithoutCuttingItsCorner()
        {
            // A wall across the middle with a gap on the right.
            bool Clear(Vector2 at) => Mathf.Abs(at.y) > 0.5f || at.x > 3;
            var map = new TrailMap(new Rect(-5, -5, 10, 10), 0.25f, Clear);
            var route = new List<Vector2>();
            Assert.That(map.Route(new Vector2(-3, -3), new Vector2(-3.1f, 3.1f), route));
            Assert.That(route[route.Count - 1], Is.EqualTo(new Vector2(-3.1f, 3.1f)));
            Assert.That(route.Count, Is.LessThan(8), "Only the corners");
            var from = new Vector2(-3, -3);
            foreach (var to in route)
            {
                for (var t = 0f; t <= 1; t += 0.02f) Assert.That(Clear(Vector2.Lerp(from, to, t)), $"{from} to {to}");
                from = to;
            }
        }

        [Test]
        public void ARouteToAnIslandEndsAtTheClosestShoreAndNowhereIsRefused()
        {
            Func<Vector2, bool> split = at => Mathf.Abs(at.x) > 1;
            var map = new TrailMap(new Rect(-5, -5, 10, 10), 0.5f, split);
            var route = new List<Vector2>();
            Assert.That(map.Route(new Vector2(-3, 0), new Vector2(4, 2.2f), route));
            Assert.That(route[route.Count - 1].x, Is.EqualTo(-1.25f).Within(0.01f));
            Assert.That(route[route.Count - 1].y, Is.EqualTo(2.25f).Within(0.01f));
            Assert.That(map.Route(new Vector2(-3, 0), new Vector2(90, 90), route), "Far outside the map");
            Assert.That(map.Route(new Vector2(0.4f, 0), new Vector2(-3, 0), route), "Starting in a tight spot");
            Assert.That(new TrailMap(new Rect(0, 0, 2, 2), 0.5f, _ => false).Route(Vector2.one, Vector2.zero, route), Is.False);
        }

        IEnumerator Begin()
        {
            yield return ChooseTap();
            yield return Tap("Explore");
            // Taps rest for a moment after the controls appear.
            yield return new WaitForSecondsRealtime(0.55f);
        }

        IEnumerator ChooseTap()
        {
            yield return Tap("Settings");
            yield return Tap("Walking tab");
            CheckLabels();
            yield return Tap("Walk by tap");
            yield return Tap("Done");
        }

        Vector2 OnScreen(Vector3 place) => camera.WorldToScreenPoint(place);

        IEnumerator TapGround(Vector3 place)
        {
            yield return new WaitForSecondsRealtime(0.55f);
            var at = OnScreen(place);
            Assert.That(new Rect(0, 0, Screen.width, Screen.height).Contains(at), $"{place} is not on screen");
            yield return TapAt(at);
        }

        // No button covers this point.
        static bool Bare(Vector2 at)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = at }, hits);
            return hits.Count > 0 && hits[0].gameObject.GetComponentInParent<DragSurface>();
        }

        static GameObject Marker() => GameObject.Find("Walk marker");

        IEnumerator Arrive()
        {
            var guide = Object.FindAnyObjectByType<TrailGuide>();
            for (var i = 0; i < 400 && guide.Leading; i++) yield return null;
            Assert.That(guide.Leading, Is.False, $"Still walking at {player.position}");
        }

        IEnumerator StaysPut()
        {
            var stood = player.position;
            for (var i = 0; i < 15; i++) yield return null;
            Assert.That(player.position, Is.EqualTo(stood));
        }

        IEnumerator GoTo(string landmark, string verb)
        {
            yield return GoTo(GameObject.Find(landmark).GetComponent<BoxCollider>().bounds.center,
                () => GameObject.Find("Interact") && Verb() == verb);
            Assert.That(Verb(), Is.EqualTo(verb));
        }

        // Tap the place when it is in view, or a nearby spot in that direction to turn toward it first.
        IEnumerator GoTo(Vector3 place, Func<bool> there = null)
        {
            there ??= () => new Vector2(place.x - player.position.x, place.z - player.position.z).magnitude < 0.3f;
            for (var i = 0; i < 8 && !there(); i++)
            {
                var at = camera.WorldToScreenPoint(place);
                var view = new Rect(Screen.width * 0.02f, Screen.height * 0.02f, Screen.width * 0.96f, Screen.height * 0.8f);
                var way = Vector3.ProjectOnPlane(place - player.position, Vector3.up).normalized;
                var spot = at.z > 0 && view.Contains(at) && Bare(at) ? place : player.position + way * 1.1f;
                if (!Bare(OnScreen(spot))) spot = player.position + Quaternion.Euler(0, 35, 0) * way * 1.1f;
                if (!Bare(OnScreen(spot))) spot = player.position + Quaternion.Euler(0, -35, 0) * way * 1.1f;
                yield return TapGround(spot);
                yield return Arrive();
                yield return null;
            }
            Assert.That(there(), $"Did not reach {place} from {player.position}");
        }
    }
}
