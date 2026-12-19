using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lengthens the jumps of the character and lets a wall close enough break its falls, as Dancing Leaf does.
    public sealed class PassiveJumpDistanceBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Jump Distance Bonus";

        private int _JumpDistanceBonusFeet = 5;
        private int _FallWallAdjacencyFeet = 5;

        public PassiveJumpDistanceBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveJumpDistanceBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _JumpDistanceBonusFeet = BR.ReadInt32();
            _FallWallAdjacencyFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_JumpDistanceBonusFeet);
            BW.Write(_FallWallAdjacencyFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            TraitOwner.Combat.JumpDistanceBonusFeet = Math.Max(TraitOwner.Combat.JumpDistanceBonusFeet, _JumpDistanceBonusFeet);
            TraitOwner.Combat.FallWallAdjacencyFeet = Math.Max(TraitOwner.Combat.FallWallAdjacencyFeet, _FallWallAdjacencyFeet);

            return "Jump distance +" + _JumpDistanceBonusFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveJumpDistanceBonusEffect NewEffect = new PassiveJumpDistanceBonusEffect(Params);

            NewEffect._JumpDistanceBonusFeet = _JumpDistanceBonusFeet;
            NewEffect._FallWallAdjacencyFeet = _FallWallAdjacencyFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveJumpDistanceBonusEffect CopyEffect = (PassiveJumpDistanceBonusEffect)Copy;

            _JumpDistanceBonusFeet = CopyEffect._JumpDistanceBonusFeet;
            _FallWallAdjacencyFeet = CopyEffect._FallWallAdjacencyFeet;
        }

        #region Properties

        [Category("Movement")]
        [Description("Feet added to the distance of the jumps of the character.")]
        [DefaultValue(5)]
        public int JumpDistanceBonusFeet
        {
            get
            {
                return _JumpDistanceBonusFeet;
            }
            set
            {
                _JumpDistanceBonusFeet = value;
            }
        }

        [Category("Movement")]
        [Description("Distance in feet to a wall within which a fall deals no damage to the character.")]
        [DefaultValue(5)]
        public int FallWallAdjacencyFeet
        {
            get
            {
                return _FallWallAdjacencyFeet;
            }
            set
            {
                _FallWallAdjacencyFeet = value;
            }
        }

        #endregion
    }
}
