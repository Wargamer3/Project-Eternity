using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a foot of a climber is on the wall, on the map, while the body moves.
    public sealed class ClimbFoothold
    {
        // The step the foot last landed in, for it to leave from there in the next one.
        private ClimbStep LandedStep;
        private const float PassRate = 8f;
        private bool IsPlanted;
        // How far the wall is from a foot that goes along it.
        private float PassedWay;
        private Vector3 Place;

        // The wall it goes along can jut out at once: the foot gets there little by little.
        public float PassOver(float WallWay, float Seconds)
        {
            PassedWay += (WallWay - PassedWay) * (1f - MathF.Exp(-PassRate * Seconds));
            return PassedWay;
        }

        public void Release()
        {
            IsPlanted = false;
            LandedStep = null;
        }

        public void Rebase(Vector3 Offset)
        {
            Place += Offset;
        }

        // While the body waits: the foot stays where it is, and gets there first when it isn't on the wall yet.
        public Vector3 Hold(Vector3 WantedPlace, float LongestWay)
        {
            LandedStep = null;
            if (!IsPlanted || Vector3.Distance(Place, WantedPlace) > LongestWay)
            {
                IsPlanted = true;
                Place = WantedPlace;
            }

            return Place;
        }

        // While the body moves: from where the foot was to where its motion puts it. Share: how far it is from one to the other. Arc: how far out of its way it goes.
        public Vector3 Move(ClimbStep Step, Vector3 WantedPlace, float Share, Vector3 Arc)
        {
            if (LandedStep == Step)
            {
                return Place;
            }

            if (Share >= 1f)
            {
                LandedStep = Step;
                IsPlanted = true;
                Place = WantedPlace;
                return Place;
            }

            if (!IsPlanted)
            {
                return WantedPlace;
            }

            return Vector3.Lerp(Place, WantedPlace, Share) + Arc * (4f * Share * (1f - Share));
        }
    }
}
