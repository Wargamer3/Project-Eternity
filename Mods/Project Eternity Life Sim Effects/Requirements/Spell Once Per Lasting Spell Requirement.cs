using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Spell Cast Check moment, valid while another spell or action the character used still lasts and it has not cast this one since, as what it does once each rage.
    public sealed class SpellOncePerLastingSpellRequirement : LifeSimRequirement
    {
        private string _SpellPath = "";

        public SpellOncePerLastingSpellRequirement()
            : this(null)
        {
        }

        public SpellOncePerLastingSpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Once Per Lasting Spell", Params)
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
            string CastPath = Params.SpellCastContext.CastSpell.RelativePath;
            foreach (ActiveSpell OwnSpell in Params.BattleContext.Self.ActiveSpells.GetCastSpells())
            {
                if (string.Equals(OwnSpell.CastSpell.RelativePath, _SpellPath, StringComparison.OrdinalIgnoreCase) && !OwnSpell.ListUserCastPath.Contains(CastPath))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellOncePerLastingSpellRequirement NewRequirement = new SpellOncePerLastingSpellRequirement(Params);
            NewRequirement._SpellPath = _SpellPath;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellOncePerLastingSpellRequirement CopyRequirement = (SpellOncePerLastingSpellRequirement)Copy;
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
