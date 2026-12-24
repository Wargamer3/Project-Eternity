using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The owner of the creature owns a territory next to the battle.
    /// </summary>
    public sealed class AdjacentTerritoryRequirement : SorcererStreetRequirement
    {
        public AdjacentTerritoryRequirement()
            : this(null)
        {
        }

        public AdjacentTerritoryRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Adjacent Territory", Params)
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
            SorcererStreetBattleContext Context = Params.GlobalContext;
            return BattleTerrainBonuses.CountAdjacentTerritories(Context.ListSummonedCreature, Context.ActiveTerrain, Context.SelfCreature.Owner) > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            return new AdjacentTerritoryRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
