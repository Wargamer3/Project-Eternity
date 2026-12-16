using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class Area
    {
        public string Name;
        public List<TerrainSorcererStreet> ListTerrainInArea;

        public Area(string Name)
        {
            ListTerrainInArea = new List<TerrainSorcererStreet>();
            this.Name = Name;
        }
    }
}
