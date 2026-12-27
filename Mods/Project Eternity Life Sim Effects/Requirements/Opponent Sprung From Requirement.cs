using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True for the creature the character jumped off this turn, as if it were a wall.
    public sealed class OpponentSprungFromRequirement : LifeSimRequirement
    {
        public OpponentSprungFromRequirement()
            : this(null)
        {
        }

        public OpponentSprungFromRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Sprung From", Params)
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

            return Params.BattleContext.Self.Combat.WallHolds.SprungCreature == Params.BattleContext.Opponent;
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentSprungFromRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
