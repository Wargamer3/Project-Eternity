using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetPlayerTargetType : SorcererStreetSpellTarget
    {
        public static string Name = "Sorcerer Street Player";

        public SorcererStreetPlayerTargetType()
            : this(null)
        {
        }

        public SorcererStreetPlayerTargetType(SorcererStreetBattleParams Params)
            : this(Name, Params)
        {
        }

        protected SorcererStreetPlayerTargetType(string Name, SorcererStreetBattleParams Params)
            : base(Name, Params)
        {
            PlayerTarget = PlayerTargets.Any;
        }

        public override List<SpellActivationContext> GetSpellTargets(ManualSkill Spell, out bool RandomPlayer)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            RandomPlayer = PlayerTarget == PlayerTargets.RandomEnemy;
            List<SpellActivationContext> ListSpellTargets = new List<SpellActivationContext>();
            foreach (Player TargetPlayer in GetEligiblePlayers(Spell, SpellContext))
            {
                ListSpellTargets.Add(new SpellActivationContext(SpellContext, TargetPlayer));
            }
            return ListSpellTargets;
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetPlayerTargetType NewTarget = new SorcererStreetPlayerTargetType(Params);
            NewTarget.CopyMembers(this);
            return NewTarget;
        }
    }
}
