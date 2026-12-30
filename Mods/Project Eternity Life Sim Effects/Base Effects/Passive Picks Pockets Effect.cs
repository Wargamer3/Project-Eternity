using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character empties pockets as easily as a pouch left open.
    public sealed class PassivePicksPocketsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Picks Pockets";

        public PassivePicksPocketsEffect()
            : base(Name, false)
        {
        }

        public PassivePicksPocketsEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.TheftTraining.PicksPockets = true;
            return "Picks pockets";
        }

        protected override BaseEffect DoCopy()
        {
            PassivePicksPocketsEffect NewEffect = new PassivePicksPocketsEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
