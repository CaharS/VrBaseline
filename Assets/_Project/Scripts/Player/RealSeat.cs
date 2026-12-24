using System;
using UnityEngine;

namespace VrBaseline.Player
{
    // The seat the player really sits in, in the room they really are in.
    [Serializable]
    public class RealSeat
    {
        // For each metre the eyes are above the floor when standing: how far they are above the seat when sitting.
        const float EyesAboveSeat = 0.48f;
        // Of the eyes of the player when standing: whoever has them higher is not sitting.
        const float HighestEyes = 0.9f;
        // Whoever leans forward or to a side still sits in it.
        const float Aside = 0.35f;
        const float Above = 0.2f;

        // Where they are when sitting upright.
        public Vector3 eyes;
        // Which way the player looks, in degrees.
        public float turn;
        public float height = 0.45f;

        public static bool IsStanding(Vector3 head, float standingEyes) => head.y > standingEyes * HighestEyes;

        // From sitting upright and looking ahead.
        public static RealSeat Of(Vector3 head, Quaternion headTurn, float standingEyes) => new RealSeat
        {
            eyes = head,
            turn = PlayerSeating.Ahead(headTurn).eulerAngles.y,
            height = Mathf.Clamp(head.y - standingEyes * EyesAboveSeat, 0.25f, 0.8f),
        };

        public bool IsAtHeight(Vector3 head) => Mathf.Abs(head.y - eyes.y) < Above;

        public bool Holds(Vector3 head)
        {
            Vector3 aside = head - eyes;
            aside.y = 0f;
            return IsAtHeight(head) && aside.sqrMagnitude < Aside * Aside;
        }
    }
}
