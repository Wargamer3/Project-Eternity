using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is the character itself or one of its allies, such as the creatures a spell that helps "you and your allies" affects.
    public sealed class OpponentAlliedRequirement : LifeSimRequirement
    {
        public OpponentAlliedRequirement()
            : this(null)
        {
        }

        public OpponentAlliedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Allied", Params)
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

            if (Params.BattleContext.Opponent == Params.BattleContext.Self)
            {
                return true;
            }

            return Params.BattleContext.Fight.Relations.IsAllied(Params.BattleContext.Opponent, Params.BattleContext.Self);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentAlliedRequirement NewRequirement = new OpponentAlliedRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
