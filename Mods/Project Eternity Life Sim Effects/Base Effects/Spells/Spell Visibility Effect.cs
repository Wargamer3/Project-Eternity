using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hides the creatures the spell affects for its duration: a creature that targets one attempts a flat check.
    public sealed class SpellVisibilityEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Visibility";

        private bool _InvisibleUntilMoveAction = false;
        private bool _ConcealedWhileMoving = false;
        private bool _ConcealedOutsideBrightLight = false;
        private bool _LeavesLocationObvious = false;
        private bool _Conceals = false;

        public SpellVisibilityEffect()
            : base(Name, false)
        {
        }

        public SpellVisibilityEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _InvisibleUntilMoveAction = BR.ReadBoolean();
            _ConcealedWhileMoving = BR.ReadBoolean();
            _ConcealedOutsideBrightLight = BR.ReadBoolean();
            _LeavesLocationObvious = BR.ReadBoolean();
            _Conceals = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_InvisibleUntilMoveAction);
            BW.Write(_ConcealedWhileMoving);
            BW.Write(_ConcealedOutsideBrightLight);
            BW.Write(_LeavesLocationObvious);
            BW.Write(_Conceals);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.InvisibleUntilMoveAction |= _InvisibleUntilMoveAction;
            LastingSpell.ConcealedWhileMoving |= _ConcealedWhileMoving;
            LastingSpell.ConcealedOutsideBrightLight |= _ConcealedOutsideBrightLight;
            LastingSpell.LeavesLocationObvious |= _LeavesLocationObvious;
            LastingSpell.Conceals |= _Conceals;
            return "Visibility";
        }

        protected override BaseEffect DoCopy()
        {
            SpellVisibilityEffect NewEffect = new SpellVisibilityEffect(Params);
            NewEffect._InvisibleUntilMoveAction = _InvisibleUntilMoveAction;
            NewEffect._ConcealedWhileMoving = _ConcealedWhileMoving;
            NewEffect._ConcealedOutsideBrightLight = _ConcealedOutsideBrightLight;
            NewEffect._LeavesLocationObvious = _LeavesLocationObvious;
            NewEffect._Conceals = _Conceals;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellVisibilityEffect CopyEffect = (SpellVisibilityEffect)Copy;
            _InvisibleUntilMoveAction = CopyEffect._InvisibleUntilMoveAction;
            _ConcealedWhileMoving = CopyEffect._ConcealedWhileMoving;
            _ConcealedOutsideBrightLight = CopyEffect._ConcealedOutsideBrightLight;
            _LeavesLocationObvious = CopyEffect._LeavesLocationObvious;
            _Conceals = CopyEffect._Conceals;
        }

        #region Properties

        [Category("Visibility")]
        [Description("The user is invisible until it takes a move action on its turn: DC 11 flat check.")]
        [DefaultValue(false)]
        public bool InvisibleUntilMoveAction
        {
            get
            {
                return _InvisibleUntilMoveAction;
            }
            set
            {
                _InvisibleUntilMoveAction = value;
            }
        }

        [Category("Visibility")]
        [Description("The user is concealed while it moves: DC 5 flat check.")]
        [DefaultValue(false)]
        public bool ConcealedWhileMoving
        {
            get
            {
                return _ConcealedWhileMoving;
            }
            set
            {
                _ConcealedWhileMoving = value;
            }
        }

        [Category("Visibility")]
        [Description("The creatures are concealed while they are not in bright light: DC 5 flat check.")]
        [DefaultValue(false)]
        public bool ConcealedOutsideBrightLight
        {
            get
            {
                return _ConcealedOutsideBrightLight;
            }
            set
            {
                _ConcealedOutsideBrightLight = value;
            }
        }

        [Category("Visibility")]
        [Description("The concealment still shows where the creatures are, as gloom mantle's: they can't use it to Hide or Sneak.")]
        [DefaultValue(false)]
        public bool LeavesLocationObvious
        {
            get
            {
                return _LeavesLocationObvious;
            }
            set
            {
                _LeavesLocationObvious = value;
            }
        }

        [Category("Visibility")]
        [Description("True when the creatures the spell affects are concealed while it lasts, as a blur.")]
        [DefaultValue(false)]
        public bool Conceals
        {
            get
            {
                return _Conceals;
            }
            set
            {
                _Conceals = value;
            }
        }

        #endregion
    }
}
