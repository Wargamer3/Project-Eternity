using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The saved replays, latest first, each named after the time it was saved, its map and its mode, in the single player menu's style. Confirm loads the
    /// chosen replay's race to watch again, X asks to delete it and cancel goes back to the single player menu. Without a saved replay, the list says so.
    /// </summary>
    public sealed class RacingReplaysScreen : GameScreen
    {
        private const string NoReplayText = "No Replays Saved";

        private readonly RacingMenuSounds Sounds;
        private readonly RacingMenuArt Art;
        private List<string> ListReplayFilePath;
        private RacingMenuScene Scene;
        private bool IsScreenAbove;

        public RacingReplaysScreen(RacingMenuSounds Sounds, RacingMenuArt Art)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            IsScreenAbove = false;
        }

        public override void Load()
        {
            LoadReplays(0);
        }

        /// <summary>
        /// Reads the saved replays again and shows the list with the given replay selected, or the last one when the list is shorter.
        /// </summary>
        private void LoadReplays(int SelectedIndex)
        {
            ListReplayFilePath = RaceReplayRecording.GetListReplayFilePath();

            List<RacingMenuEntry> ListEntry = new List<RacingMenuEntry>();
            foreach (string ReplayFilePath in ListReplayFilePath)
            {
                ListEntry.Add(new RacingMenuEntry(RaceReplayRecording.GetLabel(ReplayFilePath), true, Art.sprQuickRaceLogo));
            }

            if (ListEntry.Count == 0)
            {
                ListEntry.Add(new RacingMenuEntry(NoReplayText, true, Art.sprQuickRaceLogo));
            }

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            if (ListReplayFilePath.Count > 0)
            {
                ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonXCoordinates, "Delete"));
                ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Watch"));
            }

            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));

            Scene = new RacingMenuScene(Art, Sounds, "REPLAYS", ListEntry, ListButtonHint);
            Scene.MenuList.SelectEntry(System.Math.Min(SelectedIndex, ListEntry.Count - 1));
            Scene.Activate();
        }

        public override void Update(GameTime gameTime)
        {
            if (IsScreenAbove)
            {
                IsScreenAbove = false;
                LoadReplays(Scene.MenuList.SelectedIndex);
            }

            Scene.Update(gameTime);
            if (InputHelper.InputConfirmPressed() && ListReplayFilePath.Count > 0)
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                RaceReplayRecording Replay = RaceReplayRecording.LoadFile(ListReplayFilePath[Scene.MenuList.SelectedIndex]);
                PushScreen(new RacingLoadingScreen(new RacingMap(Replay, Sounds, Art)));
                IsScreenAbove = true;
            }
            else if (InputHelper.InputCommand2Pressed() && ListReplayFilePath.Count > 0)
            {
                PushScreen(new RacingReplayDeletePopupScreen(Art, Sounds, ListReplayFilePath[Scene.MenuList.SelectedIndex]));
                IsScreenAbove = true;
            }
            else if (InputHelper.InputCancelPressed())
            {
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Scene.Draw(g);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
