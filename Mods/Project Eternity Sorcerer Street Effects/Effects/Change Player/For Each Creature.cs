using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Places every creature on the board in the context, one at a time, and activates the following skills on the Each Creature moment for it.
    public sealed class ForEachCreatureEffect : SorcererStreetEffect
    {
        public const string EachCreatureRequirementName = "Sorcerer Street Each Creature";

        public static string Name = "Sorcerer Street For Each Creature";

        public ForEachCreatureEffect()
            : base(Name, false)
        {
        }

        public ForEachCreatureEffect(SorcererStreetBattleParams Params)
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
            SorcererStreetBattleContext GlobalContext = Params.GlobalContext;
            BattleCreatureInfo SourceSelfCreature = GlobalContext.SelfCreature;
            BattleCreatureInfo SourceOpponentCreature = GlobalContext.OpponentCreature;
            TerrainSorcererStreet SourceTerrain = GlobalContext.ActiveTerrain;
            Player SourcePlayer = Params.GlobalPlayerContext.ActivePlayer;
            int SourcePlayerIndex = Params.GlobalPlayerContext.ActivePlayerIndex;

            List<TerrainSorcererStreet> ListCreatureTerritory = new List<TerrainSorcererStreet>(Map.ListSummonedCreature);
            List<CreatureCard> ListCreature = new List<CreatureCard>(ListCreatureTerritory.Count);
            foreach (TerrainSorcererStreet CreatureTerritory in ListCreatureTerritory)
            {
                ListCreature.Add(CreatureTerritory.DefendingCreature);
            }

            for (int C = 0; C < ListCreatureTerritory.Count; C++)
            {
                TerrainSorcererStreet CreatureTerritory = ListCreatureTerritory[C];
                CreatureCard EachCreature = ListCreature[C];
                if (CreatureTerritory.DefendingCreature != EachCreature || CreatureTerritory.PlayerOwner == null)
                {
                    continue;
                }

                Player CreatureOwner = CreatureTerritory.PlayerOwner;
                int CreatureOwnerIndex = Map.ListPlayer.IndexOf(CreatureOwner);
                BattleCreatureInfo EachCreatureInfo = new BattleCreatureInfo(EachCreature, CreatureOwner, Map.DicTeam[CreatureOwner.TeamIndex]);
                EachCreatureInfo.PlayerIndex = CreatureOwnerIndex;
                GlobalContext.SelfCreature = EachCreatureInfo;
                GlobalContext.OpponentCreature = EachCreatureInfo;
                GlobalContext.ActiveTerrain = CreatureTerritory;
                Params.GlobalPlayerContext.SetPlayer(CreatureOwnerIndex, CreatureOwner);

                foreach (BaseAutomaticSkill EachCreatureSkill in ListFollowingSkill)
                {
                    EachCreatureSkill.AddSkillEffectsToTarget(EachCreatureRequirementName);
                }
            }

            GlobalContext.SelfCreature = SourceSelfCreature;
            GlobalContext.OpponentCreature = SourceOpponentCreature;
            GlobalContext.ActiveTerrain = SourceTerrain;
            Params.GlobalPlayerContext.SetPlayer(SourcePlayerIndex, SourcePlayer);
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new ForEachCreatureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
