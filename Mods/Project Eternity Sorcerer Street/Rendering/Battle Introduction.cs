using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.GameScreens.SorcererStreetScreen.ActionPanelBattle;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleIntroduction
    {
        private const string InvaderEntrancePath = "Sorcerer Street/Card Entrance Left";
        private const string DefenderEntrancePath = "Sorcerer Street/Card Entrance Right";
        private const double FramesPerSecond = 60;
        private const double InvaderEntranceSeconds = 31 / FramesPerSecond;
        private const double VersusVoiceSeconds = 111 / FramesPerSecond;
        private const double DefenderEntranceSeconds = 172 / FramesPerSecond;
        private const double VersusWindowSeconds = 254 / FramesPerSecond;
        private const double IntroductionSeconds = 375 / FramesPerSecond;

        private readonly SorcererStreetMap Map;
        private readonly SorcererStreetBattleContext Battle;
        private readonly BattleContent BattleAssets;
        private readonly ContentManager Content;
        private double CurrentSeconds;

        public bool HasEnded
        {
            get
            {
                return CurrentSeconds >= IntroductionSeconds;
            }
        }

        public BattleIntroduction(SorcererStreetMap Map, SorcererStreetBattleContext Battle, BattleContent BattleAssets, ContentManager Content)
        {
            this.Map = Map;
            this.Battle = Battle;
            this.BattleAssets = BattleAssets;
            this.Content = Content;
        }

        public void Update(GameTime gameTime)
        {
            double PreviousSeconds = CurrentSeconds;
            CurrentSeconds += gameTime.ElapsedGameTime.TotalSeconds;

            if (HasJustReached(InvaderEntranceSeconds, PreviousSeconds))
            {
                StartEntrance(Battle.InvaderCreature, InvaderEntrancePath);
            }

            if (HasJustReached(VersusVoiceSeconds, PreviousSeconds))
            {
                SorcererStreetAudio.PlayVersus(Map);
            }

            if (HasJustReached(DefenderEntranceSeconds, PreviousSeconds))
            {
                StartEntrance(Battle.DefenderCreature, DefenderEntrancePath);
            }

            Battle.AbilityPlayback.UpdateQueuedAnimation(gameTime, Content);
        }

        private bool HasJustReached(double MomentSeconds, double PreviousSeconds)
        {
            return PreviousSeconds < MomentSeconds && CurrentSeconds >= MomentSeconds;
        }

        private void StartEntrance(BattleCreatureInfo EnteringCreature, string EntrancePath)
        {
            SorcererStreetAudio.PlayCardName(Map, EnteringCreature.Creature);
            if (EnteringCreature.Creature.UseCardAnimation)
            {
                Battle.AbilityPlayback.QueueAnimation(new SideOrientedAbilityAnimation(EnteringCreature, EntrancePath, null));
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (CurrentSeconds < InvaderEntranceSeconds)
            {
                float FadeOpacity = 1f - Convert.ToSingle(CurrentSeconds / InvaderEntranceSeconds);
                g.Draw(GameScreen.sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), Color.Black * FadeOpacity);
                return;
            }

            DrawStandingCreature(g, Battle.InvaderCreature);
            if (CurrentSeconds >= DefenderEntranceSeconds)
            {
                DrawStandingCreature(g, Battle.DefenderCreature);
            }

            Battle.AbilityPlayback.DrawAnimation(g);
            if (CurrentSeconds >= VersusWindowSeconds)
            {
                DisplayVersusText(g, BattleAssets, Battle);
            }
        }

        private void DrawStandingCreature(CustomSpriteBatch g, BattleCreatureInfo StandingCreature)
        {
            if (Battle.AbilityPlayback.PlayingAnimationCreature != StandingCreature)
            {
                StandingCreature.Animation.Draw(g);
            }
        }
    }
}
