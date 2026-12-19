using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when targeting the opponent needs no flat check, concealment aside.
    public sealed class OpponentVisibleRequirement : LifeSimRequirement
    {
        public OpponentVisibleRequirement()
            : this(null)
        {
        }

        public OpponentVisibleRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Visible", Params)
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
            return EncounterSight.GetFlatCheckDifficulty(Params.BattleContext.Fight, Params.BattleContext.Self, Params.BattleContext.Opponent, true) == 0;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentVisibleRequirement NewRequirement = new OpponentVisibleRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
