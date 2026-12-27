using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character feels where its allies near it are: one it can't see is only hidden from it, and the flat check to target it is DC 5.
    public sealed class PassiveAllyAwarenessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Ally Awareness";

        private int _DistanceFeet = 60;

        public PassiveAllyAwarenessEffect()
            : base(Name, false)
        {
        }

        public PassiveAllyAwarenessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SightTraining Training = Params.BattleContext.Self.Combat.SightTraining;
            Training.AllyAwarenessFeet = Math.Max(Training.AllyAwarenessFeet, _DistanceFeet);
            return "Feels its allies";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveAllyAwarenessEffect NewEffect = new PassiveAllyAwarenessEffect(Params);
            NewEffect._DistanceFeet = _DistanceFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveAllyAwarenessEffect CopyEffect = (PassiveAllyAwarenessEffect)Copy;
            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Senses")]
        [Description("How near they must be, in feet.")]
        [DefaultValue(60)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
