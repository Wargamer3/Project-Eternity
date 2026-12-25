using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell loses Hit Points that nothing reduces, and each creature the spell reaches regains as many, as one who gives its own life.
    public sealed class SpellUserGivesHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell User Gives Hit Points";

        private int _DiceCount = 1;
        private int _DiceFaces = 8;
        private int _DiceCountPerHeighten = 0;

        public SpellUserGivesHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellUserGivesHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _DiceCountPerHeighten = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_DiceCountPerHeighten);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            DamageExpression GivenHitPoints = new DamageExpression();
            GivenHitPoints.Count = _DiceCount + _DiceCountPerHeighten * Params.SpellCastContext.HeightenSteps;
            GivenHitPoints.Faces = _DiceFaces;
            Params.SpellCastContext.Outcome.ListGivenHitPoints.Add(GivenHitPoints);
            return "Gives its own Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellUserGivesHitPointsEffect NewEffect = new SpellUserGivesHitPointsEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUserGivesHitPointsEffect CopyEffect = (SpellUserGivesHitPointsEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
        }

        #region Properties

        [Category("Healing")]
        [Description("Dice rolled for the Hit Points given.")]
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

        [Category("Healing")]
        [Description("Faces of each die.")]
        [DefaultValue(8)]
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

        [Category("Healing")]
        [Description("More dice for each rank above the first.")]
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

        #endregion
    }
}
