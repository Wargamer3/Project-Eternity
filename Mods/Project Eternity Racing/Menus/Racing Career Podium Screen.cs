using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Sounds;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The podium the series ends on, the original's Podium map under Podium_Overlay: the series' first three pilots' crafts on their steps, the
    /// map's looping camera and music, and the overlay's Rank panel with the player's series rank, name and combat champion line.
    /// As the overlay opens, its black fades out in 1.005 seconds; the rank fades in from 2.476 to 3.049 seconds, the name from 3.042 to 3.614 and the
    /// combat champion's line from 4.938 to 5.763. The A Continue button answers after a second, the scene's delay; confirming fades the black back
    /// in for 0.467 seconds, then the rewards show.
    /// A split screen series has Podium_Overlay_2p instead: Rank1 with the first player's rank and name in Text_Glow_Blue on the left, Rank2 with
    /// the second player's in Text_Glow_Red on the right, the first fading in from 2.476 to 3.049 seconds and the second from 3.042 to 3.614, each
    /// combat champion's icon from 4.873 to 5.691 in its own image and its text from 4.938 to 5.763 in its label. That overlay has no black opening.
    /// The rewards then show the first player's, as the second player has no profile here.
    /// </summary>
    public sealed class RacingCareerPodiumScreen : GameScreen
    {
        private const float PanelLeft = 0.42813f * RacingMenuArt.ReferenceWidth;
        private const float PanelTop = 0.08889f * RacingMenuArt.ReferenceHeight;
        /// <summary>
        /// Podium_Overlay_2p's Rank1 and Rank2 panels.
        /// </summary>
        private const float FirstPanelLeft = 0.2f * RacingMenuArt.ReferenceWidth;
        private const float FirstPanelTop = 0.11111f * RacingMenuArt.ReferenceHeight;
        private const float FirstPanelWidth = (0.3625f - 0.2f) * RacingMenuArt.ReferenceWidth;
        private const float FirstPanelHeight = (0.27778f - 0.11111f) * RacingMenuArt.ReferenceHeight;
        private const float SecondPanelLeft = 0.68125f * RacingMenuArt.ReferenceWidth;
        private const float SecondPanelTop = 0.12222f * RacingMenuArt.ReferenceHeight;
        private const float SecondPanelWidth = (0.825f - 0.68125f) * RacingMenuArt.ReferenceWidth;
        private const float SecondPanelHeight = (0.27778f - 0.12222f) * RacingMenuArt.ReferenceHeight;
        private const float ButtonDelay = 1f;
        private const int PodiumPlaceCount = 3;

        private readonly RacingMenuSounds Sounds;
        private readonly RacingCareerSeriesRun SeriesRun;
        private readonly RacingMenuCurve OpenBlackCurve;
        private readonly RacingMenuCurve RankAlphaCurve;
        private readonly RacingMenuCurve NameAlphaCurve;
        private readonly RacingMenuCurve CombatOpacityCurve;
        private readonly RacingMenuCurve CombatIconAlphaCurve;
        private readonly RacingMenuCurve LeaveBlackCurve;
        private RacingPodiumStage Stage;
        private readonly RacingMenuArt Art;
        private RacingMenuButtonBar ButtonBar;
        private List<SoundCuePlayback> ListPodiumSound;
        private float OverlayTime;
        private float LeaveTime;
        private bool IsLeaving;

        public RacingCareerPodiumScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerSeriesRun SeriesRun)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.SeriesRun = SeriesRun;
            OpenBlackCurve = new RacingMenuCurve().AddKey(0f, 1f).AddKey(1.00507f, 0f);
            RankAlphaCurve = new RacingMenuCurve().AddKey(2.47597f, 0f).AddKey(3.04864f, 1f);
            NameAlphaCurve = new RacingMenuCurve().AddKey(3.04174f, 0f).AddKey(3.61441f, 1f);
            CombatOpacityCurve = new RacingMenuCurve().AddKey(4.93819f, 0f).AddKey(5.76292f, 1f);
            CombatIconAlphaCurve = new RacingMenuCurve().AddKey(4.87321f, 0f).AddKey(5.69139f, 1f);
            LeaveBlackCurve = new RacingMenuCurve().AddKey(0.02871f, 0f).AddKey(0.49552f, 1f);
            OverlayTime = 0f;
            LeaveTime = 0f;
            IsLeaving = false;
        }

        public override void Load()
        {
            Stage = new RacingPodiumStage(GraphicsDevice, Content, SeriesRun.Catalog.PodiumSceneryFilePath);
            int PodiumShipCount = Math.Min(PodiumPlaceCount, SeriesRun.ListPilot.Count);
            for (int P = 0; P < PodiumShipCount; ++P)
            {
                RacingCraft PodiumCraft = SeriesRun.ListPilot[P].PilotCraft;
                Stage.AddPodiumCraft(Content, new RacingVehicle(PodiumCraft.VehiclePath), PodiumCraft);
            }

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Continue"));
            ButtonBar = new RacingMenuButtonBar(ListButtonHint);
            ListPodiumSound = Sounds.PlaySceneryAutoPlayedSounds(SeriesRun.Catalog.PodiumSceneryFilePath);
        }

        public override void Unload()
        {
            foreach (SoundCuePlayback PodiumSound in ListPodiumSound)
            {
                PodiumSound.Stop();
            }

            Stage.Dispose();
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            OverlayTime += DeltaTime;
            Stage.Update(DeltaTime);
            Sounds.Update(DeltaTime);

            if (IsLeaving)
            {
                LeaveTime += DeltaTime;
                if (LeaveTime >= LeaveBlackCurve.GetEndTime())
                {
                    RemoveScreen(this);
                    PushScreen(new RacingCareerRewardsScreen(Sounds, Art, SeriesRun));
                }

                return;
            }

            if (OverlayTime >= ButtonDelay && InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                IsLeaving = true;
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            PresentationParameters Presentation = GraphicsDevice.PresentationParameters;
            Stage.DrawScene(Presentation.BackBufferWidth, Presentation.BackBufferHeight);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Stage.DrawOnViewport();
            RacingMenuBlack.Draw(g, Stage.GetFadeAlpha());
            Art.Begin(g, OverlayTime);
            if (SeriesRun.IsSplitScreen())
            {
                DrawSplitScreenOverlay(g);
            }
            else
            {
                DrawOverlay(g);
            }

            ButtonBar.Draw(g, Art, 1f);
            g.End();
            if (!SeriesRun.IsSplitScreen())
            {
                RacingMenuBlack.Draw(g, OpenBlackCurve.GetValue(OverlayTime));
            }

            if (IsLeaving)
            {
                RacingMenuBlack.Draw(g, LeaveBlackCurve.GetValue(LeaveTime));
            }

            g.Begin(SpriteSortMode.Deferred, null);
        }

        private void DrawOverlay(CustomSpriteBatch g)
        {
            RacingCareerSeriesPlayer SoloPlayer = SeriesRun.ListLocalPlayer[0];
            Vector2 PanelTopLeft = new Vector2(PanelLeft, PanelTop);
            RacingRankBadge.DrawRank(g, Art, PanelTopLeft, SeriesRun.GetPlayerRank(SoloPlayer), RankAlphaCurve.GetValue(OverlayTime));
            RacingRankBadge.DrawName(g, Art, PanelTopLeft, SoloPlayer.PilotName, NameAlphaCurve.GetValue(OverlayTime));
            if (SeriesRun.HasMostCombatPoints(SoloPlayer.Pilot))
            {
                RacingRankBadge.DrawCombatChampion(g, Art, PanelTopLeft, CombatOpacityCurve.GetValue(OverlayTime));
            }
        }

        /// <summary>
        /// Podium_Overlay_2p's Rank1 and Rank2, their widgets placed in shares of their panel; NumberSuffix in shares of its RaceRank.
        /// </summary>
        private void DrawSplitScreenOverlay(CustomSpriteBatch g)
        {
            Rectangle FirstPanel = new Rectangle((int)FirstPanelLeft, (int)FirstPanelTop, (int)FirstPanelWidth, (int)FirstPanelHeight);
            Rectangle FirstRank = GetOwnedBox(FirstPanel, 0.04327f, 0.05832f, 0.56731f, 0.85616f);
            Rectangle FirstSuffix = GetOwnedBox(FirstRank, 0.7627f, 0.20439f, 0.50847f, 0.30728f);
            Rectangle FirstName = GetOwnedBox(FirstPanel, -0.73077f, 0.96665f, 2.09615f, 0.53333f);
            Rectangle FirstCombat = GetOwnedBox(FirstPanel, -0.18269f, 1.33332f, 1.75f, 0.33333f);
            Rectangle FirstCombatIcon = GetOwnedBox(FirstPanel, -0.49038f, 1.19999f, 0.28846f, 0.5f);
            DrawSplitScreenPlayer(g, SeriesRun.ListLocalPlayer[0], RacingMenuTextMaterial.GlowBlue, RankAlphaCurve.GetValue(OverlayTime), FirstRank, FirstSuffix, FirstName,
                FirstCombat, FirstCombatIcon);

            Rectangle SecondPanel = new Rectangle((int)SecondPanelLeft, (int)SecondPanelTop, (int)SecondPanelWidth, (int)SecondPanelHeight);
            Rectangle SecondRank = GetOwnedBox(SecondPanel, -0.03804f, -0.00893f, 0.64131f, 0.91732f);
            Rectangle SecondSuffix = GetOwnedBox(SecondRank, 0.76271f, 0.2044f, 0.50847f, 0.30728f);
            Rectangle SecondName = GetOwnedBox(SecondPanel, -0.94566f, 0.96426f, 2.36957f, 0.57143f);
            Rectangle SecondCombat = GetOwnedBox(SecondPanel, -0.38044f, 1.35713f, 1.97826f, 0.35714f);
            Rectangle SecondCombatIcon = GetOwnedBox(SecondPanel, -0.72826f, 1.21428f, 0.32609f, 0.53571f);
            DrawSplitScreenPlayer(g, SeriesRun.ListLocalPlayer[1], RacingMenuTextMaterial.GlowRed, NameAlphaCurve.GetValue(OverlayTime), SecondRank, SecondSuffix, SecondName,
                SecondCombat, SecondCombatIcon);
        }

        /// <summary>
        /// A box placed and sized in shares of its owner's box, in whole pixels.
        /// </summary>
        private static Rectangle GetOwnedBox(Rectangle OwnerBox, float LeftShare, float TopShare, float WidthShare, float HeightShare)
        {
            return new Rectangle((int)(OwnerBox.X + LeftShare * OwnerBox.Width), (int)(OwnerBox.Y + TopShare * OwnerBox.Height), (int)(WidthShare * OwnerBox.Width),
                (int)(HeightShare * OwnerBox.Height));
        }

        private void DrawSplitScreenPlayer(CustomSpriteBatch g, RacingCareerSeriesPlayer SeriesPlayer, RacingMenuTextMaterial NameMaterial, float RankAlpha, Rectangle RankBox,
            Rectangle SuffixBox, Rectangle NameBox, Rectangle CombatBox, Rectangle CombatIconBox)
        {
            RacingRankBadge.DrawRankAt(g, Art, RankBox.Center.ToVector2(), SuffixBox.Center.ToVector2(), SeriesRun.GetPlayerRank(SeriesPlayer), RankAlpha);
            RacingRankBadge.DrawNameAt(g, Art, NameBox.Center.ToVector2(), SeriesPlayer.PilotName, NameMaterial, RankAlpha);
            if (SeriesRun.HasMostCombatPoints(SeriesPlayer.Pilot))
            {
                RacingRankBadge.DrawCombatChampionWidgets(g, Art, CombatIconBox, CombatBox, CombatIconAlphaCurve.GetValue(OverlayTime),
                    CombatOpacityCurve.GetValue(OverlayTime));
            }
        }
    }
}
