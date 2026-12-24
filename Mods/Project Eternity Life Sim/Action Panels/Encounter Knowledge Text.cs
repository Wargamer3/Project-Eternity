using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the viewer's side recalled about the creature a list of targets points at, under that list.
    public static class EncounterKnowledgeText
    {
        const int Left = 40;
        const int TopMargin = 8;
        const int LineHeight = 22;
        const int LineWidth = 600;

        // Top: where the list ends.
        public static void Draw(CustomSpriteBatch g, Skirmish Fight, PlayerCharacter Viewer, PlayerCharacter Creature, int Top)
        {
            int LineTop = Top + TopMargin;
            foreach (string FactText in Fight.Knowledge.GetFacts(Viewer.Combat.Side, Creature))
            {
                foreach (string TextLine in TextHelper.FitToWidth(TextHelper.fntShadowFont, FactText, LineWidth))
                {
                    TextHelper.DrawText(g, TextLine, new Vector2(Left, LineTop), Color.LightSkyBlue);
                    LineTop += LineHeight;
                }
            }
        }
    }
}
