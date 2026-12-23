using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What follows an effect's damage to a creature once it took it: it flinches from a spell, as a Strike shows its own hit, the creatures of the fight are asked about the damage it took, the creature that dealt it about
    /// the damage it dealt, then the spells on that creature and the spells it cast act on it, as a curse that blinds a creature to the one it damages or a wheel that
    /// gains thermal energy; a spell cast as a reaction to this damage doesn't act on it. Damage no creature dealt asks nothing.
    /// </summary>
    public sealed class EncounterAfterDamage : EncounterSequence
    {
        public enum Stages { ShowSpellHit, OfferTookDamageReactions, OfferDealtDamageReactions, PlayDealtDamageMoments }

        private readonly Skirmish Fight;
        private readonly DamageEvent Damage;
        private readonly EncounterDamageReactionOffer TookDamageOffer;
        private EncounterDamageReactionOffer DealtDamageOffer;
        // The source's spells that act on the damage it deals, taken before the reactions to this damage, which cast none of them on it.
        private readonly List<ActiveSpell> ListMomentSpell;
        private Stages Stage;

        public EncounterAfterDamage(Skirmish Fight, DamageEvent Damage)
        {
            this.Fight = Fight;
            this.Damage = Damage;
            if (Damage.Source == null || Damage.DamageTaken <= 0)
            {
                IsComplete = true;
                return;
            }

            ListMomentSpell = Damage.Source.ActiveSpells.GetSpellsActingOnDealtDamage();
            TookDamageOffer = new EncounterDamageReactionOffer(Fight, EncounterDamageReactionOffer.DamageMoments.TookDamage, Damage);
            Stage = Stages.ShowSpellHit;
        }

        public override void PlayStages()
        {
            if (IsComplete)
            {
                return;
            }

            if (Stage == Stages.ShowSpellHit)
            {
                if (Damage.Kind == LifeSimDamageContext.DamageKinds.Spell || Damage.Kind == LifeSimDamageContext.DamageKinds.SpellAttack)
                {
                    Damage.Target.Animation.Flinch();
                }

                Stage = Stages.OfferTookDamageReactions;
            }

            if (Stage == Stages.OfferTookDamageReactions)
            {
                TookDamageOffer.PlayStages();
                if (!TookDamageOffer.IsComplete)
                {
                    return;
                }

                DealtDamageOffer = new EncounterDamageReactionOffer(Fight, EncounterDamageReactionOffer.DamageMoments.DealtDamage, Damage);
                Stage = Stages.OfferDealtDamageReactions;
            }

            if (Stage == Stages.OfferDealtDamageReactions)
            {
                DealtDamageOffer.PlayStages();
                if (!DealtDamageOffer.IsComplete)
                {
                    return;
                }

                Stage = Stages.PlayDealtDamageMoments;
            }

            Damage.Source.ActiveSpells.PlayDealtDamageMoments(Fight, Damage, ListMomentSpell);
            IsComplete = true;
        }
    }
}
