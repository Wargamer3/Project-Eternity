using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The other creature is one the spell that granted this one lasts on, as the one a touch of death marked. Never valid for a spell nothing granted.
    public sealed class OpponentAffectedByGrantingSpellRequirement : LifeSimRequirement
    {
        public OpponentAffectedByGrantingSpellRequirement()
            : this(null)
        {
        }

        public OpponentAffectedByGrantingSpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Affected By Granting Spell", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            ActiveSpell GrantingSpell = Params.SpellCastContext.GrantingSpell;
            return GrantingSpell != null && GrantingSpell.ListAffected.Contains(Params.BattleContext.Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentAffectedByGrantingSpellRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
