using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Norune on the festival's night and after the Dark Genie burned it (MapLoad and MapLoad2, game/title/op_c.cpp): each model, its shadow's, its place in
    /// tenths of a unit and its turn in degrees. A row without a model is another copy of the last one named.
    /// </summary>
    public static class OpeningNightScenery
    {
        /// <summary>
        /// The village on the festival's night.
        /// </summary>
        public static List<OpeningModelPlace> GetBuildings()
        {
            OpeningScenery Scenery = new OpeningScenery("opdat/norn2/", "");
            Scenery.Add("t0207", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("e01h01_0", "e01h01_s", -35f, 0f, -20f, 0f, 0f, 0f);
            Scenery.Add("e01h05_2", "", 50f, 0f, 20f, 0f, -90f, 0f);
            Scenery.Add("e01h11_2", "", 50f, 0f, -10f, 0f, -90f, 0f);
            Scenery.Add("e01h07_2", "", 5f, 0f, -20f, 0f, 0f, 0f);
            Scenery.Add("e01h08_2", "", -45f, 0f, -45f, 0f, 0f, 0f);
            Scenery.Add("e01h02_2", "", -60f, 0f, 30f, 0f, 90f, 0f);
            Scenery.Add("e01h06_2", "", 0f, 4.7424f, 79.274f, 0f, 0f, 0f);
            Scenery.Add("e01a02_1", "", 0f, 0f, 59.965f, 0f, 0f, 0f);
            Scenery.Add("t0002", "", -23.7809f, 0f, 19.8331f, 0f, -4.4f, 0f);
            Scenery.Add("", "", 23.1908f, 0f, 38.0943f, 0f, -170.971f, 0f);
            Scenery.Add("e01t01_0", "", -45f, 0.1f, -5f, 0f, 0f, 0f);
            Scenery.Add("e01t01_1", "", 65f, 0.1f, 45f, 0f, -90f, 0f);
            Scenery.Add("", "", 55f, 0.1f, 55f, 0f, -90f, 0f);
            Scenery.Add("", "", -45f, 0.1f, 55f, 0f, -90f, 0f);
            Scenery.Add("", "", 55f, 0.1f, 5f, 0f, -90f, 0f);
            Scenery.Add("e01c01_0", "", 25f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -45f, 0f, 5f, 0f, -90f, 0f);
            Scenery.Add("e01c02_0", "", -45f, 0f, 25f, 0f, 0f, 0f);
            Scenery.Add("", "", -45f, 0f, 15f, 0f, 0f, 0f);
            Scenery.Add("", "", -25f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -5f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -15f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 15f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 25f, 0f, -5f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, 0f, -15f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, 0f, -25f, 0f, 0f, 0f);
            Scenery.Add("e01c06_0", "", -45f, 0f, 35f, 0f, 180f, 0f);
            Scenery.Add("e01c07_0", "", -35f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 5f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("e01c08_0", "", 25f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -45f, -0.01f, 5f, 0f, -90f, 0f);
            Scenery.Add("", "", -45f, -0.01f, 25f, 0f, 0f, 0f);
            Scenery.Add("", "", -45f, -0.01f, 15f, 0f, 0f, 0f);
            Scenery.Add("", "", -25f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -5f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -15f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 15f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 25f, -0.01f, -5f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, -0.01f, -15f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, -0.01f, -25f, 0f, 0f, 0f);
            Scenery.Add("", "", -45f, -0.01f, 35f, 0f, 180f, 0f);
            Scenery.Add("", "", -35f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 5f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("e01w01_0", "", 25f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -45f, 0f, 5f, 0f, -90f, 0f);
            Scenery.Add("e01w02_0", "", -45f, 0f, 25f, 0f, 0f, 0f);
            Scenery.Add("", "", -45f, 0f, 15f, 0f, 0f, 0f);
            Scenery.Add("", "", -25f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -5f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -15f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 15f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 25f, 0f, -5f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, 0f, -15f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, 0f, -25f, 0f, 0f, 0f);
            Scenery.Add("e01w06_0", "", -45f, 0f, 35f, 0f, 180f, 0f);
            Scenery.Add("e01r02_0", "", -35f, 0.05f, -35f, 0f, 90f, 0f);
            Scenery.Add("", "", -25f, 0.05f, -35f, 0f, 90f, 0f);
            Scenery.Add("e01r02_0", "", -15f, 0.05f, -25f, 0f, 0f, 0f);
            Scenery.Add("", "", -5f, 0.05f, -5f, 0f, -90f, 0f);
            Scenery.Add("", "", -15f, 0.05f, -15f, 0f, 0f, 0f);
            Scenery.Add("", "", -25f, 0.05f, -5f, 0f, 90f, 0f);
            Scenery.Add("e01r03_0", "", -15f, 0.05f, -35f, 0f, 0f, 0f);
            Scenery.Add("", "", -15f, 0.05f, -5f, 0f, 180f, 0f);
            Scenery.Add("e01r06_0", "", -35f, 0.05f, -5f, 0f, 90f, 0f);
            Scenery.Add("", "", 5f, 0.05f, -5f, 0f, -90f, 0f);
            Scenery.Add("t0004", "", -32.9331f, 0.06f, 10.3033f, 0f, 0f, 0f);
            Scenery.Add("", "", -36.9302f, 0.06f, 10.3033f, 0f, 0f, 0f);
            Scenery.Add("", "", -36.9302f, 0.06f, -0.0916f, 0f, 0f, 0f);
            Scenery.Add("", "", -32.9331f, 0.06f, -0.0916f, 0f, 0f, 0f);
            Scenery.Add("", "", 3.0797f, 0.06f, -0.0916f, 0f, 0f, 0f);
            Scenery.Add("", "", 7.0849f, 0.06f, -0.0916f, 0f, 0f, 0f);
            Scenery.Add("", "", 7.0849f, 0.06f, 10.3125f, 0f, 0f, 0f);
            Scenery.Add("", "", 3.0797f, 0.06f, 10.3125f, 0f, 0f, 0f);
            Scenery.Add("t0213", "", 0f, 0f, 0f, 0f, 0f, 0f);
            return Scenery.ListPlace;
        }

        /// <summary>
        /// The night's sky, the fences, the bonfire and what stands around it.
        /// </summary>
        public static List<OpeningModelPlace> GetGround()
        {
            OpeningScenery Scenery = new OpeningScenery("opdat/norn2/", "");
            Scenery.Add("opdat/norn/t0006", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("t0001", "", -33.25f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", -23.25f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", -13.25f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", -3.25f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", 14.9146f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", 24.9146f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", 34.9146f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", 36.4833f, 0.03f, 17.4747f, 0f, -90f, 0f);
            Scenery.Add("", "", 36.4833f, 0.03f, 27.4747f, 0f, -90f, 0f);
            Scenery.Add("", "", 36.4833f, 0.03f, 37.4747f, 0f, -90f, 0f);
            Scenery.Add("", "", 36.4833f, 0.03f, 47.4747f, 0f, -90f, 0f);
            Scenery.Add("", "", 34.9598f, 0.03f, 52.2721f, 0f, -180f, 0f);
            Scenery.Add("", "", 25.8411f, 0.03f, 52.2721f, 0f, -180f, 0f);
            Scenery.Add("", "", 16.0658f, 0.03f, 52.2721f, 0f, -180f, 0f);
            Scenery.Add("", "", 6.657f, 0.03f, 52.2721f, 0f, -180f, 0f);
            Scenery.Add("", "", -6.7301f, 0.03f, 52.2721f, 0f, -180f, 0f);
            Scenery.Add("", "", -15.4243f, 0.03f, 52.2721f, 0f, -180f, 0f);
            Scenery.Add("", "", -24.5027f, 0.03f, 52.2721f, 0f, -180f, 0f);
            Scenery.Add("", "", -33.5025f, 0.03f, 52.2721f, 0f, -180f, 0f);
            Scenery.Add("", "", -35.0227f, 0.03f, 47.4712f, 0f, 90f, 0f);
            Scenery.Add("", "", -35.0227f, 0.03f, 37.4712f, 0f, 90f, 0f);
            Scenery.Add("", "", -35.0227f, 0.03f, 27.4712f, 0f, 90f, 0f);
            Scenery.Add("", "", -35.0227f, 0.03f, 17.4712f, 0f, 90f, 0f);
            Scenery.Add("t0003", "", -28.23f, 0.03f, 13.1174f, 0f, 0f, 0f);
            Scenery.Add("", "", -18.23f, 0.03f, 13.1174f, 0f, 0f, 0f);
            Scenery.Add("", "", -8.23f, 0.03f, 13.1174f, 0f, 0f, 0f);
            Scenery.Add("", "", 19.937f, 0.03f, 13.1174f, 0f, 0f, 0f);
            Scenery.Add("", "", 29.937f, 0.03f, 13.1174f, 0f, 0f, 0f);
            Scenery.Add("", "", 36.4365f, 0.03f, 22.4967f, 0f, -90f, 0f);
            Scenery.Add("", "", 36.4365f, 0.03f, 32.4967f, 0f, -90f, 0f);
            Scenery.Add("", "", 36.4365f, 0.03f, 42.4967f, 0f, -90f, 0f);
            Scenery.Add("", "", 31.6374f, 0.03f, 52.3176f, 0f, -180f, 0f);
            Scenery.Add("", "", 21.6374f, 0.03f, 52.3176f, 0f, -180f, 0f);
            Scenery.Add("", "", 11.6374f, 0.03f, 52.3176f, 0f, -180f, 0f);
            Scenery.Add("", "", -10.1013f, 0.03f, 52.3176f, 0f, -180f, 0f);
            Scenery.Add("", "", -20.1013f, 0.03f, 52.3176f, 0f, -180f, 0f);
            Scenery.Add("", "", -30.1013f, 0.03f, 52.3176f, 0f, -180f, 0f);
            Scenery.Add("", "", -34.9775f, 0.03f, 42.4508f, 0f, 90f, 0f);
            Scenery.Add("", "", -34.9775f, 0.03f, 32.4508f, 0f, 90f, 0f);
            Scenery.Add("", "", -34.9775f, 0.03f, 22.4508f, 0f, 90f, 0f);
            Scenery.Add("t0212", "", 0f, 0.02f, 30f, 0f, 0f, 0f);
            Scenery.Add("t0208", "", 0f, 0f, 29.999f, 0f, 0f, 0f);
            Scenery.Add("t0201", "", 8.1246f, 0f, 21.2374f, 0f, -190.452f, 0f);
            Scenery.Add("", "", 9.3114f, 0f, 21.4458f, 0f, -243.621f, 0f);
            Scenery.Add("", "", 9.8278f, 0f, 22.3789f, 0f, -237.204f, 0f);
            Scenery.Add("", "", 9.6149f, 1.2748f, 21.9196f, 0f, -237.777f, 0f);
            Scenery.Add("", "", -10.8524f, 0f, 38.0058f, 0f, 279.8325f, 0f);
            Scenery.Add("", "", -11.6807f, 0f, 36.7247f, 0f, 281.7807f, 0f);
            Scenery.Add("", "", -11.9794f, 0f, 37.8902f, 0f, 287.5107f, 0f);
            Scenery.Add("", "", -12.2587f, 0f, 39.046f, 0f, 288.9999f, 0f);
            Scenery.Add("", "", -10.9969f, 0f, 39.1231f, 0f, 280.291f, 0f);
            Scenery.Add("", "", 24.4449f, 0f, 28.8081f, 0f, -84.5684f, 0f);
            Scenery.Add("", "", 24.5097f, 1.2748f, 29.317f, 0f, -84.5684f, 0f);
            Scenery.Add("", "", 24.7114f, 0f, 29.8031f, 0f, -84.5684f, 0f);
            Scenery.Add("", "", 24.9802f, 1.2748f, 30.2274f, 0f, -84.5684f, 0f);
            Scenery.Add("", "", 25.2412f, 0f, 30.6682f, 0f, -84.5684f, 0f);
            Scenery.Add("t0202", "", 6.9352f, 0f, 22.8016f, 0f, -66.4631f, 0f);
            Scenery.Add("", "", -14.5591f, 0f, 35.5869f, 0f, 112.4143f, 0f);
            Scenery.Add("t0203", "", 8.5959f, 0f, 23.4822f, 0f, -49.7327f, 0f);
            Scenery.Add("", "", -13.0716f, 0f, 36.4929f, 0f, 129.2592f, 0f);
            Scenery.Add("", "", -14.4103f, 0f, 37.4364f, 0f, 112.5289f, 0f);
            Scenery.Add("t0204", "", -9.0122f, 0f, 20.8749f, 0f, -234.912f, 0f);
            Scenery.Add("", "", -9.9647f, 0f, 21.4127f, 0f, -227.234f, 0f);
            Scenery.Add("", "", -10.7374f, 0f, 22.1576f, 0f, -223.797f, 0f);
            Scenery.Add("", "", -9.4268f, 0.9971f, 21.1822f, 0f, -241.444f, 0f);
            Scenery.Add("", "", -10.3487f, 0.9971f, 21.8464f, 0f, -225.287f, 0f);
            Scenery.Add("", "", -9.8716f, 1.9904f, 21.4498f, 0f, -228.61f, 0f);
            Scenery.Add("", "", 12.8223f, 0f, 26.3336f, 0f, -343.545f, 0f);
            Scenery.Add("", "", 11.8478f, 0f, 26.9861f, 0f, -348.702f, 0f);
            Scenery.Add("", "", 11.9701f, 0f, 28.1885f, 0f, -354.661f, 0f);
            Scenery.Add("", "", 13.085f, 0f, 27.3741f, 0f, -346.983f, 0f);
            Scenery.Add("", "", 11.7334f, 0.9971f, 27.8052f, 0f, -348.358f, 0f);
            Scenery.Add("", "", 12.58f, 0.9971f, 26.905f, 0f, -337.013f, 0f);
            Scenery.Add("", "", 12.8088f, 0f, 38.6433f, 0f, -382.965f, 0f);
            Scenery.Add("", "", 11.6416f, 0f, 38.5285f, 0f, -388.121f, 0f);
            Scenery.Add("", "", 10.9726f, 0f, 39.535f, 0f, -394.08f, 0f);
            Scenery.Add("", "", 12.3514f, 0f, 39.6143f, 0f, -386.402f, 0f);
            Scenery.Add("", "", 11.0331f, 0.9971f, 39.0886f, 0f, -387.777f, 0f);
            Scenery.Add("", "", 12.2587f, 0.9971f, 38.9308f, 0f, -376.433f, 0f);
            Scenery.Add("t0205", "", -9.8702f, 2.9808f, 21.5102f, 0f, -140.374f, 0f);
            Scenery.Add("", "", -11.6688f, 1.2789f, 36.7089f, 0f, -61.7649f, 0f);
            Scenery.Add("", "", 12.4831f, 1.9258f, 26.9556f, 0f, -84.3394f, 0f);
            Scenery.Add("t0206", "", -4.3913f, 0f, 18.9443f, 0f, 18.3347f, 0f);
            Scenery.Add("", "", -13.2586f, 0f, 27.5378f, 0f, 77.6931f, 0f);
            Scenery.Add("", "", 4.648f, 0f, 19.1829f, 0f, -21.6578f, 0f);
            Scenery.Add("", "", 13.7675f, 0f, 33.1962f, 0f, -110.58f, 0f);
            return Scenery.ListPlace;
        }

        /// <summary>
        /// The burning village.
        /// </summary>
        public static List<OpeningModelPlace> GetRuins()
        {
            OpeningScenery Scenery = new OpeningScenery("", "opdat/norn3/norn3.pak");
            Scenery.Add("b0301", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("e01h01_1", "", -35f, 0f, -20f, 0f, 0f, 0f);
            Scenery.Add("e01h05_2", "", 50f, 0f, 20f, 0f, -90f, 0f);
            Scenery.Add("e01h11_2", "", 55f, 0f, -10f, 0f, -90f, 0f);
            Scenery.Add("e01h07_2", "", 5f, 0f, -20f, 0f, 0f, 0f);
            Scenery.Add("e01h02_2", "", -60f, 0f, 30f, 0f, 90f, 0f);
            Scenery.Add("e01h06_2", "", 0f, 4.7424f, 79.274f, 0f, 0f, 0f);
            Scenery.Add("e01a02_1", "", 0f, 0f, 59.965f, 0f, 0f, 0f);
            Scenery.Add("t0304", "", -5f, 0f, -45f, 0f, 0f, 0f);
            Scenery.Add("", "", -25f, 0f, -45f, 0f, 0f, 0f);
            Scenery.Add("t0305", "", 45f, 0f, -50f, 0f, 0f, 0f);
            Scenery.Add("t0002", "", -23.7809f, 0f, 19.8331f, 0f, -4.4f, 0f);
            Scenery.Add("", "", 23.1908f, 0f, 38.0943f, 0f, -170.971f, 0f);
            Scenery.Add("e01t01_0", "", -45f, 0.1f, -5f, 0f, 0f, 0f);
            Scenery.Add("", "", 65f, 0.1f, 45f, 0f, 0f, 0f);
            Scenery.Add("e01t01_1", "", 55f, 0.1f, -35f, 0f, -90f, 0f);
            Scenery.Add("", "", -45f, 0.1f, 55f, 0f, -90f, 0f);
            Scenery.Add("", "", -55f, 0.1f, 5f, 0f, -90f, 0f);
            Scenery.Add("e01c01_0", "", 25f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -45f, 0f, 5f, 0f, -90f, 0f);
            Scenery.Add("e01c02_0", "", -45f, 0f, 25f, 0f, 0f, 0f);
            Scenery.Add("", "", -45f, 0f, 15f, 0f, 0f, 0f);
            Scenery.Add("", "", -25f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -5f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -15f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 15f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 25f, 0f, -5f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, 0f, -15f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, 0f, -25f, 0f, 0f, 0f);
            Scenery.Add("e01c06_0", "", -45f, 0f, 35f, 0f, 180f, 0f);
            Scenery.Add("e01c07_0", "", -35f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 5f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("e01c08_0", "", 25f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -45f, -0.01f, 5f, 0f, -90f, 0f);
            Scenery.Add("", "", -45f, -0.01f, 25f, 0f, 0f, 0f);
            Scenery.Add("", "", -45f, -0.01f, 15f, 0f, 0f, 0f);
            Scenery.Add("", "", -25f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -5f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -15f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 15f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 25f, -0.01f, -5f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, -0.01f, -15f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, -0.01f, -25f, 0f, 0f, 0f);
            Scenery.Add("", "", -45f, -0.01f, 35f, 0f, 180f, 0f);
            Scenery.Add("", "", -35f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 5f, -0.01f, 5f, 0f, 90f, 0f);
            Scenery.Add("e01w01_0", "", 25f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -45f, 0f, 5f, 0f, -90f, 0f);
            Scenery.Add("e01w02_0", "", -45f, 0f, 25f, 0f, 0f, 0f);
            Scenery.Add("", "", -45f, 0f, 15f, 0f, 0f, 0f);
            Scenery.Add("", "", -25f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -5f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", -15f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 15f, 0f, 5f, 0f, 90f, 0f);
            Scenery.Add("", "", 25f, 0f, -5f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, 0f, -15f, 0f, 0f, 0f);
            Scenery.Add("", "", 25f, 0f, -25f, 0f, 0f, 0f);
            Scenery.Add("e01w06_0", "", -45f, 0f, 35f, 0f, 180f, 0f);
            Scenery.Add("e01r02_0", "", -35f, 0.05f, -35f, 0f, 90f, 0f);
            Scenery.Add("", "", -25f, 0.05f, -35f, 0f, 90f, 0f);
            Scenery.Add("e01r02_0", "", -15f, 0.05f, -25f, 0f, 0f, 0f);
            Scenery.Add("", "", -5f, 0.05f, -5f, 0f, -90f, 0f);
            Scenery.Add("", "", -15f, 0.05f, -15f, 0f, 0f, 0f);
            Scenery.Add("", "", -25f, 0.05f, -5f, 0f, 90f, 0f);
            Scenery.Add("e01r03_0", "", -15f, 0.05f, -35f, 0f, 0f, 0f);
            Scenery.Add("", "", -15f, 0.05f, -5f, 0f, 180f, 0f);
            Scenery.Add("e01r06_0", "", -35f, 0.05f, -5f, 0f, 90f, 0f);
            Scenery.Add("", "", 5f, 0.05f, -5f, 0f, -90f, 0f);
            Scenery.Add("t0302", "", 2.9721f, 0.06f, -0.6331f, 0f, 36.2109f, 0f);
            Scenery.Add("", "", 7.2685f, 0.06f, 11.4402f, 0f, -116.883f, 0f);
            Scenery.Add("", "", 2.9715f, 0.06f, 12.3798f, 0f, 135.9057f, 0f);
            Scenery.Add("", "", 7.6022f, 0.06f, -3.0402f, 0f, 75.5158f, 0f);
            Scenery.Add("", "", -35.9097f, 0.06f, 12.6724f, 0f, 145.6459f, 0f);
            Scenery.Add("t0213", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("t0306", "", 45f, 0f, 50f, 0f, 90f, 0f);
            Scenery.Add("t0307", "", 45f, 0f, 50f, 0f, 180f, 0f);
            return Scenery.ListPlace;
        }

        /// <summary>
        /// What is left around the bonfire.
        /// </summary>
        public static List<OpeningModelPlace> GetRuinedGround()
        {
            OpeningScenery Scenery = new OpeningScenery("", "opdat/norn3/norn3.pak");
            Scenery.Add("t0006", "", 0f, 0f, 0f, 0f, 0f, 0f);
            Scenery.Add("t0001", "", -33.25f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", -23.25f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", -3.25f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", 14.9146f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", 24.9146f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", 34.9146f, 0.03f, 13.0707f, 0f, 0f, 0f);
            Scenery.Add("", "", 36.4833f, 0.03f, 17.4747f, 0f, -90f, 0f);
            Scenery.Add("", "", 6.657f, 0.03f, 52.2721f, 0f, -180f, 0f);
            Scenery.Add("", "", -24.5027f, 0.03f, 52.2721f, 0f, -180f, 0f);
            Scenery.Add("", "", -33.5025f, 0.03f, 52.2721f, 0f, -180f, 0f);
            Scenery.Add("", "", -35.0227f, 0.03f, 37.4712f, 0f, 90f, 0f);
            Scenery.Add("", "", -35.0227f, 0.03f, 27.4712f, 0f, 90f, 0f);
            Scenery.Add("t0301", "", -35.6934f, 0f, 20.4342f, 0f, 130f, 0f);
            Scenery.Add("", "", -32.5089f, 0f, 46.7067f, 0f, -74.3699f, 0f);
            Scenery.Add("", "", -10.4729f, 0f, 13.2973f, 0f, 79.7557f, 0f);
            Scenery.Add("", "", 15.1651f, 0f, 54.5186f, 0f, 207f, 0f);
            Scenery.Add("", "", 35.441f, 0f, 28.889f, 0f, 156.3029f, 0f);
            Scenery.Add("", "", -6.7649f, 0f, 49.889f, 0f, 17.6471f, 0f);
            Scenery.Add("", "", -17.6795f, 0f, 54.369f, 0f, 105.768f, 0f);
            Scenery.Add("", "", 34.153f, 0f, 39.193f, 0f, 42.628f, 0f);
            Scenery.Add("", "", 28.736f, 0f, 55.7777f, 0f, 121.467f, 0f);
            Scenery.Add("t0003", "", -28.23f, 0.03f, 13.1174f, 0f, 0f, 0f);
            Scenery.Add("", "", 19.937f, 0.03f, 13.1174f, 0f, 0f, 0f);
            Scenery.Add("", "", 29.937f, 0.03f, 13.1174f, 0f, 0f, 0f);
            Scenery.Add("", "", -30.1013f, 0.03f, 52.3176f, 0f, -180f, 0f);
            Scenery.Add("t0212", "", 0f, 0.02f, 30f, 0f, 0f, 0f);
            Scenery.Add("t0208", "", 0f, 0f, 29.999f, 0f, 0f, 0f);
            Scenery.Add("t0201", "", 9.8278f, 0f, 22.3789f, 0f, -237.204f, 0f);
            Scenery.Add("", "", -11.6807f, 0f, 36.7247f, 0f, 281.7807f, 0f);
            Scenery.Add("t0303", "", 5.6932f, 0f, 21.7183f, 0f, -40f, 0f);
            Scenery.Add("", "", 8.0326f, 0f, 25.0416f, 0f, 57f, 0f);
            Scenery.Add("", "", 8.1469f, 0f, 18.4168f, 0f, 77f, 0f);
            Scenery.Add("", "", -11.9749f, 0f, 34.2407f, 0f, 157f, 0f);
            Scenery.Add("", "", -10.5469f, 0f, 36.1527f, 0f, 217f, 0f);
            Scenery.Add("", "", -18.8727f, 0f, 32.604f, 0f, 40f, 0f);
            Scenery.Add("", "", 12.1088f, 0f, 43.2429f, 0f, -55f, 0f);
            Scenery.Add("", "", -25.5735f, 0f, 30.4597f, 0f, -52f, 0f);
            Scenery.Add("", "", -27.1088f, 0f, 29.2536f, 0f, 22f, 0f);
            Scenery.Add("", "", -28.1088f, 0f, 33.4081f, 0f, 78f, 0f);
            Scenery.Add("t0202", "", 6.9352f, 0f, 22.8016f, 0f, -66.4631f, 0f);
            Scenery.Add("", "", -14.5591f, 0f, 35.5869f, 0f, 112.4143f, 0f);
            Scenery.Add("t0203", "", 8.5959f, 0f, 23.4822f, 0f, -49.7327f, 0f);
            Scenery.Add("", "", -13.0716f, 0f, 36.4929f, 0f, 129.2592f, 0f);
            Scenery.Add("", "", -14.4103f, 0f, 37.4364f, 0f, 112.5289f, 0f);
            Scenery.Add("t0204", "", 19.0043f, 0f, 20.5515f, 0f, 18.2201f, 0f);
            Scenery.Add("", "", 23.1962f, 0f, 27.52f, 0f, 71.7343f, 0f);
            Scenery.Add("", "", 19.0335f, 0f, 22.3668f, 0f, 39.5341f, 0f);
            Scenery.Add("", "", 15.9599f, 0f, 27.5015f, 0f, -11.6883f, 0f);
            Scenery.Add("", "", -11.7777f, 0f, 28.0256f, 0f, -16.9596f, 0f);
            Scenery.Add("", "", -8.2194f, 0f, 22.6732f, 0f, -23.3767f, 0f);
            Scenery.Add("", "", -8.9274f, 0f, 17.7011f, 0f, 28.9917f, 0f);
            Scenery.Add("", "", -15.2388f, 0f, 22.5856f, 0f, -15.5854f, 0f);
            Scenery.Add("", "", -12.4433f, 0f, 23.0674f, 0f, 15.2407f, 0f);
            Scenery.Add("", "", -11.3862f, 0f, 21.697f, 0f, -10.657f, 0f);
            Scenery.Add("", "", 11.704f, 0f, 38.1355f, 0f, -45.7425f, 0f);
            Scenery.Add("", "", 14.5128f, 0f, 38.3406f, 0f, -16.272f, 0f);
            Scenery.Add("", "", 10.6253f, 0f, 40.4613f, 0f, 25.3247f, 0f);
            Scenery.Add("", "", -21.0844f, 0f, 38.2517f, 0f, 50f, 0f);
            Scenery.Add("t0205", "", -11.6688f, 1.2789f, 36.7089f, 0f, -61.7649f, 0f);
            Scenery.Add("t0206", "", -4.3913f, 0f, 18.9443f, 0f, 18.3347f, 0f);
            Scenery.Add("", "", 13.2586f, 0f, 33.1962f, 0f, 110.58f, 0f);
            return Scenery.ListPlace;
        }
    }
}
