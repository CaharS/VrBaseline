using UnityEngine;

namespace VrBaseline.Player
{
    // What the player reads about the things in their room.
    public static class RealThingWords
    {
        static readonly string[] s_Pole =
        {
            "Put the bottom end of a controller on the side of the\npole or pipe, near one end. Pull its trigger.",
            "Now near the other end, or as far as you can reach.",
            "Now the opposite side of it, anywhere.\nThat tells how thick it is.",
        };

        static readonly string[] s_Wall =
        {
            "Put the bottom end of a controller on one end\nof the wall and pull its trigger.",
            "Now the other end, or as far as you want it.",
            "Now as high as it goes, or as high as you want it.",
        };

        static readonly string[] s_Box =
        {
            "Put the bottom end of a controller on a front corner\nof its top and pull its trigger.",
            "Now the other front corner of the top.",
            "Now the back edge of the top, anywhere.",
        };

        static readonly string[] s_Table =
        {
            "Put the bottom end of a controller on a front corner\nof the table and pull its trigger.",
            "Now the other front corner.",
            "Now the back edge, anywhere.",
        };

        static readonly string[] s_Chair =
        {
            "Put the bottom end of a controller on a front corner\nof the seat and pull its trigger.",
            "Now the other front corner of the seat.",
            "Now the back edge of the seat, anywhere.",
        };

        // The ends of a wall are where the player said they are.
        public const string SameWall = "Put the bottom end of a controller on the same end\nof the wall as before and pull its trigger.";

        // What to touch, one after the other.
        public static string[] Requests(RealThingKind kind) => kind switch
        {
            RealThingKind.Pole => s_Pole,
            RealThingKind.Wall => s_Wall,
            RealThingKind.Box => s_Box,
            RealThingKind.Table => s_Table,
            _ => s_Chair,
        };

        // To start again when the touches are not possible.
        public static string Warning(RealThingKind kind) => $"That does not fit a {kind.ToString().ToLowerInvariant()}. Once more:\n" + kind switch
        {
            RealThingKind.Pole => "the side of it, near one end.",
            RealThingKind.Wall => "one end of it.",
            RealThingKind.Box => "a front corner of its top.",
            RealThingKind.Table => "a front corner.",
            _ => "a front corner of the seat.",
        };

        // Said when it is measured: the headset shows a step, but not the player's feet.
        public static string Caution(RealThing thing) =>
            thing.kind != RealThingKind.Box ? "" : thing.IsStep ? "\nStep on it slowly, best with someone near." : "\nToo high to step on: only lean on it or sit.";

        public static string Name(RealThingKind kind) => kind == RealThingKind.Box ? "Box or step" : kind.ToString();

        public static string Describe(RealThing thing)
        {
            Vector3 size = thing.size;
            return Name(thing.kind) + ", " + thing.kind switch
            {
                RealThingKind.Pole => $"{Centimetres(size.y)} cm long, {Centimetres(size.x)} cm thick",
                RealThingKind.Wall => $"{Centimetres(size.x)} cm wide, {Centimetres(size.y)} cm high",
                _ => $"{Centimetres(size.x)} x {Centimetres(size.z)} cm, {Centimetres(size.y)} cm high",
            };
        }

        public static int Centimetres(float metres) => Mathf.RoundToInt(metres * 100f);
    }
}
