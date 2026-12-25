using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user, or the creature the spell targets, regains Focus Points. Runs at the Spell Cast moment.
    public sealed class SpellRestoresFocusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Restores Focus";

        private int _Points = 1;
        private bool _GoesToTarget = false;

        public SpellRestoresFocusEffect()
            : base(Name, false)
        {
        }

        public SpellRestoresFocusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Points = BR.ReadInt32();
            _GoesToTarget = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Points);
            BW.Write(_GoesToTarget);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellOutcomeRules Outcome = Params.SpellCastContext.Outcome;
            if (_GoesToTarget)
            {
                Outcome.TargetFocusChange += _Points;
            }
            else
            {
                Outcome.UserFocusChange += _Points;
            }

            return "Restores focus";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRestoresFocusEffect NewEffect = new SpellRestoresFocusEffect(Params);
            NewEffect._Points = _Points;
            NewEffect._GoesToTarget = _GoesToTarget;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRestoresFocusEffect CopyEffect = (SpellRestoresFocusEffect)Copy;
            _Points = CopyEffect._Points;
            _GoesToTarget = CopyEffect._GoesToTarget;
        }

        #region Properties

        [Category("Focus")]
        [Description("How many it regains, up to all of them.")]
        [DefaultValue(1)]
        public int Points
        {
            get
            {
                return _Points;
            }

            set
            {
                _Points = value;
            }
        }

        [Category("Focus")]
        [Description("The target regains them instead of the spell user.")]
        [DefaultValue(false)]
        public bool GoesToTarget
        {
            get
            {
                return _GoesToTarget;
            }

            set
            {
                _GoesToTarget = value;
            }
        }

        #endregion
    }
}
