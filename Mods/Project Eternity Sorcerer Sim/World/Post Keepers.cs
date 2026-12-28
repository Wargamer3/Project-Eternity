using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The people of the world who stand at their post, such as a merchant or the champion of a board. They turn to the sorcerer who comes close.
    /// </summary>
    public static class PostKeepers
    {
        private const float AttentionDistance = 14f * PracticeMath.UnitsPerMeter;
        // Farther from it, they are on their way there or back.
        private const float PostDistance = 1.5f * PracticeMath.UnitsPerMeter;

        public static void WelcomeVisitor(NavMapGameManager MapManager, PlayerCharacter Visitor, double Seconds)
        {
            Vector3 VisitorPoint = ArenaGround.GetWorldPosition(Visitor);
            foreach (MapInfo AwakeChunk in MapManager.UpdatedMaps)
            {
                foreach (PlayerCharacter Resident in AwakeChunk.People)
                {
                    bool IsFree = Resident != Visitor && Resident.SceneHold == null && Resident.Combat.CombatEncounter == null;
                    if (IsFree && Vector3.Distance(ArenaGround.GetWorldPosition(Resident), VisitorPoint) <= AttentionDistance && IsAtPost(Resident))
                    {
                        Turning.FacePerson(Resident, Visitor, Seconds);
                    }
                }
            }
        }

        private static bool IsAtPost(PlayerCharacter Resident)
        {
            MapInfo PostChunk;
            Vector3 Post;
            return WorkSchedule.GetShiftPost(Resident, out PostChunk, out Post) && PostChunk == Resident.SharedMapContex.CurrentMapInfo && Vector3.Distance(Post, Resident.Position) <= PostDistance;
        }
    }
}
