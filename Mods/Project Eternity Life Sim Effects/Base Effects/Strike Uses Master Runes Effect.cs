using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strikes of a companion have the runes of the magic weapon its master holds, as its potency and its dice.
    public sealed class StrikeUsesMasterRunesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Uses Master Runes";
        private const string RuneFolder = "/Runes/";

        public StrikeUsesMasterRunesEffect()
            : base(Name, false)
        {
        }

        public StrikeUsesMasterRunesEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter Master = Params.BattleContext.Self.Combat.Owner;
            foreach (Weapon HeldWeapon in Master.Combat.GetHeldWeapons())
            {
                HeldWeapon.EnsureTraits();
                foreach (Trait WeaponTrait in HeldWeapon.ListTraits)
                {
                    if (WeaponTrait.AssetPath.Contains(RuneFolder) && !Params.BattleContext.Roll.HasWeaponTrait(WeaponTrait.AssetPath))
                    {
                        Params.BattleContext.Roll.ListAddedTrait.Add(WeaponTrait);
                    }
                }
            }

            return "Runes of " + Master.Name;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeUsesMasterRunesEffect NewEffect = new StrikeUsesMasterRunesEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
