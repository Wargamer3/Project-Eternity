using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Turns the sails of every windmill of the world. They are pieces of the buildings around the player, apart from the towers.
    /// </summary>
    public sealed class WindmillSails
    {
        private const string SailsFileName = "Windmill Sails.glb";
        // Buildings come and go with the places the player walks through.
        private const double SearchSeconds = 2d;
        // In radians.
        private const float TurnPerSecond = 0.6f;

        private readonly List<BuildingItem> ListSails;
        private double SearchDelay;

        public WindmillSails()
        {
            ListSails = new List<BuildingItem>();
        }

        public void Update(double Seconds)
        {
            SearchDelay -= Seconds;
            if (SearchDelay <= 0d)
            {
                SearchDelay = SearchSeconds;
                FindSails();
            }

            foreach (BuildingItem TurningSails in ListSails)
            {
                // The property would tell the whole building that its shape changed, and its light would be computed again.
                TurningSails.Body.Roll = MathHelper.WrapAngle(TurningSails.Body.Roll + TurnPerSecond * Convert.ToSingle(Seconds));
            }
        }

        private void FindSails()
        {
            ListSails.Clear();
            foreach (Structure WorldStructure in WorldStream.Structures.Structures)
            {
                foreach (BuildingItem WorldPiece in WorldStructure.Buildings)
                {
                    if (WorldPiece.Model != null && WorldPiece.Model.EndsWith(SailsFileName, StringComparison.Ordinal))
                    {
                        ListSails.Add(WorldPiece);
                    }
                }
            }
        }
    }
}
