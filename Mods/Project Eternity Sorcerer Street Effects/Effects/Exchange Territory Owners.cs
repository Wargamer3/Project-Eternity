using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ExchangeTerritoryOwnersEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Exchange Territory Owners";

        public ExchangeTerritoryOwnersEffect()
            : base(Name, false)
        {
        }

        public ExchangeTerritoryOwnersEffect(SorcererStreetBattleParams Params)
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
            SpellActivationContext SpellContext = Params.AISpellPreview.SpellContext;
            long EstimatedGoldValue = 0;
            SorcererStreetMap Map = Params.Map;
            foreach (TerrainSorcererStreet ActiveTerritory in Map.ListSummonedCreature)
            {
                Player PreviousOwner = ActiveTerritory.PlayerOwner;
                Player NewOwner = GetOwnerAfterTrade(ActiveTerritory, SpellContext);
                if (PreviousOwner.TeamIndex != SpellContext.SpellUser.TeamIndex && PreviousOwner.TeamIndex != SpellContext.Target.TeamIndex)
                {
                    continue;
                }

                Area TerritoryArea = Map.GetTerrainArea(ActiveTerritory);
                int NewChain = 0;
                foreach (TerrainSorcererStreet OtherTerritory in Map.ListSummonedCreature)
                {
                    if (OtherTerritory.TerrainTypeIndex == ActiveTerritory.TerrainTypeIndex && GetOwnerAfterTrade(OtherTerritory, SpellContext).TeamIndex == NewOwner.TeamIndex
                        && (TerritoryArea == null || TerritoryArea.ListTerrainInArea.Contains(OtherTerritory)))
                    {
                        NewChain++;
                    }
                }

                long PreviousValue = ActiveTerritory.CalculateValue(Map.GetTerrainChainLevel(ActiveTerritory));
                long NewValue = ActiveTerritory.CalculateValue(NewChain);
                if (PreviousOwner.TeamIndex == SpellContext.SpellUser.TeamIndex)
                {
                    EstimatedGoldValue -= PreviousValue;
                }
                else
                {
                    EstimatedGoldValue += PreviousValue;
                }

                if (NewOwner.TeamIndex == SpellContext.SpellUser.TeamIndex)
                {
                    EstimatedGoldValue += NewValue;
                }
                else
                {
                    EstimatedGoldValue -= NewValue;
                }
            }

            CreatureCard Incoming = SpellContext.SecondaryTerrain.DefendingCreature;
            CreatureCard Outgoing = SpellContext.Terrain.DefendingCreature;
            EstimatedGoldValue += 2L * (Incoming.CurrentHP + Incoming.CurrentST - Outgoing.CurrentHP - Outgoing.CurrentST);
            Params.AISpellPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedGoldValue);
            return true;
        }

        private static Player GetOwnerAfterTrade(TerrainSorcererStreet Territory, SpellActivationContext SpellContext)
        {
            if (Territory == SpellContext.Terrain)
            {
                return SpellContext.Target;
            }
            if (Territory == SpellContext.SecondaryTerrain)
            {
                return SpellContext.SpellUser;
            }
            return Territory.PlayerOwner;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            TerrainSorcererStreet SpellUserTerritory = TargetSpellContext.Terrain;
            TerrainSorcererStreet OpposingTerritory = TargetSpellContext.SecondaryTerrain;

            TerrainSorcererStreet First = SpellUserTerritory;
            TerrainSorcererStreet Second = OpposingTerritory;
            Player FirstOwner = First.PlayerOwner;
            Player SecondOwner = Second.PlayerOwner;
            Params.Map.DicTeam[FirstOwner.TeamIndex].DecreaseChainLevels(First.TerrainTypeIndex);
            Params.Map.DicTeam[SecondOwner.TeamIndex].DecreaseChainLevels(Second.TerrainTypeIndex);
            FirstOwner.ListSummonedCreature.Remove(First);
            SecondOwner.ListSummonedCreature.Remove(Second);
            First.PlayerOwner = SecondOwner;
            Second.PlayerOwner = FirstOwner;
            FirstOwner.ListSummonedCreature.Add(Second);
            SecondOwner.ListSummonedCreature.Add(First);
            Params.Map.DicTeam[FirstOwner.TeamIndex].IncreaseChainLevels(Second.TerrainTypeIndex);
            Params.Map.DicTeam[SecondOwner.TeamIndex].IncreaseChainLevels(First.TerrainTypeIndex);
            Params.Map.UpdateTotalMagic();
            return "Exchange territory owners";
        }

        protected override BaseEffect DoCopy()
        {
            return new ExchangeTerritoryOwnersEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
