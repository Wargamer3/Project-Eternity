using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DowngradeHighestTerritoryEffect : SorcererStreetCreatureEffect
    {
        public static string Name = "Sorcerer Street Downgrade Highest Territory";

        public DowngradeHighestTerritoryEffect()
            : base(Name, false)
        {
        }

        public DowngradeHighestTerritoryEffect(SorcererStreetBattleParams Params)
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

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            ExpectedCreatureState.LandLevel = System.Math.Max(1, ExpectedCreatureState.LandLevel - 1);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;
            TargetTerritory.LandLevel = System.Math.Max(1, TargetTerritory.LandLevel - 1);
            Params.Map.UpdateTotalMagic();
            return "Downgrade highest territory";
        }

        protected override BaseEffect DoCopy()
        {
            return new DowngradeHighestTerritoryEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
