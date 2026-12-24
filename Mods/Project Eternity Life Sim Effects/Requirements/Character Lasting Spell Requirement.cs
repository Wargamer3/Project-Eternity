using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while a spell or an action the character used still lasts, as its rage, whatever option it used it with or with one of them only. It can count only when the
    // character used it for free as it rolled initiative.
    public sealed class CharacterLastingSpellRequirement : LifeSimRequirement
    {
        private string _SpellPath = "";
        private string _Choice = "";
        private bool _UsedOnInitiative = false;

        public CharacterLastingSpellRequirement()
            : this(null)
        {
        }

        public CharacterLastingSpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Lasting Spell", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _Choice = BR.ReadString();
            _UsedOnInitiative = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_Choice);
            BW.Write(_UsedOnInitiative);
        }

        public override bool CanActivatePassive()
        {
            foreach (ActiveSpell OwnSpell in Params.BattleContext.Self.ActiveSpells.GetCastSpells())
            {
                if (string.Equals(OwnSpell.CastSpell.RelativePath, _SpellPath, StringComparison.OrdinalIgnoreCase)
                    && (_Choice.Length == 0 || SpellOptions.HasOption(OwnSpell.Choice, _Choice)) && (!_UsedOnInitiative || OwnSpell.SourceCastableSpell.UsedOnInitiative))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterLastingSpellRequirement NewRequirement = new CharacterLastingSpellRequirement(Params);
            NewRequirement._SpellPath = _SpellPath;
            NewRequirement._Choice = _Choice;
            NewRequirement._UsedOnInitiative = _UsedOnInitiative;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterLastingSpellRequirement CopyRequirement = (CharacterLastingSpellRequirement)Copy;
            _SpellPath = CopyRequirement._SpellPath;
            _Choice = CopyRequirement._Choice;
            _UsedOnInitiative = CopyRequirement._UsedOnInitiative;
        }

        #region Properties

        [Category("Spell")]
        [Description("Path of the spell or action under Life Sim/Spells, without the extension.")]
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

        [Category("Spell")]
        [Description("The option it was used with, one its Spell Cast Choices effect lists. Empty for any.")]
        [DefaultValue("")]
        public string Choice
        {
            get
            {
                return _Choice;
            }
            set
            {
                _Choice = value;
            }
        }

        [Category("Spell")]
        [Description("Counts only when the character used it for free as it rolled initiative.")]
        [DefaultValue(false)]
        public bool UsedOnInitiative
        {
            get
            {
                return _UsedOnInitiative;
            }
            set
            {
                _UsedOnInitiative = value;
            }
        }

        #endregion
    }
}
