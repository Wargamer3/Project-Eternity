using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent stands in the zone of the spell that gives the spell user the action it uses, as the briars that impale whoever is among them.
    public sealed class OpponentInGrantingSpellZoneRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentInGrantingSpellZoneRequirement()
            : this(null)
        {
        }

        public OpponentInGrantingSpellZoneRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent In Granting Spell Zone", Params)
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
            ActiveSpell GrantingSpell = Params.SpellCastContext.GrantingSpell;
            if (Params.BattleContext.Opponent == null || GrantingSpell == null || GrantingSpell.ListZone.Count == 0)
            {
                return false;
            }

            return GrantingSpell.ListZone[0].Contains(Params.BattleContext.Fight, Params.BattleContext.Opponent) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentInGrantingSpellZoneRequirement NewRequirement = new OpponentInGrantingSpellZoneRequirement(Params);

            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentInGrantingSpellZoneRequirement CopyRequirement = (OpponentInGrantingSpellZoneRequirement)Copy;

            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True when the opponent must stand out of the zone.")]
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
