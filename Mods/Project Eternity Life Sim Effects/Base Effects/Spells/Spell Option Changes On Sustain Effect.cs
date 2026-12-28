using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user can Sustain the spell to change its option for another one, as one shape for another: the spell then gives what the new option gives. Added at the
    // Spell Cast moment, after the options.
    public sealed class SpellOptionChangesOnSustainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Option Changes On Sustain";

        private bool _OffersEachOnce = false;

        public SpellOptionChangesOnSustainEffect()
            : base(Name, false)
        {
        }

        public SpellOptionChangesOnSustainEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _OffersEachOnce = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_OffersEachOnce);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellSustainRules SustainRules = SpellCastContext.LastingSpell.SustainRules;
            SustainRules.ChangesOption = true;
            SustainRules.OffersEachOptionOnce = _OffersEachOnce;
            foreach (string OtherChoice in SpellCastContext.ListCastChoice)
            {
                if (OtherChoice != SpellCastContext.Choice && !SustainRules.ListChoice.Contains(OtherChoice))
                {
                    SustainRules.ListChoice.Add(OtherChoice);
                }
            }

            return "Changes its option";
        }

        protected override BaseEffect DoCopy()
        {
            SpellOptionChangesOnSustainEffect NewEffect = new SpellOptionChangesOnSustainEffect(Params);
            NewEffect._OffersEachOnce = _OffersEachOnce;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellOptionChangesOnSustainEffect CopyEffect = (SpellOptionChangesOnSustainEffect)Copy;
            _OffersEachOnce = CopyEffect._OffersEachOnce;
        }

        #region Properties

        [Category("Effects")]
        [Description("True when an option taken before can't be taken again.")]
        [DefaultValue(false)]
        public bool OffersEachOnce
        {
            get
            {
                return _OffersEachOnce;
            }

            set
            {
                _OffersEachOnce = value;
            }
        }

        #endregion
    }
}
