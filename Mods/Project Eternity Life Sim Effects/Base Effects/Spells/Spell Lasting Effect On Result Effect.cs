using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the spell gives while it lasts goes only to the creatures whose result says so, as a bane only the enemies that failed their save suffer. With a zone that
    // affects the creatures inside, they have it while they stand there. At the Spell Creature Reached moment, it decides for that creature.
    public sealed class SpellLastingEffectOnResultEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lasting Effect On Result";

        private string _When = "Failure";

        public SpellLastingEffectOnResultEffect()
            : base(Name, false)
        {
        }

        public SpellLastingEffectOnResultEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.LastingEffectWhen = _When;

            return "Lasting effect on a result";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLastingEffectOnResultEffect NewEffect = new SpellLastingEffectOnResultEffect(Params);

            NewEffect._When = _When;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLastingEffectOnResultEffect CopyEffect = (SpellLastingEffectOnResultEffect)Copy;

            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Result")]
        [Description("The degree that gives it: Always, Success, FailureOnly, Failure (both failures), CriticalFailure, Critical or Never.")]
        [DefaultValue("Failure")]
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

        #endregion
    }
}
