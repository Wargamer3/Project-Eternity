using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The meadow the hero wakes on (OpD_InitProcess2, game/title/op_d.cpp): each model, its place in tenths of a unit and its turn in degrees.
    /// </summary>
    public static class OpeningMeadowScenery
    {
        /// <summary>
        /// The hill, the village's edge, the flower and the sky.
        /// </summary>
        public static List<OpeningModelPlace> GetPlaces()
        {
            OpeningScenery Scenery = new OpeningScenery("", "opdat/norn4/seirei2.pak");
            Scenery.Add("b0403", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("e01g02_0", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("e01g03_0", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("e01g04_0", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("e01h06_2", "", 0f, 4.7424f, 79.274f, 0f, 0f, 0f);
            Scenery.Add("e01a02_2", "", 0f, 0f, 59.965f, 0f, 0f, 0f);
            Scenery.Add("flower", "", 0f, 0f, 0f, 0f, 0f, 0f);
            // The dome asks for a picture its pack does not hold (f01sky12): only its colours show, blue as the background at the top and white at the foot
            // (SkyColor). The import wrote them in its vertices, with a picture that is white where the dome reads it.
            Scenery.Add("e01s05_0", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("e01s01_0", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("e01s01_1", "", 104.195f, 3.399f, -150.395f, 0f, 0f, 0f);
            return Scenery.ListPlace;
        }
    }
}
