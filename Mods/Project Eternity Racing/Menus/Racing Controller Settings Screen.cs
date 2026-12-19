using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The options' 99_Options_Controls, CONTROLLER SETTINGS: the shared frame, the heading, the control set's choice box (Config 1 to 3), the controller
    /// (xbox_control, 512 pixels square) and its labels, and the button bar, the heading, the box and the controller fading in as the scene opens.
    /// The labels sit in the scene's Preset1 panel, from 327 to 1011 across and 384 pixels high from 200 down, each 0.35088 of its width and 0.08333
    /// of its height; each gives its button's command in the chosen set, as FISeqAct_BuildControllerSettingString does, or None.
    /// Left and right change the set, which goes straight to the player's options; cancel saves them and goes back.
    /// </summary>
    public sealed class RacingControllerSettingsScreen : GameScreen
    {
        private const float HeadingTextScale = 0.75f;
        private const string HeadingText = "CONTROLLER SETTINGS";
        private const string ControlSetsIniPath = "Content/Racing/Racing Control Sets.ini";
        private const string UnboundCommand = "None";
        private const float PanelLeft = 327f;
        private const float PanelTop = 200f;
        private const float PanelWidth = 684f;
        private const float PanelHeight = 384f;
        private const float LabelWidthShare = 0.35088f;
        private const float CentredLabelWidthShare = 0.26754f;
        private const float LabelHeightShare = 0.08333f;
        private const float ControllerLeftShare = 0.08333f;
        private const float ControllerTopShare = -0.13281f;
        private const float ControllerSize = 512f;

        private readonly RacingMenuSounds Sounds;
        private readonly RacingOptions Options;
        private readonly RacingMenuChoiceBox ControlSetBox;
        private readonly List<RacingControllerLabel> ListLabel;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private RacingMenuButtonBar ButtonBar;
        private Texture2D sprController;
        private Dictionary<string, string> DicCommandNameByCommand;
        private RacingControlSet ControlSet;

        public RacingControllerSettingsScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingOptions Options)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.Options = Options;

            ControlSetBox = new RacingMenuChoiceBox(485.33096f, 144f, 794.66704f, 184.00032f);
            List<string> ListControlSetName = new List<string>();
            for (int C = 0; C < RacingControlSet.ControlSetCount; ++C)
            {
                ListControlSetName.Add("Config " + (C + 1));
            }

            ControlSetBox.SetValues(ListControlSetName, Options.ControlSetIndex);

            ListLabel = new List<RacingControllerLabel>();
            AddLabel("A", 0.77632f, 0.53125f, LabelWidthShare, RacingControllerLabel.Alignments.Left, false);
            AddLabel("B", 0.79386f, 0.39323f, LabelWidthShare, RacingControllerLabel.Alignments.Left, false);
            AddLabel("X", 0.81779f, 0.63879f, LabelWidthShare, RacingControllerLabel.Alignments.Left, false);
            AddLabel("Y", 0.74708f, 0.28906f, LabelWidthShare, RacingControllerLabel.Alignments.Left, false);
            AddLabel("RT", 0.72368f, -0.0026f, LabelWidthShare, RacingControllerLabel.Alignments.Left, false);
            AddLabel("RB", 0.72369f, 0.1224f, LabelWidthShare, RacingControllerLabel.Alignments.Left, false);
            AddLabel("LT", -0.16228f, 0.01823f, LabelWidthShare, RacingControllerLabel.Alignments.Right, false);
            AddLabel("LB", -0.17397f, 0.14323f, LabelWidthShare, RacingControllerLabel.Alignments.Right, false);
            AddLabel("LS", -0.22369f, 0.39323f, LabelWidthShare, RacingControllerLabel.Alignments.Right, false);
            AddLabel("Down", -0.26024f, 0.71875f, LabelWidthShare, RacingControllerLabel.Alignments.Right, true);
            AddLabel("Back", 0.33073f, 0.93662f, CentredLabelWidthShare, RacingControllerLabel.Alignments.Center, true);
            AddLabel("Start", 0.3421f, 0.84375f, CentredLabelWidthShare, RacingControllerLabel.Alignments.Left, false);
            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
        }

        private void AddLabel(string ButtonName, float LeftShare, float TopShare, float WidthShare, RacingControllerLabel.Alignments Alignment, bool IsVerticallyCentered)
        {
            Rectangle Box = new Rectangle((int)(PanelLeft + LeftShare * PanelWidth), (int)(PanelTop + TopShare * PanelHeight), (int)(WidthShare * PanelWidth), (int)(LabelHeightShare * PanelHeight));
            ListLabel.Add(new RacingControllerLabel(ButtonName, Box, Alignment, IsVerticallyCentered));
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);
            sprController = Content.Load<Texture2D>("Racing/Menus/Controller Layout");
            DicCommandNameByCommand = IniFile.ReadFromFile(ControlSetsIniPath).ReadHeader("Command Names");
            ControlSet = new RacingControlSet(Options.ControlSetIndex);

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            ButtonBar = new RacingMenuButtonBar(ListButtonHint);
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Frame.Update(gameTime);
            SceneFadeIn.Update(DeltaTime);
            Sounds.Update(DeltaTime);

            if (InputHelper.InputCancelPressed())
            {
                Options.SaveOptions();
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
                return;
            }

            int Direction = ControlSetBox.UpdateSelection();
            if (Direction != 0)
            {
                Sounds.PlayListMove(Direction);
                Options.ControlSetIndex = ControlSetBox.SelectedIndex;
                ControlSet = new RacingControlSet(Options.ControlSetIndex);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Frame.Draw(g);
            float Opacity = SceneFadeIn.GetOpacity();

            Art.UseText(RacingMenuTextMaterial.Plain);
            Rectangle HeadingRegion = RacingMenuFrame.HeadingRegion;
            float HeadingHeight = HeadingTextScale * RaceHudLayout.GetCellHeight(Art.TitleFont);
            RaceHudLayout.DrawTopLeftText(g, Art.TitleFont, HeadingText, new Vector2(HeadingRegion.Left, HeadingRegion.Top), HeadingHeight, Color.White * Opacity);

            ControlSetBox.Draw(g, Art, true, Opacity);

            float ControllerLeft = PanelLeft + ControllerLeftShare * PanelWidth;
            float ControllerTop = PanelTop + ControllerTopShare * PanelHeight;
            Art.UsePicture();
            RacingMenuArt.DrawFaces(g, sprController, new Rectangle(0, 0, sprController.Width, sprController.Height), ControllerLeft, ControllerTop, ControllerLeft + ControllerSize,
                ControllerTop + ControllerSize, 0f, Opacity);

            foreach (RacingControllerLabel ActiveLabel in ListLabel)
            {
                string Command = ControlSet.GetCommand(ActiveLabel.ButtonName);
                if (Command.Length == 0)
                {
                    Command = UnboundCommand;
                }

                ActiveLabel.Draw(g, Art, DicCommandNameByCommand[Command], Opacity);
            }

            ButtonBar.Draw(g, Art, 1f);

            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
