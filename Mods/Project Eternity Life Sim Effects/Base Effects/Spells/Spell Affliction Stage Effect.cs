using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell lowers the stage of an affliction of the creature by one, once for each case of it, never below its first stage.
    public sealed class SpellAfflictionStageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Affliction Stage";

        private string _When = "Always";
        private string _AfflictionTypes = "Disease|Poison";
        private bool _ChangesEach = false;

        public SpellAfflictionStageEffect()
            : base(Name, false)
        {
        }

        public SpellAfflictionStageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _AfflictionTypes = BR.ReadString();
            _ChangesEach = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_AfflictionTypes);
            BW.Write(_ChangesEach);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListAfflictionChange.Add(new SpellAfflictionChange(_When, _AfflictionTypes, SpellAfflictionChange.Changes.LowersStage, 0, _ChangesEach));
            return "Lowers the stage of " + _AfflictionTypes;
        }

        protected override BaseEffect DoCopy()
        {
            SpellAfflictionStageEffect NewEffect = new SpellAfflictionStageEffect(Params);
            NewEffect._When = _When;
            NewEffect._AfflictionTypes = _AfflictionTypes;
            NewEffect._ChangesEach = _ChangesEach;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAfflictionStageEffect CopyEffect = (SpellAfflictionStageEffect)Copy;
            _When = CopyEffect._When;
            _AfflictionTypes = CopyEffect._AfflictionTypes;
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
