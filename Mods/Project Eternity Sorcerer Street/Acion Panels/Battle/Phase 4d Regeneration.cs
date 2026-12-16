using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A creature that regenerates recovers its HP. What its opponent does about it follows, before the other creature regenerates.</summary>
    public sealed class ActionPanelBattleRegenerationPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleRegenerationPhase";

        private readonly int AttackOrderIndex;

        public ActionPanelBattleRegenerationPhase(SorcererStreetMap Map, BattleContent BattleAssets, int AttackOrderIndex)
            : base(Map, PanelName, BattleAssets)
        {
            this.AttackOrderIndex = AttackOrderIndex;
        }

        public override void OnSelect()
        {
            ApplyRegeneration(Map.GlobalSorcererStreetBattleContext, AttackOrderIndex);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (!HasFinishedUpdatingBars(gameTime, Battle))
            {
                return;
            }

            if (Battle.AbilityPlayback.UpdateQueuedAnimation(gameTime, Map.Content))
            {
                return;
            }

            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelBattleAfterOpponentRegenerationPhase(Map, BattleAssets, AttackOrderIndex));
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
            return new ActionPanelBattleRegenerationPhase(Map, BattleAssets, AttackOrderIndex);
        }

        public static void ApplyRegeneration(SorcererStreetBattleContext Battle, int AttackOrderIndex)
        {
            BattleCreatureInfo Regenerator = Battle.GetCreatureInAttackOrder(AttackOrderIndex);
            if (!Regenerator.DisplacedFromBattle)
            {
                ApplyBattleRegeneration(Battle, Regenerator);
            }
        }

        // True when the creature recovered its HP. A creature at full HP is still marked as able to regenerate, for what its opponent does about it next.
        public static bool ApplyBattleRegeneration(SorcererStreetBattleContext Battle, BattleCreatureInfo Victim)
        {
            if (!Battle.CanUseEndBattleEffects)
            {
                return false;
            }

            CreatureCard VictimCreature = Victim.Creature;
            CardAbilities VictimAbilities = VictimCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle);
            bool CanRegenerate = Battle.GetGlobalAbilities().BattleRegeneration || VictimAbilities.Regenerate && !SorcererStreetBattleContext.IsBattleParalyzed(Victim);
            if (!CanRegenerate || VictimCreature.CurrentHP <= 0)
            {
                return false;
            }

            Victim.RegenerationEligible = true;
            if (VictimCreature.CurrentHP >= VictimCreature.MaxHP || Victim.Regenerated)
            {
                return false;
            }

            Victim.Regenerated = true;
            VictimCreature.CurrentHP = VictimCreature.MaxHP;
            Battle.AbilityPlayback.QueueAnimation(new BattleAbilityAnimation(Victim, "Sorcerer Street/Regeneration Ability 3D"));
            return true;
        }
    }
}
