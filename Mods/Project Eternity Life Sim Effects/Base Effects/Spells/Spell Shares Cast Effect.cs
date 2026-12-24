using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The allies the spell reaches count the lasting casts of a spell of its user as their own, as the prey a hunter points out, with some of its traits. Runs at the Spell
    // Cast moment. A spell that shares its own cast can be cast at allies on top of the creatures it acts on.
    public sealed class SpellSharesCastEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shares Cast";

        private string _SpellPath = "";
        private string _TraitPaths = "";
        private int _MaximumAllies = 1;
        private string _When = "Always";
        private SpellClock.ClockEnds _ClockEnd = SpellClock.ClockEnds.SpellEnd;
        private int _TurnCount = 1;

        public SpellSharesCastEffect()
            : base(Name, false)
        {
        }

        public SpellSharesCastEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _TraitPaths = BR.ReadString();
            _MaximumAllies = BR.ReadInt32();
            _When = BR.ReadString();
            _ClockEnd = (SpellClock.ClockEnds)BR.ReadByte();
            _TurnCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_TraitPaths);
            BW.Write(_MaximumAllies);
            BW.Write(_When);
            BW.Write((byte)_ClockEnd);
            BW.Write(_TurnCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.TimedOutcome.SetCastShare(new SpellCastShare(_When, _ClockEnd, _TurnCount, _SpellPath, _TraitPaths, _MaximumAllies));
            return "Shares its casts";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSharesCastEffect NewEffect = new SpellSharesCastEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._MaximumAllies = _MaximumAllies;
            NewEffect._When = _When;
            NewEffect._ClockEnd = _ClockEnd;
            NewEffect._TurnCount = _TurnCount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSharesCastEffect CopyEffect = (SpellSharesCastEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
            _TraitPaths = CopyEffect._TraitPaths;
            _MaximumAllies = CopyEffect._MaximumAllies;
            _When = CopyEffect._When;
            _ClockEnd = CopyEffect._ClockEnd;
            _TurnCount = CopyEffect._TurnCount;
        }

        #region Properties

        [Category("Share")]
        [Description("Path of the spell or action under Life Sim/Spells, without the extension.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }
            set
            {
                _SpellPath = value;
            }
        }

        [Category("Share")]
        [Description("Paths of the traits under Life Sim/Traits the allies get with it, without the extension, separated by |. Only those the spell user has count.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }
            set
            {
                _TraitPaths = value;
            }
        }

        [Category("Share")]
        [Description("The most allies a spell that shares its own cast is shared with. 0 for no limit.")]
        [DefaultValue(1)]
        public int MaximumAllies
        {
            get
            {
                return _MaximumAllies;
            }
            set
            {
                _MaximumAllies = value;
            }
        }

        [Category("Share")]
        [Description("The result it is shared on: Always, or a degree as Success.")]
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

        [Category("Duration")]
        [Description("When the share ends: with the spell, or at the start or the end of a turn.")]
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
        [Description("How many of those turns it lasts.")]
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

        #endregion
    }
}
