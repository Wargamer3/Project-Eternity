using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelBattleApplyDamagePhase : ActionPanelBattle
    {
        private const string PanelName = "BattleApplyDamagePhase";

        private readonly BattleCreatureInfo Attacker;
        private readonly BattleCreatureInfo Defender;
        private readonly Queue<BattleAttackAnimation> PendingDamageAnimations;
        private bool AbilitiesFollow;
        private int DamageDealt;

        public ActionPanelBattleApplyDamagePhase(SorcererStreetMap Map, BattleContent BattleAssets, BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
            : base(Map, PanelName, BattleAssets)
        {
            this.Attacker = Attacker;
            this.Defender = Defender;
            PendingDamageAnimations = new Queue<BattleAttackAnimation>();
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            ActionPanelBattleAttackDamagePhase.ApplyHitDamage(Attacker, Defender, out AbilitiesFollow, out DamageDealt);
            BattleAttackAnimation.MarkDefenderDeath(Attacker, Defender, Battle);
            if (ActionPanelBattleAttackPhase.PlayAnimations && !Map.IsServer)
            {
                foreach (BattleAttackAnimation DamageAnimationToPlay in BattleAttackAnimation.GetDamageAnimations(Attacker, Defender, Battle))
                {
                    PendingDamageAnimations.Enqueue(DamageAnimationToPlay);
                }
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (!HasFinishedUpdatingBars(gameTime, Battle))
            {
                return;
            }

            if (PendingDamageAnimations.Count > 0)
            {
                StartNextDamageAnimation();
                return;
            }

            RemoveFromPanelList(this);
            if (AbilitiesFollow)
            {
                AddToPanelListAndSelect(new ActionPanelBattleAfterDefensePhase(Map, BattleAssets, Attacker, Defender, DamageDealt));
            }
        }

        private void StartNextDamageAnimation()
        {
            BattleAttackAnimation PendingAnimation = PendingDamageAnimations.Peek();
            bool TargetDefends = PendingAnimation.TargetCreature == Map.GlobalSorcererStreetBattleContext.DefenderCreature;
            ActionPanelBattleAttackAnimationPhase AnimationPanel = new ActionPanelBattleAttackAnimationPhase(Map, PendingAnimation.TargetCreature, PendingAnimation.AnimationPath, TargetDefends, PendingAnimation.DeathAnimationPath);
            AnimationPanel.OnSelect();
            AddToPanelList(AnimationPanel);
            PendingDamageAnimations.Dequeue();
        }

        protected override void OnCancelPanel()
        {
            PendingDamageAnimations.Clear();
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
            return new ActionPanelBattleApplyDamagePhase(Map, BattleAssets, Attacker, Defender);
        }
    }
}
