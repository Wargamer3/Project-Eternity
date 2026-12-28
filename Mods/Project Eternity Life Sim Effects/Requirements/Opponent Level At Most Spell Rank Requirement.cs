using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the level of the opponent is no higher than the rank the spell is cast at.
    public sealed class OpponentLevelAtMostSpellRankRequirement : LifeSimRequirement
    {
        public OpponentLevelAtMostSpellRankRequirement()
            : this(null)
        {
        }

        public OpponentLevelAtMostSpellRankRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Level At Most Spell Rank", Params)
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
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            return Params.BattleContext.Opponent.Level <= Params.SpellCastContext.CastRank;
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentLevelAtMostSpellRankRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
