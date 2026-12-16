using System.Collections.Generic;

namespace VrBaseline.Authoring
{
    public sealed class SettingSection
    {
        readonly List<SettingField> _fields = new List<SettingField>();

        public SettingSection(string title)
        {
            Title = title;
        }

        public string Title { get; }
        public IReadOnlyList<SettingField> Fields => _fields;

        internal void Add(SettingField field) => _fields.Add(field);
    }
}
