using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the spell or the action being used is none of these, as what a character can't do while something else guides it.
    public sealed class SpellCastIsOtherRequirement : LifeSimRequirement
    {
        private string _SpellPaths = "";

        public SpellCastIsOtherRequirement()
            : this(null)
        {
        }

        public SpellCastIsOtherRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Cast Is Other", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPaths = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPaths);
        }

        public override bool CanActivatePassive()
        {
            foreach (string SpellPath in _SpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(SpellPath, Params.SpellCastContext.CastSpell.RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellCastIsOtherRequirement NewRequirement = new SpellCastIsOtherRequirement(Params);
            NewRequirement._SpellPaths = _SpellPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellCastIsOtherRequirement CopyRequirement = (SpellCastIsOtherRequirement)Copy;
            _SpellPaths = CopyRequirement._SpellPaths;
        }

        #region Properties

        [Category("Spell")]
        [Description("The paths of the spells and actions, separated by |.")]
        [DefaultValue("")]
        public string SpellPaths
        {
            get
            {
                return _SpellPaths;
            }

            set
            {
                _SpellPaths = value;
            }
        }

        #endregion
    }
}
