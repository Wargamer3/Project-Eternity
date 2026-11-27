using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeLandToMostCommonElementEffect : SorcererStreetCreatureEffect
    {
        public static string Name = "Sorcerer Street Change Land To Most Common Element";

        public ChangeLandToMostCommonElementEffect()
            : base(Name, false)
        {
        }

        public ChangeLandToMostCommonElementEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public static IReadOnlyList<string> GetMostNumerousTerrainTypes(SorcererStreetMap Map, TerrainSorcererStreet TargetTerritory)
        {
            string[] ArrayEligibleTerrainType =
            {
                "Earth",
                "Water",
                "Fire",
                "Air",
                "Neutral",
                TerrainSorcererStreet.MultiElement
            };

            if (TargetTerritory == null || TargetTerritory.PlayerOwner == null)
            {
                return Array.Empty<string>();
            }

            int[] ArrayOwnedTerrainCount = new int[ArrayEligibleTerrainType.Length];
            int HighestOwnedTerrainCount = 0;
            foreach (TerrainSorcererStreet OwnedTerritory in TargetTerritory.PlayerOwner.ListSummonedCreature)
            {
                int TerrainTypeIndex = Array.IndexOf(ArrayEligibleTerrainType, Map.TerrainHolder.ListTerrainType[OwnedTerritory.TerrainTypeIndex]);
                if (TerrainTypeIndex >= 0)
                {
                    ArrayOwnedTerrainCount[TerrainTypeIndex]++;
                    HighestOwnedTerrainCount = Math.Max(HighestOwnedTerrainCount, ArrayOwnedTerrainCount[TerrainTypeIndex]);
                }
            }

            if (HighestOwnedTerrainCount == 0)
            {
                return Array.Empty<string>();
            }

            List<string> ListMostNumerousTerrainType = new List<string>();
            for (int T = 0; T < ArrayEligibleTerrainType.Length; T++)
            {
                if (ArrayOwnedTerrainCount[T] == HighestOwnedTerrainCount)
                {
                    ListMostNumerousTerrainType.Add(ArrayEligibleTerrainType[T]);
                }
            }

            return ListMostNumerousTerrainType.ToArray();
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return GetMostNumerousTerrainTypes(Params.Map, Params.GlobalSpellContext.Terrain).Count > 0;
        }

        public override void MakeChoiceBeforeSpellAnimation()
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            IReadOnlyList<string> ListTerrainType = GetMostNumerousTerrainTypes(Params.Map, SpellContext.Terrain);
            SpellContext.TerrainType = ListTerrainType[ProjectEternity.Core.RandomHelper.Next(ListTerrainType.Count)];
        }

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            ExpectedCreatureState.ListPossibleLandElement = GetMostNumerousTerrainTypes(Params.Map, ExpectedCreatureState.Territory);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;
            string ChosenTerrainType = TargetSpellContext.TerrainType;
            foreach (string EligibleTerrainType in GetMostNumerousTerrainTypes(Params.Map, TargetTerritory))
            {
                if (EligibleTerrainType == ChosenTerrainType)
                {
                    ActionPanelTerrainChange.ChangeTerrainElement(Params.Map, TargetTerritory, ChosenTerrainType);
                    return "Land changed to " + ChosenTerrainType;
                }
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new ChangeLandToMostCommonElementEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
