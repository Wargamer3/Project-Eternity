using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when difficult terrain slows the opponent where it stands. A creature in flight is above it.
    public sealed class OpponentInDifficultTerrainRequirement : LifeSimRequirement
    {
        public OpponentInDifficultTerrainRequirement()
            : this(null)
        {
        }

        public OpponentInDifficultTerrainRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent In Difficult Terrain", Params)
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
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            return Opponent != null && Params.BattleContext.Fight.IsInDifficultTerrain(Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentInDifficultTerrainRequirement NewRequirement = new OpponentInDifficultTerrainRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
