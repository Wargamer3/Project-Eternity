using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A full magic charge is held: at once, then again and again.
    /// </summary>
    public sealed class PowerChargeHeldRequirement : WeaponPowerRequirement
    {
        private const int DefaultTicks = 156;

        private int _Ticks;

        public PowerChargeHeldRequirement()
            : this(null)
        {
        }

        public PowerChargeHeldRequirement(WeaponPowerParams Params)
            : base(ChargeHeldName, Params)
        {
            _Ticks = DefaultTicks;
        }

        protected override void Load(BinaryReader BR)
        {
            _Ticks = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Ticks);
        }

        public override bool CanActicateManually(string ManualActivationName)
        {
            return ManualActivationName == SkillRequirementName && Params.GlobalContext.User.OverchargeTicks % _Ticks == 1 % _Ticks;
        }

        public override BaseSkillRequirement Copy()
        {
            PowerChargeHeldRequirement NewRequirement = new PowerChargeHeldRequirement(Params);
            NewRequirement._Ticks = _Ticks;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            PowerChargeHeldRequirement CopiedRequirement = (PowerChargeHeldRequirement)Copy;
            _Ticks = CopiedRequirement._Ticks;
        }

        #region Properties

        [Category("Moment"),
        Description("How many ticks go by between two times, 60 for a second."),
        DefaultValue(DefaultTicks)]
        public int Ticks
        {
            get
            {
                return _Ticks;
            }
            set
            {
                _Ticks = Math.Max(1, value);
            }
        }

        #endregion
    }
}
