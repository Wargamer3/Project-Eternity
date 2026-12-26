using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Shows on the ground the areas that are about to go off in an action fight, each frame, until they do: in red those that would touch a player.
    public static class ActionAreaWarningDrawing
    {
        private static readonly Color DangerColor = new Color(255, 74, 30, 255);
        private static readonly Color OtherColor = new Color(120, 200, 255, 90);

        // ListViewer: the combatants of the players who see the field.
        public static void Add(ActionCombat Combat, List<PlayerCharacter> ListViewer, NavMapGameManager MapManager)
        {
            foreach (ActionAreaWarning ShownWarning in Combat.ListAreaWarning)
            {
                Color ShownColor = OtherColor;
                foreach (PlayerCharacter Viewer in ListViewer)
                {
                    if (ShownWarning.Threatens(Viewer))
                    {
                        ShownColor = DangerColor;
                    }
                }

                foreach (SpellDamageArea AreaPiece in ShownWarning.GetArea().GetPieces())
                {
                    Vector3 Shift = ChunkOrigin.Shift(AreaPiece.Frame);
                    List<Vector3> ListEdge = new List<Vector3>();
                    foreach (Vector3 EdgePoint in EncounterSpellZoneOutlines.GetEdge(AreaPiece))
                    {
                        ListEdge.Add(ChunkOrigin.ModelWorld(EdgePoint, Shift));
                    }

                    MapManager.AddGroundArea(new GroundArea(ChunkOrigin.ModelWorld(AreaPiece.Origin, Shift), ListEdge, ShownWarning.GetShare(), ShownColor));
                }
            }
        }
    }
}
