using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelBattleAttackAnimationPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleAttackAnimationPhase";
        private BattleCreatureInfo Defender;
        private string AttackAnimationPath;
        private readonly string DeathAnimationPath;
        private bool LeftSideAttackRightSide;
        private BattleCardAnimation AttackAnimation;
        private SimpleAnimation PreviousAnimation;
        private bool Finished;

        public ActionPanelBattleAttackAnimationPhase(SorcererStreetMap Map)
            : base(Map, PanelName)
        {
            this.Map = Map;
        }

        public ActionPanelBattleAttackAnimationPhase(SorcererStreetMap Map, BattleCreatureInfo Defender, string AttackAnimationPath, bool LeftSideAttackRightSide, string DeathAnimationPath = null)
            : base(Map, PanelName)
        {
            this.Map = Map;
            this.Defender = Defender;
            this.AttackAnimationPath = AttackAnimationPath;
            this.DeathAnimationPath = DeathAnimationPath;
            this.LeftSideAttackRightSide = LeftSideAttackRightSide;

            if (string.IsNullOrEmpty(AttackAnimationPath))
            {
                this.AttackAnimationPath = "Sorcerer Street/Default";
            }
        }

        public override void OnSelect()
        {
            if (AttackAnimation != null)
            {
                return;
            }

            BattleCardAnimation LoadedAttackAnimation = new BattleCardAnimation(AttackAnimationPath, Defender, LeftSideAttackRightSide, false, false, Map.Content);
            if (Map.Content != null)
            {
                LoadedAttackAnimation.LoadOnBattleCard();
                // The attack's damage is already applied, so a defeated target keeps the death animation chosen by this attack.
                if (Defender.FinalHP <= 0 && DeathAnimationPath != null)
                {
                    Defender.PendingCardDeathAnimationPath = DeathAnimationPath;
                }
            }
            else
            {
                LoadedAttackAnimation.PlaceOnBattleCard();
            }

            AttackAnimation = LoadedAttackAnimation;
            if (Defender.Creature.UseCardAnimation)
            {
                Defender.EffectAnimation = AttackAnimation;
            }
            else
            {
                PreviousAnimation = Defender.Animation;
                Defender.Animation = AttackAnimation;
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            HasFinishedUpdatingBars(gameTime, Map.GlobalSorcererStreetBattleContext);

            if (!Map.GlobalSorcererStreetBattleContext.InvaderCreature.Animation.HasEnded)
            {
                Map.GlobalSorcererStreetBattleContext.InvaderCreature.Animation.Update(gameTime);
            }

            if (!Map.GlobalSorcererStreetBattleContext.DefenderCreature.Animation.HasEnded)
            {
                Map.GlobalSorcererStreetBattleContext.DefenderCreature.Animation.Update(gameTime);
            }

            if (Defender.EffectAnimation == AttackAnimation && !AttackAnimation.HasEnded)
            {
                AttackAnimation.Update(gameTime);
            }

            if (AttackAnimation.HasEnded)
            {
                FinishPhase();
            }
        }

        public void FinishPhase()
        {
            if (Finished)
            {
                return;
            }

            Finished = true;
            AttackAnimation.ActiveAnimation.Unload();
            if (Defender.EffectAnimation == AttackAnimation)
            {
                Defender.EffectAnimation = null;
            }
            if (Defender.Animation == AttackAnimation)
            {
                Defender.Animation = PreviousAnimation;
            }

            RemoveFromPanelList(this);
        }

        protected override void OnCancelPanel()
        {
            FinishPhase();
        }

        public override void DoRead(ByteReader BR)
        {
            AttackAnimationPath = BR.ReadString();
            LeftSideAttackRightSide = BR.ReadBoolean();

            if (LeftSideAttackRightSide)
            {
                Defender = Map.GlobalSorcererStreetBattleContext.DefenderCreature;
            }
            else
            {
                Defender = Map.GlobalSorcererStreetBattleContext.InvaderCreature;
            }

            OnSelect();
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendString(AttackAnimationPath);
            BW.AppendBoolean(LeftSideAttackRightSide);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattleAttackAnimationPhase(Map);
        }
    }
}
