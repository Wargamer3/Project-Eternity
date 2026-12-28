using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the spell is cast at, as a companion, teleports to the nearest weapon on the ground the spell user can hold, brings it to its hand and goes back. Runs
    // at the Spell Cast moment.
    public sealed class SpellCompanionFetchesWeaponEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Companion Fetches Weapon";

        private int _RangeFeet = 120;

        public SpellCompanionFetchesWeaponEffect()
            : base(Name, false)
        {
        }

        public SpellCompanionFetchesWeaponEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellWeaponFetchFollowUp(_RangeFeet));
            return "Fetches a weapon";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCompanionFetchesWeaponEffect NewEffect = new SpellCompanionFetchesWeaponEffect(Params);
            NewEffect._RangeFeet = _RangeFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCompanionFetchesWeaponEffect CopyEffect = (SpellCompanionFetchesWeaponEffect)Copy;
            _RangeFeet = CopyEffect._RangeFeet;
        }

        #region Properties

        [Category("Effects")]
        [Description("How far from the spell user the weapon can be, in feet.")]
        [DefaultValue(120)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }

            set
            {
                _RangeFeet = value;
            }
        }

        #endregion
    }
}
