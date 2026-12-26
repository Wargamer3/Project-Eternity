using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The successful Long Jumps of the character go several times as far, up to their usual limit, and its High Jumps can go as high as a Long Jump goes far.
    public sealed class PassiveLongJumpReachEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Long Jump Reach";

        private int _DistanceMultiplier = 3;
        private bool _HighJumpsAsFar = true;

        public PassiveLongJumpReachEffect()
            : base(Name, false)
        {
        }

        public PassiveLongJumpReachEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceMultiplier = BR.ReadInt32();
            _HighJumpsAsFar = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceMultiplier);
            BW.Write(_HighJumpsAsFar);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.LongJumpMultiplier = Math.Max(Combat.LongJumpMultiplier, _DistanceMultiplier);
            Combat.HighJumpsAsFar = Combat.HighJumpsAsFar || _HighJumpsAsFar;
            return "Long Jumps x" + _DistanceMultiplier;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveLongJumpReachEffect NewEffect = new PassiveLongJumpReachEffect(Params);
            NewEffect._DistanceMultiplier = _DistanceMultiplier;
            NewEffect._HighJumpsAsFar = _HighJumpsAsFar;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveLongJumpReachEffect CopyEffect = (PassiveLongJumpReachEffect)Copy;
            _DistanceMultiplier = CopyEffect._DistanceMultiplier;
            _HighJumpsAsFar = CopyEffect._HighJumpsAsFar;
        }

        #region Properties

        [Category("Jump")]
        [Description("How many times the usual distance a Long Jump goes. The best one counts.")]
        [DefaultValue(3)]
        public int DistanceMultiplier
        {
            get
            {
                return _DistanceMultiplier;
            }

            set
            {
                _DistanceMultiplier = value;
            }
        }

        [Category("Jump")]
        [Description("A High Jump goes as high as a Long Jump of the usual distance goes far.")]
        [DefaultValue(true)]
        public bool HighJumpsAsFar
        {
            get
            {
                return _HighJumpsAsFar;
            }

            set
            {
                _HighJumpsAsFar = value;
            }
        }

        #endregion
    }
}
