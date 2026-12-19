using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character has a line of effect to the opponent.
    public sealed class OpponentInLineOfEffectRequirement : LifeSimRequirement
    {
        public OpponentInLineOfEffectRequirement()
            : this(null)
        {
        }

        public OpponentInLineOfEffectRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent In Line Of Effect", Params)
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
            return Params.BattleContext.Fight.HasLineOfEffect(Params.BattleContext.Self, Params.BattleContext.Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentInLineOfEffectRequirement NewRequirement = new OpponentInLineOfEffectRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
