using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature attempts its next save against an affliction at once, as one hastened past its worst.
    public sealed class SpellAfflictionSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Affliction Save";

        private string _When = "Always";
        private string _AfflictionTypes = "Disease|Poison";
        private int _StatusModifier = 0;
        private bool _ChangesEach = false;

        public SpellAfflictionSaveEffect()
            : base(Name, false)
        {
        }

        public SpellAfflictionSaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _AfflictionTypes = BR.ReadString();
            _StatusModifier = BR.ReadInt32();
            _ChangesEach = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_AfflictionTypes);
            BW.Write(_StatusModifier);
            BW.Write(_ChangesEach);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListAfflictionChange.Add(new SpellAfflictionChange(_When, _AfflictionTypes, SpellAfflictionChange.Changes.SavesNow, _StatusModifier, _ChangesEach));
            return "Saves now against " + _AfflictionTypes;
        }

        protected override BaseEffect DoCopy()
        {
            SpellAfflictionSaveEffect NewEffect = new SpellAfflictionSaveEffect(Params);
            NewEffect._When = _When;
            NewEffect._AfflictionTypes = _AfflictionTypes;
            NewEffect._StatusModifier = _StatusModifier;
            NewEffect._ChangesEach = _ChangesEach;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAfflictionSaveEffect CopyEffect = (SpellAfflictionSaveEffect)Copy;
            _When = CopyEffect._When;
            _AfflictionTypes = CopyEffect._AfflictionTypes;
            _StatusModifier = CopyEffect._StatusModifier;
            _ChangesEach = CopyEffect._ChangesEach;
        }

        #region Properties

        [Category("Result")]
        [Description("The degree of the result it needs, or several separated by |. Always for a spell without a save or an attack.")]
        [DefaultValue("Always")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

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

        [Category("Affliction")]
        [Description("True for each affliction of the types instead of the most serious one.")]
        [DefaultValue(false)]
        public bool ChangesEach
        {
            get
            {
                return _ChangesEach;
            }
            set
            {
                _ChangesEach = value;
            }
        }

        #endregion
    }
}
