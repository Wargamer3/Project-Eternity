namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What a camera shows sharp at one moment, and how much the rest is blurred.
    /// </summary>
    public sealed class SceneFocus
    {
        // Distance from the camera to what is sharp, in scene units.
        public float Distance;
        // How far everything stays fully sharp in front of the focus and behind it, in scene units.
        public float SharpDepth;
        // Size of the blur far behind the focus, in percent of the picture's height; 0 when everything is sharp.
        public float Blur;
    }
}
