using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can Step into difficult terrain. Greater difficult terrain still stops its Step.
    public sealed class PassiveStepsIntoDifficultTerrainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Steps Into Difficult Terrain";

        public PassiveStepsIntoDifficultTerrainEffect()
            : base(Name, false)
        {
        }

        public PassiveStepsIntoDifficultTerrainEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.StepsIntoDifficultTerrain = true;
            return "Steps into difficult terrain";
        }

        protected override BaseEffect DoCopy()
        {
            return new PassiveStepsIntoDifficultTerrainEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
