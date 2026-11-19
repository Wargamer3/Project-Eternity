using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelBattleResultPhase : ActionPanelBattle
    {
        public const string RequirementName = "Sorcerer Street Battle Result Phase";
        private const string PanelName = "BattleResultPhase";
        private double AnimationTime;
        private bool SpokeResult;
        private BattleResultSequence BattleResult;

        public ActionPanelBattleResultPhase(SorcererStreetMap Map, BattleContent BattleAssets)
            : base(Map, PanelName, BattleAssets)
        {
        }

        public override void OnSelect()
        {
            AnimationTime = 0;
            BattleResult = new BattleResultSequence(Map.GlobalSorcererStreetBattleContext, Map);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!HasFinishedUpdatingBars(gameTime, Map.GlobalSorcererStreetBattleContext))
            {
                return;
            }

            if (Map.GlobalSorcererStreetBattleContext.AbilityPlayback.Update(gameTime, Map.Content))
            {
                return;
            }

            BattleResult.AdvanceBattleSequence();
            if (!BattleResult.IsComplete)
            {
                return;
            }

            if (!SpokeResult)
            {
                SpokeResult = true;
                BattleCreatureInfo Invader = Map.GlobalSorcererStreetBattleContext.InvaderCreature;
                BattleCreatureInfo Defender = Map.GlobalSorcererStreetBattleContext.DefenderCreature;
                bool InvaderStanding = Invader.Creature.CurrentHP > 0 && !Invader.DisplacedFromBattle;
                bool DefenderStanding = Defender.Creature.CurrentHP > 0 && !Defender.DisplacedFromBattle;
                SorcererStreetAudio.PlayBattleResult(Map, InvaderStanding, DefenderStanding);
            }

            if (AnimationTime < 1)
            {
                AdvanceResultClock(gameTime);
            }
            else if (AnimationTime < 4.2f)
            {
                AdvanceResultClock(gameTime);
                Map.GlobalSorcererStreetBattleContext.SelfCreature.Animation = null;
                Map.GlobalSorcererStreetBattleContext.OpponentCreature.Animation = null;
            }
            else if (AnimationTime < 6)
            {
                AdvanceResultClock(gameTime);
            }
            else
            {
                RemoveFromPanelList(this);
                if (Map.GlobalSorcererStreetBattleContext.DefenderCreature.Creature.CurrentHP > 0 && !Map.GlobalSorcererStreetBattleContext.DefenderCreature.DisplacedFromBattle)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelBattleDefenderWinPhase(Map));
                }
                else
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelBattleDefenderDefeatedPhase(Map));
                }
            }
        }

        public override void UpdatePassive(GameTime gameTime)
        {
            if (!HasFinishedUpdatingBars(gameTime, Map.GlobalSorcererStreetBattleContext))
            {
                return;
            }

            if (AnimationTime < 1)
            {
                AdvanceResultClock(gameTime);
            }
            else if (AnimationTime < 4.2f)
            {
                AdvanceResultClock(gameTime);
                Map.GlobalSorcererStreetBattleContext.SelfCreature.Animation = null;
                Map.GlobalSorcererStreetBattleContext.OpponentCreature.Animation = null;
            }
            else if (AnimationTime < 6)
            {
                AdvanceResultClock(gameTime);
            }
        }

        private void AdvanceResultClock(GameTime gameTime)
        {
            AnimationTime += gameTime.ElapsedGameTime.TotalSeconds;
            if (AnimationTime >= 4.2)
            {
                Map.GlobalSorcererStreetBattleContext.Background.BeginFadeOut();
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ReadPlayerInfo(BR, Map);
        }

        public override void DoWrite(ByteWriter BW)
        {
            WritePlayerInfo(BW, Map);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattleResultPhase(Map, BattleAssets);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);
            if (AnimationTime < 1)
            {
                if (Map.GlobalSorcererStreetBattleContext.OpponentCreature.Creature.CurrentHP > 0)
                {
                    DefenderReturnToTerrain(g);
                    if (Map.GlobalSorcererStreetBattleContext.SelfCreature.Creature.CurrentHP > 0)
                    {
                        InvaderLoseAndLeave(g);
                    }
                }
                else
                {
                    if (Map.GlobalSorcererStreetBattleContext.SelfCreature.Creature.CurrentHP > 0)
                    {
                        InvaderWinAndLeave(g);
                    }
                }
            }
            else if (AnimationTime < 4)
            {
                DrawBattleResult(g);
            }
        }

        private void KillInvader(CustomSpriteBatch g)
        {
        //Play card destruction animation
        }

        private void KillDefender(CustomSpriteBatch g)
        {
        //Play card destruction animation
        }

        private void InvaderWinAndLeave(CustomSpriteBatch g)
        {
            //Spin card from the left
            float MaxScale = 1f;
            float AnimationProgress = Convert.ToSingle(AnimationTime) / 0.7f;
            float FinalX = Constants.Width + 200;
            float StartX = Constants.Width / 9;
            float DistanceX = FinalX - StartX;
            AnimationProgress *= Convert.ToSingle(Math.Sin(AnimationProgress * MathHelper.PiOver4));
            float X = StartX + (AnimationProgress) * DistanceX;
            float Y = 48 + AnimationProgress * 45;
            MaxScale += AnimationProgress / 9;
            Map.GlobalSorcererStreetBattleContext.SelfCreature.Animation.Position = new Vector2(X, Y);
            Map.GlobalSorcererStreetBattleContext.SelfCreature.Animation.Scale = new Vector2(MaxScale);
        }

        private void InvaderLoseAndLeave(CustomSpriteBatch g)
        {
            //Spin card from the left
            float MaxScale = 1f;
            float AnimationProgress = Convert.ToSingle(AnimationTime) / 0.7f;
            float FinalX = -200;
            float StartX = Constants.Width / 9;
            float DistanceX = FinalX - StartX;
            AnimationProgress *= Convert.ToSingle(Math.Sin(AnimationProgress * MathHelper.PiOver4));
            float X = StartX + (AnimationProgress) * DistanceX;
            float Y = 48 + AnimationProgress * 45;
            MaxScale -= AnimationProgress / 9;
            Map.GlobalSorcererStreetBattleContext.SelfCreature.Animation.Position = new Vector2(X, Y);
            Map.GlobalSorcererStreetBattleContext.SelfCreature.Animation.Scale = new Vector2(MaxScale);
        }

        private void DefenderReturnToTerrain(CustomSpriteBatch g)
        {
            //Spin card from the left
            float MaxScale = 1f;
            float AnimationProgress = Convert.ToSingle(AnimationTime) / 0.7f;
            float FinalX = Constants.Width + 200;
            float StartX = Constants.Width - Map.GlobalSorcererStreetBattleContext.OpponentCreature.Creature.sprCard.Width - Constants.Width / 9;
            float DistanceX = FinalX - StartX;
            AnimationProgress *= Convert.ToSingle(Math.Sin(AnimationProgress * MathHelper.PiOver4));
            float X = StartX + (AnimationProgress) * DistanceX;
            float Y = 48 + AnimationProgress * 45;
            MaxScale += AnimationProgress / 9;
            Map.GlobalSorcererStreetBattleContext.OpponentCreature.Animation.Position = new Vector2(X, Y);
            Map.GlobalSorcererStreetBattleContext.OpponentCreature.Animation.Scale = new Vector2(MaxScale);
        }

        private void DrawBattleResult(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            int Y = Convert.ToInt32(Math.Truncate((165 * Ratio)));
            int BoxX = Constants.Width / 16;
            int BoxWidth = Constants.Width - Constants.Width / 8;
            g.Draw(BattleAssets.sprBattle, new Vector2(Constants.Width / 2, Y + 16 * Ratio), null, Color.White, 0f, new Vector2(Convert.ToInt32(Math.Truncate((BattleAssets.sprBattle.Width / 2f))), BattleAssets.sprBattle.Height), 1f, SpriteEffects.None, 0f);
            Y += 23;
            MenuHelper.DrawBox(g, new Vector2(BoxX, Y), BoxWidth, Constants.Height / 5, 1);
            Y = Convert.ToInt32(Math.Truncate((190 * Ratio)));
            g.DrawStringMiddleAligned(BattleAssets.fntMenuText, Map.GlobalSorcererStreetBattleContext.InvaderCreature.Owner.Name, new Vector2(Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            g.DrawStringMiddleAligned(BattleAssets.fntMenuText, Map.GlobalSorcererStreetBattleContext.DefenderCreature.Owner.Name, new Vector2(Constants.Width - Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            Y = Convert.ToInt32(Math.Truncate((225 * Ratio)));
            g.DrawLine(GameScreen.sprPixel, new Vector2(Constants.Width / 12, Y), new Vector2(Constants.Width - Constants.Width / 12, Y), Color.White);
            Y = Convert.ToInt32(Math.Truncate((230 * Ratio)));
            g.DrawStringMiddleAligned(Map.fntMenuText, Map.GlobalSorcererStreetBattleContext.InvaderCreature.Creature.Name, new Vector2(Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            g.DrawStringMiddleAligned(Map.fntMenuText, Map.GlobalSorcererStreetBattleContext.DefenderCreature.Creature.Name, new Vector2(Constants.Width - Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            Y += 43;
            if (Map.GlobalSorcererStreetBattleContext.DefenderCreature.Creature.CurrentHP > 0 && !Map.GlobalSorcererStreetBattleContext.DefenderCreature.DisplacedFromBattle)
            {
                if (Map.GlobalSorcererStreetBattleContext.InvaderCreature.Creature.CurrentHP > 0)
                {
                    g.DrawStringMiddleAligned(Map.fntMenuText, "survived", new Vector2(Constants.Width / 4, Y), SorcererStreetMap.TextColor);
                }
                else
                {
                    g.DrawStringMiddleAligned(Map.fntMenuText, "was destroyed", new Vector2(Constants.Width / 4, Y), SorcererStreetMap.TextColor);
                }

                g.DrawStringMiddleAligned(Map.fntMenuText, "defended the land", new Vector2(Constants.Width - Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            }
            else
            {
                g.DrawStringMiddleAligned(Map.fntMenuText, "took the land", new Vector2(Constants.Width / 4, Y), SorcererStreetMap.TextColor);
                g.DrawStringMiddleAligned(Map.fntMenuText, "was destroyed", new Vector2(Constants.Width - Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            }
        }
    }
}
