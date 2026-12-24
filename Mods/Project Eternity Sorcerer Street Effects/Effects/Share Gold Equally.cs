using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Every player ends up with the same amount of gold.
    /// </summary>
    public sealed class ShareGoldEquallyEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Share Gold Equally";

        public ShareGoldEquallyEffect()
            : this(null)
        {
        }

        public ShareGoldEquallyEffect(SorcererStreetBattleParams Params)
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

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }


            List<Player> ListSharingPlayer = GetSharingPlayers();
            int Share = GetShare(ListSharingPlayer);
            long EstimatedValue = 0;
            foreach (Player SharingPlayer in ListSharingPlayer)
            {
                if (SharingPlayer.TeamIndex == SpellContext.SpellUser.TeamIndex)
                {
                    EstimatedValue += Share - SharingPlayer.Gold;
                }
                else
                {
                    EstimatedValue -= Share - SharingPlayer.Gold;
                }
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            List<Player> ListSharingPlayer = GetSharingPlayers();
            int Share = GetShare(ListSharingPlayer);
            foreach (Player SharingPlayer in ListSharingPlayer)
            {
                SharingPlayer.Gold = Share;
            }

            Params.Map.UpdateTotalMagic();
            return "Everyone has " + Share + "G";
        }

        private List<Player> GetSharingPlayers()
        {
            List<Player> ListSharingPlayer = new List<Player>();
            foreach (Player BoardPlayer in Params.Map.ListPlayer)
            {
                if (BoardPlayer.TeamIndex >= 0 && BoardPlayer.Inventory != null)
                {
                    ListSharingPlayer.Add(BoardPlayer);
                }
            }

            return ListSharingPlayer;
        }

        private static int GetShare(List<Player> ListSharingPlayer)
        {
            long TotalGold = 0;
            foreach (Player SharingPlayer in ListSharingPlayer)
            {
                TotalGold += SharingPlayer.Gold;
            }

            return Convert.ToInt32(TotalGold / ListSharingPlayer.Count);
        }

        protected override BaseEffect DoCopy()
        {
            return new ShareGoldEquallyEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
