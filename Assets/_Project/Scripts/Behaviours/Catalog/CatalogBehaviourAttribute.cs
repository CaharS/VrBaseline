using System;

namespace VrBaseline.Behaviours.Catalog
{
    // Registers a component in the catalog. The id is written to experience files: never change it.
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class CatalogBehaviourAttribute : Attribute
    {
        public CatalogBehaviourAttribute(string id, Type settingsType, int version = 1)
        {
            Id = id;
            SettingsType = settingsType;
            Version = version;
        }

        public string Id { get; }
        public Type SettingsType { get; }
        public int Version { get; }
    }
}
