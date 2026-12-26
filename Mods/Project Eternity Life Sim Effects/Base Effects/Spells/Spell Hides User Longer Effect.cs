using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of a diversion stays hidden after the end of its turn, from those its check diverts enough.
    public sealed class SpellHidesUserLongerEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Hides User Longer";

        private string _When = "Critical";
        private int _AddedTurns = 1;

        public SpellHidesUserLongerEffect()
            : base(Name, false)
        {
        }

        public SpellHidesUserLongerEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _AddedTurns = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_AddedTurns);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.HidesUserLongerWhen = _When;
            Params.SpellCastContext.Outcome.AddedHiddenTurns = _AddedTurns;
            return "Hidden longer";
        }

        protected override BaseEffect DoCopy()
        {
            SpellHidesUserLongerEffect NewEffect = new SpellHidesUserLongerEffect(Params);
            NewEffect._When = _When;
            NewEffect._AddedTurns = _AddedTurns;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHidesUserLongerEffect CopyEffect = (SpellHidesUserLongerEffect)Copy;
            _When = CopyEffect._When;
            _AddedTurns = CopyEffect._AddedTurns;
        }

        #region Properties

        [Category("Check")]
        [Description("The degrees of the check that do it: Always, Hit for any success, Success for one that isn't critical, Critical, Failure for any, FailureOnly, CriticalFailure, or several separated by |.")]
        [DefaultValue("Critical")]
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

        [Category("Check")]
        [Description("How many of its turns more it stays hidden.")]
        [DefaultValue(1)]
        public int AddedTurns
        {
            get
            {
                return _AddedTurns;
            }

            set
            {
                _AddedTurns = value;
            }
        }

        #endregion
    }
}
