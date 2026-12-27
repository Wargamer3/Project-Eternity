using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class GrabbableBombMutator : DeathmatchMutator
    {
        public GrabbableBombMutator(DeathmatchParams Params)
            : base("Grabbable Bomb", "Add throw", Params)
        {
        }

        public override void OnSquadSelected(ActionPanel PanelOwner, int ActivePlayerIndex, int ActiveSquadIndex)
        {
            Terrain SquadTerrain = Params.Map.GetTerrain(Params.Map.ListPlayer[ActivePlayerIndex].ListSquad[ActiveSquadIndex].Position);

            foreach (PERAttack ActiveAttack in Params.Map.ListPERAttack)
            {
                if (ActiveAttack.IsOnGround && Params.Map.GetTerrain(ActiveAttack.Position) == SquadTerrain)
                {
                    PanelOwner.AddChoiceToCurrentPanel(new ActionPanelThrowBomb(Params.Map, ActivePlayerIndex, ActiveSquadIndex, ActiveAttack));
                    return;
                }
            }
        }
    }
}
