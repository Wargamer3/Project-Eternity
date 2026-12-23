using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A cloud layer of a sky that turns by itself (SKY_ANIME, SKYB_ANIME).
    /// </summary>
    public class GridSkyTurn
    {
        public readonly int Band;
        public readonly string NodeName;

        /// <summary>
        /// Radians in a tick.
        /// </summary>
        public readonly float Speed;

        public GridSkyTurn(int Band, string NodeName, float Speed)
        {
            this.Band = Band;
            this.NodeName = NodeName;
            this.Speed = Speed;
        }
    }

    /// <summary>
    /// The info.cfg of a .sky pack (mapsky.cpp): the clouds, the sun and the sky behind them of each part of the day, and how they turn.
    /// </summary>
    public class GridSkyScript
    {
        public const int BandCount = 4;

        /// <summary>
        /// The models over the sun and those behind it, by part of the day; an empty name draws nothing.
        /// </summary>
        public readonly string[] ArraySkyName;
        public readonly string[] ArrayBackName;
        public readonly string[] ArraySunName;
        public readonly float[] ArraySkySpeed;
        public readonly float[] ArrayBackSpeed;
        public readonly List<GridSkyTurn> ListSkyTurn;
        public readonly List<GridSkyTurn> ListBackTurn;

        public GridSkyScript()
        {
            ArraySkyName = new string[] { string.Empty, string.Empty, string.Empty, string.Empty };
            ArrayBackName = new string[] { string.Empty, string.Empty, string.Empty, string.Empty };
            ArraySunName = new string[] { string.Empty, string.Empty, string.Empty, string.Empty };
            ArraySkySpeed = new float[BandCount];
            ArrayBackSpeed = new float[BandCount];
            ListSkyTurn = new List<GridSkyTurn>();
            ListBackTurn = new List<GridSkyTurn>();
        }

        public static GridSkyScript Parse(string Text)
        {
            GridSkyScript NewScript = new GridSkyScript();
            List<string> ListStack = new List<string>();
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(Text))
            {
                ActiveStatement.PushArguments(ListStack);
                int Band = ActiveStatement.GetInteger(0);
                if (Band < 0 || Band >= BandCount)
                {
                    continue;
                }

                string Name = ActiveStatement.GetText(1);
                float Speed = MathHelper.ToRadians(ActiveStatement.GetNumber(2));
                switch (ActiveStatement.Tag)
                {
                    case "SKY_MDS":
                        NewScript.ArraySkyName[Band] = Name;
                        NewScript.ArraySkySpeed[Band] = Speed;
                        break;

                    case "SKYB_MDS":
                        NewScript.ArrayBackName[Band] = Name;
                        NewScript.ArrayBackSpeed[Band] = Speed;
                        break;

                    case "SUN_MDS":
                        NewScript.ArraySunName[Band] = Name;
                        break;

                    case "SKY_ANIME":
                        NewScript.ListSkyTurn.Add(new GridSkyTurn(Band, Name, Speed));
                        break;

                    case "SKYB_ANIME":
                        NewScript.ListBackTurn.Add(new GridSkyTurn(Band, Name, Speed));
                        break;
                }
            }

            return NewScript;
        }
    }
}
