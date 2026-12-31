using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the ground is at one place: the color and height of its grass next to the common grass, and how much of it is earth or one of the layers of the world.
    public struct MeadowLook
    {
        // Multiplies the color of the grass.
        public Vector3 Tint;
        // Multiplies the height of the blades. 0 leaves none.
        public float BladeHeight;
        // From 0, all grass, to 1, all earth.
        public float BareShare;
        // How much of each layer of WorldGrounds.ListLayer lies there, from 0 to 1: the first four, then the others.
        public Vector4 FirstLayers;
        public Vector3 LastLayers;
        // How much of the snow is missing there, from 0 to 1.
        public float MissingSnow;

        public MeadowLook(Vector3 Tint, float BladeHeight, float BareShare)
        {
            this.Tint = Tint;
            this.BladeHeight = BladeHeight;
            this.BareShare = BareShare;
            FirstLayers = Vector4.Zero;
            LastLayers = Vector3.Zero;
            MissingSnow = 0f;
        }

        public static MeadowLook Blend(MeadowLook From, MeadowLook To, float Share)
        {
            MeadowLook Mixed = new MeadowLook(Vector3.Lerp(From.Tint, To.Tint, Share), MathHelper.Lerp(From.BladeHeight, To.BladeHeight, Share), MathHelper.Lerp(From.BareShare, To.BareShare, Share));
            Mixed.FirstLayers = Vector4.Lerp(From.FirstLayers, To.FirstLayers, Share);
            Mixed.LastLayers = Vector3.Lerp(From.LastLayers, To.LastLayers, Share);
            Mixed.MissingSnow = MathHelper.Lerp(From.MissingSnow, To.MissingSnow, Share);
            return Mixed;
        }

        public float GetLayerShare(int Layer)
        {
            switch (Layer)
            {
                case 0:
                    return FirstLayers.X;

                case 1:
                    return FirstLayers.Y;

                case 2:
                    return FirstLayers.Z;

                case 3:
                    return FirstLayers.W;

                case 4:
                    return LastLayers.X;

                case 5:
                    return LastLayers.Y;

                default:
                    return LastLayers.Z;
            }
        }

        public void SetLayerShare(int Layer, float Share)
        {
            switch (Layer)
            {
                case 0:
                    FirstLayers.X = Share;
                    break;

                case 1:
                    FirstLayers.Y = Share;
                    break;

                case 2:
                    FirstLayers.Z = Share;
                    break;

                case 3:
                    FirstLayers.W = Share;
                    break;

                case 4:
                    LastLayers.X = Share;
                    break;

                case 5:
                    LastLayers.Y = Share;
                    break;

                default:
                    LastLayers.Z = Share;
                    break;
            }
        }

        // How much of the place is something else than grass: no blade grows there.
        public float GetCoveredShare(WorldGrounds Grounds)
        {
            float Covered = BareShare;
            for (int L = 0; L < Grounds.ListLayer.Count; L++)
            {
                if (Grounds.ListLayer[L].Blending == GroundLayer.Blendings.Covers)
                {
                    Covered += GetLayerShare(L);
                }
            }

            return MathHelper.Clamp(Covered, 0f, 1f);
        }
    }
}
