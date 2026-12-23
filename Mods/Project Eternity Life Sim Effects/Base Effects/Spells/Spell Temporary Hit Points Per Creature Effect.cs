using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user gains temporary Hit Points for each creature in the area of the spell, added together, as roots that feed on all they pierce.
    public sealed class SpellTemporaryHitPointsPerCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Temporary Hit Points Per Creature";

        private int _DiceCount = 1;
        private int _DiceFaces = 4;
        private string _ExcludedTraitPaths = "";

        public SpellTemporaryHitPointsPerCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellTemporaryHitPointsPerCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _ExcludedTraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_ExcludedTraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellOutcomeRules Outcome = Params.SpellCastContext.Outcome;
            Outcome.HitPointsPerCreature = new DamagePacket();
            Outcome.HitPointsPerCreature.Count = _DiceCount;
            Outcome.HitPointsPerCreature.Faces = _DiceFaces;
            Outcome.HitPointsExcludedTraitPaths = _ExcludedTraitPaths;
            return "Temporary Hit Points for each creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTemporaryHitPointsPerCreatureEffect NewEffect = new SpellTemporaryHitPointsPerCreatureEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._ExcludedTraitPaths = _ExcludedTraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTemporaryHitPointsPerCreatureEffect CopyEffect = (SpellTemporaryHitPointsPerCreatureEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _ExcludedTraitPaths = CopyEffect._ExcludedTraitPaths;
        }

        #region Properties

        [Category("Hit Points")]
        [Description("How many dice each creature gives.")]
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

        [Category("Hit Points")]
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

        [Category("Hit Points")]
        [Description("The paths of the creature traits, separated by |, of the creatures that give none, as undead and constructs.")]
        [DefaultValue("")]
        public string ExcludedTraitPaths
        {
            get
            {
                return _ExcludedTraitPaths;
            }
            set
            {
                _ExcludedTraitPaths = value;
            }
        }

        #endregion
    }
}
