using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when a spell or an action the character cast lasts on the opponent, as the care it gives a poisoned creature.
    public sealed class OpponentUnderOwnSpellRequirement : LifeSimRequirement
    {
        private string _SpellPath = "";
        private bool _Excluded = false;

        public OpponentUnderOwnSpellRequirement()
            : this(null)
        {
        }

        public OpponentUnderOwnSpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Under Own Spell", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            foreach (ActiveSpell OwnSpell in Params.BattleContext.Self.ActiveSpells.GetCastSpells())
            {
                if (string.Equals(OwnSpell.CastSpell.RelativePath, _SpellPath, StringComparison.OrdinalIgnoreCase) && OwnSpell.ListAffected.Contains(Params.BattleContext.Opponent))
                {
                    return !_Excluded;
                }
            }

            return _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentUnderOwnSpellRequirement NewRequirement = new OpponentUnderOwnSpellRequirement(Params);
            NewRequirement._SpellPath = _SpellPath;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentUnderOwnSpellRequirement CopyRequirement = (OpponentUnderOwnSpellRequirement)Copy;
            _SpellPath = CopyRequirement._SpellPath;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("Path of the spell or the action under Life Sim/Spells, without the extension.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }

            set
            {
                _SpellPath = value;
            }
        }

        [Category("Opponent")]
        [Description("Valid when it doesn't instead.")]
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
