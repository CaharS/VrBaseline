using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Experiences.Rules
{
    // One rule at work, with everything it is about found.
    sealed class LiveRule
    {
        public struct Step
        {
            public Action<EventSignal> Do;
            // Below 0 for a step that is not a wait.
            public float Wait;
        }

        // For messages: the object it is kept in and its key.
        public string Address;
        // The object that brought it along. The rules of the experience itself have none.
        public GameObject Owner;
        public bool HasOwner;
        public LiveTrigger[] Triggers;
        public Func<bool>[] Conditions;
        public bool Any;
        public bool Random;
        public Step[] Steps;
        public bool IsStopped;
        public int AddedFrame;
        int _lastPick = -1;

        public bool IsGone => HasOwner && Owner == null;

        public bool ConditionsHold()
        {
            if (Conditions.Length == 0)
                return true;
            for (int i = 0; i < Conditions.Length; i++)
            {
                if (Conditions[i]() == Any)
                    return Any;
            }
            return !Any;
        }

        // Never the same one twice in a row, when there is another.
        public int PickStep()
        {
            int pick = UnityEngine.Random.Range(0, _lastPick < 0 || Steps.Length < 2 ? Steps.Length : Steps.Length - 1);
            if (_lastPick >= 0 && Steps.Length > 1 && pick >= _lastPick)
                pick++;
            return _lastPick = pick;
        }
    }
}
