using System;
using UnityEngine;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // Field names are part of the experience data format: never rename without a migration.
    [Serializable]
    public class PlayerSettings
    {
        public bool smoothMove = true;
        public bool teleport = true;
        public bool gravity = true;
        public bool fly;
        public TurnMode turn = TurnMode.Snap;
        public Stance stance = Stance.Standing;
        public BodyKind body = BodyKind.PlayersChoice;
        public HandMode handMode = HandMode.SolidWhileGrip;
        public bool grab = true;
        public bool remoteGrab;
        // A socket on each hip that keeps what is let go there.
        public bool hipSockets = true;
        public bool physicalHead;
        public FallDetectionMethod fallDetection = FallDetectionMethod.Combined;
        public bool fadeOnFall;
        // Rushing air, streaks and rumbling hands on a long fall.
        public bool fallEffects = true;
        // Arms held out drift a long fall to where they point.
        public bool steerFall = true;
        // A hard landing ends the round: the screen stays dark until the player goes back to the start.
        public bool restartAfterFall;
        public bool climb = true;
        public bool climbFatigue;
        [Range(30f, 150f)] public float playerKg = 75f;
        // How long one fresh hand holds the full weight.
        [Range(2f, 120f)] public float climbEnduranceSeconds = 20f;
        // A hand carrying less than this recovers.
        [Range(5f, 75f)] public float climbRestKg = 40f;
        public bool vehicleVignette = true;
        // What stands in the player's own room and comes along with them.
        public RealThingsLook realThings = RealThingsLook.PlayersChoice;
        // 1 is what the eyes see. Less fits more into the view like a wide lens, more brings it closer like a telescope.
        [Range(0.4f, 4f), Step(0.1f)] public float zoom = 1f;
        [Range(0.5f, 5f)] public float moveSpeed = 2f;
        [Range(15f, 90f)] public float snapTurnAngle = 45f;
        [Range(30f, 360f)] public float smoothTurnSpeed = 90f;
        public ViewSettings view = new ViewSettings();
    }
}
