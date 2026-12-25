using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell cast at once as part of another action (SpellCastPart).
    public sealed class EncounterPartSpellCast : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly CastableSpell PartSpell;
        private readonly List<PlayerCharacter> ListTarget;
        private readonly int ActionsSpent;
        private EncounterSpellCast SpellCast;

        public EncounterPartSpellCast(Skirmish Fight, CastableSpell PartSpell, List<PlayerCharacter> ListTarget, int ActionsSpent)
        {
            this.Fight = Fight;
            this.PartSpell = PartSpell;
            this.ListTarget = new List<PlayerCharacter>(ListTarget);
            this.ActionsSpent = ActionsSpent;
        }

        public override void PlayStages()
        {
            if (SpellCast == null)
            {
                SpellCast = PartSpell.Cast(Fight, ListTarget, ActionsSpent, RandomHelper.Next(20) + 1);
            }

            IsComplete = SpellCast.IsComplete;
        }
    }
}
