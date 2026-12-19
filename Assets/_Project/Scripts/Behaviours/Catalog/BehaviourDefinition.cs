using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Catalog
{
    public sealed class BehaviourDefinition
    {
        internal BehaviourDefinition(CatalogBehaviourAttribute attribute, Type componentType)
        {
            Id = attribute.Id;
            Version = attribute.Version;
            SettingsType = attribute.SettingsType;
            ComponentType = componentType;
        }

        public string Id { get; }
        public int Version { get; }
        public Type SettingsType { get; }
        public Type ComponentType { get; }

        public Component AddTo(GameObject target, object settings)
        {
            Component component = target.AddComponent(ComponentType);
            ((ICatalogBehaviour)component).Configure(settings);
            return component;
        }
    }
}
