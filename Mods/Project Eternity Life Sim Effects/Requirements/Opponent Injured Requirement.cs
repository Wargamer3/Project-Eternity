using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent lost Hit Points or is wounded.
    public sealed class OpponentInjuredRequirement : LifeSimRequirement
    {
        public OpponentInjuredRequirement()
            : this(null)
        {
        }

        public OpponentInjuredRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Injured", Params)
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

            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            return Opponent.CurrentHP < Opponent.MaxHP || Opponent.Combat.Wounded > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentInjuredRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
