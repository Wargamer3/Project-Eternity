using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the spell or the action being used is one of these. A trait that changes an action names it with this, as an instinct its rage.
    public sealed class SpellCastIsRequirement : LifeSimRequirement
    {
        private string _SpellPaths = "";

        public SpellCastIsRequirement()
            : this(null)
        {
        }

        public SpellCastIsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Cast Is", Params)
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
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellCastIsRequirement NewRequirement = new SpellCastIsRequirement(Params);
            NewRequirement._SpellPaths = _SpellPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellCastIsRequirement CopyRequirement = (SpellCastIsRequirement)Copy;
            _SpellPaths = CopyRequirement._SpellPaths;
        }

        #region Properties

        [Category("Spell")]
        [Description("Paths of the spells and actions under Life Sim/Spells, without the extension, separated by |.")]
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
