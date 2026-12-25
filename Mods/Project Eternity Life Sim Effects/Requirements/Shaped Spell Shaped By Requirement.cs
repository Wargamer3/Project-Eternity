using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Shapes Spell moment, valid when one of the actions shapes the spell.
    public sealed class ShapedSpellShapedByRequirement : LifeSimRequirement
    {
        private string _ShapingPaths = "";

        public ShapedSpellShapedByRequirement()
            : this(null)
        {
        }

        public ShapedSpellShapedByRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Shaped By", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ShapingPaths = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ShapingPaths);
        }

        public override bool CanActivatePassive()
        {
            CastableSpell ShapingAction = Params.SpellCastContext.LastingSpell.SourceCastableSpell.Opening.Spellshape;
            if (ShapingAction == null)
            {
                return false;
            }

            foreach (string ShapingPath in _ShapingPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(ShapingPath, ShapingAction.CastSpell.RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return _ShapingPaths.Length == 0;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellShapedByRequirement NewRequirement = new ShapedSpellShapedByRequirement(Params);
            NewRequirement._ShapingPaths = _ShapingPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShapedSpellShapedByRequirement CopyRequirement = (ShapedSpellShapedByRequirement)Copy;
            _ShapingPaths = CopyRequirement._ShapingPaths;
        }

        #region Properties

        [Category("Shape")]
        [Description("Paths of the actions under Life Sim/Spells, without the extension, separated by |. Empty for any action that shapes a spell.")]
        [DefaultValue("")]
        public string ShapingPaths
        {
            get
            {
                return _ShapingPaths;
            }

            set
            {
                _ShapingPaths = value;
            }
        }

        #endregion
    }
}
