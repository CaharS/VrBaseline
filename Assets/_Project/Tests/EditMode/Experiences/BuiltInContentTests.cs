using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Tests.Experiences
{
    public class BuiltInContentTests
    {
        GameObject _root;
        ObjectPalette _palette;

        static string Read(string path) => File.ReadAllText(Path.Combine(Application.streamingAssetsPath, path));

        static Dictionary<string, JObject> Templates() =>
            ExperienceJson.ParseFile<TemplateLibrary>(Read(ContentFiles.PlatformTemplates)).templates;

        static IEnumerable<string> IndexedFiles() =>
            ExperienceLibrary.ReadIndex(Read(ContentFiles.BuiltInIndex)).Select(entry => entry.Location);

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root");
            _palette = UnityEditor.AssetDatabase.LoadAssetAtPath<ObjectPalette>("Assets/_Project/Config/ObjectPalette.asset");
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void IndexEntriesAreComplete()
        {
            List<LibraryEntry> entries = ExperienceLibrary.ReadIndex(Read(ContentFiles.BuiltInIndex));

            Assert.IsNotEmpty(entries);
            CollectionAssert.AllItemsAreUnique(entries.Select(entry => entry.Manifest.id));
            foreach (LibraryEntry entry in entries)
            {
                Assert.IsNotEmpty(entry.Manifest.id, entry.Location);
                Assert.IsNotEmpty(entry.Manifest.name, entry.Location);
                Assert.IsNotEmpty(entry.Manifest.author, entry.Location);
            }
        }

        [TestCase("crate", true)]
        [TestCase("ball", true)]
        [TestCase("magazine", true)]
        [TestCase("table", false)]
        [TestCase("door", false)]
        [TestCase("hover-platform", false)]
        public void LooseObjectsHaveWeightWhileEditing(string template, bool loose) =>
            Assert.AreEqual(loose, ObjectBuilder.IsLoose(new TemplateResolver(Templates()).ResolveTemplate(template)));

        // An experience that makes the player a vehicle builds this one when it has none of its own.
        [TestCase("drone", "vehicle", new[] { "frame" })]
        [TestCase("camera-drone", "vehicle", new[] { "frame", "camera" })]
        [TestCase("rc-car", "car", new[] { "front-left", "front-right", "back-left", "back-right" })]
        public void ThePlayerCanBe(string template, string drives, string[] parts)
        {
            ObjectData vehicle = new TemplateResolver(Templates()).ResolveTemplate(template);
            CollectionAssert.IsSubsetOf(new[] { drives, "vehicle-body" }, vehicle.behaviours.Keys);
            CollectionAssert.IsSubsetOf(parts, vehicle.children.Keys, "parts that move on their own");
            var body = ExperienceJson.To(vehicle.behaviours["vehicle-body"].settings, typeof(VehicleBodySettings)) as VehicleBodySettings;
            Assert.AreEqual(template != "rc-car", body.fixedCamera);
            Assert.AreEqual(template == "camera-drone", body.gimbal);
        }

        [TestCase("drone-remote", "drone", "camera-drone")]
        [TestCase("car-remote", "rc-car")]
        public void ARemoteSteersWhatItIsMadeFor(string remote, params string[] vehicles)
        {
            var resolver = new TemplateResolver(Templates());
            var settings = ExperienceJson.To(resolver.ResolveTemplate(remote).behaviours["remote-control"].settings, typeof(RemoteControlSettings)) as RemoteControlSettings;
            foreach (string vehicle in vehicles)
                CollectionAssert.Contains(resolver.ResolveTemplate(vehicle).tags, settings.vehicleTag);
        }

        // Every gate brings out the next, and starting over brings back the first. The rally goes round and round.
        [TestCase("little-drone", BodyKind.Drone, "drone", "done")]
        [TestCase("tabletop-rally", BodyKind.Car, "car", "gate-1")]
        public void TheCourseLeadsFromGateToGate(string file, BodyKind body, string vehicle, string afterLast)
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile(file)));
            int gates = data.objects.Keys.Count(id => id.StartsWith("gate-"));
            bool Linked(string from, string to) => data.links.Values.Any(link => link.from == from && link.to == to);

            Assert.AreEqual(body, data.settings.player.body);
            Assert.Greater(gates, 5);
            for (int i = 1; i <= gates; i++)
            {
                Assert.IsTrue(Linked($"gate-{i}:area.entered", $"gate-{i}:visibility.hide"), i + " stays");
                Assert.IsTrue(Linked($"gate-{i}:area.entered", (i < gates ? $"gate-{i + 1}" : afterLast) + ":visibility.show"), i + " leads nowhere");
                Assert.IsTrue(Linked(vehicle + ":vehicle-body.entered", $"gate-{i}:visibility.{(i == 1 ? "show" : "hide")}"), i + " is not put back");
            }
        }

        [Test]
        public void EveryLoadOfTheCraneHasAPlaceThatCounts()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("crane-operator")));
            var resolver = new TemplateResolver(data.templates, Templates());
            string[] loads = data.objects.Keys.Where(id => resolver.Resolve(data.objects[id]).tags.Contains("load")).ToArray();
            float jobs = data.objects["jobs"].SelectToken("behaviours.resource.settings.amount").Value<float>();

            Assert.AreEqual(jobs, loads.Length);
            foreach (string load in loads)
            {
                ObjectData place = resolver.Resolve(data.objects["place-" + load]);
                CollectionAssert.IsSubsetOf(place.behaviours["area"].settings["tags"].Values<string>(), resolver.Resolve(data.objects[load]).tags, load);
                Assert.IsTrue(data.links.Values.Any(link => link.from == $"place-{load}:area.entered" && link.to == "jobs:consumer.use"), load);
            }
        }

        [Test]
        public void EveryTargetOfTheRangeCounts()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("shooting-range")));
            string[] targets = new TemplateResolver(data.templates, Templates()).Resolve(data.objects["gallery"]).children.Keys.ToArray();

            Assert.AreEqual(10, targets.Length);
            foreach (string target in targets)
                foreach (string counter in new[] { "score:", "medals:" })
                    Assert.AreEqual(1, data.links.Values.Count(link => link.from == $"gallery/{target}:consumer.used" && link.to.StartsWith(counter) && link.to.EndsWith(".start")), target + " " + counter);
        }

        // From the drawer to the open air: every step brings the next one within reach.
        [Test]
        public void TheEscapeRoomCanBeSolved()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("escape-room")));
            var resolver = new TemplateResolver(data.templates, Templates());
            void Linked(string from, string to) => Assert.IsTrue(data.links.Values.Any(link => link.from == from && link.to == to), from + " does not reach " + to);
            Color DiscColor(string id) => resolver.Resolve(data.objects[id]).children["disc"].color;

            Assert.AreEqual(DiscColor("clue"), DiscColor("valve-2"), "the clue shows the right valve");
            Assert.AreNotEqual(DiscColor("valve-1"), DiscColor("valve-2"));
            Assert.AreNotEqual(DiscColor("valve-3"), DiscColor("valve-2"));
            Linked("valve-2:mechanism.reachedMax", "secret:consumer.use");
            Linked("secret:consumer.used", "key:visibility.show");
            Linked("secret:resource.fraction", "picture:mover.speed");
            Linked("key-lock:socket.filled", "cupboard-front:mover.speed");

            string[] fuses = data.objects.Keys.Where(id => id.StartsWith("fuse-") && data.objects.ContainsKey("slot-" + id.Substring(5))).ToArray();
            Assert.AreEqual(data.objects["fuses"].SelectToken("behaviours.resource.settings.amount").Value<int>(), fuses.Length);
            foreach (string fuse in fuses)
            {
                string slot = "slot-" + fuse.Substring(5);
                Linked("key-lock:socket.inserted", fuse + ":visibility.show");
                CollectionAssert.IsSubsetOf(resolver.Resolve(data.objects[slot]).behaviours["socket"].settings["acceptTags"].Values<string>(), resolver.Resolve(data.objects[fuse]).tags);
                Linked(slot + ":socket.inserted", "fuses:consumer.use");
                Linked(slot + ":socket.filled", slot + ":socket.locked");
            }

            Linked("fuses:resource.emptied", "current:resource.refill");
            Linked("main-switch:mechanism.reachedMin", "current:consumer.use");
            Linked("current:consumer.used", "grid:resource.refill");
            Linked("grid:resource.fraction", "gate:mover.power");
            Linked("plate:pressable.value", "gate:mover.speed");
            Linked("finish:pressable.pressed", "result:visibility.show");
        }

        // Teleporting would skip the climb, and a ledge has to catch a fall before it is a hard one.
        [Test]
        public void TheRockTowerHasToBeClimbed()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("rock-tower")));
            PlayerSettings player = data.settings.player;
            float Height(string id) => data.objects[id]["position"][1].Value<float>();
            float[] ledges = data.objects.Keys.Where(id => id.StartsWith("ledge-")).Select(Height).OrderBy(height => height).ToArray();

            Assert.IsTrue(player.climb && player.climbFatigue && player.restartAfterFall);
            Assert.IsFalse(player.teleport || player.fly);
            Assert.Greater(ledges.Length, 5);
            for (int i = 1; i < ledges.Length; i++)
                Assert.Less(ledges[i] - ledges[i - 1], 2.6f);
        }

        [Test]
        public void EveryHitAtTheFairPays()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("fairground")));
            var resolver = new TemplateResolver(data.templates, Templates());
            bool Linked(string from, string to) => data.links.Values.Any(link => link.from == from && link.to == to);
            bool Pays(string from) => data.links.Values.Any(link => link.from == from && link.to.StartsWith("turns:") && link.to.EndsWith(".use")
                && Linked(link.to.Replace(".use", ".used"), link.to.Replace("turns:", "tickets:add-").Replace(".use", ".start")));

            string[] popUps = data.objects.Keys.Where(id => id.StartsWith("balloons-pop-")).ToArray();
            string[] onWheel = resolver.Resolve(data.objects["balloons-wheel"]).children.Keys.Where(id => id.StartsWith("balloon-")).ToArray();
            string[] hoops = data.objects.Keys.Where(id => data.objects[id]["template"]?.Value<string>() == "hoop").ToArray();
            Assert.IsTrue(popUps.Length > 0 && onWheel.Length > 0 && hoops.Length > 0);
            foreach (string source in popUps.Select(id => id + "/skin").Concat(onWheel.Select(id => $"balloons-wheel/{id}/skin")).Concat(hoops.Select(id => id + "/in")))
                Assert.IsTrue(Pays(source + ":area.entered"), source);
            Assert.IsTrue(Pays("cans-floor:converter.done"));

            string[] cans = data.objects.Keys.Where(id => id.StartsWith("cans-spot-")).ToArray();
            Assert.AreEqual(data.objects["cans-left"].SelectToken("behaviours.resource.settings.amount").Value<int>(), cans.Length);
            foreach (string can in cans)
                Assert.IsTrue(Linked("cans-stack:resource.filled", can + ":spawner.spawn"), can);
        }

        [Test]
        public void EveryJuiceOrderOpensTheNext()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("juice-bar")));
            var resolver = new TemplateResolver(data.templates, Templates());
            bool Linked(string from, string to) => data.links.Values.Any(link => link.from == from && link.to == to);

            // What the three juicers make, by the tags on the bottles.
            var juices = new HashSet<string>(data.objects.Keys.Where(id => id.StartsWith("juicer-"))
                .Select(id => (string)resolver.Resolve(data.objects[id]).behaviours["converter"].settings["outputTemplate"])
                .SelectMany(id => data.templates[id]["tags"].Values<string>()));
            int orders = data.objects.Keys.Count(id => id.StartsWith("order-"));
            Assert.AreEqual(3, data.objects.Keys.Count(id => id.StartsWith("juicer-")));
            Assert.Greater(orders, 1);
            for (int i = 1; i <= orders; i++)
            {
                string order = "order-" + i, next = "order-" + (i % orders + 1), served = order + ":resource.emptied";
                ObjectData resolved = resolver.Resolve(data.objects[order]);
                string[] wishes = resolved.children.Keys.Where(id => id.StartsWith("wish-")).ToArray();
                Assert.AreEqual(wishes.Length, resolved.behaviours["resource"].settings["amount"].Value<int>(), order);
                foreach (string wish in wishes)
                    Assert.IsTrue(juices.Contains((string)resolved.children[wish].behaviours["area"].settings["tags"][0]), $"{order}/{wish}");

                Assert.IsTrue(Linked(served, order + ":visibility.hide"), order);
                Assert.IsTrue(Linked(served, $"till:pay-{wishes.Length}.start"), order);
                Assert.IsTrue(Linked(served, next + ":visibility.show"), order);
                Assert.IsTrue(Linked(served, next + ":resource.refill"), order);
                foreach (string wish in resolver.Resolve(data.objects[next]).children.Keys.Where(id => id.StartsWith("wish-")))
                    Assert.IsTrue(Linked(served, $"{next}/{wish}:visibility.show"), $"{next}/{wish}");
                Assert.IsTrue(Linked("clock:resource.emptied", order + ":visibility.hide"), order);
            }
        }

        [Test]
        public void EveryParcelHasARoof()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("sky-courier")));
            var resolver = new TemplateResolver(data.templates, Templates());
            bool Linked(string from, string to) => data.links.Values.Any(link => link.from == from && link.to == to);

            string[] parcels = data.objects.Keys.Where(id => id.StartsWith("parcel-")).Select(id => id.Substring("parcel-".Length)).ToArray();
            Assert.AreEqual(data.objects["jobs"].SelectToken("behaviours.resource.settings.amount").Value<int>(), parcels.Length);
            foreach (string id in parcels)
            {
                Assert.Contains(id, resolver.Resolve(data.objects["parcel-" + id]).tags);
                Assert.AreEqual(id, (string)resolver.Resolve(data.objects["box-" + id]).children["in"].behaviours["area"].settings["tags"][0]);
                Assert.IsTrue(Linked($"box-{id}:consumer.used", "jobs:consumer.use"), id);
                Assert.IsTrue(Linked($"lost-{id}:area.entered", $"parcel-{id}:reset.play"), id);
            }

            // A vehicle runs from a parcel in a slot inside the box around its solid parts.
            foreach (KeyValuePair<string, ObjectData> part in resolver.Resolve(data.objects["platform"]).children.Where(part => part.Key.StartsWith("cargo-")))
                Assert.IsFalse(part.Value.solid, part.Key);
        }

        [Test]
        public void TheGoalkeeperFacesEveryShotOnce()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("goalkeeper")));
            bool Linked(string from, string to) => data.links.Values.Any(link => link.from == from && link.to == to);
            int Most(string id) => data.objects[id].SelectToken("behaviours.resource.settings.max").Value<int>();

            string[] rounds = data.objects.Keys.Where(id => id.StartsWith("cannon-")).Select(id => id.Substring("cannon-".Length)).ToArray();
            Assert.AreEqual(3, rounds.Length);
            Assert.AreEqual(Most("to-come"), rounds.Sum(id => Most("shots-" + id)));
            Assert.AreEqual(Most("to-come"), Most("saved"));
            foreach (string id in rounds)
            {
                Assert.IsFalse(data.objects["cannon-" + id].SelectToken("children.muzzle.behaviours.launcher.settings.autoFire").Value<bool>(), id);
                Assert.AreEqual(1, data.links.Values.Count(link => link.to == $"cannon-{id}/muzzle:launcher.fire"), id);
                Assert.IsTrue(Linked($"shots-{id}:consumer.used", $"cannon-{id}/muzzle:launcher.fire"), id);
                Assert.IsTrue(Linked($"wait-{id}:resource.filled", $"shots-{id}:resource.refill"), id);
            }
        }

        [Test]
        public void EveryRingIsDeepEnoughForTheFall()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("skydive-rings")));
            var resolver = new TemplateResolver(data.templates, Templates());
            Assert.IsTrue(data.settings.player.physicalHead);
            Assert.IsFalse(data.settings.player.restartAfterFall);

            foreach (string course in new[] { "blue", "red" })
            {
                string[] rings = data.objects.Keys.Where(id => id.StartsWith(course + "-")).ToArray();
                Assert.AreEqual(10, rings.Length, course);
                foreach (string id in rings)
                {
                    ObjectData ring = resolver.Resolve(data.objects[id]);
                    float perStep = Mathf.Sqrt(2f * 10f * -ring.position.y) / 72f;
                    Assert.Greater(ring.children["in"].behaviours["area"].settings["size"][1].Value<float>(), 2f * perStep, id);
                    // A solid ring would be the ground the fall ends on.
                    foreach (KeyValuePair<string, ObjectData> part in ring.children.Where(part => part.Key != "in"))
                        Assert.IsFalse(part.Value.solid, id);
                    Assert.AreEqual(1, data.links.Values.Count(link => link.from == $"{id}/in:area.entered" && link.to == "rings:converter.start"), id);
                }
            }
        }

        [Test]
        public void EveryShieldAndArrivalCountsAtTheCastle()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("castle-archery")));
            var resolver = new TemplateResolver(data.templates, Templates());
            bool Linked(string from, string to) => data.links.Values.Any(link => link.from == from && link.to == to);
            float arrowStep = Templates()["bow"].SelectToken("children.string.children.nock.behaviours.spawner.settings.speed").Value<float>() / 72f;

            string[] machines = data.objects.Keys.Where(id => data.objects[id].SelectToken("children.march") != null).ToArray();
            Assert.AreEqual(9, machines.Length);
            foreach (string id in machines)
            {
                ObjectData machine = resolver.Resolve(data.objects[id]);
                KeyValuePair<string, ObjectData>[] shields = machine.children["body"].children.Where(part => part.Key.StartsWith("shield-")).ToArray();
                Assert.AreEqual(machine.behaviours["armour"].settings["max"].Value<int>(), shields.Length, id);
                foreach (KeyValuePair<string, ObjectData> shield in shields)
                {
                    Assert.IsTrue(Linked($"{id}/body/{shield.Key}/plate/in:area.entered", $"{id}:consumer.use"), id + shield.Key);
                    Assert.Greater(shield.Value.children["plate"].children["in"].behaviours["area"].settings["size"][1].Value<float>(), 2f * arrowStep, id);
                }
                Assert.IsTrue(Linked($"{id}:mover.reachedMax", "hearts:consumer.use"), id);
                Assert.IsTrue(Linked("hearts:resource.emptied", $"{id}/march:resource.empty"), id);
            }
            foreach (string wave in new[] { "wave-1", "wave-2", "wave-3" })
            {
                int size = data.objects[wave].SelectToken("behaviours.resource.settings.max").Value<int>();
                Assert.AreEqual(2 * size, data.links.Values.Count(link => link.to == wave + ":consumer.use"), wave);
            }
        }

        [Test]
        public void EveryWatchPointLeadsToTheNext()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("night-shift")));
            bool Linked(string from, string to) => data.links.Values.Any(link => link.from == from && link.to == to);

            int last = data.objects.Keys.Count(id => id.StartsWith("point-")) - 1;
            Assert.AreEqual(6, last);
            for (int i = 0; i < last; i++)
            {
                Assert.IsTrue(Linked($"point-{i}:consumer.used", $"point-{i + 1}:resource.refill"), i.ToString());
                Assert.IsTrue(Linked($"point-{i}:consumer.used", $"point-{i + 1}/beacon:visibility.show"), i.ToString());
            }
            Assert.IsTrue(Linked($"point-{last}:consumer.used", "gate:open.refill"));
            Assert.IsTrue(Linked($"point-{last}:consumer.used", "finish:resource.refill"));

            // Lamps give no light on the headset's own quality level, so the dark must never be complete.
            Assert.Greater(data.environment.ambientColor.maxColorComponent, 0.25f);
        }

        [Test]
        public void EveryChestLeadsToTheNextAndHome()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("submarine")));
            bool Linked(string from, string to) => data.links.Values.Any(link => link.from == from && link.to == to);

            int chests = data.objects.Keys.Count(id => id.StartsWith("chest-"));
            Assert.AreEqual(5, chests);
            Assert.AreEqual(chests, (int)data.objects["score"].SelectToken("behaviours.resource.settings.max"));
            for (int i = 1; i <= chests; i++)
            {
                string next = i < chests ? $"chest-{i + 1}" : "home";
                Assert.IsTrue(Linked($"chest-{i}:consumer.used", "score:converter.start"), i + " does not count");
                Assert.IsTrue(Linked($"chest-{i}:consumer.used", next + ":resource.refill"), i + " leads nowhere");
                Assert.IsTrue(Linked($"chest-{i}:consumer.used", $"way-{i + 1}:visibility.show"), i + " has no lamps after it");
            }

            // Whoever runs out of air is towed home with full tanks instead of losing the dive.
            foreach (string lost in new[] { "air", "hull" })
            {
                Assert.IsTrue(Linked(lost + ":resource.emptied", "sub:reset.play"), lost);
                Assert.IsTrue(Linked(lost + ":resource.emptied", lost + ":resource.refill"), lost);
            }
        }

        [Test]
        public void EveryPartOfTheMachineStandsUpAgain()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("chain-reaction")));
            bool Linked(string from, string to) => data.links.Values.Any(link => link.from == from && link.to == to);

            const string setUp = "stage:resource.filled";
            string[] parts = data.objects.Keys.Where(id => Regex.IsMatch(id, "^(domino|block|end|ball)-[0-9]+$")).ToArray();
            Assert.Greater(parts.Length, 25);
            foreach (string part in parts)
                Assert.IsTrue(Linked(setUp, part + ":reset.play"), part);

            // Five marks give a part that falls, the sixth a rail that stays.
            int marks = data.objects.Keys.Count(id => id.StartsWith("mark-"));
            Assert.AreEqual(6, marks);
            for (int i = 1; i <= marks; i++)
            {
                string part = i < marks ? $"gap-{i}" : "rail-3";
                Assert.IsTrue(Linked($"mark-{i}:converter.done", part + ":visibility.show"), part);
                if (i == marks)
                    continue;
                // Only what was put there: a hidden part does not know yet where it stands.
                Assert.IsTrue(Linked(setUp, $"placed-{i}:consumer.use"), part);
                Assert.IsTrue(Linked($"placed-{i}:consumer.used", part + ":reset.play"), part);
            }
        }

        [Test]
        public void EveryFruitCountsOnceWhenItIsCut()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("fruit-dojo")));
            bool Linked(string from, string to) => data.links.Values.Any(link => link.from == from && link.to == to);

            string[] thrown = data.objects.Values.Select(thrower => (string)thrower.SelectToken("behaviours.launcher.settings.projectile"))
                .Where(id => id != null).Distinct().ToArray();
            CollectionAssert.Contains(thrown, "bomb");
            string[] counted = { "cut", "cut-big" };
            foreach (string fruit in thrown.Where(id => id != "bomb"))
            {
                JObject whole = data.templates[fruit];
                Assert.IsTrue(whole["links"].Values<JProperty>().Any(link => (string)link.Value["to"] == ":visibility.hide"), fruit);
                int points = whole.SelectTokens("children.*.behaviours.spawner.settings.template")
                    .Count(half => data.templates[(string)half]["tags"].Values<string>().Any(counted.Contains));
                Assert.AreEqual(1, points, fruit);
            }

            // The board and the medals have to agree.
            Assert.IsTrue(Linked("sees-cut:area.entered", "score:converter.start"));
            Assert.IsTrue(Linked("sees-cut:area.entered", "medals:one.start"));
            Assert.IsTrue(Linked("sees-big-cut:area.entered", "score:three.start"));
            Assert.IsTrue(Linked("sees-big-cut:area.entered", "medals:three.start"));
            Assert.IsTrue(Linked("sees-bang:area.entered", "score:consumer.use"));
            Assert.IsTrue(Linked("sees-bang:area.entered", "medals:bang.use"));
        }

        [Test]
        public void TheMineCartFindsItsWayThereAndBack()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("mine-cart")));
            bool Linked(string from, string to) => data.links.Values.Any(link => link.from == from && link.to == to);

            // Each piece of the way carries the next one, the last one the turntable with the cart.
            var ways = new List<string>();
            string path = "way";
            for (JToken node = data.objects["way"]; node != null; node = node.SelectToken("children.next"))
            {
                ways.Add(path);
                path += "/next";
            }
            Assert.Greater(ways.Count, 10);
            string turntable = ways[ways.Count - 1] + "/turntable";

            for (int i = 0; i < ways.Count; i++)
            {
                Assert.IsTrue(Linked($"gate-{i + 1}:resource.amount", ways[i] + ":mover.power"), ways[i]);
                Assert.IsTrue(Linked("throttle-out:mover.value", ways[i] + ":mover.speed"), ways[i]);
                Assert.IsTrue(Linked("throttle-home:mover.value", ways[i] + ":mover.speed"), ways[i]);
                if (i < ways.Count - 1)
                    Assert.IsTrue(Linked(ways[i] + ":mover.reachedMax", $"gate-{i + 2}:resource.refill"), ways[i]);
                if (i > 0)
                    Assert.IsTrue(Linked(ways[i] + ":mover.reachedMin", $"gate-{i}:resource.refill"), ways[i]);
            }
            Assert.IsTrue(Linked(ways[ways.Count - 1] + ":mover.reachedMax", "turned:resource.refill"));
            Assert.IsTrue(Linked(turntable + ":mover.reachedMax", "go-home:resource.refill"));
            Assert.IsTrue(Linked(ways[0] + ":mover.reachedMin", "turned:resource.empty"));
            Assert.IsTrue(Linked(turntable + ":mover.reachedMin", "ready:resource.refill"));
        }

        [TestCase("twinkle", "c c g g a a g f f e e d d c")]
        [TestCase("joy", "e e f g g f e d c c d e e d d")]
        public void EveryNoteOfTheSongAsksForTheNext(string song, string melody)
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("beat-studio")));
            List<(string from, string to)> links = data.links.Values.Select(link => (link.from, link.to)).ToList();

            string[] notes = melody.Split(' ');
            for (int i = 1; i <= notes.Length; i++)
            {
                string bar = "bar-" + notes[i - 1], next = i < notes.Length ? $"{song}-{i + 1}:resource.refill" : "bravo:visibility.show";
                CollectionAssert.Contains(links, ($"{song}-{i}:resource.amount", bar + "/guide:light.intensity"));
                CollectionAssert.Contains(links, ($"{song}-{i}:consumer.used", next));
                int asked = links.IndexOf((bar + "/in:area.entered", $"{song}-{i}:consumer.use"));
                Assert.GreaterOrEqual(asked, 0);
                // One hit must not play the same note twice, so the later one is asked first.
                if (i < notes.Length && notes[i] == notes[i - 1])
                    Assert.Greater(asked, links.IndexOf((bar + "/in:area.entered", $"{song}-{i + 1}:consumer.use")));
            }
        }

        // Broken objects and links only log, so any log fails the test.
        [TestCaseSource(nameof(IndexedFiles))]
        public void BuiltInExperienceBuildsWithoutWarnings(string file)
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile(file)));
            var resolver = new TemplateResolver(data.templates, Templates());
            var builder = new ObjectBuilder(resolver, _palette, _root.transform);
            var built = new Dictionary<string, ExperienceObject>();
            foreach (KeyValuePair<string, JObject> entry in data.objects)
                built.Add(entry.Key, builder.Build(entry.Key, resolver.Resolve(entry.Value)));

            ObjectBuilder.Link(_root, path => ExperienceLoader.FindObject(built, path), data.links);

            LogAssert.NoUnexpectedReceived();
        }

        // A ball that comes back out of the net was a goal nobody believes.
        [Test]
        public void AbsorbingSurfacesDecideHowMuchThingsBounce()
        {
            var resolver = new TemplateResolver(new Dictionary<string, JObject>());
            var builder = new ObjectBuilder(resolver, _palette, _root.transform);
            JObject net = JObject.Parse(@"{ 'shape': 'Cube', 'physics': { 'bounciness': 0.05, 'absorbs': true } }");
            JObject wall = JObject.Parse(@"{ 'shape': 'Cube', 'physics': { 'bounciness': 0.05 } }");

            Collider soft = builder.Build("net", resolver.Resolve(net)).GetComponentInChildren<Collider>(true);
            Collider hard = builder.Build("wall", resolver.Resolve(wall)).GetComponentInChildren<Collider>(true);

            Assert.AreEqual(PhysicsMaterialCombine.Minimum, soft.sharedMaterial.bounceCombine);
            Assert.AreEqual(PhysicsMaterialCombine.Average, hard.sharedMaterial.bounceCombine);
        }

        // Fails after adding a template: run VrBaseline > Build Museum.
        [Test]
        public void EveryTemplateIsInTheMuseum()
        {
            var museum = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("museum")));
            foreach (string id in Templates().Keys)
                Assert.IsTrue(museum.objects.ContainsKey("item-" + id) || museum.objects.ContainsKey("board-" + id), id + " is not in the museum");
        }

        [Test]
        public void EveryTemplateIsDescribed()
        {
            foreach (KeyValuePair<string, JObject> template in Templates())
                Assert.IsNotEmpty(template.Value.Value<string>("description") ?? "", template.Key);
        }

        [Test]
        public void CoverSizeIsReadFromTheHeader()
        {
            var texture = new Texture2D(48, 32, TextureFormat.RGB24, false);
            byte[] jpeg = texture.EncodeToJPG();
            Object.DestroyImmediate(texture);

            Assert.IsTrue(CoverImage.TryReadSize(jpeg, out int width, out int height));
            Assert.AreEqual(48, width);
            Assert.AreEqual(32, height);
            Assert.IsFalse(CoverImage.TryReadSize(null, out _, out _));
            Assert.IsFalse(CoverImage.TryReadSize(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0 }, out _, out _));
        }

        // Claims to be 65535 pixels wide: never decoded.
        [Test]
        public void HugeCoversAreNotDecoded() =>
            Assert.IsNull(CoverImage.Decode(new byte[] { 0xFF, 0xD8, 0xFF, 0xC0, 0, 17, 8, 0xFF, 0xFF, 0xFF, 0xFF, 3 }));
    }
}
