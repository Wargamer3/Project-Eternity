using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Spell Cast moment, the user names an action of its target once the target is chosen, for the Action Is Named requirement: a Strike, a Stride, or another action the target
    // used in this fight. For a spell with one target.
    public sealed class SpellNamesActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Names Action";

        private bool _OffersStrikeAndStride = true;
        private bool _OffersAnySpell = true;

        public SpellNamesActionEffect()
            : base(Name, false)
        {
        }

        public SpellNamesActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _OffersStrikeAndStride = BR.ReadBoolean();
            _OffersAnySpell = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_OffersStrikeAndStride);
            BW.Write(_OffersAnySpell);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.NamingRules.NamesAction = true;
            Params.SpellCastContext.NamingRules.OffersStrikeAndStride = _OffersStrikeAndStride;
            Params.SpellCastContext.NamingRules.OffersAnySpell = _OffersAnySpell;
            return "Its user names an action";
        }

        protected override BaseEffect DoCopy()
        {
            SpellNamesActionEffect NewEffect = new SpellNamesActionEffect(Params);
            NewEffect._OffersStrikeAndStride = _OffersStrikeAndStride;
            NewEffect._OffersAnySpell = _OffersAnySpell;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellNamesActionEffect CopyEffect = (SpellNamesActionEffect)Copy;
            _OffersStrikeAndStride = CopyEffect._OffersStrikeAndStride;
            _OffersAnySpell = CopyEffect._OffersAnySpell;
        }

        #region Properties

        [Category("Action")]
        [Description("A Strike and a Stride, which every creature takes, are among the actions offered.")]
        [DefaultValue(true)]
        public bool OffersStrikeAndStride
        {
            get
            {
                return _OffersStrikeAndStride;
            }
            set
            {
                _OffersStrikeAndStride = value;
            }
        }

        [Category("Action")]
        [Description("Casting a spell, whatever it is, is one of the actions offered.")]
        [DefaultValue(true)]
        public bool OffersAnySpell
        {
            get
            {
                return _OffersAnySpell;
            }
            set
            {
                _OffersAnySpell = value;
            }
        }

        #endregion
    }
}
