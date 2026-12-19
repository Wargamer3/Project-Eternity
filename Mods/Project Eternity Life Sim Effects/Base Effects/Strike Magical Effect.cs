using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike counts as magical against the defenses of its target.
    public sealed class StrikeMagicalEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Magical";

        public StrikeMagicalEffect()
            : base(Name, false)
        {
        }

        public StrikeMagicalEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.IsMagical = true;

            return "Magical";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeMagicalEffect NewEffect = new StrikeMagicalEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
