using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Draws on the materials of a scene's models what a game draws on them by its own rules, such as eyes that blink, and lights them as it does. It is only used where the scene
    /// plays without the game's world, as in the preview of the scene editor. A mod adds one with the plugins of its timelines, with a constructor that
    /// takes the playback and the graphics device; each playback makes its own.
    /// </summary>
    public abstract class SceneModelPainter : IDisposable
    {
        protected readonly CinematicPlayback Owner;
        protected readonly GraphicsDevice Device;

        protected SceneModelPainter(CinematicPlayback Owner, GraphicsDevice Device)
        {
            this.Owner = Owner;
            this.Device = Device;
        }

        /// <summary>
        /// Gives the preview model of a character or an object of the game's world as the game makes it, or null to have the scene load the file as it is.
        /// Each call gives a model of its own. It stays the painter's: the scene shows it until the painter is disposed of, and does not dispose of it.
        /// </summary>
        public virtual Animated3DModel GetWorldModel(ContentManager Content, string ModelPath)
        {
            return null;
        }

        /// <summary>
        /// Gives the textures a model shows on a picture, by material index. The scene's own texture cues go over them.
        /// The story frame stands still while a page without a timeline is on screen; the page frames go on from the moment the page appeared.
        /// </summary>
        public abstract void Paint(string ModelName, List<string> ListMaterialName, float StoryFrame, double PageFrames, Dictionary<int, Texture2D> DicTextureByMaterial);

        /// <summary>
        /// Gives the light a model placed at World takes on a picture: the one of its lighting group, unless the game lights it by its own rules.
        /// The directions of a light are in the space of the model. A light that changed has to be a new one, since a model only looks at another one.
        /// </summary>
        public virtual SceneLighting GetLighting(string ModelName, SceneLighting GroupLighting, Matrix World, float StoryFrame)
        {
            return GroupLighting;
        }

        /// <summary>
        /// Gives how near the camera shows the scene, unless the game has its own distance: what is nearer is left out of the picture.
        /// </summary>
        public virtual float GetNearPlane(float NearPlane)
        {
            return NearPlane;
        }

        /// <summary>
        /// Gives how far the camera shows the scene, unless the game has its own distance.
        /// </summary>
        public virtual float GetFarPlane(float FarPlane)
        {
            return FarPlane;
        }

        /// <summary>
        /// Readies the shadow a visible model casts as the game casts it, for DrawShadows. It is asked before anything of the picture is drawn but the background,
        /// with the model in its pose. True keeps the shadows off the model, which may cast none itself; false leaves it to the scene's shadow cues.
        /// </summary>
        public virtual bool AddShadow(string ModelName, Animated3DModel Model, Matrix World, float StoryFrame)
        {
            return false;
        }

        /// <summary>
        /// Draws the shadows readied by AddShadow on the models that cast none, before those that cast one. It leaves the state of the graphics device as it found it.
        /// </summary>
        public virtual void DrawShadows(Matrix View, Matrix Projection, float StoryFrame)
        {
        }

        /// <summary>
        /// Draws what the game shows over all the models of a scene, such as the shadows of its houses. It leaves the state of the graphics device as it found it.
        /// </summary>
        public virtual void DrawForeground(AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, float StoryFrame)
        {
        }

        /// <summary>
        /// Draws what the game shows behind the models of a scene, such as a sky, before each picture's models.
        /// It leaves the state of the graphics device as it found it.
        /// </summary>
        public virtual void DrawBackground(AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, float StoryFrame)
        {
        }

        /// <summary>
        /// Draws what the game adds to a model, just after it and over it, such as its cloths. It leaves the state of the graphics device as it found it, and the
        /// model with the light and the samples the scene gave it (DicMaterialSample, by material index).
        /// </summary>
        public virtual void DrawOverModel(string ModelName, Animated3DModel Model, Dictionary<int, ModelMaterialSample> DicMaterialSample, AlphaTestEffect ModelEffect,
            Matrix View, Matrix Projection, Matrix World, float Opacity, float StoryFrame)
        {
        }

        public abstract void Dispose();
    }
}
