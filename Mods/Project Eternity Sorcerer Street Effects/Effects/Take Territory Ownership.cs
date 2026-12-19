using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TakeTerritoryOwnershipEffect : SorcererStreetEffect
    {
        public const string Name = "Sorcerer Street Take Territory Ownership";

        public TakeTerritoryOwnershipEffect()
            : this(null)
        {
        }

        public TakeTerritoryOwnershipEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public static void ChangeTerritoryOwner(SorcererStreetMap Map, TerrainSorcererStreet TargetTerritory, Player NewOwner)
        {
            Player PreviousOwner = TargetTerritory.PlayerOwner;
            if (NewOwner == PreviousOwner)
            {
                return;
            }

            PreviousOwner.ListSummonedCreature.Remove(TargetTerritory);
            Map.DicTeam[PreviousOwner.TeamIndex].DecreaseChainLevels(TargetTerritory.TerrainTypeIndex);
            TargetTerritory.PlayerOwner = NewOwner;
            NewOwner.ListSummonedCreature.Add(TargetTerritory);
            Map.DicTeam[NewOwner.TeamIndex].IncreaseChainLevels(TargetTerritory.TerrainTypeIndex);
            Map.UpdateTotalMagic();
            Map.RefreshLandBorders();
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            AIExpectedCreatureState ExpectedCreatureState = Preview.ExpectedCreatureState;
            if (Preview.SpellContext == null || ExpectedCreatureState == null)
            {
                return false;
            }

            if (ExpectedCreatureState.Owner.TeamIndex != Preview.SpellContext.SpellUser.TeamIndex)
            {
                TerrainSorcererStreet TakenTerritory = ExpectedCreatureState.Territory;
                long TerritoryValue = Math.Max(TakenTerritory.BaseValue, TakenTerritory.CurrentValue);
                Preview.ResourceEstimates.AddBoardGoldEstimate(TerritoryValue * 2);
            }

            return true;
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            ChangeTerritoryOwner(Params.Map, TargetSpellContext.Terrain, TargetSpellContext.SpellUser);
            return "Take Territory Ownership";
        }

        protected override BaseEffect DoCopy()
        {
            return new TakeTerritoryOwnershipEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
