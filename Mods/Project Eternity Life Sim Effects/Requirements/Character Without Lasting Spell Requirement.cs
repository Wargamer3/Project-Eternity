using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while no spell or action of that path the character used still lasts, as what it does a second time only once the first ended, or while none it used with one of
    // its options does.
    public sealed class CharacterWithoutLastingSpellRequirement : LifeSimRequirement
    {
        private string _SpellPath = "";
        private string _Choice = "";

        public CharacterWithoutLastingSpellRequirement()
            : this(null)
        {
        }

        public CharacterWithoutLastingSpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Without Lasting Spell", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _Choice = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_Choice);
        }

        public override bool CanActivatePassive()
        {
            foreach (ActiveSpell LastingSpell in Params.BattleContext.Self.ActiveSpells.GetLastingCasts(_SpellPath))
            {
                if (_Choice.Length == 0 || SpellOptions.HasOption(LastingSpell.Choice, _Choice))
                {
                    return false;
                }
            }

            return true;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterWithoutLastingSpellRequirement NewRequirement = new CharacterWithoutLastingSpellRequirement(Params);
            NewRequirement._SpellPath = _SpellPath;
            NewRequirement._Choice = _Choice;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterWithoutLastingSpellRequirement CopyRequirement = (CharacterWithoutLastingSpellRequirement)Copy;
            _SpellPath = CopyRequirement._SpellPath;
            _Choice = CopyRequirement._Choice;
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
        [Description("The option that must not be the one in use, as the options of the spell name it. Empty for any use.")]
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

        #endregion
    }
}
