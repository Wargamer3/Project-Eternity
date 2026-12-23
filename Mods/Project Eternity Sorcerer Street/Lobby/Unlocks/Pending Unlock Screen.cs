using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class PendingUnlockScreen : GameScreen
    {
        public static List<GameScreen> ListPendingUnlocks = new List<GameScreen>();
        private static DateTime LastUpdate = DateTime.UtcNow;

        private readonly string Message;
        private readonly DateTime UnlockTime;
        private readonly string UnlockScenePath;
        private readonly Player StoryPlayer;

        private LobbyQuestionBox MessageBox;

        public PendingUnlockScreen(string Message)
        {
            this.Message = Message;
            UnlockTime = DateTime.Now;
        }

        public PendingUnlockScreen(string Message, string UnlockScenePath, Player StoryPlayer)
            : this(Message)
        {
            this.UnlockScenePath = UnlockScenePath;
            this.StoryPlayer = StoryPlayer;
        }

        public static void CheckForUnlocks(GameScreen Owner)
        {
            if ((DateTime.UtcNow - LastUpdate).TotalSeconds > 1)
            {
                LastUpdate = DateTime.UtcNow;
                foreach (OnlinePlayerBase ActivePlayer in PlayerManager.ListLocalPlayer)
                {
                    ListPendingUnlocks.AddRange(ActivePlayer.UnlocksEvaluator.Evaluate(Owner.Content));
                }
            }
        }

        public static void UpdateUnlockScreens(GameScreen Owner)
        {
            if (ListPendingUnlocks.Count > 0)
            {
                Owner.PushScreen(ListPendingUnlocks[0]);
                ListPendingUnlocks.RemoveAt(0);
            }
        }

        public override void Load()
        {
            MessageBox = new LobbyQuestionBox(Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top"), Content.Load<SpriteFont>("Fonts/Oxanium Regular"));
            MessageBox.Ask(Message + "\n" + UnlockTime.ToString("dd/MM/yyyy HH:mm"), 0);
            MessageBox.ListChoice.Add("OK");

            if (!string.IsNullOrEmpty(UnlockScenePath))
            {
                PushScreen(new SorcererStreetCinematicScreen(ContentPaths.GetReadPath(Path.Combine("Content/Scenes/Sorcerer Street", UnlockScenePath)), StoryPlayer));
            }
        }

        public override void Update(GameTime gameTime)
        {
            MessageBox.Update();
            if (MessageBox.ChosenIndex != LobbyQuestionBox.NothingChosen)
            {
                RemoveScreen(this);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MessageBox.Draw(g);
        }
    }
}
