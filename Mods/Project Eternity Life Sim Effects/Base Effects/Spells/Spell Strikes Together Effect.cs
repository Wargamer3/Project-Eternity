using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strikes of the spell go together: none raises the multiple attack penalty of the others, which counts them once they are all made. Runs at the Spell Cast moment.
    public sealed class SpellStrikesTogetherEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strikes Together";

        private bool _SharesAttackRoll = false;
        private bool _SharesDamageRoll = false;
        private bool _SharesProjectile = false;
        private int _SpacingFeet = 0;
        private int _CountedAttacks = 0;

        public SpellStrikesTogetherEffect()
            : base(Name, false)
        {
        }

        public SpellStrikesTogetherEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SharesAttackRoll = BR.ReadBoolean();
            _SharesDamageRoll = BR.ReadBoolean();
            _SharesProjectile = BR.ReadBoolean();
            _SpacingFeet = BR.ReadInt32();
            _CountedAttacks = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SharesAttackRoll);
            BW.Write(_SharesDamageRoll);
            BW.Write(_SharesProjectile);
            BW.Write(_SpacingFeet);
            BW.Write(_CountedAttacks);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellStrikeGroupRules StrikeGroup = Params.SpellCastContext.StrikeGroup;
            StrikeGroup.IsRequested = true;
            StrikeGroup.SharesAttackRoll = _SharesAttackRoll;
            StrikeGroup.SharesDamageRoll = _SharesDamageRoll;
            StrikeGroup.SharesProjectile = _SharesProjectile;
            StrikeGroup.SpacingFeet = _SpacingFeet;
            StrikeGroup.CountedAttacks = _CountedAttacks;
            return "Strikes together";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikesTogetherEffect NewEffect = new SpellStrikesTogetherEffect(Params);
            NewEffect._SharesAttackRoll = _SharesAttackRoll;
            NewEffect._SharesDamageRoll = _SharesDamageRoll;
            NewEffect._SharesProjectile = _SharesProjectile;
            NewEffect._SpacingFeet = _SpacingFeet;
            NewEffect._CountedAttacks = _CountedAttacks;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikesTogetherEffect CopyEffect = (SpellStrikesTogetherEffect)Copy;
            _SharesAttackRoll = CopyEffect._SharesAttackRoll;
            _SharesDamageRoll = CopyEffect._SharesDamageRoll;
            _SharesProjectile = CopyEffect._SharesProjectile;
            _SpacingFeet = CopyEffect._SpacingFeet;
            _CountedAttacks = CopyEffect._CountedAttacks;
        }

        #region Properties

        [Category("Strikes")]
        [Description("One attack roll is compared to the AC of each creature, as one wide swing.")]
        [DefaultValue(false)]
        public bool SharesAttackRoll
        {
            get
            {
                return _SharesAttackRoll;
            }
            set
            {
                _SharesAttackRoll = value;
            }
        }

        [Category("Strikes")]
        [Description("The damage is rolled once for all of them.")]
        [DefaultValue(false)]
        public bool SharesDamageRoll
        {
            get
            {
                return _SharesDamageRoll;
            }
            set
            {
                _SharesDamageRoll = value;
            }
        }

        [Category("Strikes")]
        [Description("One projectile goes through all the creatures: one shot is spent, and none of them gives cover to the others.")]
        [DefaultValue(false)]
        public bool SharesProjectile
        {
            get
            {
                return _SharesProjectile;
            }
            set
            {
                _SharesProjectile = value;
            }
        }

        [Category("Strikes")]
        [Description("How far from the first creature the others can be, in feet. 0 for any distance.")]
        [DefaultValue(0)]
        public int SpacingFeet
        {
            get
            {
                return _SpacingFeet;
            }
            set
            {
                _SpacingFeet = value;
            }
        }

        [Category("Strikes")]
        [Description("How many attacks they count as for the multiple attack penalty. 0 for as many as there are Strikes.")]
        [DefaultValue(0)]
        public int CountedAttacks
        {
            get
            {
                return _CountedAttacks;
            }
            set
            {
                _CountedAttacks = value;
            }
        }

        #endregion
    }
}
