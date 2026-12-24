using System;
using System.Collections.Generic;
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
        private const string ElementFramePrefix = "Sorcerer Street/";
        private const string ElementFrameSuffix = " Element Ability 3D";
        private double AnimationTime;
        private bool SpokeResult;

        public ActionPanelBattleResultPhase(SorcererStreetMap Map, BattleContent BattleAssets)
            : base(Map, PanelName, BattleAssets)
        {
        }

        public override void OnSelect()
        {
            AnimationTime = 0;
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (IsStanding(Battle.InvaderCreature) && !IsStanding(Battle.DefenderCreature))
            {
                List<string> ListElementName = GetElementFrameNames(Battle.InvaderCreature.Creature);
                if (ListElementName.Count > 0)
                {
                    Battle.AbilityPlayback.QueueAnimation(new CreatureAbilityAnimation(Battle.InvaderCreature, ElementFramePrefix + string.Join(" ", ListElementName) + ElementFrameSuffix));
                }
            }
        }

        private static bool IsStanding(BattleCreatureInfo Combatant)
        {
            return Combatant.Creature.CurrentHP > 0 && !Combatant.DisplacedFromBattle;
        }

        private static string GetInvaderResult(BattleCreatureInfo Invader, BattleCreatureInfo Defender)
        {
            if (!IsStanding(Invader))
            {
                return GetDepartureResult(Invader);
            }

            if (IsStanding(Defender))
            {
                return "survived";
            }

            return "took the land";
        }

        private static string GetDefenderResult(BattleCreatureInfo Defender)
        {
            if (!IsStanding(Defender))
            {
                return GetDepartureResult(Defender);
            }

            return "defended the land";
        }

        private static string GetDepartureResult(BattleCreatureInfo DepartedCreature)
        {
            if (DepartedCreature.DefeatReturnSucceeded)
            {
                return "returned to the hand";
            }

            if (!DepartedCreature.DisplacedFromBattle)
            {
                return "was destroyed";
            }

            if (DepartedCreature.ExitDestination == SorcererStreetBattleContext.BattleExitDestinations.Hand)
            {
                return "returned to the hand";
            }

            if (DepartedCreature.ExitDestination == SorcererStreetBattleContext.BattleExitDestinations.OpposingHand)
            {
                return "was charmed";
            }

            return "was blown away";
        }

        private static List<string> GetElementFrameNames(CreatureCard Winner)
        {
            CreatureCard.ElementalAffinity[] ArrayElement = Winner.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity;
            bool HasFire = Array.IndexOf(ArrayElement, CreatureCard.ElementalAffinity.Fire) >= 0;
            bool HasWater = Array.IndexOf(ArrayElement, CreatureCard.ElementalAffinity.Water) >= 0;
            bool HasEarth = Array.IndexOf(ArrayElement, CreatureCard.ElementalAffinity.Earth) >= 0;
            bool HasAir = Array.IndexOf(ArrayElement, CreatureCard.ElementalAffinity.Air) >= 0;
            List<string> ListElementName = new List<string>();
            if (HasFire)
            {
                ListElementName.Add(CreatureCard.ElementalAffinity.Fire.ToString());
            }
            if (HasWater)
            {
                ListElementName.Add(CreatureCard.ElementalAffinity.Water.ToString());
            }
            if (HasEarth)
            {
                ListElementName.Add(CreatureCard.ElementalAffinity.Earth.ToString());
            }
            if (HasAir)
            {
                ListElementName.Add(CreatureCard.ElementalAffinity.Air.ToString());
            }

            if (ListElementName.Count == 0)
            {
                ListElementName.Add(CreatureCard.ElementalAffinity.Neutral.ToString());
            }
            else if (ListElementName.Count > 2 || (HasFire && HasAir) || (HasWater && HasEarth))
            {
                ListElementName.Clear();
            }

            return ListElementName;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Map.GlobalSorcererStreetBattleContext.AbilityPlayback.UpdateQueuedAnimation(gameTime, Map.Content))
            {
                return;
            }

            if (!SpokeResult)
            {
                SpokeResult = true;
                BattleCreatureInfo Invader = Map.GlobalSorcererStreetBattleContext.InvaderCreature;
                BattleCreatureInfo Defender = Map.GlobalSorcererStreetBattleContext.DefenderCreature;
                SorcererStreetAudio.PlayBattleResult(Map, IsStanding(Invader), IsStanding(Defender));
            }

            if (AnimationTime < 1)
            {
                AdvanceResultClock(gameTime);
            }
            else if (AnimationTime < 4.2f)
            {
                AdvanceResultClock(gameTime);
                Map.GlobalSorcererStreetBattleContext.InvaderCreature.Animation = null;
                Map.GlobalSorcererStreetBattleContext.DefenderCreature.Animation = null;
            }
            else if (AnimationTime < 6)
            {
                AdvanceResultClock(gameTime);
            }
            else
            {
                RemoveFromPanelList(this);
                if (IsStanding(Map.GlobalSorcererStreetBattleContext.DefenderCreature))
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

            if (Map.GlobalSorcererStreetBattleContext.AbilityPlayback.UpdateQueuedAnimation(gameTime, Map.Content))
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
                Map.GlobalSorcererStreetBattleContext.InvaderCreature.Animation = null;
                Map.GlobalSorcererStreetBattleContext.DefenderCreature.Animation = null;
            }
            else if (AnimationTime < 6)
            {
                AdvanceResultClock(gameTime);
            }
        }

        public static bool ShowBoardResultQuote(SorcererStreetMap Map)
        {
            if (!ActionPanelDialogPhase.CanShowQuotes(Map) || Map.ActiveSpellInvasion != null)
            {
                return false;
            }

            BattleCreatureInfo Defender = Map.GlobalSorcererStreetBattleContext.DefenderCreature;
            BattleCreatureInfo Invader = Map.GlobalSorcererStreetBattleContext.InvaderCreature;
            if (Defender.Owner != null)
            {
                if (Defender.Owner.IsPlayerControlled || !ActionPanelDialogPhase.CanSpeak(Defender.Owner) || RandomHelper.Next(100) >= 60)
                {
                    return false;
                }

                PlayerCharacter Character = Defender.Owner.Inventory.Character.Character;
                if (IsStanding(Defender))
                {
                    return ActionPanelDialogPhase.ShowQuote(Map, Defender.Owner, Character.SuccessfulDefense, Invader.Owner);
                }

                return ActionPanelDialogPhase.ShowQuote(Map, Defender.Owner, Character.FailedDefense, Invader.Owner);
            }

            if (IsStanding(Invader) && ActionPanelDialogPhase.CanSpeak(Invader.Owner) && !Invader.Owner.IsPlayerControlled && RandomHelper.Next(100) < 60)
            {
                return ActionPanelDialogPhase.ShowQuote(Map, Invader.Owner, Invader.Owner.Inventory.Character.Character.FailedInvasion);
            }

            return false;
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
            if (AnimationTime < 1)
            {
                bool InvaderStanding = IsStanding(Map.GlobalSorcererStreetBattleContext.InvaderCreature);
                if (IsStanding(Map.GlobalSorcererStreetBattleContext.DefenderCreature))
                {
                    DefenderReturnToTerrain(g);
                    if (InvaderStanding)
                    {
                        InvaderLoseAndLeave(g);
                    }
                }
                else if (InvaderStanding)
                {
                    InvaderWinAndLeave(g);
                }
            }

            base.Draw(g);
            if (AnimationTime >= 1 && AnimationTime < 4)
            {
                DrawBattleResult(g);
            }
        }

        private void InvaderWinAndLeave(CustomSpriteBatch g)
        {
            //Spin card from the left
            float MaxScale = CreatureCardAnimation.GetBattleCardScale();
            float AnimationProgress = Convert.ToSingle(AnimationTime) / 0.7f;
            float FinalX = Constants.Width + 200;
            float StartX = Constants.Width / 9;
            float DistanceX = FinalX - StartX;
            AnimationProgress *= Convert.ToSingle(Math.Sin(AnimationProgress * MathHelper.PiOver4));
            float X = StartX + (AnimationProgress) * DistanceX;
            float Y = Constants.Height / 12 + AnimationProgress * 45;
            MaxScale *= 1 + AnimationProgress / 9;
            Map.GlobalSorcererStreetBattleContext.InvaderCreature.Animation.Position = new Vector2(X, Y);
            Map.GlobalSorcererStreetBattleContext.InvaderCreature.Animation.Scale = new Vector2(MaxScale);
        }

        private void InvaderLoseAndLeave(CustomSpriteBatch g)
        {
            //Spin card from the left
            float MaxScale = CreatureCardAnimation.GetBattleCardScale();
            float AnimationProgress = Convert.ToSingle(AnimationTime) / 0.7f;
            float FinalX = -200;
            float StartX = Constants.Width / 9;
            float DistanceX = FinalX - StartX;
            AnimationProgress *= Convert.ToSingle(Math.Sin(AnimationProgress * MathHelper.PiOver4));
            float X = StartX + (AnimationProgress) * DistanceX;
            float Y = Constants.Height / 12 + AnimationProgress * 45;
            MaxScale *= 1 - AnimationProgress / 9;
            Map.GlobalSorcererStreetBattleContext.InvaderCreature.Animation.Position = new Vector2(X, Y);
            Map.GlobalSorcererStreetBattleContext.InvaderCreature.Animation.Scale = new Vector2(MaxScale);
        }

        private void DefenderReturnToTerrain(CustomSpriteBatch g)
        {
            //Spin card from the left
            float MaxScale = CreatureCardAnimation.GetBattleCardScale();
            float AnimationProgress = Convert.ToSingle(AnimationTime) / 0.7f;
            float FinalX = Constants.Width + 200;
            float StartX = CreatureCardAnimation.GetBattleCardSlotPosition(Map.GlobalSorcererStreetBattleContext.DefenderCreature.Creature, true).X;
            float DistanceX = FinalX - StartX;
            AnimationProgress *= Convert.ToSingle(Math.Sin(AnimationProgress * MathHelper.PiOver4));
            float X = StartX + (AnimationProgress) * DistanceX;
            float Y = Constants.Height / 12 + AnimationProgress * 45;
            MaxScale *= 1 + AnimationProgress / 9;
            Map.GlobalSorcererStreetBattleContext.DefenderCreature.Animation.Position = new Vector2(X, Y);
            Map.GlobalSorcererStreetBattleContext.DefenderCreature.Animation.Scale = new Vector2(MaxScale);
        }

        private void DrawBattleResult(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            int Y = Convert.ToInt32(Math.Truncate((165 * Ratio)));
            int BoxX = Constants.Width / 16;
            int BoxWidth = Constants.Width - Constants.Width / 8;
            g.Draw(BattleAssets.sprBattle, new Vector2(Constants.Width / 2, Y + 16 * Ratio), null, Color.White, 0f, new Vector2(Convert.ToInt32(Math.Truncate((BattleAssets.sprBattle.Width / 2f))), BattleAssets.sprBattle.Height), Ratio, SpriteEffects.None, 0f);
            Y += Convert.ToInt32(Math.Truncate(23 * Ratio));
            MenuHelper.DrawBox(g, new Vector2(BoxX, Y), BoxWidth, Constants.Height / 5);
            Y = Convert.ToInt32(Math.Truncate((190 * Ratio)));
            g.DrawStringMiddleAligned(BattleAssets.fntMenuText, Map.GlobalSorcererStreetBattleContext.InvaderCreature.Owner.Name, new Vector2(Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            g.DrawStringMiddleAligned(BattleAssets.fntMenuText, Map.GlobalSorcererStreetBattleContext.DefenderCreature.Owner.Name, new Vector2(Constants.Width - Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            Y = Convert.ToInt32(Math.Truncate((225 * Ratio)));
            g.DrawLine(GameScreen.sprPixel, new Vector2(Constants.Width / 12, Y), new Vector2(Constants.Width - Constants.Width / 12, Y), Color.White);
            Y = Convert.ToInt32(Math.Truncate((230 * Ratio)));
            g.DrawStringMiddleAligned(Map.fntMenuText, Map.GlobalSorcererStreetBattleContext.InvaderCreature.Creature.Name, new Vector2(Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            g.DrawStringMiddleAligned(Map.fntMenuText, Map.GlobalSorcererStreetBattleContext.DefenderCreature.Creature.Name, new Vector2(Constants.Width - Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            Y += Convert.ToInt32(Math.Truncate(36 * Ratio));
            BattleCreatureInfo Invader = Map.GlobalSorcererStreetBattleContext.InvaderCreature;
            BattleCreatureInfo Defender = Map.GlobalSorcererStreetBattleContext.DefenderCreature;
            g.DrawStringMiddleAligned(Map.fntMenuText, GetInvaderResult(Invader, Defender), new Vector2(Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            g.DrawStringMiddleAligned(Map.fntMenuText, GetDefenderResult(Defender), new Vector2(Constants.Width - Constants.Width / 4, Y), SorcererStreetMap.TextColor);
        }
    }
}
