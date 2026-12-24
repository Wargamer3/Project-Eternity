using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ranged Strikes of the character trigger no reaction to a ranged attack until it leaves its stance.
    public sealed class PassiveStanceShotsGiveNoOpeningEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Shots Give No Opening";

        public PassiveStanceShotsGiveNoOpeningEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceShotsGiveNoOpeningEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.StanceShotsGiveNoOpening = true;
            return "Shots give no opening";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceShotsGiveNoOpeningEffect NewEffect = new PassiveStanceShotsGiveNoOpeningEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
