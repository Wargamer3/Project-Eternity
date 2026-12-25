using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A game world whose scenery and sky a scene can light. A world without it keeps its own light.
    /// </summary>
    public interface ICinematicWorldLight
    {
        // How much of the day there is: 1 while the sun is up, 0 at night, and in between as it rises and sets.
        float DayShare { get; }

        /// <summary>
        /// Gives the light of the next picture, before the world draws it, in the axes and at the places of the scene: its first direction stands for the sun, its ambient for the light of
        /// the sky. Disabled, the world keeps its own; without a direction, only the point lights are added to it.
        /// </summary>
        void SetLighting(SceneLighting Lighting);
    }
}
