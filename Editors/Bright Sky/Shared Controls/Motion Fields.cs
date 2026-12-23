using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// The fields of a motion's key frames and of a group of texture animations, which several editors list.
    /// </summary>
    public static class MotionFields
    {
        private const int PanelWidth = 280;
        private const int LabelWidth = 100;

        public static FieldPanel CreateMotionPanel(string Title)
        {
            FieldPanel pnlMotion = new FieldPanel(typeof(MonsterMotion));
            pnlMotion.StartColumn(PanelWidth);
            FieldGroup gbMotion = pnlMotion.AddGroup(Title, LabelWidth);
            gbMotion.AddField("First key", nameof(MonsterMotion.Start));
            gbMotion.AddField("Last key", nameof(MonsterMotion.End));
            gbMotion.AddField("Speed", nameof(MonsterMotion.Speed));
            return pnlMotion;
        }

        public static ElementSection CreateMotionSection(string Title)
        {
            return new ElementSection(new List<FieldPanel> { CreateMotionPanel(Title) });
        }

        /// <summary>
        /// The frames of a group keep the property grid: each fills its thirteen values differently.
        /// </summary>
        public static ElementSection CreateTextureGroupSection()
        {
            FieldPanel pnlGroup = new FieldPanel(typeof(MonsterTextureGroup));
            pnlGroup.StartColumn(PanelWidth);
            FieldGroup gbGroup = pnlGroup.AddGroup("Group", LabelWidth);
            gbGroup.AddField("Number", nameof(MonsterTextureGroup.Number));
            gbGroup.AddField("Starts on", nameof(MonsterTextureGroup.IsEnabled));
            return new ElementSection(new List<FieldPanel> { pnlGroup });
        }
    }
}
