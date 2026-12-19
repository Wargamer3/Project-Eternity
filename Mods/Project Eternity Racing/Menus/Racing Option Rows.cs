using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The rows of an options scene: each option's label, at half the regular font's cells, glowing purple while its choice box, beside it, has the focus.
    /// Up and down move the focus between the rows and stop at the ends; left and right change the focused option's value, which goes straight
    /// to the player's options. The scene plays the sounds and applies what the change calls for. A scene with a button above the rows takes
    /// the focus away from them while the button has it.
    /// </summary>
    public class RacingOptionRows
    {
        private const float LabelTextScale = 0.5f;

        private readonly RacingOptions Options;
        private readonly List<RacingOptionChoices.Settings> ListSetting;
        private readonly List<string> ListLabel;
        private readonly List<Vector2> ListLabelPosition;
        private readonly List<RacingMenuChoiceBox> ListChoiceBox;
        private int FocusedRowIndex;

        public RacingOptionRows(RacingOptions Options)
        {
            this.Options = Options;
            ListSetting = new List<RacingOptionChoices.Settings>();
            ListLabel = new List<string>();
            ListLabelPosition = new List<Vector2>();
            ListChoiceBox = new List<RacingMenuChoiceBox>();
            FocusedRowIndex = 0;
        }

        /// <summary>
        /// A row's label from its left and top, and its box from its left, right and bottom, its top the label's, on the 1280 by 720 screen.
        /// </summary>
        public void AddRow(RacingOptionChoices.Settings Setting, string Label, float LabelLeft, float Top, float BoxLeft, float BoxRight, float BoxBottom)
        {
            RacingMenuChoiceBox NewChoiceBox = new RacingMenuChoiceBox(BoxLeft, Top, BoxRight, BoxBottom);
            NewChoiceBox.SetValues(RacingOptionChoices.GetListValue(Setting), RacingOptionChoices.GetValueIndex(Options, Setting));
            ListSetting.Add(Setting);
            ListLabel.Add(Label);
            ListLabelPosition.Add(new Vector2(LabelLeft, Top));
            ListChoiceBox.Add(NewChoiceBox);
        }

        public bool HasFocusedRow()
        {
            return FocusedRowIndex >= 0;
        }

        public bool IsFirstRowFocused()
        {
            return FocusedRowIndex == 0;
        }

        public void FocusFirstRow()
        {
            FocusedRowIndex = 0;
        }

        public void ClearFocus()
        {
            FocusedRowIndex = -1;
        }

        public RacingOptionChoices.Settings GetFocusedSetting()
        {
            return ListSetting[FocusedRowIndex];
        }

        /// <summary>
        /// Moves the focus by the player's input. Returns -1 when it moved up, 1 when it moved down and 0 otherwise.
        /// </summary>
        public int UpdateFocus()
        {
            if (InputHelper.InputUpPressed() && FocusedRowIndex > 0)
            {
                --FocusedRowIndex;
                return -1;
            }

            if (InputHelper.InputDownPressed() && FocusedRowIndex < ListSetting.Count - 1)
            {
                ++FocusedRowIndex;
                return 1;
            }

            return 0;
        }

        /// <summary>
        /// Changes the focused option's value by the player's input. Returns -1 when it moved left, 1 when it moved right and 0 otherwise.
        /// </summary>
        public int UpdateValue()
        {
            RacingMenuChoiceBox FocusedChoiceBox = ListChoiceBox[FocusedRowIndex];
            int Direction = FocusedChoiceBox.UpdateSelection();
            if (Direction != 0)
            {
                RacingOptionChoices.SetValueIndex(Options, ListSetting[FocusedRowIndex], FocusedChoiceBox.SelectedIndex);
            }

            return Direction;
        }

        public void Draw(CustomSpriteBatch g, RacingMenuArt Art, float Opacity)
        {
            float LabelHeight = LabelTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            for (int R = 0; R < ListSetting.Count; ++R)
            {
                RacingMenuTextMaterial LabelMaterial = RacingMenuTextMaterial.Plain;
                if (R == FocusedRowIndex)
                {
                    LabelMaterial = RacingMenuTextMaterial.GlowPurple;
                }

                Art.UseText(LabelMaterial);
                RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, ListLabel[R], ListLabelPosition[R], LabelHeight, Color.White * Opacity);
                ListChoiceBox[R].Draw(g, Art, R == FocusedRowIndex, Opacity);
            }
        }
    }
}
