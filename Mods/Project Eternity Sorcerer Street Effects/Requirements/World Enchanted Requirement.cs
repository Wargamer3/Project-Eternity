using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The world has an enchantment.
    /// </summary>
    public sealed class WorldEnchantedRequirement : SorcererStreetRequirement
    {
        public WorldEnchantedRequirement()
            : this(null)
        {
        }

        public WorldEnchantedRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street World Enchanted", Params)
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
            return Params.Map.ActiveWorldEnchant != null;
        }

        public override BaseSkillRequirement Copy()
        {
            return new WorldEnchantedRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
