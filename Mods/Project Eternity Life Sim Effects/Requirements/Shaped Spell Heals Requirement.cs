using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Shapes Spell moment, valid when the spell restores Hit Points to the creature it is cast at, or when that healing hurts the creature instead, as an undead, once Harms
    // is true.
    public sealed class ShapedSpellHealsRequirement : LifeSimRequirement
    {
        private bool _Harms = false;

        public ShapedSpellHealsRequirement()
            : this(null)
        {
        }

        public ShapedSpellHealsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Heals", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Harms = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Harms);
        }

        public override bool CanActivatePassive()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            bool HarmsTarget = SpellCastContext.Target != null && SpellCastContext.HealingHarm.Harms(SpellCastContext.Target, SpellCastContext.CastSpell.RelativePath);
            return SpellCastContext.ListHealing.Count > 0 && HarmsTarget == _Harms;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellHealsRequirement NewRequirement = new ShapedSpellHealsRequirement(Params);
            NewRequirement._Harms = _Harms;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShapedSpellHealsRequirement CopyRequirement = (ShapedSpellHealsRequirement)Copy;
            _Harms = CopyRequirement._Harms;
        }

        #region Properties

        [Category("Spell")]
        [Description("True for a healing that hurts the creature instead, as vitality does an undead.")]
        [DefaultValue(false)]
        public bool Harms
        {
            get
            {
                return _Harms;
            }

            set
            {
                _Harms = value;
            }
        }

        #endregion
    }
}
