using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the action casts one of the spells it holds as part of it, as one it channels through its Strike.
    public sealed class SpellCastsHeldSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Casts Held Spell";

        private string _SpellPaths = "";
        private string _SpentSpellPath = "";
        private bool _SpendsNothing = false;
        private int _ActionsSpent = 1;
        private string _When = "Always";
        private string _LostWhen = "";
        private SpellHeldCastRules.Recipients _Recipient = SpellHeldCastRules.Recipients.Target;
        private bool _GivesStrikeResult = false;
        private bool _LeavesOutGestures = false;
        private bool _SpendsReaction = false;
        private int _SpentMinimumRank = 0;
        private int _SavePenalty = 0;

        public SpellCastsHeldSpellEffect()
            : base(Name, false)
        {
        }

        public SpellCastsHeldSpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPaths = BR.ReadString();
            _SpentSpellPath = BR.ReadString();
            _SpendsNothing = BR.ReadBoolean();
            _ActionsSpent = BR.ReadInt32();
            _When = BR.ReadString();
            _LostWhen = BR.ReadString();
            _Recipient = (SpellHeldCastRules.Recipients)BR.ReadByte();
            _GivesStrikeResult = BR.ReadBoolean();
            _LeavesOutGestures = BR.ReadBoolean();
            _SpendsReaction = BR.ReadBoolean();
            _SpentMinimumRank = BR.ReadInt32();
            _SavePenalty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPaths);
            BW.Write(_SpentSpellPath);
            BW.Write(_SpendsNothing);
            BW.Write(_ActionsSpent);
            BW.Write(_When);
            BW.Write(_LostWhen);
            BW.Write((byte)_Recipient);
            BW.Write(_GivesStrikeResult);
            BW.Write(_LeavesOutGestures);
            BW.Write(_SpendsReaction);
            BW.Write(_SpentMinimumRank);
            BW.Write(_SavePenalty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellHeldCastRules Rules = new SpellHeldCastRules(_SpellPaths);
            Rules.SpentSpellPath = _SpentSpellPath;
            Rules.SpendsNothing = _SpendsNothing;
            Rules.ActionsSpent = _ActionsSpent;
            Rules.When = _When;
            Rules.LostWhen = _LostWhen;
            Rules.Recipient = _Recipient;
            Rules.GivesStrikeResult = _GivesStrikeResult;
            Rules.LeavesOutGestures = _LeavesOutGestures;
            Rules.SpendsReaction = _SpendsReaction;
            Rules.SpentMinimumRank = _SpentMinimumRank;
            Rules.SavePenalty = _SavePenalty;
            Params.SpellCastContext.ListFollowUp.Add(new SpellHeldCastFollowUp(Rules));
            return "Casts a spell its user holds";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCastsHeldSpellEffect NewEffect = new SpellCastsHeldSpellEffect(Params);
            NewEffect._SpellPaths = _SpellPaths;
            NewEffect._SpentSpellPath = _SpentSpellPath;
            NewEffect._SpendsNothing = _SpendsNothing;
            NewEffect._ActionsSpent = _ActionsSpent;
            NewEffect._When = _When;
            NewEffect._LostWhen = _LostWhen;
            NewEffect._Recipient = _Recipient;
            NewEffect._GivesStrikeResult = _GivesStrikeResult;
            NewEffect._LeavesOutGestures = _LeavesOutGestures;
            NewEffect._SpendsReaction = _SpendsReaction;
            NewEffect._SpentMinimumRank = _SpentMinimumRank;
            NewEffect._SavePenalty = _SavePenalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCastsHeldSpellEffect CopyEffect = (SpellCastsHeldSpellEffect)Copy;
            _SpellPaths = CopyEffect._SpellPaths;
            _SpentSpellPath = CopyEffect._SpentSpellPath;
            _SpendsNothing = CopyEffect._SpendsNothing;
            _ActionsSpent = CopyEffect._ActionsSpent;
            _When = CopyEffect._When;
            _LostWhen = CopyEffect._LostWhen;
            _Recipient = CopyEffect._Recipient;
            _GivesStrikeResult = CopyEffect._GivesStrikeResult;
            _LeavesOutGestures = CopyEffect._LeavesOutGestures;
            _SpendsReaction = CopyEffect._SpendsReaction;
            _SpentMinimumRank = CopyEffect._SpentMinimumRank;
            _SavePenalty = CopyEffect._SavePenalty;
        }

        #region Properties

        [Category("Follow Up")]
        [Description("Paths of the spells its user can cast, relative to Life Sim/Spells, without the file extension, separated by |. The first one it has a slot for that suits the creature is cast.")]
        [DefaultValue("")]
        public string SpellPaths
        {
            get
            {
                return _SpellPaths;
            }

            set
            {
                _SpellPaths = value;
            }
        }

        [Category("Follow Up")]
        [Description("The spell whose slot is spent instead, when the spell cast replaces another one. The spell is cast at the rank of that slot. Empty for the slot of the spell itself.")]
        [DefaultValue("")]
        public string SpentSpellPath
        {
            get
            {
                return _SpentSpellPath;
            }

            set
            {
                _SpentSpellPath = value;
            }
        }

        [Category("Follow Up")]
        [Description("The spell comes with the cast it follows: it has the rank of that cast and spends nothing.")]
        [DefaultValue(false)]
        public bool SpendsNothing
        {
            get
            {
                return _SpendsNothing;
            }

            set
            {
                _SpendsNothing = value;
            }
        }

        [Category("Follow Up")]
        [Description("The actions the spell counts as cast with, which choose its version. They cost nothing more.")]
        [DefaultValue(1)]
        public int ActionsSpent
        {
            get
            {
                return _ActionsSpent;
            }

            set
            {
                _ActionsSpent = value;
            }
        }

        [Category("Follow Up")]
        [Description("The results of the Strike or of the save on which the spell is cast: Hit, Critical, Success, Failure, FailureOnly, CriticalFailure or Always, or several of them separated by |.")]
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

        [Category("Follow Up")]
        [Description("The results on which the slot is spent for nothing. Empty for none.")]
        [DefaultValue("")]
        public string LostWhen
        {
            get
            {
                return _LostWhen;
            }

            set
            {
                _LostWhen = value;
            }
        }

        [Category("Follow Up")]
        [Description("Who the spell is cast at: the target of the action, its user, its user and the most wounded ally beside the target, or the creature it suits best besides the target.")]
        [DefaultValue(SpellHeldCastRules.Recipients.Target)]
        public SpellHeldCastRules.Recipients Recipient
        {
            get
            {
                return _Recipient;
            }

            set
            {
                _Recipient = value;
            }
        }

        [Category("Follow Up")]
        [Description("The target has no save to roll: it fails after a hit, and critically fails after a critical hit.")]
        [DefaultValue(false)]
        public bool GivesStrikeResult
        {
            get
            {
                return _GivesStrikeResult;
            }

            set
            {
                _GivesStrikeResult = value;
            }
        }

        [Category("Follow Up")]
        [Description("The spell is cast without gestures, so nobody can react to them.")]
        [DefaultValue(false)]
        public bool LeavesOutGestures
        {
            get
            {
                return _LeavesOutGestures;
            }

            set
            {
                _LeavesOutGestures = value;
            }
        }

        [Category("Follow Up")]
        [Description("The spell costs the reaction of its user, and is not cast without one.")]
        [DefaultValue(false)]
        public bool SpendsReaction
        {
            get
            {
                return _SpendsReaction;
            }

            set
            {
                _SpendsReaction = value;
            }
        }

        [Category("Follow Up")]
        [Description("The circumstance penalty of the target to its save against the spell.")]
        [DefaultValue(0)]
        public int SavePenalty
        {
            get
            {
                return _SavePenalty;
            }

            set
            {
                _SavePenalty = value;
            }
        }

        [Category("Follow Up")]
        [Description("Any prepared spell of this rank or more is spent instead of the spell itself, the weakest one first, and gives its rank to the cast. 0 to spend the slot of the spell.")]
        [DefaultValue(0)]
        public int SpentMinimumRank
        {
            get
            {
                return _SpentMinimumRank;
            }

            set
            {
                _SpentMinimumRank = value;
            }
        }

        #endregion
    }
}
