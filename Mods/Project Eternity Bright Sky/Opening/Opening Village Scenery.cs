using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Norune by day as the opening lays it out (OpB_InitProcess, game/title/op_b.cpp): each model, its shadow's, its place in tenths of a unit and its
    /// turn in degrees. A row without a model is another copy of the last one named.
    /// </summary>
    public static class OpeningVillageScenery
    {
        /// <summary>
        /// The village's houses, trees, rocks and torches.
        /// </summary>
        public static List<OpeningModelPlace> GetBuildings()
        {
            OpeningScenery Scenery = new OpeningScenery("opdat/norn/", "");
            Scenery.Add("t0005", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("e01h01_0", "e01h01_s", -35f, 0f, -10f, 0f, 0f, 0f);
            Scenery.Add("e01h03_2", "e01h03_s", -15f, 0f, -50f, 0f, 0f, 0f);
            Scenery.Add("e01h10_2", "e01h10_s", 15f, 0f, -50f, 0f, 0f, 0f);
            Scenery.Add("e01h07_0", "e01h07_s", 5f, 0f, -10f, 0f, 0f, 0f);
            Scenery.Add("e01h08_2", "e01h08_s", -45f, 0f, -35f, 0f, 0f, 0f);
            Scenery.Add("t0002", "", -35f, 0f, -55f, 0f, 0f, 0f);
            Scenery.Add("", "", -55f, 0f, -45f, 0f, 0f, 0f);
            Scenery.Add("e01t01_0", "", -5f, 0.1f, 5f, 0f, 0f, 0f);
            Scenery.Add("e01t01_1", "", 15f, 0.1f, 5f, 0f, 0f, 0f);
            Scenery.Add("", "", -55f, 0.1f, 15f, 0f, 0f, 0f);
            Scenery.Add("e01t01_2", "", -45f, 0.1f, -55f, 0f, 0f, 0f);
            Scenery.Add("", "", -55f, 0.1f, -65f, 0f, 0f, 0f);
            Scenery.Add("", "", -45f, 0.1f, -65f, 0f, 0f, 0f);
            Scenery.Add("", "", -35f, 0.1f, -65f, 0f, 0f, 0f);
            Scenery.Add("", "", -5f, 0.1f, -75f, 0f, 0f, 0f);
            Scenery.Add("", "", 5f, 0.1f, -75f, 0f, 0f, 0f);
            Scenery.Add("", "", 15f, 0.1f, -65f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, 0.1f, -65f, 0f, 0f, 0f);
            Scenery.Add("", "", 35f, 0.1f, -55f, 0f, 0f, 0f);
            Scenery.Add("e01c01_0", "", 25f, 0f, -35f, 0f, 180f, 0f);
            Scenery.Add("", "", -55f, 0f, -25f, 0f, 90f, 0f);
            Scenery.Add("", "", -55f, 0f, -25f, 0f, -90f, 0f);
            Scenery.Add("e01c02_0", "", -25f, 0f, -35f, 0f, 90f, 0f);
            Scenery.Add("", "", -5f, 0f, -35f, 0f, 90f, 0f);
            Scenery.Add("", "", 5f, 0f, -35f, 0f, 90f, 0f);
            Scenery.Add("", "", 15f, 0f, -35f, 0f, 90f, 0f);
            Scenery.Add("", "", 25f, 0f, -15f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, 0f, -5f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, 0f, 5f, 0f, 0f, 0f);
            Scenery.Add("", "", 15f, 0f, 15f, 0f, 90f, 0f);
            Scenery.Add("", "", -5f, 0f, 15f, 0f, 90f, 0f);
            Scenery.Add("", "", -15f, 0f, 15f, 0f, 90f, 0f);
            Scenery.Add("", "", -35f, 0f, 15f, 0f, 90f, 0f);
            Scenery.Add("", "", -45f, 0f, 25f, 0f, 0f, 0f);
            Scenery.Add("", "", -45f, 0f, 35f, 0f, 0f, 0f);
            Scenery.Add("", "", -45f, 0f, 45f, 0f, 0f, 0f);
            Scenery.Add("e01c06_0", "", -35f, 0f, -35f, 0f, 90f, 0f);
            Scenery.Add("e01c07_0", "", -15f, 0f, -35f, 0f, -90f, 0f);
            Scenery.Add("", "", 25f, 0f, -25f, 0f, 0f, 0f);
            Scenery.Add("", "", 5f, 0f, 15f, 0f, 90f, 0f);
            Scenery.Add("", "", 0f, 0f, 15f, 0f, 90f, 0f);
            Scenery.Add("e01r01_0", "", -55f, 0.05f, -35f, 0f, -90f, 0f);
            Scenery.Add("", "", -55f, 0.05f, -25f, 0f, 90f, 0f);
            Scenery.Add("e01r02_0", "", -45f, 0.05f, -25f, 0f, 90f, 0f);
            Scenery.Add("", "", -35f, 0.05f, -25f, 0f, 90f, 0f);
            Scenery.Add("", "", -25f, 0.05f, -25f, 0f, 90f, 0f);
            Scenery.Add("", "", -5f, 0.05f, -25f, 0f, 90f, 0f);
            Scenery.Add("", "", 5f, 0.05f, -25f, 0f, 90f, 0f);
            Scenery.Add("", "", 15f, 0.05f, -25f, 0f, 90f, 0f);
            Scenery.Add("", "", -15f, 0.05f, -15f, 0f, 0f, 0f);
            Scenery.Add("e01r03_0", "", -15f, 0.05f, -25f, 0f, 0f, 0f);
            Scenery.Add("e01r06_0", "", -65f, 0.05f, -35f, 0f, 90f, 0f);
            Scenery.Add("", "", -15f, 0.05f, -5f, 0f, 180f, 0f);
            Scenery.Add("t0004", "", -22.9331f, 0.05f, 9.8816f, 0f, 0f, 0f);
            Scenery.Add("", "", -26.9302f, 0.05f, 9.8816f, 0f, 0f, 0f);
            Scenery.Add("", "", -26.9302f, 0.05f, 20.2919f, 0f, 0f, 0f);
            Scenery.Add("", "", -22.9331f, 0.05f, 20.2919f, 0f, 0f, 0f);
            Scenery.Add("", "", 3.0797f, 0.05f, 20.2919f, 0f, 0f, 0f);
            Scenery.Add("", "", 7.0849f, 0.05f, 20.2919f, 0f, 0f, 0f);
            Scenery.Add("", "", 7.0849f, 0.05f, 9.8816f, 0f, 0f, 0f);
            Scenery.Add("", "", 3.0797f, 0.05f, 9.8816f, 0f, 0f, 0f);
            Scenery.Add("", "", 19.8785f, 0.05f, -22.8436f, 0f, 0f, 0f);
            Scenery.Add("", "", 19.8785f, 0.05f, -27.0007f, 0f, 0f, 0f);
            Scenery.Add("", "", -12.8131f, 0.05f, -28.8014f, 0f, 0f, 0f);
            Scenery.Add("", "", -16.9416f, 0.05f, -28.8014f, 0f, 0f, 0f);
            Scenery.Add("e01g02_0", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("e01g03_0", "", 0f, 0f, 0f, 0f, 0f, 0f);
            return Scenery.ListPlace;
        }

        /// <summary>
        /// The sky, the river's banks and the fences.
        /// </summary>
        public static List<OpeningModelPlace> GetGround()
        {
            OpeningScenery Scenery = new OpeningScenery("opdat/norn/", "");
            Scenery.Add("t0006", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("t0001", "", -25.0203f, 0.03f, -21.3403f, 0f, 0f, 0f);
            Scenery.Add("", "", -35.0203f, 0.03f, -21.3403f, 0f, 0f, 0f);
            Scenery.Add("", "", -45.0203f, 0.03f, -21.3403f, 0f, 0f, 0f);
            Scenery.Add("", "", -55.0203f, 0.03f, -21.3403f, 0f, 0f, 0f);
            Scenery.Add("", "", -45.0203f, 0.03f, -28.3403f, 0f, 0f, 0f);
            Scenery.Add("", "", -35.0203f, 0.03f, -28.3403f, 0f, 0f, 0f);
            Scenery.Add("", "", -25.0203f, 0.03f, -28.3403f, 0f, 0f, 0f);
            Scenery.Add("", "", -5.0203f, 0.03f, -28.3403f, 0f, 0f, 0f);
            Scenery.Add("", "", 4.9797f, 0.03f, -28.3403f, 0f, 0f, 0f);
            Scenery.Add("", "", 14.9797f, 0.03f, -21.3403f, 0f, 0f, 0f);
            Scenery.Add("", "", 14.9797f, 0.03f, -28.3403f, 0f, 0f, 0f);
            Scenery.Add("", "", 4.9797f, 0.03f, -21.3403f, 0f, 0f, 0f);
            Scenery.Add("", "", -5.0203f, 0.03f, -21.3403f, 0f, 0f, 0f);
            Scenery.Add("t0003", "", -50f, 0.03f, -21.2932f, 0f, 0f, 0f);
            Scenery.Add("", "", -40f, 0.03f, -21.2932f, 0f, 0f, 0f);
            Scenery.Add("", "", -30f, 0.03f, -21.2932f, 0f, 0f, 0f);
            Scenery.Add("", "", 0f, 0.03f, -21.2932f, 0f, 0f, 0f);
            Scenery.Add("", "", 10f, 0.03f, -21.2932f, 0f, 0f, 0f);
            Scenery.Add("", "", 10f, 0.03f, -28.2932f, 0f, 0f, 0f);
            Scenery.Add("", "", -30f, 0.03f, -28.2932f, 0f, 0f, 0f);
            Scenery.Add("", "", 0f, 0.03f, -28.2932f, 0f, 0f, 0f);
            Scenery.Add("", "", -40f, 0.03f, -28.2932f, 0f, 0f, 0f);
            return Scenery.ListPlace;
        }
    }
}
