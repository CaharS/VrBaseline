using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace VrBaseline.Experiences.Rules
{
    // When any of these things happens, if the conditions are met, do all of that. Paths start at the object the rule
    // is kept in, or with the id of an object when the experience itself keeps it.
    public class RuleData
    {
        [Tooltip("What it is called in the list. Without one it is described.")]
        public string name = "";
        public bool enabled = true;
        public TriggerData[] when = Array.Empty<TriggerData>();
        [Tooltip("On: one of the conditions is enough.")]
        public bool any;
        [JsonProperty("if")] public ConditionData[] conditions = Array.Empty<ConditionData>();
        [Tooltip("On: only one of them, another one each time.")]
        public bool random;
        [JsonProperty("do")] public ActionData[] actions = Array.Empty<ActionData>();

        // Everything in it that names an object.
        [JsonIgnore] public IEnumerable<RuleStep> Steps
        {
            get
            {
                foreach (TriggerData trigger in when)
                    yield return trigger;
                foreach (ConditionData condition in conditions)
                    yield return condition;
                foreach (ActionData action in actions)
                    yield return action;
            }
        }
    }
}
