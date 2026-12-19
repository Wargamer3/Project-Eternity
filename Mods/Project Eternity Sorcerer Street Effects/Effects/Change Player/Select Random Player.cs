using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Used by Imprisonment in the dark shrine. Force the current player to change and it is not undone afterwards because the Shrine result reads it to name the player.
    public sealed class SelectRandomPlayerEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Select Random Player";

        public SelectRandomPlayerEffect()
            : base(Name, false)
        {
        }

        public SelectRandomPlayerEffect(SorcererStreetBattleParams Params)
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
            SorcererStreetMap Map = Params.Map;
            List<int> ListPlayerIndexInGame = new List<int>();
            foreach (int OccupiedPlayerIndex in Map.GetOccupiedPlayerIndexes())
            {
                if (Map.ListPlayer[OccupiedPlayerIndex].TeamIndex >= 0)
                {
                    ListPlayerIndexInGame.Add(OccupiedPlayerIndex);
                }
            }

            int SelectedPlayerIndex = ListPlayerIndexInGame[RandomHelper.Next(ListPlayerIndexInGame.Count)];
            Player SelectedPlayer = Map.ListPlayer[SelectedPlayerIndex];
            BattleCreatureInfo SelectedPlayerInfo = new BattleCreatureInfo(null, SelectedPlayer, Map.DicTeam[SelectedPlayer.TeamIndex]);
            SelectedPlayerInfo.PlayerIndex = SelectedPlayerIndex;
            Params.GlobalContext.SelfCreature = SelectedPlayerInfo;
            Params.GlobalPlayerContext.SetPlayer(SelectedPlayerIndex, SelectedPlayer);
            return SelectedPlayer.Name;
        }

        protected override BaseEffect DoCopy()
        {
            return new SelectRandomPlayerEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
