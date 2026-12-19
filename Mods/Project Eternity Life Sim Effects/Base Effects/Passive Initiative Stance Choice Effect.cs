using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can enter a stance when it rolls initiative, as with Reflexive Stance.
    public sealed class PassiveInitiativeStanceChoiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Initiative Stance Choice";

        public PassiveInitiativeStanceChoiceEffect()
            : base(Name, false)
        {
        }

        public PassiveInitiativeStanceChoiceEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.InitiativeStanceChoice = true;

            return "Stance choice on initiative";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveInitiativeStanceChoiceEffect NewEffect = new PassiveInitiativeStanceChoiceEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
