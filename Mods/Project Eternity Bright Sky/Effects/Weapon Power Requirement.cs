using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// When the powers of a Dark Cloud weapon run. The game asks for these moments by name; the requirements of the effect DLLs answer to them.
    /// </summary>
    public abstract class WeaponPowerRequirement : BaseSkillRequirement
    {
        /// <summary>
        /// A blow or a shot of the weapon starts, and its damage can still change.
        /// </summary>
        public const string AttackName = "Dark Cloud Attack";

        /// <summary>
        /// A hit of the weapon hurt a monster.
        /// </summary>
        public const string DamageDealtName = "Dark Cloud Damage Dealt";

        /// <summary>
        /// The weapon beat a monster.
        /// </summary>
        public const string MonsterDefeatedName = "Dark Cloud Monster Defeated";

        /// <summary>
        /// The one who holds the weapon was hurt by a monster.
        /// </summary>
        public const string HurtName = "Dark Cloud Hurt";

        /// <summary>
        /// Each tick (60 a second) on a floor with the weapon in hand.
        /// </summary>
        public const string HeldName = "Dark Cloud Held";

        /// <summary>
        /// Each tick a magic charge is held past full.
        /// </summary>
        public const string ChargeHeldName = "Dark Cloud Charge Held";

        /// <summary>
        /// An attachment was found on a floor.
        /// </summary>
        public const string AttachmentFoundName = "Dark Cloud Attachment Found";

        /// <summary>
        /// A magic circle was stepped on and has not done anything yet.
        /// </summary>
        public const string CircleSteppedName = "Dark Cloud Circle Stepped";

        /// <summary>
        /// A door asks for a key.
        /// </summary>
        public const string DoorName = "Dark Cloud Door";

        /// <summary>
        /// The power is read: what the menus say about it.
        /// </summary>
        public const string DescriptionName = "Dark Cloud Description";

        protected readonly WeaponPowerParams Params;

        protected WeaponPowerRequirement(string SkillRequirementName, WeaponPowerParams Params)
            : base(SkillRequirementName)
        {
            this.Params = Params;
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            return false;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
