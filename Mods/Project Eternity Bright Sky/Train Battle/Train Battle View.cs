using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The gauges of the train's shooting game (sgSystemDrawBuggy): the train's at the top, the buggy's at the bottom.
    /// </summary>
    public class TrainBattleView : IDisposable
    {
        private const int BarWidth = 173;
        private const int BarHeight = 6;

        private const int TrainLeft = 20;
        private const int TrainTop = 20;
        private const int TrainBarLeft = 62;
        private const int TrainBarTop = 38;
        private static readonly Rectangle TrainPlate = new Rectangle(0, 0, 226, 40);
        private static readonly Rectangle TrainBar = new Rectangle(248, 57, 6, 6);
        private static readonly Color TrainBackColor = new Color(30, 46, 31) * 0.75f;

        private const int BuggyLeft = 32;
        private const int BuggyRise = 62;
        private const int BuggyBarLeft = 79;
        private const int BuggyBarDrop = 31;
        private static readonly Rectangle BuggyPlate = new Rectangle(0, 40, 232, 50);
        private static readonly Color FullColor = new Color(255, 255, 0);
        private static readonly Color EmptyColor = new Color(255, 96, 0);

        /// <summary>
        /// The buggy's gauge goes down to its life by this much a tick.
        /// </summary>
        private const float LifeStep = 0.05f;

        private readonly BrightSky2Interface Interface;
        private readonly Texture2D Sheet;
        private float ShownLife;

        public TrainBattleView(GraphicsDevice Device, BrightSky2Interface Interface, List<string> ListLoadError)
        {
            this.Interface = Interface;
            Sheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, TrainBattleContent.GaugePicture), ListLoadError);
            Reset();
        }

        public void Reset()
        {
            ShownLife = TrainBattleBuggy.MaximumLife;
        }

        public void Step(TrainBattle Battle)
        {
            ShownLife = Math.Max(Battle.Buggy.Life, ShownLife - LifeStep);
        }

        public void Draw(CustomSpriteBatch g, TrainBattle Battle)
        {
            Interface.Begin(g, false);
            Interface.FillBox(g, TrainBarLeft, TrainBarTop, TrainBarLeft + BarWidth, TrainBarTop + BarHeight, TrainBackColor);
            int TrainWidth = (int)(BarWidth * Math.Max(0f, Battle.Train.Life));
            Interface.DrawStretch(g, Sheet, TrainBarLeft, TrainBarTop, TrainWidth, BarHeight, TrainBar.X, TrainBar.Y, TrainBar.Width, TrainBar.Height, Color.White);
            Interface.DrawRect(g, Sheet, TrainLeft, TrainTop, TrainPlate.Width, TrainPlate.Height, TrainPlate.X, TrainPlate.Y, Color.White);

            int BuggyTop = BrightSky2Interface.ScreenHeight - BuggyRise;
            float LifeRatio = ShownLife / TrainBattleBuggy.MaximumLife;
            int BarTop = BuggyTop + BuggyBarDrop;
            Interface.DrawGradient(g, BuggyBarLeft, BarTop, BuggyBarLeft + (int)(BarWidth * LifeRatio), BarTop + BarHeight, EmptyColor,
                Color.Lerp(EmptyColor, FullColor, LifeRatio));
            Interface.DrawRect(g, Sheet, BuggyLeft, BuggyTop, BuggyPlate.Width, BuggyPlate.Height, BuggyPlate.X, BuggyPlate.Y, Color.White);
            g.End();
        }

        public void Dispose()
        {
            if (Sheet != null)
            {
                Sheet.Dispose();
            }
        }
    }
}
