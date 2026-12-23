using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, the creatures it affects regain fewer Hit Points from healing.
    public sealed class SpellHealingReductionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Healing Reduction";

        private string _TraitPaths = "";
        private bool _Halves = false;
        private int _Amount = 0;
        private int _AmountPerHeighten = 0;
        private bool _FollowsSave = false;
        private bool _EndsSpell = false;

        public SpellHealingReductionEffect()
            : base(Name, false)
        {
        }

        public SpellHealingReductionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _Halves = BR.ReadBoolean();
            _Amount = BR.ReadInt32();
            _AmountPerHeighten = BR.ReadInt32();
            _FollowsSave = BR.ReadBoolean();
            _EndsSpell = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_Halves);
            BW.Write(_Amount);
            BW.Write(_AmountPerHeighten);
            BW.Write(_FollowsSave);
            BW.Write(_EndsSpell);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int GivenAmount = _Amount + _AmountPerHeighten * SpellCastContext.HeightenSteps;
            SpellCastContext.LastingSpell.ListHealingReduction.Add(new ActiveSpellHealingReduction(_TraitPaths, _Halves, GivenAmount, _FollowsSave, _EndsSpell));
            return "Healing reduced by " + GivenAmount;
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealingReductionEffect NewEffect = new SpellHealingReductionEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._Halves = _Halves;
            NewEffect._Amount = _Amount;
            NewEffect._AmountPerHeighten = _AmountPerHeighten;
            NewEffect._FollowsSave = _FollowsSave;
            NewEffect._EndsSpell = _EndsSpell;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHealingReductionEffect CopyEffect = (SpellHealingReductionEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
            _Halves = CopyEffect._Halves;
            _Amount = CopyEffect._Amount;
            _AmountPerHeighten = CopyEffect._AmountPerHeighten;
            _FollowsSave = CopyEffect._FollowsSave;
            _EndsSpell = CopyEffect._EndsSpell;
        }

        #region Properties

        [Category("Healing")]
        [Description("The paths of the traits, separated by |, of the healing it counts for, as vitality. Empty for any.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }
            set
            {
                _TraitPaths = value;
            }
        }

        [Category("Reduction")]
        [Description("True when the healing is halved.")]
        [DefaultValue(false)]
        public bool Halves
        {
            get
            {
                return _Halves;
            }
            set
            {
                _Halves = value;
            }
        }

        [Category("Reduction")]
        [Description("The Hit Points taken from the healing.")]
        [DefaultValue(0)]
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

        [Category("Reduction")]
        [Description("Added to the amount for each heightening of the spell.")]
        [DefaultValue(0)]
        public int AmountPerHeighten
        {
            get
            {
                return _AmountPerHeighten;
            }
            set
            {
                _AmountPerHeighten = value;
            }
        }

        [Category("Reduction")]
        [Description("True when the amount is halved for a creature that succeeded at its save against the spell and doubled for one that critically failed.")]
        [DefaultValue(false)]
        public bool FollowsSave
        {
            get
            {
                return _FollowsSave;
            }
            set
            {
                _FollowsSave = value;
            }
        }

        [Category("Reduction")]
        [Description("True when the spell ends for the creature once it reduced a healing.")]
        [DefaultValue(false)]
        public bool EndsSpell
        {
            get
            {
                return _EndsSpell;
            }
            set
            {
                _EndsSpell = value;
            }
        }

        #endregion
    }
}
