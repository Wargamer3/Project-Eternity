using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character identified its opponent with Recall Knowledge in this fight.
    public sealed class OpponentIdentifiedRequirement : LifeSimRequirement
    {
        public OpponentIdentifiedRequirement()
            : this(null)
        {
        }

        public OpponentIdentifiedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Identified", Params)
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
            LifeSimBattleContext BattleContext = Params.BattleContext;
            return BattleContext.Opponent != null && BattleContext.Fight != null && BattleContext.Fight.Knowledge.GetAttempts(BattleContext.Self, BattleContext.Opponent).HasSucceeded();
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentIdentifiedRequirement NewRequirement = new OpponentIdentifiedRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
