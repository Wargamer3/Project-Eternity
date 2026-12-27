using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class DestructibleTerrain
    {
        public InteractiveProp OwnerProp;//The prop saves its terrain itself, null when the terrain belongs to the map
        public Terrain ReplacementTerrain;
        public DrawableTile ReplacementTile;
        public int RemainingHP;
        public int MaxHP;
        public int Defense;//Used to determine what can damage it

        public void DamageTile()
        {
            --RemainingHP;

            if (RemainingHP <= 0)
            {
            }
            else
            {
                UpdateTile();
            }
        }

        public void UpdateTile()
        {
            ReplacementTile.Origin.X -= ReplacementTile.Origin.Width;
        }

        public static void UpdateAllTemporaryTerrain(DeathmatchMap ActiveMap)
        {
            ActiveMap.DicTemporaryTerrain.Clear();
        }
    }
}
