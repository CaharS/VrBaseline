using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class SocketSettings : IScaledSettings
    {
        public string[] acceptTags = { TagFilter.AnyTag };
        [Range(0.02f, 1f)] public float radius = 0.08f;
        public bool locked;
        public bool pullResistance;
        [Range(0f, 50f)] public float holdKg = 8f;
        public bool slipWhenTooWeak = true;
        public bool keepPlacedPose;
        // Takes a fitting object straight out of the hand that brings it. When the socket sits on a handle, such
        // as a bowstring, the hand goes on holding the handle.
        public bool takesFromHand;
        // Leaves alone what flies or rolls by; only something a hand lets go here goes in.
        public bool onlyFromHand;
        // Above 0: hands take the object out only this far ahead of the socket or further, so that the handle the
        // socket sits on stays free to grab.
        [Range(0f, 0.5f)] public float takeOutAhead;
        // Heavier objects do not fit. 0 = any weight.
        [Range(0f, 100f)] public float maxKg;
        // Optional: an object of this template is already in the socket at the start.
        [TemplateId] public string startWith = "";

        public void Scale(float factor)
        {
            radius *= factor;
            takeOutAhead *= factor;
        }
    }
}
