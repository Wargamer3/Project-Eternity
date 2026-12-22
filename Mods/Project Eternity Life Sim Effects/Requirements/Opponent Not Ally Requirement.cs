using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is neither the character nor one of its allies, whatever its Hit Points: a foe, or a stranger. Opponent Enemy leaves out strangers.
    public sealed class OpponentNotAllyRequirement : LifeSimRequirement
    {
        public OpponentNotAllyRequirement()
            : this(null)
        {
        }

        public OpponentNotAllyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Not Ally", Params)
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

            return Params.BattleContext.Opponent != Params.BattleContext.Self
                && !Params.BattleContext.Fight.Relations.IsAlliedForSupport(Params.BattleContext.Self, Params.BattleContext.Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentNotAllyRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
