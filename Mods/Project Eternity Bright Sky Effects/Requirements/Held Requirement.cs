using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The weapon has been in hand on a floor for a while, again and again.
    /// </summary>
    public sealed class HeldRequirement : DarkCloud2Requirement
    {
        private const int DefaultTicks = 150;

        private int _Ticks;

        public HeldRequirement()
            : this(null)
        {
        }

        public HeldRequirement(DarkCloud2EffectParams Params)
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
            return ManualActivationName == SkillRequirementName && Params.GlobalContext.User.HeldTicks % _Ticks == 0;
        }

        public override BaseSkillRequirement Copy()
        {
            HeldRequirement NewRequirement = new HeldRequirement(Params);
            NewRequirement._Ticks = _Ticks;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            HeldRequirement CopiedRequirement = (HeldRequirement)Copy;
            _Ticks = CopiedRequirement._Ticks;
        }

        #region Properties

        [Category("Moment"),
        Description("How many ticks go by between two times, 30 for a second."),
        DefaultValue(DefaultTicks)]
        public int Ticks
        {
            get
            {
                return _Ticks;
            }
            set
            {
                _Ticks = System.Math.Max(1, value);
            }
        }

        #endregion
    }
}
