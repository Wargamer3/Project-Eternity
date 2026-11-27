using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player gains 150% from checkpoints until they reach the castle.
    public sealed class EnchantRewardsOfServiceEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Rewards of Service";

        public EnchantRewardsOfServiceEffect()
            : base(Name, false)
        {
        }

        public EnchantRewardsOfServiceEffect(SorcererStreetBattleParams Params)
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
            SetCheckpointValueEffect NewCheckpointValueEffect = new SetCheckpointValueEffect(Params, 1.5f);
            NewCheckpointValueEffect.Lifetime[0].LifetimeType = CastleTerrain.CastleReachedLifetimeType;
            NewCheckpointValueEffect.Lifetime[0].LifetimeTypeValue = 1;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewCheckpointValueEffect }, IconHolder.Icons.sprPlayerTriumph);
            return "Rewards of Service";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantRewardsOfServiceEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
