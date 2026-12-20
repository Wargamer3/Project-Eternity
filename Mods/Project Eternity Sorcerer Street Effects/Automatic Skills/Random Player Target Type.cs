using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetRandomPlayerTargetType : SorcererStreetAutomaticTargetType
    {
        public static string Name = "Sorcerer Street Random Player";

        public SorcererStreetRandomPlayerTargetType()
            : this(null)
        {
        }

        public SorcererStreetRandomPlayerTargetType(SorcererStreetBattleParams Params)
            : base(Name, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanExecuteEffectOnTarget(BaseEffect ActiveSkillEffect)
        {
            return true;
        }

        public override void ExecuteAndAddEffectsToTarget(List<BaseEffect> ListEffect, string SkillName)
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

            BattleCreatureInfo SourceSelfCreature = Params.GlobalContext.SelfCreature;
            Player SourcePlayer = Params.GlobalPlayerContext.ActivePlayer;
            int SourcePlayerIndex = Params.GlobalPlayerContext.ActivePlayerIndex;

            BattleCreatureInfo SelectedPlayerInfo = new BattleCreatureInfo(null, SelectedPlayer, Map.DicTeam[SelectedPlayer.TeamIndex]);
            SelectedPlayerInfo.PlayerIndex = SelectedPlayerIndex;
            Params.GlobalContext.SelfCreature = SelectedPlayerInfo;
            Params.GlobalPlayerContext.SetPlayer(SelectedPlayerIndex, SelectedPlayer);

            foreach (BaseEffect ActiveEffect in ListEffect)
            {
                if (ActiveEffect.CanActivate())
                {
                    ActiveEffect.Copy().ExecuteEffect();
                }
            }

            Params.GlobalContext.SelfCreature = SourceSelfCreature;
            Params.GlobalPlayerContext.SetPlayer(SourcePlayerIndex, SourcePlayer);
        }

        public override AutomaticSkillTargetType Copy()
        {
            return new SorcererStreetRandomPlayerTargetType(Params);
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
        }
    }
}
