using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent stands in a zone of the spell that acts on it, as a pattern whose victim can recover only once it is out of it.
    public sealed class OpponentInSpellZoneRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentInSpellZoneRequirement()
            : this(null)
        {
        }

        public OpponentInSpellZoneRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent In Spell Zone", Params)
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
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            if (Opponent == null)
            {
                return false;
            }

            foreach (SpellZone LastingZone in Params.SpellCastContext.LastingSpell.ListZone)
            {
                if (LastingZone.Contains(Params.BattleContext.Fight, Opponent))
                {
                    return !_Excluded;
                }
            }

            return _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentInSpellZoneRequirement NewRequirement = new OpponentInSpellZoneRequirement(Params);

            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentInSpellZoneRequirement CopyRequirement = (OpponentInSpellZoneRequirement)Copy;

            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True when the opponent must stand out of every zone of the spell.")]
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
