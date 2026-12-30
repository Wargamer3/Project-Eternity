using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can steal what someone wears.
    public sealed class PassiveTakesWornItemsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Takes Worn Items";

        public PassiveTakesWornItemsEffect()
            : base(Name, false)
        {
        }

        public PassiveTakesWornItemsEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.TheftTraining.TakesWornItems = true;
            return "Steals worn items";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveTakesWornItemsEffect NewEffect = new PassiveTakesWornItemsEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
