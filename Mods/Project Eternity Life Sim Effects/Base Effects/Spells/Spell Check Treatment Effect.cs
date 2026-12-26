using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check of the action is made for its patients, friends included, against a DC of its own instead of one of their defenses. Comes after Life Sim Spell User Check.
    public sealed class SpellCheckTreatmentEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Treatment";

        private SpellCheckDifficulty.Sources _DifficultySource = SpellCheckDifficulty.Sources.Fixed;
        private string _Names = "";
        private int _DifficultyClass = 15;

        public SpellCheckTreatmentEffect()
            : base(Name, false)
        {
        }

        public SpellCheckTreatmentEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DifficultySource = (SpellCheckDifficulty.Sources)BR.ReadByte();
            _Names = BR.ReadString();
            _DifficultyClass = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_DifficultySource);
            BW.Write(_Names);
            BW.Write(_DifficultyClass);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.UserCheck.Difficulty = new SpellCheckDifficulty(_DifficultySource, _Names, _DifficultyClass, string.Empty);
            return "Treatment check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCheckTreatmentEffect NewEffect = new SpellCheckTreatmentEffect(Params);
            NewEffect._DifficultySource = _DifficultySource;
            NewEffect._Names = _Names;
            NewEffect._DifficultyClass = _DifficultyClass;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCheckTreatmentEffect CopyEffect = (SpellCheckTreatmentEffect)Copy;
            _DifficultySource = CopyEffect._DifficultySource;
            _Names = CopyEffect._Names;
            _DifficultyClass = CopyEffect._DifficultyClass;
        }

        #region Properties

        [Category("Check")]
        [Description("Where the DC comes from. Fixed: DifficultyClass. RecoveryCheck: that of the recovery check of a dying patient. PersistentDamage, Affliction and Condition: that of what the patient suffers from among Names. PatientLevel: the standard one of its level. "
            + "Defense: the defense of the check itself.")]
        [DefaultValue(SpellCheckDifficulty.Sources.Fixed)]
        public SpellCheckDifficulty.Sources DifficultySource
        {
            get
            {
                return _DifficultySource;
            }

            set
            {
                _DifficultySource = value;
            }
        }

        [Category("Check")]
        [Description("The types of the persistent damage, as Bleed, or of the affliction, as Poison, or the conditions, separated by |.")]
        [DefaultValue("")]
        public string Names
        {
            get
            {
                return _Names;
            }

            set
            {
                _Names = value;
            }
        }

        [Category("Check")]
        [Description("The DC of a fixed one. Added to the DC of any other source.")]
        [DefaultValue(15)]
        public int DifficultyClass
        {
            get
            {
                return _DifficultyClass;
            }

            set
            {
                _DifficultyClass = value;
            }
        }

        #endregion
    }
}
