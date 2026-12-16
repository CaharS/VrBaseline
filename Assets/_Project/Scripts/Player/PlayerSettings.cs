using System;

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
        public float moveSpeed = 2f;
        public float snapTurnAngle = 45f;
        public float smoothTurnSpeed = 90f;
    }
}
