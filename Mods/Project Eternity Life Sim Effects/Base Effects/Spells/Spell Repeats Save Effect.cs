using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user attempts its save again against an effect of a foe that lasts on it, the strongest first. The better result counts from now on. An effect gives this
    // only once. Added at the Spell Cast moment.
    public sealed class SpellRepeatsSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Repeats Save";

        private string _SaveName = "Will";
        private string _TraitPaths = "";

        public SpellRepeatsSaveEffect()
            : base(Name, false)
        {
        }

        public SpellRepeatsSaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SaveName = BR.ReadString();
            _TraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SaveName);
            BW.Write(_TraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.ListFollowUp.Add(new SpellRepeatedSaveFollowUp(_SaveName, _TraitPaths));
            return "Repeats a save";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRepeatsSaveEffect NewEffect = new SpellRepeatsSaveEffect(Params);
            NewEffect._SaveName = _SaveName;
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRepeatsSaveEffect CopyEffect = (SpellRepeatsSaveEffect)Copy;
            _SaveName = CopyEffect._SaveName;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Save")]
        [Description("The save the effect must have asked for: Fortitude, Reflex or Will.")]
        [DefaultValue("Will")]
        public string SaveName
        {
            get
            {
                return _SaveName;
            }

            set
            {
                _SaveName = value;
            }
        }

        [Category("Save")]
        [Description("Paths of the traits the effect must have one of, such as the Mental trait, separated by |. Empty for any effect.")]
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

        #endregion
    }
}
