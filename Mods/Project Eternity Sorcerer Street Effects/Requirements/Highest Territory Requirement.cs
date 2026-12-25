using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The territory is the one of its owner with the highest level. Among territories of the same level, it is the one with the most value.
    /// </summary>
    public sealed class HighestTerritoryRequirement : SorcererStreetRequirement
    {
        public HighestTerritoryRequirement()
            : this(null)
        {
        }

        public HighestTerritoryRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Highest Territory", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            TerrainSorcererStreet TargetTerritory = Params.GlobalContext.ActiveTerrain;
            TerrainSorcererStreet HighestTerritory = null;
            foreach (TerrainSorcererStreet OwnedTerritory in TargetTerritory.PlayerOwner.ListSummonedCreature)
            {
                if (HighestTerritory == null || OwnedTerritory.LandLevel > HighestTerritory.LandLevel
                    || (OwnedTerritory.LandLevel == HighestTerritory.LandLevel && OwnedTerritory.CurrentValue > HighestTerritory.CurrentValue))
                {
                    HighestTerritory = OwnedTerritory;
                }
            }

            return TargetTerritory == HighestTerritory;
        }

        public override BaseSkillRequirement Copy()
        {
            return new HighestTerritoryRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
