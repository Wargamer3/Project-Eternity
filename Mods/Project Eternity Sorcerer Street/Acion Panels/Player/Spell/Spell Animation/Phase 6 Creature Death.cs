using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Shrinks a creature the spell left without HP, then removes it from the board.</summary>
    public sealed class ActionPanelSpellCreatureDeathPhase : ActionPanelSpellAnimation
    {
        private const double ShrinkTime = 30d / 60d;

        private readonly SpellCreatureResult DyingResult;
        private readonly int CreatureResultIndex;
        private double PhaseSeconds;

        public ActionPanelSpellCreatureDeathPhase(SorcererStreetMap Map, SpellAnimationContent ActiveSpellAnimation, SpellCreatureResult DyingResult, int CreatureResultIndex)
            : base("Spell Creature Death", Map, ActiveSpellAnimation)
        {
            this.DyingResult = DyingResult;
            this.CreatureResultIndex = CreatureResultIndex;
        }

        public override void OnSelect()
        {
            if (!ActiveSpellAnimation.UsesCreatureDepartureAnimation)
            {
                ActiveSpellAnimation.PlayDeathSound(DyingResult.Creature);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            PhaseSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (PhaseSeconds >= SpellAnimationContent.DeathDuration)
            {
                ActiveSpellAnimation.FinalizeDeath(DyingResult);
                StartNextPhase(GetPhaseAfterCreature(CreatureResultIndex));
            }
        }

        public override Vector3 GetCreatureScale(CreatureCard Creature)
        {
            if (Creature != DyingResult.Creature)
            {
                return base.GetCreatureScale(Creature);
            }

            if (PhaseSeconds >= SpellAnimationContent.DeathDuration)
            {
                return Vector3.Zero;
            }

            return new Vector3(1 - Convert.ToSingle(PhaseSeconds / ShrinkTime));
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellCreatureDeathPhase(Map, ActiveSpellAnimation, DyingResult, CreatureResultIndex);
        }
    }
}
