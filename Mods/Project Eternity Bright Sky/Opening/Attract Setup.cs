using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a scene of the attract movie is made of (the InitProc functions of title/title.cpp): its cameras in the order the script plays them, its
    /// characters, its maps and how it is drawn.
    /// </summary>
    public class AttractSetup
    {
        public const int NoActor = -1;
        public const int NoFire = 0;

        public readonly int SceneNumber;
        public readonly string[] ArrayCameraName;
        public readonly List<AttractActorSetup> ListActor;
        public readonly List<OpeningModelPlace> ListPlace;

        /// <summary>
        /// The character whose hand holds the ninth object, the weapon.
        /// </summary>
        public int WeaponBearer;

        /// <summary>
        /// The character drawn with the maps, before the shadows, and whether it still casts one.
        /// </summary>
        public int GroundActor;
        public bool IsGroundActorShadowed;

        /// <summary>
        /// The layers of the cfg's fires, or NoFire; the castle alone reads their places in tenths.
        /// </summary>
        public int FireLayers;
        public bool AreFiresInTenths;

        /// <summary>
        /// The depths the picture blurs from, 0 for none.
        /// </summary>
        public float NearFocus;
        public float FarFocus;

        public AttractSetup(int SceneNumber, string[] ArrayCameraName)
        {
            this.SceneNumber = SceneNumber;
            this.ArrayCameraName = ArrayCameraName;
            ListActor = new List<AttractActorSetup>();
            ListPlace = new List<OpeningModelPlace>();
            WeaponBearer = NoActor;
            GroundActor = NoActor;
            IsGroundActorShadowed = false;
            FireLayers = NoFire;
            AreFiresInTenths = false;
            NearFocus = 0f;
            FarFocus = 0f;
        }
    }
}
