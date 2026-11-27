using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReturnToGoldEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Return To Gold";

        public ReturnToGoldEffect()
            : base(Name, false)
        {
        }

        public ReturnToGoldEffect(SorcererStreetBattleParams Params)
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

        protected override string DoExecuteSorcererStreetEffect()
        {
            TerrainSorcererStreet ReleasedTerritory = LocalContext.ActiveTerrain;
            Player TerritoryOwner = ReleasedTerritory.PlayerOwner;
            int TerritoryValue = ReleasedTerritory.CurrentValue;
            Params.Map.RemoveSummonedCreature(ReleasedTerritory);
            ReleasedTerritory.LandLevel = 1;
            TerritoryOwner.Gold += TerritoryValue;
            Params.Map.UpdateTotalMagic();
            return "Return To Gold";
        }

        protected override BaseEffect DoCopy()
        {
            return new ReturnToGoldEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
