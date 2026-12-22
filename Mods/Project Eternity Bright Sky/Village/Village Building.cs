using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The building of the village as a whole: the cursor over the ground, its menu, and what both show.
    /// </summary>
    public class VillageBuilding
    {
        /// <summary>
        /// The template whose meshes keep the cursor and the camera in the village.
        /// </summary>
        private const string WallTemplateName = "geo_check";
        private const int SoundMenu = 0x13;
        private const int HelpBottom = 24;

        /// <summary>
        /// Message 1021, which the American game's file left out though the building still asks for it; the text is that of the disc's other English file.
        /// </summary>
        private const string WasteText = "You need to \"Clean Up\" the parts\nthat are in the way first.";

        public readonly VillageStock Stock;
        public readonly VillageEditor Editor;
        public readonly VillageEditMenu Menu;
        public readonly VillageEditPad Pad;
        private readonly VillageEditView View;
        private readonly VillageMap Map;
        private readonly VillageAnalysis Analysis;
        private readonly StoryEventPlayer StoryEvents;

        /// <summary>
        /// Null in a village whose ground does not move.
        /// </summary>
        private readonly VillageBalanceGauge BalanceGauge;
        private readonly BrightSky2Interface Interface;
        private readonly ActionCommandWindow MessageBoard;
        private readonly MenuMessageBank Messages;

        /// <summary>
        /// The requests met when the party started to build (KeepEditAnalyze).
        /// </summary>
        private readonly List<bool> ListKeptRequest;
        private int MessageTicksLeft;

        public VillageBuilding(BrightSky2Interface Interface, VillagePlace Village, VillageStock Stock, StoryEventPlayer StoryEvents, VillageEditor Editor,
            VillageEditView View, VillageBalanceGauge BalanceGauge, VillageEditMenu Menu, ActionCommandWindow MessageBoard, MenuMessageBank Messages)
        {
            this.Interface = Interface;
            Map = Village.Map;
            Analysis = Village.Analysis;
            this.Stock = Stock;
            this.StoryEvents = StoryEvents;
            this.BalanceGauge = BalanceGauge;
            this.Editor = Editor;
            this.View = View;
            this.Menu = Menu;
            this.MessageBoard = MessageBoard;
            this.Messages = Messages;
            Pad = new VillageEditPad();
            ListKeptRequest = new List<bool>();
            MessageTicksLeft = 0;
        }

        public void SetFloor(GridFloor Floor)
        {
            Editor.SetFloor(Floor.GetTemplateCollision(WallTemplateName, GridModelPack.TypeCollision), Floor.GetTemplateCollision(WallTemplateName, GridModelPack.TypeCamera),
                Floor.Collision);
            View.SetFloor(Floor);
        }

        /// <summary>
        /// KeepEditAnalyze: what IsFutureChanged compares with.
        /// </summary>
        public void KeepAnalysis()
        {
            ListKeptRequest.Clear();
            for (int R = 0; R < Analysis.ListRequest.Count; ++R)
            {
                ListKeptRequest.Add(Analysis.IsRequestMet(R));
            }
        }

        public void Enter(Vector3 PlayerPosition, GridFloorCamera Camera)
        {
            KeepAnalysis();
            MessageTicksLeft = 0;
            Pad.Clear();
            Editor.Enter(PlayerPosition, Camera);
            if (BalanceGauge != null)
            {
                BalanceGauge.Reset();
            }
        }

        /// <summary>
        /// The party walks again.
        /// </summary>
        public void Leave()
        {
            CloseMessage();
            View.Leave();
            Map.UpdateBalance(false);
        }

        /// <summary>
        /// EditAnalyzeChanged: the future is not what it was when the party started to build.
        /// </summary>
        public bool IsFutureChanged()
        {
            for (int R = 0; R < ListKeptRequest.Count; ++R)
            {
                if (ListKeptRequest[R] != Analysis.IsRequestMet(R))
                {
                    return true;
                }
            }

            return false;
        }

        public void OpenMenu(ActionSounds Sounds)
        {
            CloseMessage();
            View.Leave();
            Menu.Open(Editor);
            Sounds.Play(BrightSky2Content.SystemSoundBank, SoundMenu);
        }

        /// <summary>
        /// One update of the menu; what it chose goes on the cursor.
        /// </summary>
        public void UpdateMenu(VillageMenuPad MenuPad, ActionSounds Sounds)
        {
            Menu.ListSound.Clear();
            switch (Menu.Update(MenuPad))
            {
                case VillageEditMenu.MenuResults.Place:
                    Editor.Hold(Menu.ChosenPart, Menu.ChosenCount);
                    break;

                case VillageEditMenu.MenuResults.Paint:
                    Editor.HoldPaint(Menu.ChosenPaint);
                    break;

                case VillageEditMenu.MenuResults.CleanUp:
                    Editor.HoldArm();
                    break;
            }

            foreach (int SoundNumber in Menu.ListSound)
            {
                Sounds.Play(BrightSky2Content.SystemSoundBank, SoundNumber);
            }

            if (!Menu.IsOpen)
            {
                Pad.Clear();
            }
        }

        /// <summary>
        /// One tick of the building.
        /// </summary>
        public void Step(GridFloorCamera Camera, ActionSounds Sounds)
        {
            Editor.Step(Pad, Camera);
            Pad.Clear();
            foreach (int SoundNumber in Editor.ListSound)
            {
                Sounds.Play(BrightSky2Content.SystemSoundBank, SoundNumber);
            }

            if (Editor.IsChanged)
            {
                Map.UpdateBalance(true);
                Analysis.Update(Map, StoryEvents);
            }

            Map.StepBalance();
            if (BalanceGauge != null)
            {
                BalanceGauge.Step();
            }

            View.Step(Sounds);

            if (MessageTicksLeft > 0)
            {
                --MessageTicksLeft;
                if (MessageTicksLeft == 0)
                {
                    MessageBoard.Close();
                }
            }

            if (Editor.MessageNumber != 0)
            {
                string MessageText = Messages.GetText(Editor.MessageNumber);
                if (MessageText == string.Empty)
                {
                    MessageText = WasteText;
                }

                MessageBoard.OpenNotice(MessageText);
                MessageTicksLeft = Editor.MessageTicks;
            }
        }

        private void CloseMessage()
        {
            MessageTicksLeft = 0;
            MessageBoard.Close();
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, GridFloorCamera Camera, DungeonLighting Lighting)
        {
            View.Draw(g, gameTime, ModelEffect, Camera.View, Camera.Projection, Lighting);
        }

        /// <summary>
        /// DrawEditHelpMes at the bottom, how many of the part are left, and the message.
        /// </summary>
        public void DrawInterface(CustomSpriteBatch g)
        {
            string Help = Editor.GetHelp();
            if (Editor.HeldPart != null)
            {
                Help = Editor.HeldPart.Name + " x" + Editor.RemainingCount + "   " + Help;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            int Left = (BrightSky2Interface.ScreenWidth - Interface.Font.GetTextWidth(Help)) / 2;
            if (BalanceGauge != null)
            {
                BalanceGauge.Draw(g, Editor.CursorPosition);
            }

            Interface.Font.DrawText(g, Help, Left, BrightSky2Interface.MenuHeight - HelpBottom * 2, 128, 128, 128, 128);
            g.End();
            MessageBoard.Draw(g);
        }

        public void Dispose()
        {
            View.Dispose();
        }
    }
}
