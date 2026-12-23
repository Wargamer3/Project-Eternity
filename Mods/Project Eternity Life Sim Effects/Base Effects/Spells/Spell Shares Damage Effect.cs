using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user takes a part of the damage of the creatures the spell affects instead of them, as it is, without what would lessen it. Added at the Spell Cast moment.
    public sealed class SpellSharesDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shares Damage";

        private SpellDamageShare.Shares _Share = SpellDamageShare.Shares.Amount;
        private int _Amount = 3;
        private bool _OncePerRound = false;
        private int _MaximumFeet = 0;
        private bool _EndsAtZeroHitPoints = false;

        public SpellSharesDamageEffect()
            : base(Name, false)
        {
        }

        public SpellSharesDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Share = (SpellDamageShare.Shares)BR.ReadByte();
            _Amount = BR.ReadInt32();
            _OncePerRound = BR.ReadBoolean();
            _MaximumFeet = BR.ReadInt32();
            _EndsAtZeroHitPoints = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Share);
            BW.Write(_Amount);
            BW.Write(_OncePerRound);
            BW.Write(_MaximumFeet);
            BW.Write(_EndsAtZeroHitPoints);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.DamageShare = new SpellDamageShare(_Share, _Amount, _OncePerRound, _MaximumFeet, _EndsAtZeroHitPoints);
            return "Shared damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSharesDamageEffect NewEffect = new SpellSharesDamageEffect(Params);
            NewEffect._Share = _Share;
            NewEffect._Amount = _Amount;
            NewEffect._OncePerRound = _OncePerRound;
            NewEffect._MaximumFeet = _MaximumFeet;
            NewEffect._EndsAtZeroHitPoints = _EndsAtZeroHitPoints;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSharesDamageEffect CopyEffect = (SpellSharesDamageEffect)Copy;
            _Share = CopyEffect._Share;
            _Amount = CopyEffect._Amount;
            _OncePerRound = CopyEffect._OncePerRound;
            _MaximumFeet = CopyEffect._MaximumFeet;
            _EndsAtZeroHitPoints = CopyEffect._EndsAtZeroHitPoints;
        }

        #region Properties

        [Category("Share")]
        [Description("Whether the spell user takes a set amount, or half of the damage, the creature keeping the smaller half.")]
        [DefaultValue(SpellDamageShare.Shares.Amount)]
        public SpellDamageShare.Shares Share
        {
            get
            {
                return _Share;
            }
            set
            {
                _Share = value;
            }
        }

        [Category("Share")]
        [Description("The most damage the spell user takes in the place of the creature, for a set amount.")]
        [DefaultValue(3)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        [Category("Share")]
        [Description("Only the first damage each creature takes each round is shared.")]
        [DefaultValue(false)]
        public bool OncePerRound
        {
            get
            {
                return _OncePerRound;
            }
            set
            {
                _OncePerRound = value;
            }
        }

        [Category("End")]
        [Description("The spell ends once a creature is farther than this from its user. 0 for no limit.")]
        [DefaultValue(0)]
        public int MaximumFeet
        {
            get
            {
                return _MaximumFeet;
            }
            set
            {
                _MaximumFeet = value;
            }
        }

        [Category("End")]
        [Description("The spell ends once its user or the creature is reduced to 0 Hit Points.")]
        [DefaultValue(false)]
        public bool EndsAtZeroHitPoints
        {
            get
            {
                return _EndsAtZeroHitPoints;
            }
            set
            {
                _EndsAtZeroHitPoints = value;
            }
        }

        #endregion
    }
}
