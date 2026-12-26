using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character goes first when its initiative is the same as another's.
    public sealed class PassiveWinsInitiativeTiesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Wins Initiative Ties";

        public PassiveWinsInitiativeTiesEffect()
            : base(Name, false)
        {
        }

        public PassiveWinsInitiativeTiesEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.WinsInitiativeTies = true;
            return "Wins initiative ties";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveWinsInitiativeTiesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
