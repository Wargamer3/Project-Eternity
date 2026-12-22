using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of a hurt or a death, valid when what kills the creature, or would kill it, is one of the causes: its dying condition, massive damage, 0 Hit
    // Points for a creature of the bestiary, or a killing effect such as a death effect. Excluded turns it around, as for a hurt that doesn't kill outright.
    public sealed class DeathCauseRequirement : LifeSimRequirement
    {
        private string _Causes = "KillingEffect";
        private bool _Excluded = false;

        public DeathCauseRequirement()
            : this(null)
        {
        }

        public DeathCauseRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Death Cause", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Causes = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Causes);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            CreatureDeath.DeathCauses Cause;
            if (Trigger.Death != null)
            {
                Cause = Trigger.Death.Cause;
            }
            else
            {
                Cause = LifeSimCombatOperations.GetDeathCause(Trigger.Hurt);
            }

            bool IsListed = false;
            foreach (string ListedCause in _Causes.Split('|'))
            {
                if (string.Equals(ListedCause.Trim(), Cause.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    IsListed = true;
                }
            }

            return IsListed != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            DeathCauseRequirement NewRequirement = new DeathCauseRequirement(Params);

            NewRequirement._Causes = _Causes;
            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            DeathCauseRequirement CopyRequirement = (DeathCauseRequirement)Copy;

            _Causes = CopyRequirement._Causes;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Death")]
        [Description("The causes, separated by |: Dying, MassiveDamage, ZeroHitPoints, KillingEffect. A hurt that kills nothing has the cause None.")]
        [DefaultValue("KillingEffect")]
        public string Causes
        {
            get
            {
                return _Causes;
            }
            set
            {
                _Causes = value;
            }
        }

        [Category("Death")]
        [Description("True when the cause must be none of those listed.")]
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
