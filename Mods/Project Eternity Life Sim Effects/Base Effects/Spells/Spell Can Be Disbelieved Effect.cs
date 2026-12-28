using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell is an illusion each creature can see through while it lasts, one by one: once one does, its zones, its walls and its images are nothing to it, and the
    // spell ends for it when it lasted on it. A creature attempts it as it Seeks where the illusion is, as it strikes it, or by a sight that shows things as they are.
    // Added at the Spell Cast moment.
    public sealed class SpellCanBeDisbelievedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Can Be Disbelieved";

        private SpellDisbelief.Checks _Check = SpellDisbelief.Checks.Perception;
        private bool _KeepsActing = false;
        private bool _AlwaysAfterSuccess = false;
        private bool _NeedsCriticalSuccess = false;
        private int _CriticalFailurePenalty = 0;

        public SpellCanBeDisbelievedEffect()
            : base(Name, false)
        {
        }

        public SpellCanBeDisbelievedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Check = (SpellDisbelief.Checks)BR.ReadByte();
            _KeepsActing = BR.ReadBoolean();
            _AlwaysAfterSuccess = BR.ReadBoolean();
            _NeedsCriticalSuccess = BR.ReadBoolean();
            _CriticalFailurePenalty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Check);
            BW.Write(_KeepsActing);
            BW.Write(_AlwaysAfterSuccess);
            BW.Write(_NeedsCriticalSuccess);
            BW.Write(_CriticalFailurePenalty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
        {
            Params.SpellCastContext.LastingSpell.Disbelief = new SpellDisbelief(_Check, _KeepsActing, _AlwaysAfterSuccess, _NeedsCriticalSuccess, _CriticalFailurePenalty);
            return "Can be disbelieved";
        }
        }

        protected override BaseEffect DoCopy()
        {
            SpellCanBeDisbelievedEffect NewEffect = new SpellCanBeDisbelievedEffect(Params);
            NewEffect._Check = _Check;
            NewEffect._KeepsActing = _KeepsActing;
            NewEffect._AlwaysAfterSuccess = _AlwaysAfterSuccess;
            NewEffect._NeedsCriticalSuccess = _NeedsCriticalSuccess;
            NewEffect._CriticalFailurePenalty = _CriticalFailurePenalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCanBeDisbelievedEffect CopyEffect = (SpellCanBeDisbelievedEffect)Copy;
            _Check = CopyEffect._Check;
            _KeepsActing = CopyEffect._KeepsActing;
            _AlwaysAfterSuccess = CopyEffect._AlwaysAfterSuccess;
            _NeedsCriticalSuccess = CopyEffect._NeedsCriticalSuccess;
            _CriticalFailurePenalty = CopyEffect._CriticalFailurePenalty;
        }

        #region Properties

        [Category("Disbelief")]
        [Description("What the creature rolls against the DC of the spell: a Perception check or a Will save.")]
        [DefaultValue(SpellDisbelief.Checks.Perception)]
        public SpellDisbelief.Checks Check
        {
            get
            {
                return _Check;
            }

            set
            {
                _Check = value;
            }
        }

        [Category("Disbelief")]
        [Description("True when the spell still acts on those who see through it, as its skills say with Opponent Disbelieves Spell: only what they see changes.")]
        [DefaultValue(false)]
        public bool KeepsActing
        {
            get
            {
                return _KeepsActing;
            }

            set
            {
                _KeepsActing = value;
            }
        }

        [Category("First Save")]
        [Description("True when a creature that succeeded at its save against the spell sees through it as soon as it examines it, without a check.")]
        [DefaultValue(false)]
        public bool AlwaysAfterSuccess
        {
            get
            {
                return _AlwaysAfterSuccess;
            }

            set
            {
                _AlwaysAfterSuccess = value;
            }
        }

        [Category("First Save")]
        [Description("True when a creature that critically failed its save against the spell needs a critical success.")]
        [DefaultValue(false)]
        public bool NeedsCriticalSuccess
        {
            get
            {
                return _NeedsCriticalSuccess;
            }

            set
            {
                _NeedsCriticalSuccess = value;
            }
        }

        [Category("First Save")]
        [Description("What a creature that critically failed its save against the spell subtracts from the check, as 4.")]
        [DefaultValue(0)]
        public int CriticalFailurePenalty
        {
            get
            {
                return _CriticalFailurePenalty;
            }

            set
            {
                _CriticalFailurePenalty = value;
            }
        }

        #endregion
    }
}
