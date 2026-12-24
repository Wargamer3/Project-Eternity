using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The spell user passes a tower from afar, but not the last one of the lap.
    /// </summary>
    public sealed class PassTargetCheckpointEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Pass Target Checkpoint";

        public PassTargetCheckpointEffect()
            : this(null)
        {
        }

        public PassTargetCheckpointEffect(SorcererStreetBattleParams Params)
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
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            if (SpellContext.Terrain == null || !TowerTerrain.TryGetCheckpoint(GetTerrainType(SpellContext.Terrain), out SorcererStreetMap.Checkpoints TargetCheckpoint))
            {
                return false;
            }

            int MissingCheckpointCount = 0;
            foreach (SorcererStreetMap.Checkpoints LapCheckpoint in Params.Map.ListCheckpoint)
            {
                if (!SpellContext.SpellUser.ListPassedCheckpoint.Contains(LapCheckpoint))
                {
                    MissingCheckpointCount++;
                }
            }

            return MissingCheckpointCount > 1 && !SpellContext.SpellUser.ListPassedCheckpoint.Contains(TargetCheckpoint);
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }


            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetNextLapBonus(Params.Map, SpellContext.SpellUser) / (Params.Map.ListCheckpoint.Count + 1));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            if (TowerTerrain.TryGetCheckpoint(GetTerrainType(LocalContext.ActiveTerrain), out SorcererStreetMap.Checkpoints PassedCheckpoint))
            {
                LocalContext.SpellContext.SpellUser.ListPassedCheckpoint.Add(PassedCheckpoint);
            }

            return "Passed the tower";
        }

        private string GetTerrainType(TerrainSorcererStreet Tower)
        {
            return Params.Map.TerrainHolder.ListTerrainType[Tower.TerrainTypeIndex];
        }

        protected override BaseEffect DoCopy()
        {
            return new PassTargetCheckpointEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
