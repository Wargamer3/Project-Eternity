using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // For a reaction spell, valid when the spell that triggered it is cast in one of the traditions, as an arcane spell, or in the tradition the reaction spell is cast in.
    public sealed class TriggeringSpellTraditionRequirement : LifeSimRequirement
    {
        private string _Traditions = "Arcane";
        private bool _SameAsReaction = false;

        public TriggeringSpellTraditionRequirement()
            : this(null)
        {
        }

        public TriggeringSpellTraditionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Triggering Spell Tradition", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Traditions = BR.ReadString();
            _SameAsReaction = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Traditions);
            BW.Write(_SameAsReaction);
        }

        public override bool CanActivatePassive()
        {
            string TriggeringTradition = Params.SpellCastContext.Trigger.Spell.Tradition;
            if (TriggeringTradition.Length == 0)
            {
                return false;
            }

            if (_SameAsReaction)
            {
                PlayerCharacter Reactor = Params.BattleContext.Self;
                string SourceName = Params.SpellCastContext.SourceName;
                return Reactor.Combat.HasSpellcastingSource(SourceName) && string.Equals(Reactor.Combat.GetSpellcastingSource(SourceName).Tradition, TriggeringTradition,
                    StringComparison.OrdinalIgnoreCase);
            }

            foreach (string ListedTradition in _Traditions.Split('|'))
            {
                if (string.Equals(ListedTradition.Trim(), TriggeringTradition, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            TriggeringSpellTraditionRequirement NewRequirement = new TriggeringSpellTraditionRequirement(Params);

            NewRequirement._Traditions = _Traditions;
            NewRequirement._SameAsReaction = _SameAsReaction;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TriggeringSpellTraditionRequirement CopyRequirement = (TriggeringSpellTraditionRequirement)Copy;

            _Traditions = CopyRequirement._Traditions;
            _SameAsReaction = CopyRequirement._SameAsReaction;
        }

        #region Properties

        [Category("Spell")]
        [Description("The traditions, separated by |, such as Arcane. Ignored when SameAsReaction.")]
        [DefaultValue("Arcane")]
        public string Traditions
        {
            get
            {
                return _Traditions;
            }
            set
            {
                _Traditions = value;
            }
        }

        [Category("Spell")]
        [Description("True when the triggering spell must be cast in the tradition the reaction spell is cast in.")]
        [DefaultValue(false)]
        public bool SameAsReaction
        {
            get
            {
                return _SameAsReaction;
            }
            set
            {
                _SameAsReaction = value;
            }
        }

        #endregion
    }
}
