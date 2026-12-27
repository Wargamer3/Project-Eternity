using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the creature the trigger threatens stands in a zone of the spell, as an ally beside a tree that shelters it.
    public sealed class ThreatenedCreatureInSpellZoneRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public ThreatenedCreatureInSpellZoneRequirement()
            : this(null)
        {
        }

        public ThreatenedCreatureInSpellZoneRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Threatened Creature In Spell Zone", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter ThreatenedCreature = Params.BattleContext.ThreatenedCreature;
            if (ThreatenedCreature == null)
            {
                return false;
            }

            foreach (SpellZone LastingZone in Params.SpellCastContext.LastingSpell.ListZone)
            {
                if (LastingZone.Contains(Params.BattleContext.Fight, ThreatenedCreature))
                {
                    return !_Excluded;
                }
            }

            return _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            ThreatenedCreatureInSpellZoneRequirement NewRequirement = new ThreatenedCreatureInSpellZoneRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ThreatenedCreatureInSpellZoneRequirement CopyRequirement = (ThreatenedCreatureInSpellZoneRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Spell")]
        [Description("True for a creature outside the zones instead.")]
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
