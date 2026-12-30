using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body of the character is bigger for good, as one that a ceremony or its core enlarged. It doesn't count for a creature already of that size, and the largest size
    // it is given counts, that of a spell included. Its own size, before it, stays the same.
    public sealed class PassiveGrowthEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Growth";

        private CharacterAncestry.CharacterSizes _Size = CharacterAncestry.CharacterSizes.Large;
        private int _ReachFeet = 5;
        private int _TinyReachFeet = 10;

        public PassiveGrowthEffect()
            : base(Name, false)
        {
        }

        public PassiveGrowthEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Size = (CharacterAncestry.CharacterSizes)BR.ReadByte();
            _ReachFeet = BR.ReadInt32();
            _TinyReachFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Size);
            BW.Write(_ReachFeet);
            BW.Write(_TinyReachFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.CreatureSize.AddPassiveGrowth(new PassiveGrowth(_Size, _ReachFeet, _TinyReachFeet));
            return "Grows to " + _Size;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveGrowthEffect NewEffect = new PassiveGrowthEffect(Params);
            NewEffect._Size = _Size;
            NewEffect._ReachFeet = _ReachFeet;
            NewEffect._TinyReachFeet = _TinyReachFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveGrowthEffect CopyEffect = (PassiveGrowthEffect)Copy;
            _Size = CopyEffect._Size;
            _ReachFeet = CopyEffect._ReachFeet;
            _TinyReachFeet = CopyEffect._TinyReachFeet;
        }

        #region Properties

        [Category("Size")]
        [Description("The size it grows to.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Large)]
        public CharacterAncestry.CharacterSizes Size
        {
            get
            {
                return _Size;
            }

            set
            {
                _Size = value;
            }
        }

        [Category("Size")]
        [Description("How much farther it reaches with every melee attack, in feet.")]
        [DefaultValue(5)]
        public int ReachFeet
        {
            get
            {
                return _ReachFeet;
            }

            set
            {
                _ReachFeet = value;
            }
        }

        [Category("Size")]
        [Description("The same for a creature that is Tiny without it.")]
        [DefaultValue(10)]
        public int TinyReachFeet
        {
            get
            {
                return _TinyReachFeet;
            }

            set
            {
                _TinyReachFeet = value;
            }
        }

        #endregion
    }
}
