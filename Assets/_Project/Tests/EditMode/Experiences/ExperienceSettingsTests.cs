using NUnit.Framework;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Tests.Experiences
{
    public class ExperienceSettingsTests
    {
        [Test]
        public void RoundTripKeepsValues()
        {
            var settings = new ExperienceSettings();
            settings.player.smoothMove = false;
            settings.player.teleport = false;
            settings.player.gravity = false;
            settings.player.fly = true;
            settings.player.handMode = HandMode.AlwaysSolid;
            settings.player.remoteGrab = true;
            settings.player.physicalHead = true;
            settings.player.fallDetection = FallDetectionMethod.HeadRay;
            settings.player.fadeOnFall = true;
            settings.player.restartAfterFall = true;
            settings.objectGravity = false;
            settings.objectWeight = false;
            settings.oneHandLiftKg = 25f;
            settings.objectEco = false;
            settings.player.turn = TurnMode.Smooth;
            settings.player.stance = Stance.Seated;
            settings.player.moveSpeed = 3.5f;
            settings.player.body = BodyKind.CameraDrone;
            settings.player.zoom = 2.5f;

            ExperienceSettings loaded = ExperienceSettings.FromJson(settings.ToJson());

            Assert.IsFalse(loaded.player.smoothMove);
            Assert.IsFalse(loaded.player.teleport);
            Assert.IsFalse(loaded.player.gravity);
            Assert.IsTrue(loaded.player.fly);
            Assert.AreEqual(HandMode.AlwaysSolid, loaded.player.handMode);
            Assert.IsTrue(loaded.player.remoteGrab);
            Assert.IsTrue(loaded.player.physicalHead);
            Assert.AreEqual(FallDetectionMethod.HeadRay, loaded.player.fallDetection);
            Assert.IsTrue(loaded.player.fadeOnFall);
            Assert.IsTrue(loaded.player.restartAfterFall);
            Assert.IsFalse(loaded.objectGravity);
            Assert.IsFalse(loaded.objectWeight);
            Assert.AreEqual(25f, loaded.oneHandLiftKg);
            Assert.IsFalse(loaded.objectEco);
            Assert.AreEqual(TurnMode.Smooth, loaded.player.turn);
            Assert.AreEqual(Stance.Seated, loaded.player.stance);
            Assert.AreEqual(3.5f, loaded.player.moveSpeed);
            Assert.AreEqual(BodyKind.CameraDrone, loaded.player.body);
            Assert.AreEqual(2.5f, loaded.player.zoom);
        }

        [Test]
        public void MissingFieldsKeepDefaults()
        {
            ExperienceSettings loaded = ExperienceSettings.FromJson("{\"player\":{\"teleport\":false}}");

            var defaults = new PlayerSettings();
            Assert.IsFalse(loaded.player.teleport);
            Assert.AreEqual(defaults.smoothMove, loaded.player.smoothMove);
            Assert.AreEqual(defaults.turn, loaded.player.turn);
            Assert.AreEqual(defaults.moveSpeed, loaded.player.moveSpeed);
            Assert.AreEqual(defaults.snapTurnAngle, loaded.player.snapTurnAngle);
            Assert.AreEqual(defaults.gravity, loaded.player.gravity);
            Assert.AreEqual(defaults.fly, loaded.player.fly);
            Assert.AreEqual(defaults.handMode, loaded.player.handMode);
            Assert.AreEqual(BodyKind.PlayersChoice, loaded.player.body);
            Assert.AreEqual(1f, loaded.player.zoom);
            Assert.AreEqual(defaults.grab, loaded.player.grab);
            Assert.AreEqual(defaults.remoteGrab, loaded.player.remoteGrab);
            Assert.IsFalse(loaded.player.physicalHead);
            Assert.AreEqual(FallDetectionMethod.Combined, loaded.player.fallDetection);
            Assert.IsFalse(loaded.player.fadeOnFall);
            Assert.IsFalse(loaded.player.restartAfterFall);
            Assert.IsTrue(loaded.objectPhysics);
            Assert.IsTrue(loaded.objectGravity);
            Assert.IsTrue(loaded.objectWeight);
            Assert.AreEqual(12f, loaded.oneHandLiftKg);
            Assert.IsTrue(loaded.objectEco);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("{}")]
        public void EmptyInputGivesDefaults(string json)
        {
            ExperienceSettings loaded = ExperienceSettings.FromJson(json);

            Assert.IsNotNull(loaded.player);
            Assert.AreEqual(new PlayerSettings().turn, loaded.player.turn);
        }
    }
}
