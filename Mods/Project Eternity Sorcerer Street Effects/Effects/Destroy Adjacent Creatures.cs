using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Destroys the creatures on the territories that touch the battle territory, whoever owns them.
    public sealed class DestroyAdjacentCreaturesEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Destroy Adjacent Creatures";

        public DestroyAdjacentCreaturesEffect()
            : base(Name, false)
        {
        }

        public DestroyAdjacentCreaturesEffect(SorcererStreetBattleParams Params)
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
            return Params.Map != null;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo Invader = Params.GlobalContext.InvaderCreature;
            foreach (TerrainSorcererStreet Territory in new List<TerrainSorcererStreet>(Params.Map.ListSummonedCreature))
            {
                if (Territory.DefendingCreature != Invader.Creature && BattleTerrainBonuses.IsAdjacent(Territory, Params.GlobalContext.BattleTerritory))
                {
                    Params.Map.KillCreature(Territory);
                }
            }

            Params.Map.UpdateTotalMagic();
            return "Explosion";
        }

        protected override BaseEffect DoCopy()
        {
            return new DestroyAdjacentCreaturesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
