using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Draws Dark Cloud 2's pictures of effects: the sprites of the effect scripts (DrawEffSptSprite) and the battle effects (BattleEffectMan:
    /// hit dots and sparks, flashes, death clouds). All face the camera, are tested against the depth without writing it, and blend as the
    /// PS2 does: a colour of 128 and an alpha of 128 are full, the picture times the colour over 128. The blend modes of the sprites are
    /// 1 (Cs - Cd) x As + Cd, 2 Cs x As + Cd, 3 Cd - Cs x As, 4 opaque and 5 Cs + Cd; the battle effects add as Cs x As + Cd.
    /// An alpha above 128 is folded into the colour, where the GPU cannot take a source alpha above 1.
    /// The pictures are the import's PNGs (alpha 255 for the PS2's 128), loaded once by their folder and name.
    /// </summary>
    public class ActionEffectMesh
    {
        private const int MaximumQuads = 128;
        private const int QuadVertexCount = 6;
        private const float FullColor = 128f;
        private const float VertexScale = 1f / 256f;

        /// <summary>
        /// BasicEffect's alpha, which also scales its colour: twice the vertex colour (0 to 255 over 256) gives the PS2's colour over 128.
        /// </summary>
        private const float EffectAlpha = 2f;

        /// <summary>
        /// The battle effects' pictures: dots and clouds on effect00, flashes on effect01 (TEX_SystemEffect1 and 2).
        /// </summary>
        private const string SystemEffectPicture1 = "effect00";
        private const string SystemEffectPicture2 = "effect01";

        /// <summary>
        /// CHealingEffectMan::Draw: a small glow in a wide halo to each light, both on effect01.
        /// </summary>
        private const float SpringGlowSize = 3f;
        private const float SpringHaloSize = 30f;
        private static readonly Vector3 SpringGlowColor = new Vector3(0x5A, 0x80, 0x40);
        private static readonly Vector3 SpringHaloColor = new Vector3(0x5A, 0x80, 0x5A);

        /// <summary>
        /// CHitEffectImage::DrawSpark's lengths and colours (tail at the spark, tip along its move).
        /// </summary>
        private const float SparkShortLength = 3f;
        private const float SparkLongLength = 9f;
        private static readonly Vector4 SparkTailColor = new Vector4(0x20, 0x20, 0, 0x20);
        private static readonly Vector4 SparkTipColor = new Vector4(0xFF, 0xFF, 0x80, 0xFF);

        /// <summary>
        /// CDeadEffect::Draw: clouds and glitter on effect00, 15 by 18 times their size, in seven colours by their number.
        /// </summary>
        private const int DeadCloudU = 0x80;
        private const int DeadCloudV = 0x40;
        private const int DeadGlitterU = 0xA0;
        private const int DeadGlitterV = 0x40;
        private const int DeadGlitterBlinkV = 0x60;
        private const int DeadSpan = 0x1F;
        private const float DeadWidth = 15f;
        private const float DeadHeight = 18f;
        /// <summary>
        /// CRocketLauncher::Draw: the grenade's smoke from 6 at its head, growing by 12 over the trail; CLaserGun::Draw: the beam 6 times its
        /// scale, nine more between two points, and a glow four times as big. Each sprite takes the whole 64 x 64 picture.
        /// </summary>
        private const float GrenadeTrailSize = 6f;
        private const float GrenadeTrailGrowth = 12f;
        private const float LaserTrailSize = 6f;
        private const int LaserBetweenCount = 9;
        private const float LaserBetweenStep = 0.1f;
        private const float LaserGlowSize = 4f;
        private const float LaserHeadColor = 96f;
        private const float LaserBetweenColor = 64f;
        private const float LaserGlowAlpha = 32f;
        private const int TrailPictureSpan = 0x3F;
        private const int MaximumTrailPoints = 128;

        private static readonly Vector3[] ArrayDeadColor = new Vector3[]
        {
            new Vector3(0x80, 0, 0), new Vector3(0, 0x80, 0), new Vector3(0, 0, 0x80), new Vector3(0, 0x80, 0x80),
            new Vector3(0x80, 0x80, 0), new Vector3(0x80, 0, 0x80), new Vector3(0x80, 0x80, 0x80),
        };

        /// <summary>
        /// Pictures that were asked for and not found, once each.
        /// </summary>
        public readonly List<string> ListMissingTexture;

        private readonly GraphicsDevice Device;
        private readonly Dictionary<string, Texture2D> DicTextureByPath;
        private readonly VertexPositionColorTexture[] ArrayVertex;
        private readonly VertexPositionColor[] ArrayLineVertex;
        private readonly Vector3[] ArrayTrailPoint;
        private readonly BasicEffect SpriteEffect;
        private readonly BasicEffect LineEffect;
        private readonly BlendState NormalBlend;
        private readonly BlendState AddBlend;
        private readonly BlendState SubtractBlend;
        private readonly BlendState AddNoAlphaBlend;
        private int QuadCount;
        private Vector3 CameraRight;
        private Vector3 CameraUp;

        public ActionEffectMesh(GraphicsDevice Device)
        {
            this.Device = Device;
            ListMissingTexture = new List<string>();
            DicTextureByPath = new Dictionary<string, Texture2D>();
            ArrayVertex = new VertexPositionColorTexture[MaximumQuads * QuadVertexCount];
            ArrayLineVertex = new VertexPositionColor[ActionBattleEffects.SparkCount * 2];
            ArrayTrailPoint = new Vector3[MaximumTrailPoints];

            SpriteEffect = new BasicEffect(Device);
            SpriteEffect.VertexColorEnabled = true;
            SpriteEffect.LightingEnabled = false;
            SpriteEffect.TextureEnabled = true;
            SpriteEffect.FogEnabled = false;
            SpriteEffect.World = Matrix.Identity;
            SpriteEffect.DiffuseColor = Vector3.One;
            SpriteEffect.Alpha = EffectAlpha;

            LineEffect = new BasicEffect(Device);
            LineEffect.VertexColorEnabled = true;
            LineEffect.LightingEnabled = false;
            LineEffect.TextureEnabled = false;
            LineEffect.FogEnabled = false;
            LineEffect.World = Matrix.Identity;
            LineEffect.DiffuseColor = Vector3.One;
            LineEffect.Alpha = EffectAlpha;

            NormalBlend = CreateBlend(Blend.SourceAlpha, Blend.InverseSourceAlpha, BlendFunction.Add);
            AddBlend = CreateBlend(Blend.SourceAlpha, Blend.One, BlendFunction.Add);
            SubtractBlend = CreateBlend(Blend.SourceAlpha, Blend.One, BlendFunction.ReverseSubtract);
            AddNoAlphaBlend = CreateBlend(Blend.One, Blend.One, BlendFunction.Add);
            QuadCount = 0;
            CameraRight = Vector3.Right;
            CameraUp = Vector3.Up;
        }

        /// <summary>
        /// The effects' sprites, the battle effects, then the trails of the guns' shots. LitColor is what a lit effect's sprites take
        /// (_SET_LIGHT_FLAG: 0.3 of the first light's colour and the ambient, 128 full). HealingSpring is null on a floor without one.
        /// </summary>
        public void Draw(Matrix View, Matrix Projection, List<ActionEffect> ListEffect, ActionBattleEffects BattleEffects, ActionGunShots GunShots, Vector3 LitColor,
            ActionHealingSpring HealingSpring)
        {
            Matrix CameraWorld = Matrix.Invert(View);
            CameraRight = CameraWorld.Right;
            CameraUp = CameraWorld.Up;
            SpriteEffect.View = View;
            SpriteEffect.Projection = Projection;
            LineEffect.View = View;
            LineEffect.Projection = Projection;

            BlendState OldBlend = Device.BlendState;
            DepthStencilState OldDepth = Device.DepthStencilState;
            RasterizerState OldRasterizer = Device.RasterizerState;
            SamplerState OldSampler = Device.SamplerStates[0];
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SamplerState.LinearClamp;

            if (HealingSpring != null)
            {
                DrawHealingSpring(HealingSpring, CameraWorld.Translation);
            }

            foreach (ActionEffect ActiveEffect in ListEffect)
            {
                DrawSprites(ActiveEffect, LitColor);
            }

            if (BattleEffects != null)
            {
                DrawBattleEffects(BattleEffects);
            }

            if (GunShots != null)
            {
                DrawGunShots(GunShots);
            }

            Device.BlendState = OldBlend;
            Device.DepthStencilState = OldDepth;
            Device.RasterizerState = OldRasterizer;
            Device.SamplerStates[0] = OldSampler;
        }

        public void Dispose()
        {
            foreach (Texture2D ActiveTexture in DicTextureByPath.Values)
            {
                if (ActiveTexture != null)
                {
                    ActiveTexture.Dispose();
                }
            }

            DicTextureByPath.Clear();
            SpriteEffect.Dispose();
            LineEffect.Dispose();
        }

        /// <summary>
        /// A picture of a folder of Textures, loaded once, or null when it is not there.
        /// </summary>
        public Texture2D GetTexture(string TextureFolder, string PictureName)
        {
            string TexturePath = BrightSky2Content.GetTexturePath(TextureFolder, PictureName);
            Texture2D LoadedTexture;
            if (DicTextureByPath.TryGetValue(TexturePath, out LoadedTexture))
            {
                return LoadedTexture;
            }

            LoadedTexture = null;
            if (File.Exists(TexturePath))
            {
                FileStream TextureStream = new FileStream(TexturePath, FileMode.Open, FileAccess.Read);
                LoadedTexture = Texture2D.FromStream(Device, TextureStream);
                TextureStream.Close();
            }
            else
            {
                ListMissingTexture.Add(TexturePath);
            }

            DicTextureByPath.Add(TexturePath, LoadedTexture);
            return LoadedTexture;
        }

        /// <summary>
        /// DrawEffSptSprite: each shown sprite at its position plus the effect's offset, its size times its scale, turned on the screen,
        /// in its colour (or the light's for a lit effect), drawn in the order of the sprites with their blend modes.
        /// </summary>
        private void DrawSprites(ActionEffect ActiveEffect, Vector3 LitColor)
        {
            if (ActiveEffect.ArraySprite == null || ActiveEffect.ArraySprite.Length == 0 || ActiveEffect.TextureName == string.Empty
                || ActiveEffect.Definition.TextureFolder == string.Empty)
            {
                return;
            }

            Texture2D Picture = GetTexture(ActiveEffect.Definition.TextureFolder, ActiveEffect.TextureName);
            if (Picture == null)
            {
                return;
            }

            Vector3 Offset = ActiveEffect.GetDrawOffset();
            int BlendMode = ActiveEffect.ArraySprite[0].Blend;
            foreach (ActionSprite ActiveSprite in ActiveEffect.ArraySprite)
            {
                if (!ActiveSprite.IsDrawn)
                {
                    continue;
                }

                if (ActiveSprite.Blend != BlendMode)
                {
                    Flush(Picture, BlendMode);
                    BlendMode = ActiveSprite.Blend;
                }

                Vector4 SpriteColor = ActiveSprite.GetDrawColor();
                if (ActiveEffect.IsLit)
                {
                    SpriteColor = new Vector4(LitColor, SpriteColor.W);
                }

                Vector2 Size = ActiveSprite.PutSize * ActiveSprite.Scale;
                Vector4 Source = ActiveSprite.SourceRectangle;
                AddQuad(ActiveSprite.Position + Offset, Size.X, Size.Y, ActionSprite.AngleLimit(ActiveSprite.RotationZ), Picture,
                    Source.X, Source.Y, Source.X + Source.Z, Source.Y + Source.W, SpriteColor, BlendMode);
                if (QuadCount >= MaximumQuads)
                {
                    Flush(Picture, BlendMode);
                }
            }

            Flush(Picture, BlendMode);
        }

        /// <summary>
        /// CHealingEffectMan::Draw: the spring's lights.
        /// </summary>
        private void DrawHealingSpring(ActionHealingSpring HealingSpring, Vector3 CameraPosition)
        {
            float GlowAlpha;
            float HaloAlpha;
            HealingSpring.GetAlpha(CameraPosition, out GlowAlpha, out HaloAlpha);
            Texture2D Picture = GetTexture(BrightSky2Content.SystemTextureFolder, SystemEffectPicture1);
            if (GlowAlpha <= 0f || Picture == null)
            {
                return;
            }

            float GlowSize = SpringGlowSize * HealingSpring.Brightness;
            float HaloSize = SpringHaloSize * HealingSpring.Brightness;
            foreach (ActionHealingLight ActiveLight in HealingSpring.ListLight)
            {
                Vector3 LightPosition = ActiveLight.GetPosition(HealingSpring.Position);
                AddQuad(LightPosition, GlowSize, GlowSize, 0f, Picture, 0, 0x20, 0x1F, 0x3F, new Vector4(SpringGlowColor, GlowAlpha), ActionSprite.BlendAdd);
                AddQuad(LightPosition, HaloSize, HaloSize, 0f, Picture, 0x40, 0x40, 0x7F, 0x7F, new Vector4(SpringHaloColor, HaloAlpha), ActionSprite.BlendAdd);
            }

            Flush(Picture, ActionSprite.BlendAdd);
        }

        /// <summary>
        /// BattleEffectMan::Draw: the hits (dots or sparks), the flashes, then the death clouds.
        /// </summary>
        private void DrawBattleEffects(ActionBattleEffects BattleEffects)
        {
            Texture2D FirstPicture = GetTexture(BrightSky2Content.SystemTextureFolder, SystemEffectPicture1);
            Texture2D SecondPicture = GetTexture(BrightSky2Content.SystemTextureFolder, SystemEffectPicture2);
            Texture2D HitPicture = FirstPicture;
            if (BattleEffects.HitPicture != null)
            {
                HitPicture = BattleEffects.HitPicture;
            }

            foreach (ActionBattleEffects.HitEffect ActiveHit in BattleEffects.ArrayHit)
            {
                if (ActiveHit.LiveNumber <= 0)
                {
                    continue;
                }

                if (ActiveHit.Kind == ActionBattleEffects.HitKinds.Board)
                {
                    DrawHitBoard(ActiveHit, HitPicture);
                }
                else
                {
                    DrawHitSparks(ActiveHit);
                }
            }

            if (SecondPicture != null)
            {
                foreach (ActionBattleEffects.FlushEffect ActiveFlush in BattleEffects.ArrayFlush)
                {
                    if (!ActiveFlush.IsActive)
                    {
                        continue;
                    }

                    int U = ActiveFlush.TextureU;
                    int V = ActiveFlush.TextureV;
                    AddQuad(ActiveFlush.Position, ActiveFlush.Size, ActiveFlush.Size, 0f, SecondPicture, U, V, U + ActiveFlush.TextureSize, V + ActiveFlush.TextureSize,
                        new Vector4(FullColor, FullColor, FullColor, ActiveFlush.Alpha), ActionSprite.BlendAdd);
                }

                Flush(SecondPicture, ActionSprite.BlendAdd);
            }

            if (FirstPicture != null)
            {
                foreach (ActionBattleEffects.DeadEffect ActiveDead in BattleEffects.ArrayDead)
                {
                    DrawDead(ActiveDead, FirstPicture);
                }
            }
        }

        /// <summary>
        /// CRocketLauncherMan::Draw and CLaserGunMan::Draw: the trail of each shot that is out, along the curve through its ring of positions,
        /// from its newest point back as far as its trail goes.
        /// </summary>
        private void DrawGunShots(ActionGunShots GunShots)
        {
            Texture2D GrenadePicture = GetTexture(BrightSky2Content.GrenadeTrailTextureFolder, BrightSky2Content.GrenadeTrailPicture);
            if (GrenadePicture != null)
            {
                foreach (ActionGunShots.TrailShot ActiveGrenade in GunShots.ArrayRocket)
                {
                    if (ActiveGrenade.State != ActionGunShots.ShotStates.Free)
                    {
                        DrawGrenadeTrail(ActiveGrenade, GrenadePicture);
                    }
                }
            }

            Texture2D LaserPicture = GetTexture(BrightSky2Content.SystemTextureFolder, BrightSky2Content.LaserTrailPicture);
            if (LaserPicture != null)
            {
                foreach (ActionGunShots.TrailShot ActiveLaser in GunShots.ArrayLaser)
                {
                    if (ActiveLaser.State != ActionGunShots.ShotStates.Free)
                    {
                        DrawLaserTrail(ActiveLaser, LaserPicture);
                    }
                }
            }
        }

        /// <summary>
        /// CRocketLauncher::Draw's trail: smoke blended over the screen, fading and growing toward its tail, its colour and alpha both 128 times
        /// the fade.
        /// </summary>
        private void DrawGrenadeTrail(ActionGunShots.TrailShot Grenade, Texture2D Picture)
        {
            int PointCount = ActionGunShots.CreateSmoothPath(Grenade.ArrayTrail, Grenade.TrailIndex, ActionGunShots.TrailDivision, ArrayTrailPoint);
            int TrailLength = Math.Min(Grenade.TrailLength, PointCount);
            float Fade = 1f;
            float Size = GrenadeTrailSize;
            for (int P = PointCount - 1; P >= PointCount - TrailLength + 1; --P)
            {
                float Alpha = (int)(FullColor * Fade);
                AddQuad(ArrayTrailPoint[P], Size, Size, 0f, Picture, 0, 0, TrailPictureSpan, TrailPictureSpan, new Vector4(Alpha, Alpha, Alpha, Alpha),
                    ActionSprite.BlendNormal);
                if (QuadCount >= MaximumQuads)
                {
                    Flush(Picture, ActionSprite.BlendNormal);
                }

                Fade -= 1f / TrailLength;
                Size += GrenadeTrailGrowth / TrailLength;
            }

            Flush(Picture, ActionSprite.BlendNormal);
        }

        /// <summary>
        /// CLaserGun::Draw's trail, added to the screen: at each point a sprite in the beam's colour brightened by 96, nine more along the way
        /// from the point before brightened by 64, and a glow four times as big in the beam's colour at a quarter of the alpha.
        /// </summary>
        private void DrawLaserTrail(ActionGunShots.TrailShot Laser, Texture2D Picture)
        {
            int PointCount = ActionGunShots.CreateSmoothPath(Laser.ArrayTrail, Laser.TrailIndex, ActionGunShots.TrailDivision, ArrayTrailPoint);
            int TrailLength = Math.Min(Laser.TrailLength, PointCount);
            float Fade = 1f;
            float Size = LaserTrailSize * Laser.Scale;
            Vector3 PreviousPoint = Vector3.Zero;
            for (int P = PointCount - 1; P >= PointCount - TrailLength + 1; --P)
            {
                float Alpha = (int)(FullColor * Fade);
                AddLaserQuad(ArrayTrailPoint[P], Size, Laser.Color + new Vector3(LaserHeadColor), Alpha, Picture);
                if (P != PointCount - 1)
                {
                    Vector3 Step = ArrayTrailPoint[P] - PreviousPoint;
                    float T = LaserBetweenStep;
                    for (int B = 0; B < LaserBetweenCount; ++B)
                    {
                        AddLaserQuad(PreviousPoint + Step * T, Size, Laser.Color + new Vector3(LaserBetweenColor), Alpha, Picture);
                        T += LaserBetweenStep;
                    }
                }

                PreviousPoint = ArrayTrailPoint[P];
                AddLaserQuad(ArrayTrailPoint[P], LaserGlowSize * Size, Laser.Color, (int)(LaserGlowAlpha * Fade), Picture);
                Fade -= 1f / TrailLength;
            }

            Flush(Picture, ActionSprite.BlendAdd);
        }

        private void AddLaserQuad(Vector3 Position, float Size, Vector3 QuadColor, float Alpha, Texture2D Picture)
        {
            Vector3 RoundedColor = new Vector3((int)QuadColor.X, (int)QuadColor.Y, (int)QuadColor.Z);
            AddQuad(Position, Size, Size, 0f, Picture, 0, 0, TrailPictureSpan, TrailPictureSpan, new Vector4(RoundedColor, Alpha), ActionSprite.BlendAdd);
            if (QuadCount >= MaximumQuads)
            {
                Flush(Picture, ActionSprite.BlendAdd);
            }
        }

        /// <summary>
        /// CHitEffectImage::DrawBord: each spark a square of the sprite size, its picture's rectangle less its last texel, fading with its life.
        /// </summary>
        private void DrawHitBoard(ActionBattleEffects.HitEffect ActiveHit, Texture2D Picture)
        {
            if (Picture == null)
            {
                return;
            }

            float Left = ActiveHit.TextureLeft;
            float Top = ActiveHit.TextureTop;
            float Right = Left + ActiveHit.TextureWidth - 1;
            float Bottom = Top + ActiveHit.TextureHeight - 1;
            for (int S = 0; S < ActiveHit.SparkNumber; ++S)
            {
                ActionBattleEffects.BattleSpark ActiveSpark = ActiveHit.ArraySpark[S];
                if (ActiveSpark.Life <= 0)
                {
                    break;
                }

                Vector4 SparkColor = new Vector4(FullColor, FullColor, FullColor, FullColor * ActiveSpark.Alpha);
                AddQuad(ActiveSpark.Position, ActiveHit.SpriteSize, ActiveHit.SpriteSize, 0f, Picture, Left, Top, Right, Bottom, SparkColor, ActionSprite.BlendAdd);
            }

            Flush(Picture, ActionSprite.BlendAdd);
        }

        /// <summary>
        /// CHitEffectImage::DrawSpark: each spark a line from where it is, dim, to along its move, bright yellow.
        /// </summary>
        private void DrawHitSparks(ActionBattleEffects.HitEffect ActiveHit)
        {
            float Length = SparkShortLength;
            if (ActiveHit.Kind == ActionBattleEffects.HitKinds.SparkLong)
            {
                Length = SparkLongLength;
            }

            int VertexCount = 0;
            for (int S = 0; S < ActiveHit.SparkNumber; ++S)
            {
                ActionBattleEffects.BattleSpark ActiveSpark = ActiveHit.ArraySpark[S];
                if (ActiveSpark.Life <= 0)
                {
                    break;
                }

                ArrayLineVertex[VertexCount] = new VertexPositionColor(ActiveSpark.Position, GetVertexColor(SparkTailColor, ActionSprite.BlendAdd));
                ArrayLineVertex[VertexCount + 1] = new VertexPositionColor(ActiveSpark.Position + ActiveSpark.Velocity * Length,
                    GetVertexColor(SparkTipColor, ActionSprite.BlendAdd));
                VertexCount += 2;
            }

            if (VertexCount == 0)
            {
                return;
            }

            Device.BlendState = AddBlend;
            foreach (EffectPass ActivePass in LineEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.LineList, ArrayLineVertex, 0, VertexCount / 2);
            }
        }

        /// <summary>
        /// CDeadEffect::Draw: the clouds and glitter alive, coloured by their number, bright in the middle of their life.
        /// </summary>
        private void DrawDead(ActionBattleEffects.DeadEffect ActiveDead, Texture2D Picture)
        {
            for (int P = 0; P < ActiveDead.ArrayPrimitive.Length; ++P)
            {
                ActionBattleEffects.BattleSpark ActivePrimitive = ActiveDead.ArrayPrimitive[P];
                if (ActivePrimitive.Life <= 0)
                {
                    continue;
                }

                int U = DeadCloudU;
                int V = DeadCloudV;
                if (ActivePrimitive.Kind == ActionBattleEffects.DeadKinds.Glitter)
                {
                    U = DeadGlitterU;
                    V = DeadGlitterV;
                    if (ActivePrimitive.Life % 3 == 1)
                    {
                        V = DeadGlitterBlinkV;
                    }
                }

                float Alpha = (int)(ActivePrimitive.Rate * Math.Sin(Math.PI * ActivePrimitive.Life / ActivePrimitive.LifeMax));
                Vector4 PrimitiveColor = new Vector4(ArrayDeadColor[P % ArrayDeadColor.Length], Alpha);
                AddQuad(ActiveDead.Position + ActivePrimitive.Position, DeadWidth * ActivePrimitive.Size, DeadHeight * ActivePrimitive.Size, 0f, Picture,
                    U, V, U + DeadSpan, V + DeadSpan, PrimitiveColor, ActionSprite.BlendAdd);
                if (QuadCount >= MaximumQuads)
                {
                    Flush(Picture, ActionSprite.BlendAdd);
                }
            }

            Flush(Picture, ActionSprite.BlendAdd);
        }

        /// <summary>
        /// A quad of Width by Height centred at Position facing the camera, turned on the screen by Angle (the PS2's screen goes down, so a
        /// positive angle turns clockwise), with its picture rectangle in texels.
        /// </summary>
        private void AddQuad(Vector3 Position, float Width, float Height, float Angle, Texture2D Picture, float Left, float Top, float Right, float Bottom,
            Vector4 QuadColor, int BlendMode)
        {
            float Cosine = (float)Math.Cos(-Angle);
            float Sine = (float)Math.Sin(-Angle);
            float HalfWidth = Width / 2f;
            float HalfHeight = Height / 2f;
            Vector3 TopLeft = Position + GetCorner(-HalfWidth, HalfHeight, Cosine, Sine);
            Vector3 TopRight = Position + GetCorner(HalfWidth, HalfHeight, Cosine, Sine);
            Vector3 BottomLeft = Position + GetCorner(-HalfWidth, -HalfHeight, Cosine, Sine);
            Vector3 BottomRight = Position + GetCorner(HalfWidth, -HalfHeight, Cosine, Sine);

            float U0 = Left / Picture.Width;
            float U1 = Right / Picture.Width;
            float V0 = Top / Picture.Height;
            float V1 = Bottom / Picture.Height;
            Color VertexColor = GetVertexColor(QuadColor, BlendMode);

            int First = QuadCount * QuadVertexCount;
            ArrayVertex[First] = new VertexPositionColorTexture(TopLeft, VertexColor, new Vector2(U0, V0));
            ArrayVertex[First + 1] = new VertexPositionColorTexture(TopRight, VertexColor, new Vector2(U1, V0));
            ArrayVertex[First + 2] = new VertexPositionColorTexture(BottomLeft, VertexColor, new Vector2(U0, V1));
            ArrayVertex[First + 3] = new VertexPositionColorTexture(BottomLeft, VertexColor, new Vector2(U0, V1));
            ArrayVertex[First + 4] = new VertexPositionColorTexture(TopRight, VertexColor, new Vector2(U1, V0));
            ArrayVertex[First + 5] = new VertexPositionColorTexture(BottomRight, VertexColor, new Vector2(U1, V1));
            ++QuadCount;
        }

        private Vector3 GetCorner(float X, float Y, float Cosine, float Sine)
        {
            return CameraRight * (X * Cosine - Y * Sine) + CameraUp * (X * Sine + Y * Cosine);
        }

        /// <summary>
        /// The vertex colour of a PS2 colour (0 to 255, 128 full): half of it, which the effect's alpha of 2 doubles back. An alpha above 128
        /// multiplies the colour instead where the alpha scales the source, so the GPU's alpha stays within 1.
        /// </summary>
        private static Color GetVertexColor(Vector4 PS2Color, int BlendMode)
        {
            Vector3 ColorPart = new Vector3(PS2Color.X, PS2Color.Y, PS2Color.Z);
            float AlphaPart = PS2Color.W;
            if (AlphaPart > FullColor && BlendMode != ActionSprite.BlendOpaque && BlendMode != ActionSprite.BlendAddNoAlpha)
            {
                ColorPart *= AlphaPart / FullColor;
                AlphaPart = FullColor;
            }

            ColorPart = Vector3.Clamp(ColorPart * VertexScale, Vector3.Zero, Vector3.One);
            return new Color(ColorPart.X, ColorPart.Y, ColorPart.Z, MathHelper.Clamp(AlphaPart * VertexScale, 0f, 1f));
        }

        private void Flush(Texture2D Picture, int BlendMode)
        {
            if (QuadCount == 0)
            {
                return;
            }

            Device.BlendState = GetBlendState(BlendMode);
            SpriteEffect.Texture = Picture;
            foreach (EffectPass ActivePass in SpriteEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, QuadCount * 2);
            }

            QuadCount = 0;
        }

        /// <summary>
        /// The GS blend of a sprite blend mode; 0 keeps the screen's mode, the translucent one here.
        /// </summary>
        private BlendState GetBlendState(int BlendMode)
        {
            switch (BlendMode)
            {
                case ActionSprite.BlendAdd:
                    return AddBlend;

                case ActionSprite.BlendSubtract:
                    return SubtractBlend;

                case ActionSprite.BlendOpaque:
                    return BlendState.Opaque;

                case ActionSprite.BlendAddNoAlpha:
                    return AddNoAlphaBlend;
            }

            return NormalBlend;
        }

        /// <summary>
        /// A blend of the colour; the screen's alpha is kept.
        /// </summary>
        private static BlendState CreateBlend(Blend Source, Blend Destination, BlendFunction Function)
        {
            BlendState NewBlend = new BlendState();
            NewBlend.ColorSourceBlend = Source;
            NewBlend.ColorDestinationBlend = Destination;
            NewBlend.ColorBlendFunction = Function;
            NewBlend.AlphaSourceBlend = Blend.Zero;
            NewBlend.AlphaDestinationBlend = Blend.One;
            NewBlend.AlphaBlendFunction = BlendFunction.Add;
            return NewBlend;
        }
    }
}
