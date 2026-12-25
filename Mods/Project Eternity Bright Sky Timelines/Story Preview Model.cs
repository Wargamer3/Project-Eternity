using System;
using System.IO;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A model of the preview of a scene of Dark Cloud 2, with the file it was made from.
    /// </summary>
    public class StoryPreviewModel
    {
        public readonly Animated3DModel Model;
        private readonly GraphicsDevice Device;
        private readonly string ModelPath;
        private readonly DateTime WriteTime;

        public StoryPreviewModel(GraphicsDevice Device, ContentManager Content, string ModelPath)
        {
            this.Device = Device;
            this.ModelPath = ModelPath;
            WriteTime = File.GetLastWriteTimeUtc(ModelPath);
            ModelRoot Root = MapFrameCodes.Load(ModelPath);
            Model = new Animated3DModel(Device, Content, Root, BrightSkyModelMetadata.Instance, null);
        }

        /// <summary>
        /// Whether it is the model of that file as it is now.
        /// </summary>
        public bool IsFor(GraphicsDevice Device, string ModelPath)
        {
            return this.Device == Device && this.ModelPath == ModelPath && File.GetLastWriteTimeUtc(ModelPath) == WriteTime;
        }
    }
}
