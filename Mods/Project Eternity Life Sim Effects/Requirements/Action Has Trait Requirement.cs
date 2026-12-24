using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Uses An Action and Targeted By Hostile Action moments, valid when the action that starts has one of the traits, as an auditory action, or for any spell when the
    // rule covers those too.
    public sealed class ActionHasTraitRequirement : LifeSimRequirement
    {
        private string _Traits = string.Empty;
        private bool _OrSpell = false;
        private bool _Excluded = false;

        public ActionHasTraitRequirement()
            : this(null)
        {
        }

        public ActionHasTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Action Has Trait", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Traits = BR.ReadString();
            _OrSpell = BR.ReadBoolean();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Traits);
            BW.Write(_OrSpell);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            bool HasOne = _OrSpell && Params.BattleContext.TriggeringAction.Kind == CreatureAction.Kinds.Spell;
            foreach (string TraitRule in _Traits.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.BattleContext.TriggeringAction.FollowsTraitRule(TraitRule))
                {
                    HasOne = true;
                }
            }

            return HasOne != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            ActionHasTraitRequirement NewRequirement = new ActionHasTraitRequirement(Params);

            NewRequirement._Traits = _Traits;
            NewRequirement._OrSpell = _OrSpell;
            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ActionHasTraitRequirement CopyRequirement = (ActionHasTraitRequirement)Copy;

            _Traits = CopyRequirement._Traits;
            _OrSpell = CopyRequirement._OrSpell;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Action")]
        [Description("Traits separated by |, by name, as Auditory: one is enough. With a minus sign before it, a spell without that trait: Auditory|-Subtle for an auditory action or a spell that isn't subtle.")]
        [DefaultValue("")]
        public string Traits
        {
            get
            {
                return _Traits;
            }
            set
            {
                _Traits = value;
            }
        }

        [Category("Action")]
        [Description("Any spell counts too, whatever its traits, as for an auditory action or Casting a Spell.")]
        [DefaultValue(false)]
        public bool OrSpell
        {
            get
            {
                return _OrSpell;
            }
            set
            {
                _OrSpell = value;
            }
        }

        [Category("Action")]
        [Description("Valid when the action has none of them instead.")]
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
