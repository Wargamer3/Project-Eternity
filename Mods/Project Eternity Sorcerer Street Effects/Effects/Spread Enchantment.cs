using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The other creatures of the owner receive the enchantment of the creature.
    /// </summary>
    public sealed class SpreadEnchantmentEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Spread Enchantment";

        public SpreadEnchantmentEffect()
            : this(null)
        {
        }

        public SpreadEnchantmentEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard EnchantedCreature = LocalContext.SelfCreature.Creature;
            foreach (TerrainSorcererStreet OwnedTerritory in LocalContext.SelfCreature.Owner.ListSummonedCreature)
            {
                if (OwnedTerritory.DefendingCreature != EnchantedCreature)
                {
                    EnchantHelper.EnchantCreature(Params.Map, OwnedTerritory, EnchantedCreature.Enchant.Copy());
                }
            }

            return "Spread " + EnchantedCreature.Enchant.Skill.Name;
        }

        protected override BaseEffect DoCopy()
        {
            return new SpreadEnchantmentEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
