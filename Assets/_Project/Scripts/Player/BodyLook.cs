using System;
using UnityEngine;

namespace VrBaseline.Player
{
    // What the player has chosen to look like. Field names are part of the profile file.
    [Serializable]
    public class BodyLook
    {
        public BodyKind kind = BodyKind.FullBody;
        public Color shirt = new Color32(0x33, 0x5C, 0x80, 0xFF);
        public Color trousers = new Color32(0x33, 0x36, 0x40, 0xFF);
        public Color head = new Color32(0xED, 0xB8, 0x29, 0xFF);
    }
}
