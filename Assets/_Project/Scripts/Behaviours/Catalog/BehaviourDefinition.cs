using System;
using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Behaviours.Catalog
{
    public sealed class BehaviourDefinition
    {
        IReadOnlyList<PortInfo> _ports;

        internal BehaviourDefinition(CatalogBehaviourAttribute attribute, Type componentType)
        {
            Id = attribute.Id;
            Version = attribute.Version;
            SettingsType = attribute.SettingsType;
            ComponentType = componentType;
            Name = char.ToUpperInvariant(Id[0]) + Id.Substring(1).Replace('-', ' ');
            Description = attribute.Description;
            Motion = attribute.Motion;
            Needs = attribute.Needs;
        }

        public string Id { get; }
        // For the player.
        public string Name { get; }
        public string Description { get; }
        public ObjectMotion Motion { get; }
        public IReadOnlyList<string> Needs { get; }
        public int Version { get; }
        public Type SettingsType { get; }
        public Type ComponentType { get; }

        // Asked of a component that never wakes up: while editing, objects have none.
        public IReadOnlyList<PortInfo> Ports
        {
            get
            {
                if (_ports != null)
                    return _ports;
                var probe = new GameObject("Ports") { hideFlags = HideFlags.HideAndDontSave };
                probe.SetActive(false);
                _ports = PortMap.Of(AddTo(probe, Activator.CreateInstance(SettingsType))).All;
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(probe);
                else
                    UnityEngine.Object.DestroyImmediate(probe);
                return _ports;
            }
        }

        public Component AddTo(GameObject target, object settings)
        {
            Component component = target.AddComponent(ComponentType);
            ((ICatalogBehaviour)component).Configure(settings);
            return component;
        }
    }
}
