using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can enter a stance at the start of each of its turns, as with Master of Many Styles.
    public sealed class PassiveStartTurnStanceChoiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Start Turn Stance Choice";

        public PassiveStartTurnStanceChoiceEffect()
            : base(Name, false)
        {
        }

        public PassiveStartTurnStanceChoiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.StartTurnStanceChoice = true;

            return "Stance choice at the start of the turn";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStartTurnStanceChoiceEffect NewEffect = new PassiveStartTurnStanceChoiceEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
