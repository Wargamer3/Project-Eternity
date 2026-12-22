using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is hostile to the character.
    public sealed class OpponentHostileRequirement : LifeSimRequirement
    {
        public OpponentHostileRequirement()
            : this(null)
        {
        }

        public OpponentHostileRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Hostile", Params)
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

            return Params.BattleContext.Fight.Relations.IsHostile(Params.BattleContext.Opponent, Params.BattleContext.Self);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentHostileRequirement NewRequirement = new OpponentHostileRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
