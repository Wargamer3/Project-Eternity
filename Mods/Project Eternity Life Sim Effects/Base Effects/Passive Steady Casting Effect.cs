using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A reaction that would disrupt a spell of the character only does it when the character fails a flat check.
    public sealed class PassiveSteadyCastingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Steady Casting";

        private int _DifficultyClass = 15;

        public PassiveSteadyCastingEffect()
            : base(Name, false)
        {
        }

        public PassiveSteadyCastingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DifficultyClass = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DifficultyClass);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.SteadyCastingDifficulty = _DifficultyClass;
            return "Keeps its spells";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSteadyCastingEffect NewEffect = new PassiveSteadyCastingEffect(Params);
            NewEffect._DifficultyClass = _DifficultyClass;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSteadyCastingEffect CopyEffect = (PassiveSteadyCastingEffect)Copy;
            _DifficultyClass = CopyEffect._DifficultyClass;
        }

        #region Properties

        [Category("Spellcasting")]
        [Description("DC of the flat check that keeps the spell.")]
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
