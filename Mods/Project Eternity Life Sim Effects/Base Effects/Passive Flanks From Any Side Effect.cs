using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character flanks a foe with an ally as long as both reach it, wherever they stand around it. Its ally flanks with it too. Runs at the Refresh Passive Bonuses
    // moment.
    public sealed class PassiveFlanksFromAnySideEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Flanks From Any Side";

        public PassiveFlanksFromAnySideEffect()
            : base(Name, false)
        {
        }

        public PassiveFlanksFromAnySideEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.FlanksFromAnySide = true;
            return "Flanks from any side";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFlanksFromAnySideEffect NewEffect = new PassiveFlanksFromAnySideEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
