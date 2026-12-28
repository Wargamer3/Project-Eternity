using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The zone added last changes the ranged attacks that pass through it: a circumstance penalty to their attack rolls, as in a storm, or the distance they count, as
    // through a lens. Added at the Spell Cast moment after the zone.
    public sealed class SpellZoneShotsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Shots";

        private int _AttackPenalty = 0;
        private bool _HindersOnlyWeapons = false;
        private int _AllyRangeFeet = 0;
        private int _FoeRangeFeet = 0;
        private int _RangeFeetPerHeighten = 0;

        public SpellZoneShotsEffect()
            : base(Name, false)
        {
        }

        public SpellZoneShotsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackPenalty = BR.ReadInt32();
            _HindersOnlyWeapons = BR.ReadBoolean();
            _AllyRangeFeet = BR.ReadInt32();
            _FoeRangeFeet = BR.ReadInt32();
            _RangeFeetPerHeighten = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AttackPenalty);
            BW.Write(_HindersOnlyWeapons);
            BW.Write(_AllyRangeFeet);
            BW.Write(_FoeRangeFeet);
            BW.Write(_RangeFeetPerHeighten);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            if (LastingSpell.ListZone.Count > 0)
            {
                int AddedFeet = _RangeFeetPerHeighten * SpellCastContext.HeightenSteps;
                LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].Shots = new SpellZoneShots(_AttackPenalty, _HindersOnlyWeapons, _AllyRangeFeet + AddedFeet, _FoeRangeFeet + AddedFeet);
            }

            return "Zone shots";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneShotsEffect NewEffect = new SpellZoneShotsEffect(Params);
            NewEffect._AttackPenalty = _AttackPenalty;
            NewEffect._HindersOnlyWeapons = _HindersOnlyWeapons;
            NewEffect._AllyRangeFeet = _AllyRangeFeet;
            NewEffect._FoeRangeFeet = _FoeRangeFeet;
            NewEffect._RangeFeetPerHeighten = _RangeFeetPerHeighten;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneShotsEffect CopyEffect = (SpellZoneShotsEffect)Copy;
            _AttackPenalty = CopyEffect._AttackPenalty;
            _HindersOnlyWeapons = CopyEffect._HindersOnlyWeapons;
            _AllyRangeFeet = CopyEffect._AllyRangeFeet;
            _FoeRangeFeet = CopyEffect._FoeRangeFeet;
            _RangeFeetPerHeighten = CopyEffect._RangeFeetPerHeighten;
        }

        #region Properties

        [Category("Attack")]
        [Description("The circumstance penalty to the ranged attack rolls.")]
        [DefaultValue(0)]
        public int AttackPenalty
        {
            get
            {
                return _AttackPenalty;
            }

            set
            {
                _AttackPenalty = value;
            }
        }

        [Category("Attack")]
        [Description("True when the penalty is only for the attacks made with a weapon, not for those of spells.")]
        [DefaultValue(false)]
        public bool HindersOnlyWeapons
        {
            get
            {
                return _HindersOnlyWeapons;
            }

            set
            {
                _HindersOnlyWeapons = value;
            }
        }

        [Category("Range")]
        [Description("How many feet closer the target counts for the user of the spell and its allies.")]
        [DefaultValue(0)]
        public int AllyRangeFeet
        {
            get
            {
                return _AllyRangeFeet;
            }

            set
            {
                _AllyRangeFeet = value;
            }
        }

        [Category("Range")]
        [Description("How many feet farther the target counts for the enemies of its user out of the zone.")]
        [DefaultValue(0)]
        public int FoeRangeFeet
        {
            get
            {
                return _FoeRangeFeet;
            }

            set
            {
                _FoeRangeFeet = value;
            }
        }

        [Category("Range")]
        [Description("How many feet both gain for each step the spell is heightened.")]
        [DefaultValue(0)]
        public int RangeFeetPerHeighten
        {
            get
            {
                return _RangeFeetPerHeighten;
            }

            set
            {
                _RangeFeetPerHeighten = value;
            }
        }

        #endregion
    }
}
