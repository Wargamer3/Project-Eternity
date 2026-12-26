using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The minutes a character spends to cast a spell. The spell is paid for and takes effect at their end, on the targets still within its reach, so a cast that is
    /// interrupted costs nothing.
    /// </summary>
    public sealed class SpellCastActivity : TimedActivity
    {
        private readonly OutsideSpellCast CastWay;
        private readonly List<PlayerCharacter> ListTarget;

        public SpellCastActivity(OutsideSpellCast CastWay, List<PlayerCharacter> ListTarget)
            : base(GetName(CastWay.SpellToCast.CastSpell), CastWay.SpellToCast.GetHoursToCast())
        {
            this.CastWay = CastWay;
            this.ListTarget = new List<PlayerCharacter>(ListTarget);
        }

        private static string GetName(Spell CastSpell)
        {
            if (CastSpell.IsAction())
            {
                return CastSpell.Name;
            }

            return "Casting " + CastSpell.Name;
        }

        public override bool CanGoOn(PlayerCharacter Character)
        {
            return CastWay.SpellToCast.CanCast();
        }

        public override void Complete(PlayerCharacter Character)
        {
            List<PlayerCharacter> ListReached = new List<PlayerCharacter>();
            foreach (PlayerCharacter SpellTarget in ListTarget)
            {
                if (CastWay.CanTarget(SpellTarget))
                {
                    ListReached.Add(SpellTarget);
                }
            }

            if (ListReached.Count == 0 && CastWay.NeedsTarget())
            {
                Character.Logs.AddLog(CastWay.SpellToCast.CastSpell.Name + " does nothing: its target is out of reach.");
                return;
            }

            CastWay.Cast(ListReached);
        }
    }
}
