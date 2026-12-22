using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user gains temporary Hit Points on a degree of the save or of the spell attack: rolled dice, such as 1d4 on a hit, or as many as the Hit Points the target
    // lost to the spell, conditions such as drained included.
    public sealed class SpellUserTemporaryHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell User Temporary Hit Points";

        private string _When = "Hit";
        private int _DiceCount = 1;
        private int _DiceFaces = 4;
        private int _Flat = 0;
        private int _DiceCountPerHeighten = 0;
        private int _FlatPerHeighten = 0;
        private bool _FromHitPointsLost = false;
        private bool _ExpiresAtTurnStart = true;
        private bool _OnlyWhenTargetDies = false;
        private int _LostHitPointsDivisor = 1;
        private string _LostDamageTypes = "";

        public SpellUserTemporaryHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellUserTemporaryHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _Flat = BR.ReadInt32();
            _DiceCountPerHeighten = BR.ReadInt32();
            _FlatPerHeighten = BR.ReadInt32();
            _FromHitPointsLost = BR.ReadBoolean();
            _ExpiresAtTurnStart = BR.ReadBoolean();
            _OnlyWhenTargetDies = BR.ReadBoolean();
            _LostHitPointsDivisor = BR.ReadInt32();
            _LostDamageTypes = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_Flat);
            BW.Write(_DiceCountPerHeighten);
            BW.Write(_FlatPerHeighten);
            BW.Write(_FromHitPointsLost);
            BW.Write(_ExpiresAtTurnStart);
            BW.Write(_OnlyWhenTargetDies);
            BW.Write(_LostHitPointsDivisor);
            BW.Write(_LostDamageTypes);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            DamagePacket Amount = new DamagePacket();
            Amount.Count = _DiceCount + _DiceCountPerHeighten * SpellCastContext.HeightenSteps;
            Amount.Faces = _DiceFaces;
            Amount.Flat = _Flat + _FlatPerHeighten * SpellCastContext.HeightenSteps;
            SpellCastContext.Outcome.ListSpellUserHitPoints.Add(new SpellUserHitPointsGrant(_When, Amount, _FromHitPointsLost, _LostHitPointsDivisor, _LostDamageTypes, _ExpiresAtTurnStart,
                _OnlyWhenTargetDies, true));
            return "Spell user temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellUserTemporaryHitPointsEffect NewEffect = new SpellUserTemporaryHitPointsEffect(Params);
            NewEffect._When = _When;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._Flat = _Flat;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            NewEffect._FlatPerHeighten = _FlatPerHeighten;
            NewEffect._FromHitPointsLost = _FromHitPointsLost;
            NewEffect._ExpiresAtTurnStart = _ExpiresAtTurnStart;
            NewEffect._OnlyWhenTargetDies = _OnlyWhenTargetDies;
            NewEffect._LostHitPointsDivisor = _LostHitPointsDivisor;
            NewEffect._LostDamageTypes = _LostDamageTypes;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUserTemporaryHitPointsEffect CopyEffect = (SpellUserTemporaryHitPointsEffect)Copy;
            _When = CopyEffect._When;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _Flat = CopyEffect._Flat;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
            _FlatPerHeighten = CopyEffect._FlatPerHeighten;
            _FromHitPointsLost = CopyEffect._FromHitPointsLost;
            _ExpiresAtTurnStart = CopyEffect._ExpiresAtTurnStart;
            _OnlyWhenTargetDies = CopyEffect._OnlyWhenTargetDies;
            _LostHitPointsDivisor = CopyEffect._LostHitPointsDivisor;
            _LostDamageTypes = CopyEffect._LostDamageTypes;
        }

        #region Properties

        [Category("Temporary Hit Points")]
        [Description("Degree that gives them: Hit or Critical for a spell attack; Success, FailureOnly, Failure, CriticalFailure or Always for a save.")]
        [DefaultValue("Hit")]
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

        [Category("Temporary Hit Points")]
        [Description("How many dice of temporary Hit Points the spell user gains.")]
        [DefaultValue(1)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }
            set
            {
                _DiceCount = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("How many faces each die has.")]
        [DefaultValue(4)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }
            set
            {
                _DiceFaces = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("The temporary Hit Points added to the dice.")]
        [DefaultValue(0)]
        public int Flat
        {
            get
            {
                return _Flat;
            }
            set
            {
                _Flat = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("How many dice each heightening adds.")]
        [DefaultValue(0)]
        public int DiceCountPerHeighten
        {
            get
            {
                return _DiceCountPerHeighten;
            }
            set
            {
                _DiceCountPerHeighten = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("How much each heightening adds to the flat amount.")]
        [DefaultValue(0)]
        public int FlatPerHeighten
        {
            get
            {
                return _FlatPerHeighten;
            }
            set
            {
                _FlatPerHeighten = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("True for as many temporary Hit Points as the Hit Points the target lost to the spell, in place of the dice.")]
        [DefaultValue(false)]
        public bool FromHitPointsLost
        {
            get
            {
                return _FromHitPointsLost;
            }
            set
            {
                _FromHitPointsLost = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("True when they end at the start of the spell user's next turn.")]
        [DefaultValue(true)]
        public bool ExpiresAtTurnStart
        {
            get
            {
                return _ExpiresAtTurnStart;
            }
            set
            {
                _ExpiresAtTurnStart = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("True when the spell user gains them only when the spell kills the target, as a devoured life.")]
        [DefaultValue(false)]
        public bool OnlyWhenTargetDies
        {
            get
            {
                return _OnlyWhenTargetDies;
            }
            set
            {
                _OnlyWhenTargetDies = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("With FromHitPointsLost, the Hit Points lost are divided by this, rounded down: 1 for all of them, 2 for half.")]
        [DefaultValue(1)]
        public int LostHitPointsDivisor
        {
            get
            {
                return _LostHitPointsDivisor;
            }
            set
            {
                _LostHitPointsDivisor = value;
            }
        }

        [Category("Hit Points")]
        [Description("The damage types the Hit Points lost count, separated by commas, as Void. Empty for all of them.")]
        [DefaultValue("")]
        public string LostDamageTypes
        {
            get
            {
                return _LostDamageTypes;
            }
            set
            {
                _LostDamageTypes = value;
            }
        }

        #endregion
    }
}
