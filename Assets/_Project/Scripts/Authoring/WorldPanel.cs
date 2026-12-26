using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Sky, light and fog. Takes the place of the property panel while nothing is selected.
    public sealed class WorldPanel : FieldPanel
    {
        const string Help = "Select an object to change it instead";

        static readonly string[] s_Tabs = { "Moods", "Sky", "Light", "Fog" };

        static readonly IReadOnlyList<SettingField>[] s_Fields =
        {
            Array.Empty<SettingField>(),
            SettingsSchema.Pick(typeof(EnvironmentData), nameof(EnvironmentData.sky), nameof(EnvironmentData.skyColor)),
            SettingsSchema.Pick(typeof(EnvironmentData), nameof(EnvironmentData.sunRotation), nameof(EnvironmentData.sunIntensity), nameof(EnvironmentData.sunColor),
                nameof(EnvironmentData.ambientColor)),
            SettingsSchema.Pick(typeof(EnvironmentData), nameof(EnvironmentData.fog), nameof(EnvironmentData.fogStart), nameof(EnvironmentData.fogEnd), nameof(EnvironmentData.skyColor)),
        };

        int _tab;
        EnvironmentData _environment;
        bool _writing;

        public WorldPanel(Transform parent, float metersPerUnit, Camera eventCamera, ExperienceLoader loader, EditTools tools, PromptPanel prompt, IPanelPointer pointer)
            : base(parent, metersPerUnit, eventCamera, loader, tools, prompt, pointer)
        {
            Actions.Back = () => Go(Page.Fields);
            Actions.Tab = tab =>
            {
                _tab = tab;
                Go(Page.Fields);
            };
        }

        protected override bool HasSource => _environment != null;

        protected override string Where => "World " + _tab;

        protected override object SourceOf(SettingField field) => _environment;

        public void Open(ExperienceDocument document)
        {
            Document = document;
            View.Root.SetActive(true);
            Read();
            Go(Page.Fields);
        }

        public void Close()
        {
            if (View.Root != null)
                View.Root.SetActive(false);
        }

        // The document may be different now.
        public void Refresh()
        {
            if (!IsOpen || _writing)
                return;
            Read();
            if (Body == Page.Choices)
                ShowPage();
            else
                ShowValues();
        }

        // A copy: the document keeps what it was before a change.
        void Read() => _environment = ExperienceJson.To<EnvironmentData>(ExperienceJson.From(Document.Data.environment));

        protected override void ShowPage()
        {
            Turning = false;
            if (_tab == 0 && Body == Page.Fields)
            {
                AskMood();
                return;
            }
            View.Clear();
            View.ShowTitle("World", Body == Page.Colors, null);
            if (Body != Page.Colors)
                View.ShowTabs(s_Tabs, _tab);
            switch (Body)
            {
                case Page.Fields:
                    Fields = new List<SettingField>(s_Fields[_tab]);
                    ShowRows();
                    View.ShowDescription(Help);
                    break;
                case Page.Choices:
                    ShowChoices();
                    View.ShowDescription("Gravity and ways of moving are in the settings on the wrist");
                    break;
                case Page.Colors:
                    ShowColorPage();
                    break;
            }
        }

        void AskMood()
        {
            var choices = new List<Choice>();
            foreach (SkyMoods.Mood mood in SkyMoods.All)
            {
                choices.Add(new Choice
                {
                    Label = mood.Name,
                    Description = mood.Description,
                    IsChosen = () => SkyMoods.IsNow(mood, _environment),
                    Choose = () => Edit("Change sky to " + mood.Name.ToLowerInvariant(), environment => SkyMoods.Apply(mood, environment)),
                });
            }
            Ask("", choices);
        }

        protected override void WriteEach(SettingField field, Func<object, object> change, bool counts = false)
        {
            Edit("Change " + field.Label.ToLowerInvariant(), environment => field.SetValue(environment, change(field.GetValue(environment))), GoesOn(field, counts));
            Remember(field, counts);
        }

        void Edit(string label, Action<EnvironmentData> edit, bool continues = false)
        {
            _writing = true;
            try
            {
                Tools.Change(label, () => Document.ChangeEnvironment(label, edit), continues);
            }
            finally
            {
                _writing = false;
            }
            Refresh();
        }

        protected override void OnTurnEnded() => Refresh();

        protected override bool IsFilter(SettingField field) => false;

        protected override IEnumerable<string> CollectWords(SettingField field) => Array.Empty<string>();
    }
}
