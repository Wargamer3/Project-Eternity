using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The looping sounds of the place (CDungeonMap::DrawFire and DrawWater): a floor starts them silent, then once a tick the crackle follows the
    /// fire nearest to the camera and the hiss the water nearest to Toan, each set silent when there is none near enough.
    /// </summary>
    public static class DungeonAmbience
    {
        /// <summary>
        /// The crackle sounds while a fire is this near to the camera, fading from FireNear to FireFar as the camera hears it.
        /// </summary>
        public const float FireHearingDistance = 300f;
        public const float FireNear = 10f;
        public const float FireFar = 500f;

        /// <summary>
        /// The hiss sounds while water is nearer than this to Toan, fading from WaterNear to WaterFar as the camera hears it.
        /// </summary>
        public const float WaterHearingDistance = 300f;
        public const float WaterNear = 50f;
        public const float WaterFar = 300f;

        private const int AmbientVoice = 0;

        /// <summary>
        /// A floor's looping sounds start at volume 0 (SndSePlay(number, 0, 0)), in order.
        /// </summary>
        public static void Start(DungeonSounds Sounds, int[] ArrayAmbientSound)
        {
            foreach (int AmbientSound in ArrayAmbientSound)
            {
                Sounds.PlaySilent(AmbientSound);
            }
        }

        /// <summary>
        /// Once a tick. The fire nearest to the camera (the last of equals) sets the crackle while it is within FireHearingDistance.
        /// The water nearest to Toan (the first of equals) sets the hiss while it is nearer than WaterHearingDistance, unless the water is muted,
        /// as it is while the game holds the dungeon for a menu (driveStepHold). A sound that is not playing is left alone.
        /// </summary>
        public static void Update(DungeonSounds Sounds, List<DungeonFirePoint> ListFire, List<Vector3> ListWaterPosition, Vector3 CameraPosition,
            Vector3 PlayerPosition, bool IsWaterMuted)
        {
            float FireDistance = float.MaxValue;
            Vector3 FirePosition = Vector3.Zero;
            foreach (DungeonFirePoint ActiveFire in ListFire)
            {
                float Distance = Vector3.Distance(CameraPosition, ActiveFire.Position);
                if (Distance <= FireDistance)
                {
                    FireDistance = Distance;
                    FirePosition = ActiveFire.Position;
                }
            }

            if (FireDistance <= FireHearingDistance)
            {
                Sounds.Place(DungeonSoundNumbers.AmbientFire, AmbientVoice, FirePosition, FireNear, FireFar);
            }
            else
            {
                Sounds.Silence(DungeonSoundNumbers.AmbientFire, AmbientVoice);
            }

            float WaterDistance = float.MaxValue;
            Vector3 WaterPosition = Vector3.Zero;
            foreach (Vector3 ActiveWater in ListWaterPosition)
            {
                float Distance = Vector3.Distance(PlayerPosition, ActiveWater);
                if (Distance < WaterDistance)
                {
                    WaterDistance = Distance;
                    WaterPosition = ActiveWater;
                }
            }

            if (WaterDistance < WaterHearingDistance && !IsWaterMuted)
            {
                Sounds.Place(DungeonSoundNumbers.AmbientWater, AmbientVoice, WaterPosition, WaterNear, WaterFar);
            }
            else
            {
                Sounds.Silence(DungeonSoundNumbers.AmbientWater, AmbientVoice);
            }
        }
    }
}
