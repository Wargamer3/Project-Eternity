using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts on a creature, it has to use again, in the same order, the first actions it used on its last turn, before it can do anything else on its turn.
    // Added at the Spell Cast moment.
    public sealed class SpellLocksActionsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Locks Actions";

        private int _CountAfterSuccess = 0;
        private int _CountAfterFailure = 3;
        private int _CountAfterCriticalFailure = 3;
        private int _FreeTurns = 0;
        private bool _Stupefies = false;

        public SpellLocksActionsEffect()
            : base(Name, false)
        {
        }

        public SpellLocksActionsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CountAfterSuccess = BR.ReadInt32();
            _CountAfterFailure = BR.ReadInt32();
            _CountAfterCriticalFailure = BR.ReadInt32();
            _FreeTurns = BR.ReadInt32();
            _Stupefies = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CountAfterSuccess);
            BW.Write(_CountAfterFailure);
            BW.Write(_CountAfterCriticalFailure);
            BW.Write(_FreeTurns);
            BW.Write(_Stupefies);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
        {
            Params.SpellCastContext.LastingSpell.ActionLock = new SpellActionLock(_CountAfterSuccess, _CountAfterFailure, _CountAfterCriticalFailure, _FreeTurns, _Stupefies);
            return "Locks actions";
        }
        }

        protected override BaseEffect DoCopy()
        {
            SpellLocksActionsEffect NewEffect = new SpellLocksActionsEffect(Params);
            NewEffect._CountAfterSuccess = _CountAfterSuccess;
            NewEffect._CountAfterFailure = _CountAfterFailure;
            NewEffect._CountAfterCriticalFailure = _CountAfterCriticalFailure;
            NewEffect._FreeTurns = _FreeTurns;
            NewEffect._Stupefies = _Stupefies;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLocksActionsEffect CopyEffect = (SpellLocksActionsEffect)Copy;
            _CountAfterSuccess = CopyEffect._CountAfterSuccess;
            _CountAfterFailure = CopyEffect._CountAfterFailure;
            _CountAfterCriticalFailure = CopyEffect._CountAfterCriticalFailure;
            _FreeTurns = CopyEffect._FreeTurns;
            _Stupefies = CopyEffect._Stupefies;
        }

        #region Properties

        [Category("Actions")]
        [Description("How many actions after a success at the save. 0 for none, 3 for all of them.")]
        [DefaultValue(0)]
        public int CountAfterSuccess
        {
            get
            {
                return _CountAfterSuccess;
            }

            set
            {
                _CountAfterSuccess = value;
            }
        }

        [Category("Actions")]
        [Description("How many after a failure.")]
        [DefaultValue(3)]
        public int CountAfterFailure
        {
            get
            {
                return _CountAfterFailure;
            }

            set
            {
                _CountAfterFailure = value;
            }
        }

        [Category("Actions")]
        [Description("How many after a critical failure.")]
        [DefaultValue(3)]
        public int CountAfterCriticalFailure
        {
            get
            {
                return _CountAfterCriticalFailure;
            }

            set
            {
                _CountAfterCriticalFailure = value;
            }
        }

        [Category("Actions")]
        [Description("How many turns it first takes as it likes: 1 to repeat what it does on its next turn.")]
        [DefaultValue(0)]
        public int FreeTurns
        {
            get
            {
                return _FreeTurns;
            }

            set
            {
                _FreeTurns = value;
            }
        }

        [Category("Actions")]
        [Description("What happens when it can't use one of them: True, it acts as it likes this time but is stupefied 1 until its turn ends. False, it loses the action.")]
        [DefaultValue(false)]
        public bool Stupefies
        {
            get
            {
                return _Stupefies;
            }

            set
            {
                _Stupefies = value;
            }
        }

        #endregion
    }
}
