using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the spell that triggered the reaction reached an ally of its user, besides the user.
    public sealed class TriggeringSpellReachedAllyRequirement : LifeSimRequirement
    {
        private bool _MustSpare = true;

        public TriggeringSpellReachedAllyRequirement()
            : this(null)
        {
        }

        public TriggeringSpellReachedAllyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Triggering Spell Reached Ally", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MustSpare = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MustSpare);
        }

        public override bool CanActivatePassive()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            if (Trigger == null || Trigger.Spell == null)
            {
                return false;
            }

            TriggeringSpell OwnCast = Trigger.Spell;
            if (_MustSpare && OwnCast.CastSpell.Defense != Spell.Defenses.None)
            {
                return false;
            }

            return SpellSharedHitPointsFollowUp.GetReachedAllies(Params.BattleContext.Fight, OwnCast).Count > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            TriggeringSpellReachedAllyRequirement NewRequirement = new TriggeringSpellReachedAllyRequirement(Params);
            NewRequirement._MustSpare = _MustSpare;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TriggeringSpellReachedAllyRequirement CopyRequirement = (TriggeringSpellReachedAllyRequirement)Copy;
            _MustSpare = CopyRequirement._MustSpare;
        }

        #region Properties

        [Category("Spell")]
        [Description("True when the spell must not be one its targets save against.")]
        [DefaultValue(true)]
        public bool MustSpare
        {
            get
            {
                return _MustSpare;
            }

            set
            {
                _MustSpare = value;
            }
        }

        #endregion
    }
}
