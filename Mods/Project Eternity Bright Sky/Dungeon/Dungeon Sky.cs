using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A town map's sky (EdDrawSky), from the SKY lines of its mapinfo.cfg: the sky back (layer 5) in the clock's colours, then the sky layer of
    /// the clock's six hours (1 to 4, morning to night), the next one showing through as the hour turns, each unlit and without depth around
    /// the camera on the SKY_FOLLOW axes, its OBJ_ANIME frames turning a little each frame. The SUN lines' suns cross the sky with the clock
    /// between the sky back and the mirrored back drawn over them, the moon after the layers.
    /// </summary>
    public class DungeonSky
    {
        private const float FramesPerSecond = 60f;
        private const string PackName = "/mds.pak";
        private const float SunHeight = 2100f;
        private const float SunRootTurn = 0.5f;
        private const float SunTurnLimit = 1.57f;
        private const float MoonTurnScale = 1.2f;
        private const int NoSun = -1;
        private const int MoonIndex = 2;
        private const float FullAlpha = 128f;
        private const float HoursPerSun = 3f;
        private const float LowestFlareHeight = -100f;

        /// <summary>
        /// The frames EdLoadSky looks for in the four SUN models.
        /// </summary>
        private static readonly string[] ArraySunFrameName = { "sun1", "sun2", "sun3", "moon" };

        /// <summary>
        /// EdDrawSky's hand-overs: from each pair of hours to the next layer over the clock's last hour before it (2 to 3, 5 to 6, 8 to 9 and
        /// 11 to 12).
        /// </summary>
        private static readonly float[] ArrayTransitionEnd = { 3f, 6f, 9f, 12f };

        private readonly DungeonPartSet PartSet;
        private readonly CharacterModel[] ArraySkyModel;
        private readonly Texture2D[] ArraySkyTexture;
        private readonly List<string> ListTurnNodeName;
        private readonly DungeonSkyBack SkyBack;
        private readonly CharacterModel[] ArraySunModel;
        private readonly string[] ArraySunNodeName;
        private float Frames;

        public DungeonSky(GraphicsDevice g, ContentManager Content, DungeonPartSet PartSet, string MapFolder, List<string> ListMissingModelPath)
        {
            this.PartSet = PartSet;
            ArraySkyModel = new CharacterModel[DungeonPartSet.SkyCount - 1];
            ArraySkyTexture = new Texture2D[DungeonPartSet.SkyCount - 1];
            ListTurnNodeName = new List<string>();
            ArraySunModel = new CharacterModel[DungeonPartSet.SunCount];
            ArraySunNodeName = new string[DungeonPartSet.SunCount];
            Frames = 0f;

            for (int S = 0; S < ArraySkyModel.Length; ++S)
            {
                ArraySkyModel[S] = null;
                ArraySkyTexture[S] = null;
                string ModelPath = GetModelPath(MapFolder, PartSet.ArraySkyPath[S]);
                if (ModelPath.Length == 0)
                {
                    continue;
                }

                if (!File.Exists(ModelPath))
                {
                    ListMissingModelPath.Add(ModelPath);
                    continue;
                }

                ArraySkyModel[S] = new CharacterModel(g, Content, ModelPath);
                ArraySkyModel[S].SetUnlit();
                ArraySkyTexture[S] = LoadFirstTexture(g, ModelPath);
            }

            foreach (DungeonSkyTurn ActiveTurn in PartSet.ListSkyTurn)
            {
                string NodeName = string.Empty;
                CharacterModel TurnedModel = ArraySkyModel[MathHelper.Clamp(ActiveTurn.SkyIndex, 0, ArraySkyModel.Length - 1)];
                if (ActiveTurn.SkyIndex < ArraySkyModel.Length && TurnedModel != null)
                {
                    NodeName = TurnedModel.FindNodeName(ActiveTurn.FrameName);
                }

                ListTurnNodeName.Add(NodeName);
            }

            for (int S = 0; S < ArraySunModel.Length; ++S)
            {
                ArraySunModel[S] = null;
                ArraySunNodeName[S] = string.Empty;
                string SunPath = GetModelPath(MapFolder, PartSet.ArraySunPath[S]);
                if (SunPath.Length == 0)
                {
                    continue;
                }

                if (!File.Exists(SunPath))
                {
                    ListMissingModelPath.Add(SunPath);
                    continue;
                }

                CharacterModel SunModel = new CharacterModel(g, Content, SunPath);
                string NodeName = SunModel.FindNodeName(ArraySunFrameName[S]);
                if (NodeName == null || NodeName.Length == 0)
                {
                    SunModel.Dispose();
                    continue;
                }

                SunModel.SetUnlit();
                ArraySunModel[S] = SunModel;
                ArraySunNodeName[S] = NodeName;
            }

            SkyBack = null;
            string BackPath = GetModelPath(MapFolder, PartSet.ArraySkyPath[DungeonPartSet.SkyBackIndex]);
            if (BackPath.Length > 0)
            {
                if (File.Exists(BackPath))
                {
                    SkyBack = new DungeonSkyBack(g, BackPath);
                }
                else
                {
                    ListMissingModelPath.Add(BackPath);
                }
            }
        }

        /// <summary>
        /// Whether the cfg names any sky layer.
        /// </summary>
        public static bool HasSky(DungeonPartSet PartSet)
        {
            for (int S = 0; S < DungeonPartSet.SkyCount; ++S)
            {
                if (PartSet.ArraySkyPath[S].Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A SKY line's model as the import writes it: the member of that name in the map's own pack (gedit/s09/mds.pak__e03s01_0.mds.glb), the
        /// only one LoadGroundData reads whatever folder the line gives (Goro's house gives gedit/test). Empty for an empty path.
        /// </summary>
        public static string GetModelPath(string MapFolder, string GamePath)
        {
            if (GamePath.Length == 0)
            {
                return string.Empty;
            }

            int SlashIndex = GamePath.LastIndexOf('/');
            if (SlashIndex <= 0)
            {
                return string.Empty;
            }

            return BrightSkyContent.GetPackedModelPath(MapFolder + PackName, GamePath.Substring(SlashIndex + 1));
        }

        /// <summary>
        /// EdDrawSky's share of the layer of the hour (1 out of a hand-over, falling to 0 over its last hour), the rest the next layer's.
        /// </summary>
        public static float GetLayerOpacity(float Clock)
        {
            foreach (float TransitionEnd in ArrayTransitionEnd)
            {
                if (Clock > TransitionEnd - 1f && Clock < TransitionEnd)
                {
                    return TransitionEnd - Clock;
                }
            }

            return 1f;
        }

        /// <summary>
        /// EdDrawSky's sun of the clock: the third (sun3) from 9 to 12, the first from 0 to 3.5, the second from 3.5 to 5.5; the moon's slot (2)
        /// otherwise, when no sun is drawn. A stopped clock keeps the first.
        /// </summary>
        public static int GetSunIndex(float Clock, bool IsTimeStopped)
        {
            if (IsTimeStopped)
            {
                return 0;
            }

            int SunIndex = MoonIndex;
            if (Clock >= 9f && Clock < 12f)
            {
                SunIndex = 3;
            }

            if (Clock >= 0f && Clock < 3.5f)
            {
                SunIndex = 0;
            }

            if (Clock >= 3.5f && Clock < 5.5f)
            {
                SunIndex = 1;
            }

            return SunIndex;
        }

        /// <summary>
        /// The sun's share of full (128) while it hands over to the next one, from 11.5 to 12 and from 3 to 3.5; 1 otherwise. The next sun
        /// takes the rest.
        /// </summary>
        public static float GetSunOpacity(float Clock, out bool IsHandingOver)
        {
            IsHandingOver = false;
            float Alpha = FullAlpha;
            if (Clock > 11.5f && Clock < 12f)
            {
                Alpha = 2f * (FullAlpha * (12f - Clock));
                IsHandingOver = true;
            }

            if (Clock > 3f && Clock < 3.5f)
            {
                Alpha = 2f * (FullAlpha * (3.5f - Clock));
                IsHandingOver = true;
            }

            return Alpha / FullAlpha;
        }

        /// <summary>
        /// How far round the camera the sun has turned on Z: a quarter turn back at the clock's -2 (8 o'clock), up at 1 (2 PM), counted from
        /// -2 past 10. Past half a turn it goes the other way.
        /// </summary>
        public static float GetSunTurn(float Clock)
        {
            float AdjustedClock = Clock;
            if (Clock > 10f)
            {
                AdjustedClock = Clock - 12f;
            }

            float SunTurn = MathHelper.Pi * ((2f + AdjustedClock) / 6f) - MathHelper.PiOver2;
            if (SunTurn > MathHelper.Pi)
            {
                SunTurn -= MathHelper.TwoPi;
            }

            return SunTurn;
        }

        public static float GetMoonTurn(float Clock)
        {
            return MoonTurnScale * (MathHelper.Pi * ((Clock - 4f) / 6f) - MathHelper.PiOver2);
        }

        /// <summary>
        /// The moon's share of full from 5.5 to 9, rising over its first half hour and setting over its last; 0 outside.
        /// </summary>
        public static float GetMoonOpacity(float Clock)
        {
            if (Clock <= 5.5f || Clock >= 9f)
            {
                return 0f;
            }

            float Alpha = FullAlpha;
            if (Clock < 6f)
            {
                Alpha = FullAlpha - 2f * (FullAlpha * (6f - Clock));
            }

            if (Clock > 8.5f)
            {
                Alpha = 2f * (FullAlpha * (9f - Clock));
            }

            return Alpha / FullAlpha;
        }

        /// <summary>
        /// Where a sun frame stands: its transform matrix set to 2100 up, turned on Z by Turn, moved to the sky's place, all under the model
        /// root's half radian on X (EdLoadSky).
        /// </summary>
        public static Vector3 GetSunPosition(Vector3 Place, float Turn)
        {
            Vector3 Local = Vector3.Transform(new Vector3(0f, SunHeight, 0f), Matrix.CreateRotationZ(Turn)) + Place;
            return Vector3.Transform(Local, Matrix.CreateRotationX(SunRootTurn));
        }

        /// <summary>
        /// A billboard frame of kind 3 (b + A in its name): its Z axis toward the camera, its X axis level.
        /// </summary>
        public static Matrix GetFacingWorld(Vector3 Position, Vector3 CameraPosition)
        {
            Vector3 Toward = CameraPosition - Position;
            if (Toward.LengthSquared() == 0f)
            {
                return Matrix.CreateTranslation(Position);
            }

            Toward.Normalize();
            Vector3 Flat = new Vector3(Toward.X, 0f, Toward.Z);
            float FlatLength = Flat.Length();
            Vector3 AxisX = Vector3.UnitX;
            if (FlatLength > 0f)
            {
                Flat /= FlatLength;
                AxisX = new Vector3(Flat.Z, 0f, -Flat.X);
            }

            Vector3 AxisY = Vector3.Cross(Toward, AxisX);
            Matrix World = Matrix.Identity;
            World.Right = AxisX;
            World.Up = AxisY;
            World.Backward = Toward;
            World.Translation = Position;
            return World;
        }

        /// <summary>
        /// The sky around the camera's place, before the map: it leaves the depth clear for what follows.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Vector3 CameraPosition)
        {
            Frames += (float)gameTime.ElapsedGameTime.TotalSeconds * FramesPerSecond;
            Vector3 Place = GetPlace(CameraPosition);
            float Clock = GetDrawClock();

            int SkyIndex = PartSet.GetSkyIndex();
            int NextSky = SkyIndex + 1;
            if (NextSky >= ArraySkyModel.Length || PartSet.IsTimeStopped)
            {
                NextSky = 0;
            }

            g.BlendState = BlendState.AlphaBlend;
            g.DepthStencilState = DepthStencilState.None;
            g.RasterizerState = RasterizerState.CullNone;
            if (SkyBack != null)
            {
                SkyBack.SetColors(PartSet.BackgroundColor, PartSet.BackgroundColor2);
                SkyBack.SetTexture(ArraySkyTexture[SkyIndex]);
                SkyBack.Draw(g, View, Projection, Place);
            }

            ModelEffect.FogEnabled = false;
            DrawSuns(g, gameTime, ModelEffect, View, Projection, Place, CameraPosition, Clock);
            if (SkyBack != null)
            {
                SkyBack.DrawMirrored(g, View, Projection, Place);
            }

            ApplyTurns();
            Matrix World = Matrix.CreateTranslation(Place);
            float Opacity = GetLayerOpacity(Clock);
            if (Opacity < 1f && ArraySkyModel[NextSky] != null)
            {
                ArraySkyModel[NextSky].Draw(g, gameTime, ModelEffect, View, Projection, World, 1f - Opacity);
            }

            if (ArraySkyModel[SkyIndex] != null)
            {
                ArraySkyModel[SkyIndex].Draw(g, gameTime, ModelEffect, View, Projection, World, Opacity);
            }

            int MoonSlot = MoonIndex;
            if (PartSet.IsTimeStopped)
            {
                MoonSlot = 0;
            }

            float MoonOpacity = GetMoonOpacity(Clock);
            if (GetSunIndex(Clock, PartSet.IsTimeStopped) == MoonIndex && MoonOpacity > 0f)
            {
                DrawSun(g, gameTime, ModelEffect, View, Projection, MoonSlot, GetSunPosition(Place, GetMoonTurn(Clock)), CameraPosition, MoonOpacity);
            }

            g.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            g.DepthStencilState = DepthStencilState.Default;
            g.BlendState = BlendState.AlphaBlend;
        }

        /// <summary>
        /// Turns the sky as far as it is after that many frames, for a picture of any moment of a scene.
        /// </summary>
        public void SetFrames(float NewFrames)
        {
            Frames = NewFrames;
        }

        /// <summary>
        /// Where the sky stands: the camera's place on the SKY_FOLLOW axes, 0 on the others.
        /// </summary>
        public Vector3 GetPlace(Vector3 CameraPosition)
        {
            Vector3 Place = CameraPosition;
            if (!PartSet.ArraySkyFollow[0])
            {
                Place.X = 0f;
            }

            if (!PartSet.ArraySkyFollow[1])
            {
                Place.Y = 0f;
            }

            if (!PartSet.ArraySkyFollow[2])
            {
                Place.Z = 0f;
            }

            return Place;
        }

        /// <summary>
        /// The clock the suns are drawn by: the map's, or 0 when its time is stopped.
        /// </summary>
        public float GetDrawClock()
        {
            if (PartSet.IsTimeStopped)
            {
                return 0f;
            }

            return PartSet.Clock;
        }

        /// <summary>
        /// EdDrawLensFlare's light: the frame of the SUN model of the clock's three hours (sun1, sun2 or the fourth's moon; none for the
        /// third), where EdDrawSky put it. False when that model is missing or the frame is below -100.
        /// </summary>
        public bool GetFlarePosition(Vector3 CameraPosition, out Vector3 Position)
        {
            Position = Vector3.Zero;
            float Clock = GetDrawClock();
            int FlareIndex = (int)(Clock / HoursPerSun);
            if (FlareIndex < 0 || FlareIndex == MoonIndex || FlareIndex >= ArraySunModel.Length || ArraySunModel[FlareIndex] == null)
            {
                return false;
            }

            Position = GetSunPosition(GetPlace(CameraPosition), GetSunTurn(Clock));
            return Position.Y >= LowestFlareHeight;
        }

        public void Dispose()
        {
            for (int S = 0; S < ArraySkyModel.Length; ++S)
            {
                if (ArraySkyModel[S] != null)
                {
                    ArraySkyModel[S].Dispose();
                }

                if (ArraySkyTexture[S] != null)
                {
                    ArraySkyTexture[S].Dispose();
                }
            }

            if (SkyBack != null)
            {
                SkyBack.Dispose();
            }

            for (int S = 0; S < ArraySunModel.Length; ++S)
            {
                if (ArraySunModel[S] != null)
                {
                    ArraySunModel[S].Dispose();
                }
            }
        }

        /// <summary>
        /// EdDrawSky's suns: none in the moon's hours, nor while the sun is turned more than a quarter turn from the top; the next sun shows
        /// under the current one while it hands over, unless the next is the moon's slot.
        /// </summary>
        private void DrawSuns(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Vector3 Place,
            Vector3 CameraPosition, float Clock)
        {
            int SunIndex = GetSunIndex(Clock, PartSet.IsTimeStopped);
            if (SunIndex == MoonIndex)
            {
                return;
            }

            float SunTurn = GetSunTurn(Clock);
            if (System.Math.Abs(SunTurn) >= SunTurnLimit)
            {
                return;
            }

            int NextSun = SunIndex + 1;
            if (NextSun >= DungeonPartSet.SunCount || PartSet.IsTimeStopped)
            {
                NextSun = 0;
            }

            bool IsHandingOver;
            float SunOpacity = GetSunOpacity(Clock, out IsHandingOver);
            Vector3 SunPosition = GetSunPosition(Place, SunTurn);
            if (IsHandingOver && NextSun != MoonIndex)
            {
                DrawSun(g, gameTime, ModelEffect, View, Projection, NextSun, SunPosition, CameraPosition, 1f - SunOpacity);
            }

            DrawSun(g, gameTime, ModelEffect, View, Projection, SunIndex, SunPosition, CameraPosition, SunOpacity);
        }

        /// <summary>
        /// One SUN model's frame where the clock puts it, facing the camera: the node's own place in the model is undone.
        /// </summary>
        private void DrawSun(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, int SunIndex,
            Vector3 SunPosition, Vector3 CameraPosition, float Opacity)
        {
            CharacterModel SunModel = ArraySunModel[SunIndex];
            if (SunModel == null || Opacity <= 0f)
            {
                return;
            }

            Matrix NodeWorld = SunModel.GetNodeMatrix(ArraySunNodeName[SunIndex]);
            Matrix World = Matrix.Invert(NodeWorld) * GetFacingWorld(SunPosition, CameraPosition);
            SunModel.Draw(g, gameTime, ModelEffect, View, Projection, World, Opacity);
        }

        /// <summary>
        /// ObjAnimePlay on the skies' frames: each turned by its first value and its step times the frames gone by.
        /// </summary>
        private void ApplyTurns()
        {
            for (int T = 0; T < ListTurnNodeName.Count; ++T)
            {
                DungeonSkyTurn ActiveTurn = PartSet.ListSkyTurn[T];
                if (ListTurnNodeName[T].Length == 0)
                {
                    continue;
                }

                CharacterModel TurnedModel = ArraySkyModel[ActiveTurn.SkyIndex];
                TurnedModel.SetNodeTurn(ListTurnNodeName[T], ActiveTurn.GetTurn(Frames));
            }

            for (int S = 0; S < ArraySkyModel.Length; ++S)
            {
                if (ArraySkyModel[S] != null)
                {
                    ArraySkyModel[S].ApplyNodeTransforms();
                }
            }
        }

        /// <summary>
        /// The model's first picture, which the sky back shows while its layer is up.
        /// </summary>
        private static Texture2D LoadFirstTexture(GraphicsDevice g, string ModelPath)
        {
            ModelRoot Root = ModelRoot.Load(ModelPath);
            if (Root.LogicalTextures.Count == 0 || Root.LogicalTextures[0].PrimaryImage == null)
            {
                return null;
            }

            Stream PictureStream = Root.LogicalTextures[0].PrimaryImage.Content.Open();
            Texture2D LoadedTexture = Texture2D.FromStream(g, PictureStream);
            PictureStream.Close();
            return LoadedTexture;
        }
    }
}
