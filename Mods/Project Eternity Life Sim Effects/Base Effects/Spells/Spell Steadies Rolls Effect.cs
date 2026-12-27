using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, a natural 1 doesn't lower the result of some checks of those it affects: it is only a 1.
    public sealed class SpellSteadiesRollsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Steadies Rolls";

        private string _Rolls = "Perception,Skill";

        public SpellSteadiesRollsEffect()
            : base(Name, false)
        {
        }

        public SpellSteadiesRollsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rolls = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Rolls);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.SteadiedRolls = _Rolls;
            return "Steady rolls";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSteadiesRollsEffect NewEffect = new SpellSteadiesRollsEffect(Params);
            NewEffect._Rolls = _Rolls;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSteadiesRollsEffect CopyEffect = (SpellSteadiesRollsEffect)Copy;
            _Rolls = CopyEffect._Rolls;
        }

        #region Properties

        [Category("Check")]
        [Description("The checks, separated by commas: Perception, Skill for all the skills, or the name of one.")]
        [DefaultValue("Perception,Skill")]
        public string Rolls
        {
            get
            {
                return _Rolls;
            }

            set
            {
                _Rolls = value;
            }
        }

        #endregion
    }
}
