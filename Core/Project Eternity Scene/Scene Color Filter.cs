using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Changes the colors of the stage. Nothing is made for a scene that doesn't use it.
    /// </summary>
    public sealed class SceneColorFilter : IDisposable
    {
        private const int SettingCount = 16;

        private readonly GraphicsDevice Device;
        private readonly string ContentFolder;
        private readonly float[] ArraySetting;
        private ComputeBuffer SettingBuffer;
        private SceneComputePass FilterPass;
        private RenderTarget2D OutputTarget;
        // The color tables by their path in the content folder; null for a file that isn't one.
        private readonly Dictionary<string, SceneColorTable> DicTable;

        /// <param name="ContentFolder">Where the paths of the color tables start.</param>
        public SceneColorFilter(GraphicsDevice Device, string ContentFolder)
        {
            this.Device = Device;
            this.ContentFolder = ContentFolder;
            ArraySetting = new float[SettingCount];
            DicTable = new Dictionary<string, SceneColorTable>(StringComparer.OrdinalIgnoreCase);
        }

        private SceneColorTable GetTable(string TablePath)
        {
            SceneColorTable Table;
            if (!DicTable.TryGetValue(TablePath, out Table))
            {
                Table = SceneColorTable.Read(Device, ContentPaths.GetReadPath(Path.Combine(ContentFolder, TablePath)));
                DicTable.Add(TablePath, Table);
            }

            return Table;
        }

        /// <summary>
        /// Reads a color table before it is needed.
        /// </summary>
        public void LoadTable(string TablePath)
        {
            GetTable(TablePath);
        }

        /// <param name="FirstSetting">Where its size and its share go.</param>
        private void GiveTable(string TablePath, float Share, int Slot, int FirstSetting)
        {
            ArraySetting[FirstSetting] = 0;
            ArraySetting[FirstSetting + 1] = Share;
            if (Share <= 0)
            {
                return;
            }

            SceneColorTable Table = GetTable(TablePath);
            if (Table != null)
            {
                ArraySetting[FirstSetting] = Table.Size;
                Device.SetComputeTexture(Slot, Table.Texture);
            }
        }

        /// <summary>
        /// The picture with its colors changed. It stays valid until the next call.
        /// </summary>
        public RenderTarget2D Filter(RenderTarget2D Picture, SceneColors Colors)
        {
            if (SettingBuffer == null)
            {
                SettingBuffer = new ComputeBuffer(Device, ComputeBufferKind.Constant, SettingCount / 4, 16);
                FilterPass = new SceneComputePass(Device, "Scene Colors");
            }

            if (OutputTarget == null || OutputTarget.Width != Picture.Width || OutputTarget.Height != Picture.Height)
            {
                DisposeTarget();
                OutputTarget = RenderTarget2D.CreateUnordered(Device, Picture.Width, Picture.Height, SurfaceFormat.Rgba1010102);
            }

            ArraySetting[0] = Colors.Brightness;
            ArraySetting[1] = Colors.Contrast;
            ArraySetting[2] = Colors.Saturation;
            ArraySetting[4] = Colors.DarkTint.X;
            ArraySetting[5] = Colors.DarkTint.Y;
            ArraySetting[6] = Colors.DarkTint.Z;
            ArraySetting[8] = Colors.LightTint.X;
            ArraySetting[9] = Colors.LightTint.Y;
            ArraySetting[10] = Colors.LightTint.Z;
            GiveTable(Colors.FirstTable, Colors.FirstShare, 1, 12);
            GiveTable(Colors.SecondTable, Colors.SecondShare, 2, 14);
            SettingBuffer.SetData(ArraySetting);
            Device.SetComputeTexture(0, Picture);
            FilterPass.Run(SettingBuffer, OutputTarget);
            return OutputTarget;
        }

        private void DisposeTarget()
        {
            if (OutputTarget != null)
            {
                OutputTarget.Dispose();
                OutputTarget = null;
            }
        }

        public void Dispose()
        {
            DisposeTarget();
            if (SettingBuffer != null)
            {
                SettingBuffer.Dispose();
                FilterPass.Dispose();
                SettingBuffer = null;
            }

            foreach (SceneColorTable Table in DicTable.Values)
            {
                if (Table != null)
                {
                    Table.Dispose();
                }
            }

            DicTable.Clear();
        }
    }
}
