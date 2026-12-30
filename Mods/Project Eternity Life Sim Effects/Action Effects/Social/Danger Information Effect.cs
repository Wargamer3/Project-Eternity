using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The ways down into the dungeons the locals know of, and the creatures they saw around that would attack the asker.
    /// </summary>
    public sealed class DangerInformationEffect : InformationEffect
    {
        public const string DangerInformationEffectName = "Danger Information";
        private const string DungeonGateName = "Dungeon Gate";

        public DangerInformationEffect()
            : base(DangerInformationEffectName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            DangerInformationEffect LoadedEffect = new DangerInformationEffect();
            LoadedEffect.ReadFavor(BR);
            return LoadedEffect;
        }

        // A false answer sends the asker the other way.
        public override List<string> GetNews(PlayerCharacter Asker, int Town, bool IsTrue)
        {
            List<string> ListNews = new List<string>();
            Vector3 Corner = ChunkOrigin.Shift(Asker.SharedMapContex.CurrentMapInfo);
            Vector2 Here = new Vector2(Asker.Position.X + Corner.X, Asker.Position.Y + Corner.Z);
            foreach (Structure ActiveStructure in WorldStream.Structures.Structures)
            {
                foreach (FurnitureItem ActiveFurniture in ActiveStructure.Furniture)
                {
                    if (ActiveFurniture.Interaction == DungeonGateName)
                    {
                        Vector2 Gate = ActiveStructure.Origin + new Vector2(ActiveFurniture.Position.X, ActiveFurniture.Position.Y);
                        ListNews.Add("There is a way down into a dungeon, " + WorldDirections.GetText(Gate - Here, IsTrue) + ".");
                    }
                }
            }

            foreach (MapInfo LoadedChunk in ChunkCross.Maps)
            {
                Vector3 ChunkCorner = ChunkOrigin.Shift(LoadedChunk);
                foreach (PlayerCharacter Creature in LoadedChunk.People)
                {
                    if (TownLife.Game.Encounters.Relations.IsHostile(Creature, Asker))
                    {
                        Vector2 Place = new Vector2(Creature.Position.X + ChunkCorner.X, Creature.Position.Y + ChunkCorner.Z);
                        ListNews.Add("Someone saw " + Creature.Name + ", level " + Creature.Level + ", " + WorldDirections.GetText(Place - Here, IsTrue) + ".");
                    }
                }
            }

            return ListNews;
        }
    }
}
