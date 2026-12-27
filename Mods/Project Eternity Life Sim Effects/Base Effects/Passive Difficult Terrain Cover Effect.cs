using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can Take Cover in difficult terrain, even with nothing large enough to get behind.
    public sealed class PassiveDifficultTerrainCoverEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Difficult Terrain Cover";

        public PassiveDifficultTerrainCoverEffect()
            : base(Name, false)
        {
        }

        public PassiveDifficultTerrainCoverEffect(LifeSimCharacterParams Params)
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

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.CoversInDifficultTerrain = true;
            return "Cover in difficult terrain";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveDifficultTerrainCoverEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
