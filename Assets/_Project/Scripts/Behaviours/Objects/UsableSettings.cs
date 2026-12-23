using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class UsableSettings
    {
        [Tooltip("Hold works while the trigger is pressed. Toggle switches with every press.")]
        public UseMode mode = UseMode.Hold;
    }
}
