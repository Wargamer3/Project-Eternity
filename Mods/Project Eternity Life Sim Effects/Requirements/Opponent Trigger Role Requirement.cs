using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Spell Target Check moment of a reaction spell, valid when the creature checked has the place asked in what triggered the spell: the triggering creature,
    // as an attacker that saves against it, one the triggering attack targets or the triggering effect would damage, as an ally a cloak protects, or neither,
    // as the creature a transposition swaps in. For a gained condition, it can be the creature it comes from.
    public sealed class OpponentTriggerRoleRequirement : LifeSimRequirement
    {
        public enum TriggerRoles : byte { Other, TriggeringCreature, ThreatenedCreature, ConditionSource, HurtSource }

        private TriggerRoles _TriggerRole = TriggerRoles.TriggeringCreature;

        public OpponentTriggerRoleRequirement()
            : this(null)
        {
        }

        public OpponentTriggerRoleRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Trigger Role", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TriggerRole = (TriggerRoles)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_TriggerRole);
        }

        public override bool CanActivatePassive()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            switch (_TriggerRole)
            {
                case TriggerRoles.TriggeringCreature:
                    return Opponent == Trigger.TriggeringCreature;

                case TriggerRoles.ThreatenedCreature:
                    return Trigger.ListThreatenedCreature.Contains(Opponent);

                case TriggerRoles.ConditionSource:
                    return Opponent == Trigger.GainedCondition.OriginCreature;

                case TriggerRoles.HurtSource:
                    return Trigger.Hurt != null && Opponent == Trigger.Hurt.Source;

                default:
                    return Opponent != Trigger.TriggeringCreature && !Trigger.ListThreatenedCreature.Contains(Opponent);
            }
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentTriggerRoleRequirement NewRequirement = new OpponentTriggerRoleRequirement(Params);

            NewRequirement._TriggerRole = _TriggerRole;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentTriggerRoleRequirement CopyRequirement = (OpponentTriggerRoleRequirement)Copy;

            _TriggerRole = CopyRequirement._TriggerRole;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The place the creature checked must have in what triggered the reaction spell: the triggering creature, a creature the triggering attack targets "
            + "or the triggering effect would damage, the creature the gained condition comes from, or another creature.")]
        [DefaultValue(TriggerRoles.TriggeringCreature)]
        public TriggerRoles TriggerRole
        {
            get
            {
                return _TriggerRole;
            }
            set
            {
                _TriggerRole = value;
            }
        }

        #endregion
    }
}
