using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Activates when a single enchantment spell enchants the creature.
    /// </summary>
    public sealed class OnEnchantedRequirement : SorcererStreetRequirement
    {
        public OnEnchantedRequirement()
            : this(null)
        {
        }

        public OnEnchantedRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street On Enchanted", Params)
        {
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

        public override BaseSkillRequirement Copy()
        {
            return new OnEnchantedRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
