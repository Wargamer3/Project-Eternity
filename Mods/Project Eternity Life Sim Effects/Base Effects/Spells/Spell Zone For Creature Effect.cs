using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The zones of the spell become something else for the creature the moment acts on, on a result of its save or of the attack against it: difficult terrain only for those
    // that failed, ground a creature ignores until the end of its turn, or squares it clears as it breaks through.
    public sealed class SpellZoneForCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone For Creature";

        private string _When = "";
        private int _StrideCost = -1;
        private bool _StrideCostEndsWithTurn = false;
        private bool _SparesUntilTurnEnd = false;
        private bool _LetsGoThisTurn = false;
        private bool _ClearsSquaresWithSkill = false;

        public SpellZoneForCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellZoneForCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _StrideCost = BR.ReadInt32();
            _StrideCostEndsWithTurn = BR.ReadBoolean();
            _SparesUntilTurnEnd = BR.ReadBoolean();
            _LetsGoThisTurn = BR.ReadBoolean();
            _ClearsSquaresWithSkill = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_StrideCost);
            BW.Write(_StrideCostEndsWithTurn);
            BW.Write(_SparesUntilTurnEnd);
            BW.Write(_LetsGoThisTurn);
            BW.Write(_ClearsSquaresWithSkill);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListZoneChange.Add(new SpellZoneCreatureChange(_When, _StrideCost, _StrideCostEndsWithTurn, _SparesUntilTurnEnd, _LetsGoThisTurn,
                _ClearsSquaresWithSkill));
            return "Zone for the creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneForCreatureEffect NewEffect = new SpellZoneForCreatureEffect(Params);

            NewEffect._When = _When;
            NewEffect._StrideCost = _StrideCost;
            NewEffect._StrideCostEndsWithTurn = _StrideCostEndsWithTurn;
            NewEffect._SparesUntilTurnEnd = _SparesUntilTurnEnd;
            NewEffect._LetsGoThisTurn = _LetsGoThisTurn;
            NewEffect._ClearsSquaresWithSkill = _ClearsSquaresWithSkill;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneForCreatureEffect CopyEffect = (SpellZoneForCreatureEffect)Copy;

            _When = CopyEffect._When;
            _StrideCost = CopyEffect._StrideCost;
            _StrideCostEndsWithTurn = CopyEffect._StrideCostEndsWithTurn;
            _SparesUntilTurnEnd = CopyEffect._SparesUntilTurnEnd;
            _LetsGoThisTurn = CopyEffect._LetsGoThisTurn;
            _ClearsSquaresWithSkill = CopyEffect._ClearsSquaresWithSkill;
        }

        #region Properties

        [Category("Zone")]
        [Description("The result that changes the zones for the creature, as Failure or Success|CriticalSuccess. Empty for every result.")]
        [DefaultValue("")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Zone")]
        [Description("The extra feet the creature spends for each foot it moves in the zones: 1 for difficult terrain, 2 for greater difficult terrain. -1 changes nothing.")]
        [DefaultValue(-1)]
        public int StrideCost
        {
            get
            {
                return _StrideCost;
            }
            set
            {
                _StrideCost = value;
            }
        }

        [Category("Zone")]
        [Description("The cost lasts until the end of the creature's turn instead of as long as the spell.")]
        [DefaultValue(false)]
        public bool StrideCostEndsWithTurn
        {
            get
            {
                return _StrideCostEndsWithTurn;
            }
            set
            {
                _StrideCostEndsWithTurn = value;
            }
        }

        [Category("Zone")]
        [Description("The creature doesn't get what the spell gives in its zones, such as a penalty, until the end of its turn.")]
        [DefaultValue(false)]
        public bool SparesUntilTurnEnd
        {
            get
            {
                return _SparesUntilTurnEnd;
            }
            set
            {
                _SparesUntilTurnEnd = value;
            }
        }

        [Category("Zone")]
        [Description("The zones don't act on the creature again this turn.")]
        [DefaultValue(false)]
        public bool LetsGoThisTurn
        {
            get
            {
                return _LetsGoThisTurn;
            }
            set
            {
                _LetsGoThisTurn = value;
            }
        }

        [Category("Zone")]
        [Description("A creature that used the skill that can replace the save clears the squares it leaves during its move action, as one that tears through a web.")]
        [DefaultValue(false)]
        public bool ClearsSquaresWithSkill
        {
            get
            {
                return _ClearsSquaresWithSkill;
            }
            set
            {
                _ClearsSquaresWithSkill = value;
            }
        }

        #endregion
    }
}
