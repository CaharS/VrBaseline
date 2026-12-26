using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Two lines of a panel: how much is seen of the things in the player's real room, and what bumps into them. Both are the
    // player's own and the same in every experience.
    public sealed class RealThingsRows
    {
        const float LabelWidth = 146f;
        const float Fainter = 0.25f;
        const float Faintest = 0.25f;

        readonly RealFurniture _furniture;
        readonly TextMeshProUGUI _label;
        readonly Button _fainter;
        readonly Button _hide;
        readonly Button _solid;
        readonly TextMeshProUGUI _contact;
        RealThingsLook _look;

        // Line: the first of the two, the other one follows below it.
        public RealThingsRows(RectTransform panel, Rect line, float gap, float fontSize, RealFurniture furniture)
        {
            _furniture = furniture;
            _label = PanelUi.CreateText(panel, "Real Things", new Rect(line.x, line.y, LabelWidth, line.height), fontSize, TextAlignmentOptions.MidlineLeft);
            float width = (line.width - LabelWidth - 3f * gap) / 3f;
            var area = new Rect(line.x + LabelWidth + gap, line.y, width, line.height);
            _fainter = PanelUi.CreateButton(panel, "Fainter", "Fainter", area, fontSize, () => SetOpacity(Mathf.Max(Faintest, Room.opacity - Fainter)));
            area.x += width + gap;
            _hide = PanelUi.CreateButton(panel, "Hide", "Hide", area, fontSize, () => SetOpacity(0f));
            area.x += width + gap;
            _solid = PanelUi.CreateButton(panel, "Solid", "Solid", area, fontSize, () => SetOpacity(1f));
            _contact = PanelUi.CreateButton(panel, "Contact", "", new Rect(line.x, line.yMax + gap, line.width, line.height), fontSize, SwitchContact)
                .GetComponentInChildren<TextMeshProUGUI>();
        }

        RealRoom Room => _furniture.Room;

        // Look: what the experience says about them.
        public void Show(RealThingsLook look)
        {
            _look = look;
            Refresh();
        }

        void SetOpacity(float opacity)
        {
            Room.opacity = opacity;
            _furniture.ApplyThings();
            Refresh();
        }

        void SwitchContact()
        {
            Room.contact = Room.contact switch
            {
                RealThingsContact.WhatIPutDown => RealThingsContact.Everything,
                RealThingsContact.Everything => RealThingsContact.Nothing,
                _ => RealThingsContact.WhatIPutDown,
            };
            _furniture.ApplyThings();
            Refresh();
        }

        void Refresh()
        {
            float opacity = Room.opacity;
            _label.text = _look == RealThingsLook.Hidden ? "Real things: not here" : opacity <= 0f ? "Real things: hidden" : $"Real things: {Mathf.RoundToInt(opacity * 100f)}%";
            _fainter.interactable = opacity > Faintest;
            _hide.interactable = opacity > 0f;
            _solid.interactable = opacity < 1f;
            _contact.text = Room.contact switch
            {
                RealThingsContact.WhatIPutDown => "What I put down stays on them",
                RealThingsContact.Everything => "Everything bumps into them",
                _ => "Nothing touches them",
            };
        }
    }
}
