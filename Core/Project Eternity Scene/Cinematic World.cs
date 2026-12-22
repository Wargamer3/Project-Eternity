using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The game world a scene plays in. The world draws itself and the characters it lends; the scene moves and animates those characters
    /// and draws its own models, effects and dialogue over the world.
    /// </summary>
    public interface ICinematicWorld
    {
        // The game's own camera, shown while the scene has no camera on screen.
        Matrix View { get; }
        Matrix Projection { get; }
        // Clipping distances of the scene's cameras, in the world's units.
        float NearPlane { get; }
        float FarPlane { get; }

        /// <summary>
        /// The character with that name, as it stands when the scene is loaded.
        /// </summary>
        CinematicWorldCharacter GetCharacter(string CharacterName);

        /// <summary>
        /// Clears the current render target and draws the world with its characters. The lent characters are already posed; they are drawn at the
        /// placement and opacity they carry. The sprite batch is ended when this is called and must be ended when it returns, and the depth
        /// buffer must hold the world so it hides what the scene draws behind it.
        /// </summary>
        void Draw(CustomSpriteBatch g, Matrix View, Matrix Projection, List<CinematicWorldCharacter> ListLentCharacter);
    }
}
