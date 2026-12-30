using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The way a creature went since the spell was cast on it, shown on the ground.
    public sealed class GlitteringTrail : SpellTrace
    {
        private const float StepFeet = 5f;
        // A longer step is a teleportation: the trail goes on from there.
        private const float LongestStepFeet = 30f;
        private const float ShownFeet = 250f;
        private const int MostPoints = 4000;
        private const float WidthUnits = 3f;

        private static readonly Color TrailColor = new Color(255, 225, 130, 190);

        private readonly PlayerCharacter Creature;
        // In the world, the oldest first.
        private readonly List<Vector3> ListPoint;

        public GlitteringTrail(PlayerCharacter Creature)
        {
            this.Creature = Creature;
            ListPoint = new List<Vector3>();
        }

        public int GetPointCount()
        {
            return ListPoint.Count;
        }

        public override void Follow()
        {
            if (Creature.SharedMapContex.CurrentMapInfo == null)
            {
                return;
            }

            Vector3 Place = ArenaGround.GetWorldPosition(Creature);
            if (ListPoint.Count == 0 || Vector3.Distance(ListPoint[ListPoint.Count - 1], Place) >= PracticeMath.ToUnits(StepFeet))
            {
                ListPoint.Add(Place);
                if (ListPoint.Count > MostPoints)
                {
                    ListPoint.RemoveAt(0);
                }
            }

            Show(Place);
        }

        // Only what is around the creature is drawn, one line for each stretch.
        private void Show(Vector3 Place)
        {
            NavMapGameManager MapManager = Creature.SharedMapContex.RootMapContainer;
            if (MapManager == null)
            {
                return;
            }

            List<Vector3> ListStretch = new List<Vector3>();
            for (int P = 0; P < ListPoint.Count; P++)
            {
                bool IsShown = Vector3.Distance(ListPoint[P], Place) <= PracticeMath.ToUnits(ShownFeet);
                bool IsBroken = ListStretch.Count > 0 && Vector3.Distance(ListPoint[P - 1], ListPoint[P]) > PracticeMath.ToUnits(LongestStepFeet);
                if (!IsShown || IsBroken)
                {
                    MapManager.AddGroundPath(ListStretch, WidthUnits, TrailColor);
                    ListStretch = new List<Vector3>();
                }

                if (IsShown)
                {
                    // The point is drawn with its height in the middle.
                    ListStretch.Add(new Vector3(ListPoint[P].X, ListPoint[P].Z, ListPoint[P].Y));
                }
            }

            MapManager.AddGroundPath(ListStretch, WidthUnits, TrailColor);
        }

        public override bool IsLost()
        {
            return false;
        }

        public override void End()
        {
        }
    }
}
