using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon is worn on the hand, as a gauntlet: it leaves the hand free, and no one can take it away.
    public sealed class WeaponWornOnHandEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Weapon Worn On Hand";

        public WeaponWornOnHandEffect()
            : base(Name, false)
        {
        }

        public WeaponWornOnHandEffect(LifeSimCharacterParams Params)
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
            Params.WeaponPropertiesContext.Weapon.IsWornOnHand = true;

            return "Worn on the hand";
        }

        protected override BaseEffect DoCopy()
        {
            return new WeaponWornOnHandEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
