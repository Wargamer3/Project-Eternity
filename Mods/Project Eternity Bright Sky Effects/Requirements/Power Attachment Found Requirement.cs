using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An attachment was found on a floor.
    /// </summary>
    public sealed class PowerAttachmentFoundRequirement : WeaponPowerRequirement
    {
        public PowerAttachmentFoundRequirement()
            : this(null)
        {
        }

        public PowerAttachmentFoundRequirement(WeaponPowerParams Params)
            : base(AttachmentFoundName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new PowerAttachmentFoundRequirement(Params);
        }
    }
}
