using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// When the effects of a Dark Cloud 2 weapon run. The game asks for these moments by name; the requirements of the effect DLLs answer to them.
    /// </summary>
    public abstract class DarkCloud2Requirement : BaseSkillRequirement
    {
        /// <summary>
        /// The effect is read: its icon and what it cancels out.
        /// </summary>
        public const string DescriptionName = "Bright Sky Description";

        /// <summary>
        /// A blow or a shot of the weapon starts.
        /// </summary>
        public const string AttackName = "Bright Sky Attack";

        /// <summary>
        /// The weapon hurts a monster: what changes the damage, then what comes of it.
        /// </summary>
        public const string HitName = "Bright Sky Hit";
        public const string DamageDealtName = "Bright Sky Damage Dealt";

        /// <summary>
        /// The weapon loses WHP.
        /// </summary>
        public const string WearName = "Bright Sky Wear";

        /// <summary>
        /// The weapon beats a monster, before it leaves its money, its ABS and its items.
        /// </summary>
        public const string MonsterDefeatedName = "Bright Sky Monster Defeated";

        /// <summary>
        /// Each tick (30 a second) on a floor with the weapon in hand.
        /// </summary>
        public const string HeldName = "Bright Sky Held";

        protected readonly DarkCloud2EffectParams Params;

        protected DarkCloud2Requirement(string SkillRequirementName, DarkCloud2EffectParams Params)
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
