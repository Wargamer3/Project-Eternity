using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a creature temporary Hit Points equal to an attribute modifier of the spell user, once or more, for a time of their own on the degree of a result, as Constitution
    // on a hit and twice that on a critical hit. Runs at any moment of the spell.
    public sealed class SpellTimedAttributeHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Timed Attribute Hit Points";

        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.CON;
        private int _Multiplier = 1;
        private string _When = "Always";
        private bool _GoesToSpellUser = false;
        private SpellClock.ClockEnds _ClockEnd = SpellClock.ClockEnds.SpellEnd;
        private int _TurnCount = 1;
        private bool _EndsWithSpell = true;

        public SpellTimedAttributeHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellTimedAttributeHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Attribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
            _Multiplier = BR.ReadInt32();
            _When = BR.ReadString();
            _GoesToSpellUser = BR.ReadBoolean();
            _ClockEnd = (SpellClock.ClockEnds)BR.ReadByte();
            _TurnCount = BR.ReadInt32();
            _EndsWithSpell = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Attribute);
            BW.Write(_Multiplier);
            BW.Write(_When);
            BW.Write(_GoesToSpellUser);
            BW.Write((byte)_ClockEnd);
            BW.Write(_TurnCount);
            BW.Write(_EndsWithSpell);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int Amount = _Multiplier * SpellCastContext.LastingSpell.SpellUser.GetAttributeModifier(_Attribute);
            SpellCastContext.Outcome.TimedOutcome.ListHitPoints.Add(new SpellTimedHitPoints(_When, _GoesToSpellUser, _ClockEnd, _TurnCount, Amount, _EndsWithSpell));
            return "Timed temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTimedAttributeHitPointsEffect NewEffect = new SpellTimedAttributeHitPointsEffect(Params);
            NewEffect._Attribute = _Attribute;
            NewEffect._Multiplier = _Multiplier;
            NewEffect._When = _When;
            NewEffect._GoesToSpellUser = _GoesToSpellUser;
            NewEffect._ClockEnd = _ClockEnd;
            NewEffect._TurnCount = _TurnCount;
            NewEffect._EndsWithSpell = _EndsWithSpell;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTimedAttributeHitPointsEffect CopyEffect = (SpellTimedAttributeHitPointsEffect)Copy;
            _Attribute = CopyEffect._Attribute;
            _Multiplier = CopyEffect._Multiplier;
            _When = CopyEffect._When;
            _GoesToSpellUser = CopyEffect._GoesToSpellUser;
            _ClockEnd = CopyEffect._ClockEnd;
            _TurnCount = CopyEffect._TurnCount;
            _EndsWithSpell = CopyEffect._EndsWithSpell;
        }

        #region Properties

        [Category("Temporary Hit Points")]
        [Description("The attribute of the spell user whose modifier is counted.")]
        [DefaultValue(PlayerCharacter.CharacterStats.CON)]
        public PlayerCharacter.CharacterStats Attribute
        {
            get
            {
                return _Attribute;
            }
            set
            {
                _Attribute = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("How many times the modifier is counted.")]
        [DefaultValue(1)]
        public int Multiplier
        {
            get
            {
                return _Multiplier;
            }
            set
            {
                _Multiplier = value;
            }
        }

        [Category("Gift")]
        [Description("The degrees at which they are given, separated by |, as Failure for a failure or worse, FailureOnly, Hit or Always.")]
        [DefaultValue("Always")]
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

        [Category("Gift")]
        [Description("They go to the spell user instead of the creature the moment acts on.")]
        [DefaultValue(false)]
        public bool GoesToSpellUser
        {
            get
            {
                return _GoesToSpellUser;
            }
            set
            {
                _GoesToSpellUser = value;
            }
        }

        [Category("Duration")]
        [Description("When they end: with the spell, at the start or the end of the turns of the creature that gets them, at the end of its next turn, at the start of the turns of the spell user, or with the turn in progress.")]
        [DefaultValue(SpellClock.ClockEnds.SpellEnd)]
        public SpellClock.ClockEnds ClockEnd
        {
            get
            {
                return _ClockEnd;
            }
            set
            {
                _ClockEnd = value;
            }
        }

        [Category("Duration")]
        [Description("How many of these turns they last, as 10 for 1 minute.")]
        [DefaultValue(1)]
        public int TurnCount
        {
            get
            {
                return _TurnCount;
            }
            set
            {
                _TurnCount = value;
            }
        }

        [Category("Duration")]
        [Description("They also end when the spell does.")]
        [DefaultValue(true)]
        public bool EndsWithSpell
        {
            get
            {
                return _EndsWithSpell;
            }
            set
            {
                _EndsWithSpell = value;
            }
        }

        #endregion
    }
}
