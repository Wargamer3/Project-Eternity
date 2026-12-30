using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attack has the runes of some kinds of the weapons its user holds, as a cannon of its own body that aims like the best of them. Runs before the Strike is rolled
    // (Before Strike Roll).
    public sealed class StrikeBorrowsHeldRunesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Borrows Held Runes";

        private string _RunePaths = "";

        public StrikeBorrowsHeldRunesEffect()
            : base(Name, false)
        {
        }

        public StrikeBorrowsHeldRunesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RunePaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RunePaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            List<string> ListBorrowedPath = new List<string>(_RunePaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            foreach (Weapon HeldWeapon in Params.BattleContext.Self.Combat.GetHeldWeapons())
            {
                HeldWeapon.EnsureTraits();
                foreach (Trait WeaponTrait in HeldWeapon.ListTraits)
                {
                    if (ListBorrowedPath.Contains(WeaponTrait.AssetPath) && !Roll.HasWeaponTrait(WeaponTrait.AssetPath))
                    {
                        Roll.ListAddedTrait.Add(WeaponTrait);
                    }
                }
            }

            return "Runes of the weapons it holds";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeBorrowsHeldRunesEffect NewEffect = new StrikeBorrowsHeldRunesEffect(Params);
            NewEffect._RunePaths = _RunePaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeBorrowsHeldRunesEffect CopyEffect = (StrikeBorrowsHeldRunesEffect)Copy;
            _RunePaths = CopyEffect._RunePaths;
        }

        #region Properties

        [Category("Runes")]
        [Description("The paths of the runes it borrows under Life Sim/Traits, separated by |.")]
        [DefaultValue("")]
        public string RunePaths
        {
            get
            {
                return _RunePaths;
            }

            set
            {
                _RunePaths = value;
            }
        }

        #endregion
    }
}
