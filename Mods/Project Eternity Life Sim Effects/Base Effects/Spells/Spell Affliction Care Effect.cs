using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the action lasts, it changes the saves of the creatures it affects against the afflictions they have, as the care given to a poisoned creature.
    public sealed class SpellAfflictionCareEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Affliction Care";

        private string _AfflictionTypes = "Poison";
        private int _CircumstanceModifier = 2;
        private bool _ImprovesSuccess = false;
        private bool _EndsAfterSave = true;
        private int _InoculationHours = 0;

        public SpellAfflictionCareEffect()
            : base(Name, false)
        {
        }

        public SpellAfflictionCareEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AfflictionTypes = BR.ReadString();
            _CircumstanceModifier = BR.ReadInt32();
            _ImprovesSuccess = BR.ReadBoolean();
            _EndsAfterSave = BR.ReadBoolean();
            _InoculationHours = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AfflictionTypes);
            BW.Write(_CircumstanceModifier);
            BW.Write(_ImprovesSuccess);
            BW.Write(_EndsAfterSave);
            BW.Write(_InoculationHours);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ListAfflictionCare.Add(new AfflictionCare(_AfflictionTypes, _CircumstanceModifier, _ImprovesSuccess, _EndsAfterSave, _InoculationHours));
            return "Care against " + _AfflictionTypes;
        }

        protected override BaseEffect DoCopy()
        {
            SpellAfflictionCareEffect NewEffect = new SpellAfflictionCareEffect(Params);
            NewEffect._AfflictionTypes = _AfflictionTypes;
            NewEffect._CircumstanceModifier = _CircumstanceModifier;
            NewEffect._ImprovesSuccess = _ImprovesSuccess;
            NewEffect._EndsAfterSave = _EndsAfterSave;
            NewEffect._InoculationHours = _InoculationHours;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAfflictionCareEffect CopyEffect = (SpellAfflictionCareEffect)Copy;
            _AfflictionTypes = CopyEffect._AfflictionTypes;
            _CircumstanceModifier = CopyEffect._CircumstanceModifier;
            _ImprovesSuccess = CopyEffect._ImprovesSuccess;
            _EndsAfterSave = CopyEffect._EndsAfterSave;
            _InoculationHours = CopyEffect._InoculationHours;
        }

        #region Properties

        [Category("Care")]
        [Description("The types of affliction, separated by |: Curse, Disease or Poison.")]
        [DefaultValue("Poison")]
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

        [Category("Care")]
        [Description("The circumstance bonus to the save, or penalty when negative. The best bonus and the worst penalty count.")]
        [DefaultValue(2)]
        public int CircumstanceModifier
        {
            get
            {
                return _CircumstanceModifier;
            }

            set
            {
                _CircumstanceModifier = value;
            }
        }

        [Category("Care")]
        [Description("A success of the save is a critical success.")]
        [DefaultValue(false)]
        public bool ImprovesSuccess
        {
            get
            {
                return _ImprovesSuccess;
            }

            set
            {
                _ImprovesSuccess = value;
            }
        }

        [Category("Care")]
        [Description("The action ends for the creature once it made one such save.")]
        [DefaultValue(true)]
        public bool EndsAfterSave
        {
            get
            {
                return _EndsAfterSave;
            }

            set
            {
                _EndsAfterSave = value;
            }
        }

        [Category("Care")]
        [Description("How long a creature the save cures has a +2 circumstance bonus to its saves against the same affliction, in hours. 0 for none.")]
        [DefaultValue(0)]
        public int InoculationHours
        {
            get
            {
                return _InoculationHours;
            }

            set
            {
                _InoculationHours = value;
            }
        }

        #endregion
    }
}
