using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of the reactions to an attack, valid when its target is off-guard to it, or when it is not.
    public sealed class TargetedAttackOffGuardRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public TargetedAttackOffGuardRequirement()
            : this(null)
        {
        }

        public TargetedAttackOffGuardRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Targeted Attack Off-Guard", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            bool IsOffGuard = BattleContext.Roll.OffGuard;
            if (!Params.TargetedAttackContext.IsStrike)
            {
                IsOffGuard = BattleContext.Roll.SpellOutcome.TargetIsOffGuard
                    || BattleContext.Fight.TargetOffGuard(Trigger.TriggeringCreature, Trigger.ListThreatenedCreature[0], Params.TargetedAttackContext.IsRanged);
            }

            return IsOffGuard != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            TargetedAttackOffGuardRequirement NewRequirement = new TargetedAttackOffGuardRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TargetedAttackOffGuardRequirement CopyRequirement = (TargetedAttackOffGuardRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Attack")]
        [Description("Valid when the target is not off-guard to the attack instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
