using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature a spell reaches Seeks everything around it, as one whose senses open all at once.
    public sealed class SpellSeekFollowUp : SpellFollowUp
    {
        private readonly int Feet;

        public SpellSeekFollowUp(int Feet)
        {
            this.Feet = Feet;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            string SpellName = SpellCastContext.CastSpell.Name;
            foreach (PlayerCharacter Seeker in new List<PlayerCharacter>(ListReachedCreature))
            {
                SpellDamageArea ScannedArea = new SpellDamageArea(CombatFrame.FrameOf(Seeker), Seeker.Position, PracticeMath.ToUnits(Feet));
                EncounterSeek.ScanArea(Fight, Seeker, SpellName, ScannedArea, RandomHelper.Next(20) + 1);
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
