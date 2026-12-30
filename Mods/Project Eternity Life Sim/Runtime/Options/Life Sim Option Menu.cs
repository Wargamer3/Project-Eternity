using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Life Sim's own options: the window, then its picture settings in groups, with what the selected one does written under them.
    public sealed class LifeSimOptionMenu : GameScreen
    {
        public enum Settings { Fullscreen, Msaa, Shadows, SoftShade, LightShafts, TreeShadows, Grass, TreeDetail, TreeLodDistance, TreeTriangles, Lamps, LampLight, ViewDistance, FastTime, VoxelGi,
            EffectVolume, FootstepVolume, AmbienceVolume }

        const int SettingCount = 18;
        const int RowHeight = 22;
        const int HeaderHeight = 28;

        SpriteFont fntArial12;
        FMODSound sndSelection;
        FMODSound sndCancel;
        Settings Setting;

        public LifeSimOptionMenu()
            : base()
        {
            Setting = Settings.Fullscreen;
        }

        public override void Load()
        {
            fntArial12 = Content.Load<SpriteFont>("Fonts/Arial12");
            sndSelection = new FMODSound(FMODSystem, "Content/SFX/Selection.mp3");
            sndCancel = new FMODSound(FMODSystem, "Content/SFX/Cancel.mp3");
        }

        public override void Update(GameTime gameTime)
        {
            if (InputHelper.InputUpPressed())
            {
                int Previous = (int)Setting - 1;
                if (Previous < 0)
                {
                    Previous = SettingCount - 1;
                }

                Setting = (Settings)Previous;
                sndSelection.Play();
            }
            else if (InputHelper.InputDownPressed())
            {
                int Next = (int)Setting + 1;
                if (Next >= SettingCount)
                {
                    Next = 0;
                }

                Setting = (Settings)Next;
                sndSelection.Play();
            }
            else if (InputHelper.InputLeftPressed())
            {
                ChangeSetting(-1);
                sndSelection.Play();
            }
            else if (InputHelper.InputRightPressed() || InputHelper.InputConfirmPressed())
            {
                ChangeSetting(1);
                sndSelection.Play();
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
                sndCancel.Play();
            }
        }

        void ChangeSetting(int Direction)
        {
            switch (Setting)
            {
                case Settings.Fullscreen:
                    Constants.graphics.IsFullScreen = !Constants.graphics.IsFullScreen;
                    Constants.graphics.ApplyChanges();
                    break;

                case Settings.Msaa:
                    PictureOptions.Msaa = !PictureOptions.Msaa;
                    Constants.graphics.PreferMultiSampling = PictureOptions.Msaa;
                    Constants.graphics.ApplyChanges();
                    break;

                case Settings.Shadows:
                    PictureOptions.CycleShadows(Direction);
                    break;

                case Settings.SoftShade:
                    PictureOptions.Shade = !PictureOptions.Shade;
                    break;

                case Settings.LightShafts:
                    PictureOptions.Shafts = !PictureOptions.Shafts;
                    break;

                case Settings.TreeShadows:
                    PictureOptions.CycleTreeShadows(Direction);
                    break;

                case Settings.Grass:
                    PictureOptions.CycleGrass(Direction);
                    break;

                case Settings.TreeDetail:
                    PictureOptions.CycleTrees(Direction);
                    break;

                case Settings.TreeLodDistance:
                    PictureOptions.CycleTreeLod(Direction);
                    break;

                case Settings.TreeTriangles:
                    PictureOptions.CycleTreeTriangles(Direction);
                    break;

                case Settings.Lamps:
                    PictureOptions.Lamps = !PictureOptions.Lamps;
                    break;

                case Settings.LampLight:
                    PictureOptions.BakedLight = !PictureOptions.BakedLight;
                    break;

                case Settings.ViewDistance:
                    PictureOptions.CycleDistance(Direction);
                    break;

                case Settings.FastTime:
                    PictureOptions.FastTime = !PictureOptions.FastTime;
                    break;

                case Settings.VoxelGi:
                    PictureOptions.Voxel = !PictureOptions.Voxel;
                    break;

                case Settings.EffectVolume:
                    SoundOptions.CycleEffects(Direction);
                    break;

                case Settings.FootstepVolume:
                    SoundOptions.CycleFootsteps(Direction);
                    break;

                case Settings.AmbienceVolume:
                    SoundOptions.CycleAmbience(Direction);
                    break;
            }

            SavedOptions.Keep(Setting);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), Color.FromNonPremultiplied(0, 0, 0, 170));
            g.DrawString(fntArial12, "Life Sim options", new Vector2(10, 8), Color.White);

            int Y = 36;
            Y = DrawHeader(g, "Display", Y);
            Y = DrawRow(g, Settings.Fullscreen, "Fullscreen", GetEnabledText(Constants.graphics.IsFullScreen), Y, true);
            Y = DrawRow(g, Settings.Msaa, "MSAA", GetEnabledText(PictureOptions.Msaa), Y, true);
            Y = DrawHeader(g, "Shadows", Y);
            Y = DrawRow(g, Settings.Shadows, "Sun shadows", PictureOptions.ShadowLabel, Y, true);
            Y = DrawRow(g, Settings.SoftShade, "Soft shade", GetEnabledText(PictureOptions.Shade), Y, true);
            Y = DrawRow(g, Settings.LightShafts, "Light shafts", GetEnabledText(PictureOptions.Shafts), Y, PictureOptions.Shade);
            Y = DrawRow(g, Settings.TreeShadows, "Tree shadows", PictureOptions.TreeShadowLabel, Y, PictureOptions.ShadowCascades > 0);
            Y = DrawHeader(g, "Vegetation", Y);
            Y = DrawRow(g, Settings.Grass, "Grass", PictureOptions.GrassLabel, Y, true);
            Y = DrawRow(g, Settings.TreeDetail, "Tree detail", PictureOptions.TreeLabel, Y, true);
            Y = DrawRow(g, Settings.TreeLodDistance, "Tree LOD distance", PictureOptions.TreeLodLabel, Y, true);
            Y = DrawRow(g, Settings.TreeTriangles, "Tree triangles", GetTreeTriangleText(), Y, true);
            Y = DrawHeader(g, "Lights", Y);
            Y = DrawRow(g, Settings.Lamps, "Lamps", GetEnabledText(PictureOptions.Lamps), Y, true);
            Y = DrawRow(g, Settings.LampLight, "Lamp light", PictureOptions.LampLightLabel, Y, PictureOptions.Lamps);
            Y = DrawHeader(g, "World", Y);
            Y = DrawRow(g, Settings.ViewDistance, "View distance", PictureOptions.DistanceLabel, Y, true);
            Y = DrawRow(g, Settings.FastTime, "Fast time", GetEnabledText(PictureOptions.FastTime), Y, true);
            Y = DrawRow(g, Settings.VoxelGi, "Voxel GI", GetEnabledText(PictureOptions.Voxel), Y, true);
            Y = DrawHeader(g, "Sound", Y);
            Y = DrawRow(g, Settings.EffectVolume, "Blows and magic", SoundOptions.EffectLabel, Y, true);
            Y = DrawRow(g, Settings.FootstepVolume, "Footsteps", SoundOptions.FootstepLabel, Y, true);
            Y = DrawRow(g, Settings.AmbienceVolume, "Places", SoundOptions.AmbienceLabel, Y, true);

            Y += 12;
            g.DrawString(fntArial12, GetSettingHelp(Setting), new Vector2(10, Y), Color.LightGray);
            Y += RowHeight;
            if (string.IsNullOrEmpty(PictureOptions.RenderDiagnostic))
            {
                g.DrawString(fntArial12, "Renderer: OK", new Vector2(10, Y), Color.LightGray);
            }
            else
            {
                g.DrawString(fntArial12, "Renderer: " + PictureOptions.RenderDiagnostic, new Vector2(10, Y), Color.Orange);
            }

            Y += RowHeight;
            g.DrawString(fntArial12, "Up and down pick a setting, left and right change it. Cancel closes.", new Vector2(10, Y), Color.Gray);
        }

        int DrawHeader(CustomSpriteBatch g, string Title, int Y)
        {
            Y += 6;
            g.DrawString(fntArial12, Title, new Vector2(10, Y), Color.Gold);
            g.Draw(sprPixel, new Rectangle(10, Y + HeaderHeight - 10, Constants.Width - 20, 1), Color.FromNonPremultiplied(255, 215, 0, 90));
            return Y + HeaderHeight - 6;
        }

        int DrawRow(CustomSpriteBatch g, Settings RowSetting, string Name, string Value, int Y, bool Enabled)
        {
            if (RowSetting == Setting)
            {
                g.Draw(sprPixel, new Rectangle(0, Y, Constants.Width, RowHeight), Color.FromNonPremultiplied(255, 255, 255, 100));
            }

            Color NameColor = Color.White;
            Color ValueColor = Color.Red;
            if (!Enabled)
            {
                NameColor = Color.Gray;
                ValueColor = Color.Gray;
            }

            g.DrawString(fntArial12, Name, new Vector2(24, Y), NameColor);
            g.DrawStringRightAligned(fntArial12, Value, new Vector2(Constants.Width - 10, Y), ValueColor);
            return Y + RowHeight;
        }

        static string GetSettingHelp(Settings HelpSetting)
        {
            switch (HelpSetting)
            {
                case Settings.Fullscreen:
                    return "Fills the screen with the game's window.";

                case Settings.Msaa:
                    return "Smooths the edges of models with 4 samples per pixel.";

                case Settings.Shadows:
                    return "Near: two sun shadow maps around the player. Full: four, out to the far trees.";

                case Settings.SoftShade:
                    return "Ambient occlusion: corners, eaves and the foot of walls get less light from the sky.";

                case Settings.LightShafts:
                    return "Rays of light streaming from the sun across the screen. Needs soft shade.";

                case Settings.TreeShadows:
                    return "Light: trees cast their lighter card level. Near detail: the full tree where its shadow is large. Full: the full tree everywhere.";

                case Settings.Grass:
                    return "Thin spaces the grass cards wider apart than Full.";

                case Settings.TreeDetail:
                    return "Low draws the leaves as opaque cards that face the eye.";

                case Settings.TreeLodDistance:
                    return "How far trees keep their full mesh, against what their files ask for. Lower is lighter.";

                case Settings.TreeTriangles:
                    return "The most triangles the trees in view may draw each frame. Over it, trees take their lighter levels closer to the eye.";

                case Settings.Lamps:
                    return "Lamps and candles light the world around them.";

                case Settings.LampLight:
                    return "Baked reads lamp light from the baked volumes, with walls casting shadows. Real time computes it each frame.";

                case Settings.ViewDistance:
                    return "How far the detailed world, the trees and their cover are drawn.";

                case Settings.FastTime:
                    return "Runs the day faster.";

                case Settings.EffectVolume:
                    return "How loud the blows and the spells are.";

                case Settings.FootstepVolume:
                    return "How loud the steps are, against the rest.";

                case Settings.AmbienceVolume:
                    return "How loud the rain, the fires, the fountains and the halls of the dungeons are.";

                default:
                    return "Lights the scene with light bounced between surfaces.";
            }
        }

        // The limit, then what the trees drew in a recent frame.
        static string GetTreeTriangleText()
        {
            ForestTriangleBudget TriangleBudget = LifeSimRenderResources.Get(Constants.graphics.GraphicsDevice).Forest.TriangleBudget;
            if (!TriangleBudget.HasCount)
            {
                return PictureOptions.TreeTriangleLabel;
            }

            return PictureOptions.TreeTriangleLabel + "   (now " + PictureOptions.GetTriangleText(TriangleBudget.CountedTriangles) + ")";
        }

        static string GetEnabledText(bool Enabled)
        {
            if (Enabled)
            {
                return "On";
            }

            return "Off";
        }
    }
}
