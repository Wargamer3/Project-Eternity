using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>What the attacked creature does once the hit has played and before its damage is taken. The damage is then taken, with its reflection and the attacker's confusion, and the attacked creature's abilities after the hit follow.</summary>
    public sealed class ActionPanelBattleBeforeDamagePhase : ActionPanelBattle
    {
        private const string PanelName = "BattleBeforeDamagePhase";
        public const string RequirementName = "Sorcerer Street Before Damage";

        private readonly BattleCreatureInfo Attacker;
        private readonly BattleCreatureInfo Defender;
        private readonly Queue<BattleAttackAnimation> PendingDamageAnimations;
        private bool DamageTaken;
        private bool AbilitiesFollow;
        private int DamageDealt;

        public ActionPanelBattleBeforeDamagePhase(SorcererStreetMap Map, BattleContent BattleAssets, BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
            : base(Map, PanelName, BattleAssets)
        {
            this.Attacker = Attacker;
            this.Defender = Defender;
            PendingDamageAnimations = new Queue<BattleAttackAnimation>();
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            Battle.SetBattleAbilityOwner(Defender, Attacker);
            Battle.AbilitySequence.StartAbilities(RequirementName);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (!HasFinishedUpdatingBars(gameTime, Battle))
            {
                return;
            }

            if (Battle.AbilitySequence.Update(gameTime, Map.Content))
            {
                return;
            }

            if (!DamageTaken)
            {
                TakeDamage(Battle);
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

        private void TakeDamage(SorcererStreetBattleContext Battle)
        {
            DamageTaken = true;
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
            return new ActionPanelBattleBeforeDamagePhase(Map, BattleAssets, Attacker, Defender);
        }
    }
}
