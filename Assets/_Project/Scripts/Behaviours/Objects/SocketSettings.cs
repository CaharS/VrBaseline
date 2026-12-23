using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class SocketSettings : IScaledSettings
    {
        [Tooltip("What fits into it.")]
        public string[] acceptTags = { TagFilter.AnyTag };
        [Tooltip("How close an object has to be, in metres.")]
        [Range(0.02f, 1f)] public float radius = 0.08f;
        [Tooltip("Nothing can be taken out by hand.")]
        public bool locked;
        [Tooltip("Holds on to the object until it is pulled hard enough.")]
        public bool pullResistance;
        [Tooltip("How hard it holds on, in kilograms.")]
        [Range(0f, 50f)] public float holdKg = 8f;
        [Tooltip("What hangs in it slips out when it is too heavy to hold.")]
        public bool slipWhenTooWeak = true;
        [Tooltip("The object stays turned the way it was put in.")]
        public bool keepPlacedPose;
        [Tooltip("Takes a fitting object straight out of the hand. On a handle, such as a bowstring, the hand goes on holding the handle.")]
        public bool takesFromHand;
        [Tooltip("Leaves alone what flies or rolls by. Only something a hand lets go here goes in.")]
        public bool onlyFromHand;
        [Tooltip("Hands take the object out only this far ahead of the socket, so that the handle under it stays free to grab.")]
        [Range(0f, 0.5f)] public float takeOutAhead;
        [Tooltip("Heavier objects do not fit. 0 takes any weight.")]
        [Range(0f, 100f)] public float maxKg;
        [Tooltip("What is already in it at the start.")]
        [TemplateId] public string startWith = "";

        public void Scale(float factor)
        {
            radius *= factor;
            takeOutAhead *= factor;
        }
    }
}
