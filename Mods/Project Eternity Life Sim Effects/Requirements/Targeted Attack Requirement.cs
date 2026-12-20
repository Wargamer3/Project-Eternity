using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the attack the character is the target of, at the moments of a targeted attack, is of the kind and range asked: a melee Strike, a ranged attack.
    public sealed class TargetedAttackRequirement : LifeSimRequirement
    {
        public enum AttackKinds : byte { Any, Strike, Spell }

        public enum AttackRanges : byte { Any, Melee, Ranged }

        private AttackKinds _AttackKind = AttackKinds.Any;
        private AttackRanges _AttackRange = AttackRanges.Any;

        public TargetedAttackRequirement()
            : this(null)
        {
        }

        public TargetedAttackRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Targeted Attack", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackKind = (AttackKinds)BR.ReadByte();
            _AttackRange = (AttackRanges)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_AttackKind);
            BW.Write((byte)_AttackRange);
        }

        public override bool CanActivatePassive()
        {
            LifeSimTargetedAttackContext TargetedAttackContext = Params.TargetedAttackContext;
            if ((_AttackKind == AttackKinds.Strike && !TargetedAttackContext.IsStrike) || (_AttackKind == AttackKinds.Spell && TargetedAttackContext.IsStrike))
            {
                return false;
            }

            if ((_AttackRange == AttackRanges.Melee && TargetedAttackContext.IsRanged) || (_AttackRange == AttackRanges.Ranged && !TargetedAttackContext.IsRanged))
            {
                return false;
            }

            return true;
        }

        public override BaseSkillRequirement Copy()
        {
            TargetedAttackRequirement NewRequirement = new TargetedAttackRequirement(Params);

            NewRequirement._AttackKind = _AttackKind;
            NewRequirement._AttackRange = _AttackRange;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TargetedAttackRequirement CopyRequirement = (TargetedAttackRequirement)Copy;

            _AttackKind = CopyRequirement._AttackKind;
            _AttackRange = CopyRequirement._AttackRange;
        }

        #region Properties

        [Category("Attack")]
        [Description("The kind of attack: any, a Strike, or a spell attack.")]
        [DefaultValue(AttackKinds.Any)]
        public AttackKinds AttackKind
        {
            get
            {
                return _AttackKind;
            }
            set
            {
                _AttackKind = value;
            }
        }

        [Category("Attack")]
        [Description("The range of the attack: any, a melee attack, or a ranged attack. A spell attack of touch range is a melee attack.")]
        [DefaultValue(AttackRanges.Any)]
        public AttackRanges AttackRange
        {
            get
            {
                return _AttackRange;
            }
            set
            {
                _AttackRange = value;
            }
        }

        #endregion
    }
}
