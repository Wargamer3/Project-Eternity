using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of a Strike, valid when one of the actions has it deliver a spell of its user.
    public sealed class StrikeDeliversSpellRequirement : LifeSimRequirement
    {
        private string _ShapingPaths = "";

        public StrikeDeliversSpellRequirement()
            : this(null)
        {
        }

        public StrikeDeliversSpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Delivers Spell", Params)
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
            ActiveSpell DeliveredSpell = Params.BattleContext.Roll.MakingSpell;
            if (DeliveredSpell == null || DeliveredSpell.SourceCastableSpell.Opening.Spellshape == null || DeliveredSpell.CastSpell.IsAction())
            {
                return false;
            }

            CastableSpell ShapingAction = DeliveredSpell.SourceCastableSpell.Opening.Spellshape;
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
            StrikeDeliversSpellRequirement NewRequirement = new StrikeDeliversSpellRequirement(Params);
            NewRequirement._ShapingPaths = _ShapingPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeDeliversSpellRequirement CopyRequirement = (StrikeDeliversSpellRequirement)Copy;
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
