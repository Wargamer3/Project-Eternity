using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Every creature of the player is paralyzed until the player's next turn.
    public sealed class EnchantCurseEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Curse";

        public EnchantCurseEffect()
            : base(Name, false)
        {
        }

        public EnchantCurseEffect(SorcererStreetBattleParams Params)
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
            Player CreatureOwner = Params.GlobalPlayerContext.ActivePlayer;
            foreach (TerrainSorcererStreet OwnedTerritory in CreatureOwner.ListSummonedCreature)
            {
                ApplyParalysisEnchantEffect.ParalyzeCreature(Params, OwnedTerritory.DefendingCreature, Params.GlobalPlayerContext.ActivePlayerIndex, 1);
            }

            return "Curse";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantCurseEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
