using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace VrBaseline.Behaviours.Catalog
{
    // Every [CatalogBehaviour] component in this assembly, by id. link.xml keeps them in IL2CPP builds.
    public static class BehaviourCatalog
    {
        static Dictionary<string, BehaviourDefinition> s_Definitions;

        public static IReadOnlyCollection<BehaviourDefinition> All => Definitions.Values;

        static Dictionary<string, BehaviourDefinition> Definitions => s_Definitions ??= Collect();

        public static bool TryGet(string id, out BehaviourDefinition definition) =>
            Definitions.TryGetValue(id, out definition);

        static Dictionary<string, BehaviourDefinition> Collect()
        {
            var definitions = new Dictionary<string, BehaviourDefinition>(StringComparer.Ordinal);
            foreach (Type type in typeof(BehaviourCatalog).Assembly.GetTypes())
            {
                var attribute = type.GetCustomAttribute<CatalogBehaviourAttribute>(false);
                if (attribute == null)
                    continue;
                if (!typeof(Component).IsAssignableFrom(type) || !typeof(ICatalogBehaviour).IsAssignableFrom(type))
                    Debug.LogError($"Catalog behaviour '{attribute.Id}' ({type.Name}) must be a component implementing ICatalogBehaviour.");
                else if (!definitions.TryAdd(attribute.Id, new BehaviourDefinition(attribute, type)))
                    Debug.LogError($"Catalog behaviour id '{attribute.Id}' is used twice ({type.Name}).");
            }
            return definitions;
        }
    }
}
