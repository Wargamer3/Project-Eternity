using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when a spell or an action of the character that still lasts was used this turn, as a rage it just entered. One used as it rolled initiative counts until the end
    // of its first turn.
    public sealed class LastingSpellUsedThisTurnRequirement : LifeSimRequirement
    {
        private string _SpellPath = "";

        public LastingSpellUsedThisTurnRequirement()
            : this(null)
        {
        }

        public LastingSpellUsedThisTurnRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Lasting Spell Used This Turn", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
        }

        public override bool CanActivatePassive()
        {
            foreach (ActiveSpell OwnSpell in Params.BattleContext.Self.ActiveSpells.GetCastSpells())
            {
                if (OwnSpell.SustainedThisTurn && string.Equals(OwnSpell.CastSpell.RelativePath, _SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            LastingSpellUsedThisTurnRequirement NewRequirement = new LastingSpellUsedThisTurnRequirement(Params);
            NewRequirement._SpellPath = _SpellPath;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            LastingSpellUsedThisTurnRequirement CopyRequirement = (LastingSpellUsedThisTurnRequirement)Copy;
            _SpellPath = CopyRequirement._SpellPath;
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

        #endregion
    }
}
