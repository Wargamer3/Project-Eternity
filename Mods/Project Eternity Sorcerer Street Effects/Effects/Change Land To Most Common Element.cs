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

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return Params.Map.GetMostNumerousTerrainTypes(Params.GlobalSpellContext.Terrain).Count > 0;
        }

        public override void PreparePresentation()
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            System.Collections.Generic.IReadOnlyList<string> ListTerrainType = Params.Map.GetMostNumerousTerrainTypes(SpellContext.Terrain);
            string ChosenTerrainType = ListTerrainType[ProjectEternity.Core.RandomHelper.Next(ListTerrainType.Count)];
            Params.GlobalSpellContext = new SpellActivationContext(SpellContext, SpellContext.Target, null, SpellContext.Location, SpellContext.Terrain, null, ChosenTerrainType);
        }

        public override void PreloadContent()
        {
            SpellPresentation.PreloadTerrainChanges(Params.Map);
        }

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            ExpectedCreatureState.ListPossibleLandElement = Params.Map.GetMostNumerousTerrainTypes(ExpectedCreatureState.Territory);
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellActivationContext SpellTargets = LocalContext.RequireSelection();
            TerrainSorcererStreet TargetTerritory = SpellTargets.Terrain;
            string ChosenTerrainType = SpellTargets.TerrainType;
            foreach (string EligibleTerrainType in Params.Map.GetMostNumerousTerrainTypes(TargetTerritory))
            {
                if (EligibleTerrainType == ChosenTerrainType)
                {
                    Params.Map.ChangeTerrainElement(TargetTerritory, ChosenTerrainType);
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
