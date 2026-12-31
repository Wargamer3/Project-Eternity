using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The weapon has been in hand on a floor for a while, again and again.
    /// </summary>
    public sealed class PowerHeldRequirement : WeaponPowerRequirement
    {
        private const int DefaultTicks = 300;

        private int _Ticks;

        public PowerHeldRequirement()
            : this(null)
        {
        }

        public PowerHeldRequirement(WeaponPowerParams Params)
            : base(HeldName, Params)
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
            return ManualActivationName == SkillRequirementName && Params.GlobalContext.User.PowerTicks % _Ticks == 0;
        }

        public override BaseSkillRequirement Copy()
        {
            PowerHeldRequirement NewRequirement = new PowerHeldRequirement(Params);
            NewRequirement._Ticks = _Ticks;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            PowerHeldRequirement CopiedRequirement = (PowerHeldRequirement)Copy;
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
