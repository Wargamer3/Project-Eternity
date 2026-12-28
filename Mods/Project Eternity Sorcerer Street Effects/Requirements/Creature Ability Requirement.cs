using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// One of the creatures has an ability.
    /// </summary>
    public sealed class CreatureAbilityRequirement : SorcererStreetRequirement
    {
        public enum Targets { Self, Opponent }

        public enum RequiredAbilities { Penetrate, ScrollCriticalHit, Vigorous, Support }

        private Targets _Target = Targets.Opponent;
        private RequiredAbilities _RequiredAbility;

        public CreatureAbilityRequirement()
            : this(null)
        {
        }

        public CreatureAbilityRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Creature Ability", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _RequiredAbility = (RequiredAbilities)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_RequiredAbility);
        }

        public override bool CanActivatePassive()
        {
            BattleCreatureInfo TargetCreature = Params.GlobalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                TargetCreature = Params.GlobalContext.OpponentCreature;
            }

            CardAbilities TargetAbilities = TargetCreature.Creature.GetCurrentAbilities(Params.GlobalContext.EffectActivationPhase);
            switch (_RequiredAbility)
            {
                case RequiredAbilities.Penetrate:
                    return TargetAbilities.ArrayPenetrateAffinity != null;

                case RequiredAbilities.ScrollCriticalHit:
                    return TargetAbilities.ScrollCriticalHit;

                case RequiredAbilities.Vigorous:
                    return TargetAbilities.Vigorous;

                default:
                    return TargetAbilities.SupportCreature || TargetAbilities.ListSupportElement.Count > 0;
            }
        }

        public override BaseSkillRequirement Copy()
        {
            CreatureAbilityRequirement NewRequirement = new CreatureAbilityRequirement(Params);
            NewRequirement.CopyMembers(this);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CreatureAbilityRequirement Source = (CreatureAbilityRequirement)Copy;
            _Target = Source._Target;
            _RequiredAbility = Source._RequiredAbility;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The creature that must have the ability.")]
        [DefaultValue(Targets.Opponent)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [Category("Requirement")]
        [Description("The ability that the creature must have.")]
        [DefaultValue(RequiredAbilities.Penetrate)]
        public RequiredAbilities RequiredAbility
        {
            get
            {
                return _RequiredAbility;
            }
            set
            {
                _RequiredAbility = value;
            }
        }

        #endregion
    }
}
