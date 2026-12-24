using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The thrown weapon of the Strike flies back to its thrower once the Strike is over, as far as its range increment. Runs at the Before Strike Roll moment.
    public sealed class StrikeWeaponReboundsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Weapon Rebounds";

        public StrikeWeaponReboundsEffect()
            : base(Name, false)
        {
        }

        public StrikeWeaponReboundsEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Roll.WeaponRebounds = true;
            return "The weapon rebounds";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeWeaponReboundsEffect NewEffect = new StrikeWeaponReboundsEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
