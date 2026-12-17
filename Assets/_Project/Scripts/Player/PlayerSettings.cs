using System;
using UnityEngine;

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
        public HandMode handMode = HandMode.SolidWhileGrip;
        public bool grab = true;
        public bool remoteGrab;
        public bool physicalHead;
        public FallDetectionMethod fallDetection = FallDetectionMethod.Combined;
        public bool fadeOnFall;
        [Range(0.5f, 5f)] public float moveSpeed = 2f;
        [Range(15f, 90f)] public float snapTurnAngle = 45f;
        [Range(30f, 360f)] public float smoothTurnSpeed = 90f;
    }
}
