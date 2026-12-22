using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last zone added to the spell, placed on the field, is made of 5-foot squares cleared one by one: with an Interact action, by damage, or once a creature moves into
    // them. Its skills act at the Spell Zone Square Enter moment for each square a creature moves into. Added after the Spell Zone effect.
    public sealed class SpellZoneSquaresEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Squares";

        private bool _ClearedByInteract = false;
        private bool _ClearedOnceEntered = false;
        private bool _OnGroundOnly = false;
        private int _ArmorClass = 5;
        private string _ClearingDamage = "";

        public SpellZoneSquaresEffect()
            : base(Name, false)
        {
        }

        public SpellZoneSquaresEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ClearedByInteract = BR.ReadBoolean();
            _ClearedOnceEntered = BR.ReadBoolean();
            _OnGroundOnly = BR.ReadBoolean();
            _ArmorClass = BR.ReadInt32();
            _ClearingDamage = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ClearedByInteract);
            BW.Write(_ClearedOnceEntered);
            BW.Write(_OnGroundOnly);
            BW.Write(_ArmorClass);
            BW.Write(_ClearingDamage);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (LastingSpell.ListZone.Count > 0)
            {
                SpellZone SquaredZone = LastingSpell.ListZone[LastingSpell.ListZone.Count - 1];
                if (SquaredZone.IsPlaced())
                {
                    SpellZoneSquareRules Rules = new SpellZoneSquareRules(_ClearedByInteract, _ClearedOnceEntered, _OnGroundOnly, _ArmorClass, _ClearingDamage);
                    SquaredZone.Squares = new SpellZoneSquares(Rules, SquaredZone.GetPlacedArea());
                }
            }

            return "Zone squares";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneSquaresEffect NewEffect = new SpellZoneSquaresEffect(Params);

            NewEffect._ClearedByInteract = _ClearedByInteract;
            NewEffect._ClearedOnceEntered = _ClearedOnceEntered;
            NewEffect._OnGroundOnly = _OnGroundOnly;
            NewEffect._ArmorClass = _ArmorClass;
            NewEffect._ClearingDamage = _ClearingDamage;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneSquaresEffect CopyEffect = (SpellZoneSquaresEffect)Copy;

            _ClearedByInteract = CopyEffect._ClearedByInteract;
            _ClearedOnceEntered = CopyEffect._ClearedOnceEntered;
            _OnGroundOnly = CopyEffect._OnGroundOnly;
            _ArmorClass = CopyEffect._ArmorClass;
            _ClearingDamage = CopyEffect._ClearingDamage;
        }

        #region Properties

        [Category("Squares")]
        [Description("A creature can use an Interact action to clear a square adjacent to it, as loose rocks.")]
        [DefaultValue(false)]
        public bool ClearedByInteract
        {
            get
            {
                return _ClearedByInteract;
            }
            set
            {
                _ClearedByInteract = value;
            }
        }

        [Category("Squares")]
        [Description("A square is cleared once a creature the spell affects moves into it, as dust that explodes.")]
        [DefaultValue(false)]
        public bool ClearedOnceEntered
        {
            get
            {
                return _ClearedOnceEntered;
            }
            set
            {
                _ClearedOnceEntered = value;
            }
        }

        [Category("Squares")]
        [Description("Only a creature moving on the ground moves into the squares, as a layer of flames.")]
        [DefaultValue(false)]
        public bool OnGroundOnly
        {
            get
            {
                return _OnGroundOnly;
            }
            set
            {
                _OnGroundOnly = value;
            }
        }

        [Category("Squares")]
        [Description("The AC of a square against an attack that deals clearing damage.")]
        [DefaultValue(5)]
        public int ArmorClass
        {
            get
            {
                return _ArmorClass;
            }
            set
            {
                _ArmorClass = value;
            }
        }

        [Category("Squares")]
        [Description("The least damage of each type that clears a square, from one attack or effect, as Slashing=5|Fire=1. Empty when damage doesn't clear the squares.")]
        [DefaultValue("")]
        public string ClearingDamage
        {
            get
            {
                return _ClearingDamage;
            }
            set
            {
                _ClearingDamage = value;
            }
        }

        #endregion
    }
}
