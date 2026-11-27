using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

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
            string TurnLifetime = SkillEffect.LifetimeTypeTurns + Params.GlobalPlayerContext.ActivePlayerIndex;

            foreach (TerrainSorcererStreet OwnedTerritory in CreatureOwner.ListSummonedCreature)
            {
                SetEnchantParalysisEffect NewParalysisEffect = new SetEnchantParalysisEffect(Params);
                NewParalysisEffect.Lifetime[0].LifetimeType = TurnLifetime;
                NewParalysisEffect.Lifetime[0].LifetimeTypeValue = 1;
                NewParalysisEffect.Lifetime[0].Lifetime = 1;

                OwnedTerritory.DefendingCreature.Enchant = EnchantHelper.CreatePassiveEnchant(Name, NewParalysisEffect, IconHolder.Icons.sprCreatureParalysis);
                OwnedTerritory.DefendingCreature.ApplyEnchantParalysis();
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
