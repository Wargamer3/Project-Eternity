using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell attempts to counteract an affliction of its target, the most serious one the check can, which is cured or held back for some hours.
    public sealed class SpellCounteractAfflictionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Counteract Affliction";

        private string _AfflictionTypes = "Disease|Poison";
        private int _ExtraAfflictions = 0;
        private int _ExtraAfflictionsPerHeighten = 0;
        private int _SuspensionHours = 0;

        public SpellCounteractAfflictionEffect()
            : base(Name, false)
        {
        }

        public SpellCounteractAfflictionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AfflictionTypes = BR.ReadString();
            _ExtraAfflictions = BR.ReadInt32();
            _ExtraAfflictionsPerHeighten = BR.ReadInt32();
            _SuspensionHours = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AfflictionTypes);
            BW.Write(_ExtraAfflictions);
            BW.Write(_ExtraAfflictionsPerHeighten);
            BW.Write(_SuspensionHours);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.Counteract.AfflictionTypes = _AfflictionTypes;
            SpellCastContext.Counteract.ExtraEffects = _ExtraAfflictions + _ExtraAfflictionsPerHeighten * SpellCastContext.HeightenSteps;
            SpellCastContext.Counteract.AfflictionSuspensionHours = _SuspensionHours;
            return "Counteracts " + _AfflictionTypes;
        }

        protected override BaseEffect DoCopy()
        {
            SpellCounteractAfflictionEffect NewEffect = new SpellCounteractAfflictionEffect(Params);
            NewEffect._AfflictionTypes = _AfflictionTypes;
            NewEffect._ExtraAfflictions = _ExtraAfflictions;
            NewEffect._ExtraAfflictionsPerHeighten = _ExtraAfflictionsPerHeighten;
            NewEffect._SuspensionHours = _SuspensionHours;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCounteractAfflictionEffect CopyEffect = (SpellCounteractAfflictionEffect)Copy;
            _AfflictionTypes = CopyEffect._AfflictionTypes;
            _ExtraAfflictions = CopyEffect._ExtraAfflictions;
            _ExtraAfflictionsPerHeighten = CopyEffect._ExtraAfflictionsPerHeighten;
            _SuspensionHours = CopyEffect._SuspensionHours;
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
        [Description("How many more it can counteract with the same check.")]
        [DefaultValue(0)]
        public int ExtraAfflictions
        {
            get
            {
                return _ExtraAfflictions;
            }
            set
            {
                _ExtraAfflictions = value;
            }
        }

        [Category("Affliction")]
        [Description("Added for each heightening of the spell.")]
        [DefaultValue(0)]
        public int ExtraAfflictionsPerHeighten
        {
            get
            {
                return _ExtraAfflictionsPerHeighten;
            }
            set
            {
                _ExtraAfflictionsPerHeighten = value;
            }
        }

        [Category("Affliction")]
        [Description("The hours the affliction is held back for before it comes back. 0 when it is cured.")]
        [DefaultValue(0)]
        public int SuspensionHours
        {
            get
            {
                return _SuspensionHours;
            }
            set
            {
                _SuspensionHours = value;
            }
        }

        #endregion
    }
}
