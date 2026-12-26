using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An effect that would move the character far moves it only half the distance. Goes with Life Sim Would Be Moved.
    public sealed class HalvesForcedMovementEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Halves Forced Movement";

        private int _LeastFeet = 10;

        public HalvesForcedMovementEffect()
            : base(Name, false)
        {
        }

        public HalvesForcedMovementEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LeastFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LeastFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ForcedMovement TriggeringMovement = Params.SpellCastContext.Trigger.ForcedMovement;
            if (TriggeringMovement.DistanceFeet >= _LeastFeet)
            {
                TriggeringMovement.AllowedFeet = Math.Min(TriggeringMovement.AllowedFeet, TriggeringMovement.DistanceFeet / 2f);
            }

            return "Holds its ground";
        }

        protected override BaseEffect DoCopy()
        {
            HalvesForcedMovementEffect NewEffect = new HalvesForcedMovementEffect(Params);
            NewEffect._LeastFeet = _LeastFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            HalvesForcedMovementEffect CopyEffect = (HalvesForcedMovementEffect)Copy;
            _LeastFeet = CopyEffect._LeastFeet;
        }

        #region Properties

        [Category("Movement")]
        [Description("The shortest move that is halved, in feet.")]
        [DefaultValue(10)]
        public int LeastFeet
        {
            get
            {
                return _LeastFeet;
            }

            set
            {
                _LeastFeet = value;
            }
        }

        #endregion
    }
}
