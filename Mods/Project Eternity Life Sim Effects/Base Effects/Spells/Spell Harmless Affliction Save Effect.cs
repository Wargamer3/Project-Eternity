using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The affected creatures attempt an added save against an affliction. It stays at its stage when they fail.
    public sealed class SpellHarmlessAfflictionSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Harmless Affliction Save";

        private string _AfflictionTypes = "Disease|Poison";
        private int _StatusModifier = 0;

        public SpellHarmlessAfflictionSaveEffect()
            : base(Name, false)
        {
        }

        public SpellHarmlessAfflictionSaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AfflictionTypes = BR.ReadString();
            _StatusModifier = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AfflictionTypes);
            BW.Write(_StatusModifier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListAfflictionChange.Add(new SpellAfflictionChange("Always", _AfflictionTypes, SpellAfflictionChange.Changes.SavesWithoutHarm, _StatusModifier, false));
            return "Saves without harm against " + _AfflictionTypes;
        }

        protected override BaseEffect DoCopy()
        {
            SpellHarmlessAfflictionSaveEffect NewEffect = new SpellHarmlessAfflictionSaveEffect(Params);
            NewEffect._AfflictionTypes = _AfflictionTypes;
            NewEffect._StatusModifier = _StatusModifier;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHarmlessAfflictionSaveEffect CopyEffect = (SpellHarmlessAfflictionSaveEffect)Copy;
            _AfflictionTypes = CopyEffect._AfflictionTypes;
            _StatusModifier = CopyEffect._StatusModifier;
        }

        #region Properties

        [Category("Affliction")]
        [Description("The types of affliction, separated by |: Curse, Disease or Poison.")]
        [DefaultValue("Disease|Poison")]
        public string AfflictionTypes
        {
            get
            {
                return _AfflictionTypes;
            }

            set
            {
                _AfflictionTypes = value;
            }
        }

        [Category("Affliction")]
        [Description("The status bonus to that save, or penalty when negative.")]
        [DefaultValue(0)]
        public int StatusModifier
        {
            get
            {
                return _StatusModifier;
            }

            set
            {
                _StatusModifier = value;
            }
        }

        #endregion
    }
}
