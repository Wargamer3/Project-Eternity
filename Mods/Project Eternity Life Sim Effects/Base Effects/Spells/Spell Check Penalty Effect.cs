using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check the user of the spell makes has a penalty that adds to the others, as a Sneak in plain sight. Runs at the Spell Cast moment, after the check is added.
    public sealed class SpellCheckPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Penalty";

        private int _Penalty = 2;

        public SpellCheckPenaltyEffect()
            : base(Name, false)
        {
        }

        public SpellCheckPenaltyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Penalty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Penalty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.UserCheck.UntypedPenalty = _Penalty;
            return "-" + _Penalty + " to the check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCheckPenaltyEffect NewEffect = new SpellCheckPenaltyEffect(Params);
            NewEffect._Penalty = _Penalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCheckPenaltyEffect CopyEffect = (SpellCheckPenaltyEffect)Copy;
            _Penalty = CopyEffect._Penalty;
        }

        #region Properties

        [Category("Check")]
        [Description("The penalty to the check.")]
        [DefaultValue(2)]
        public int Penalty
        {
            get
            {
                return _Penalty;
            }
            set
            {
                _Penalty = value;
            }
        }

        #endregion
    }
}
