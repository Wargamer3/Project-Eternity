using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The character's panel of the item page (ItemMenuCharaStatusDraw): the tabs of the party, the weapon and the defense, the HP and WHP bars, the water
    /// drops and the member's 3D figure, which moves in its window. The screen loads the figure and draws it between the panel and what lies over it.
    /// </summary>
    public class ItemCharacterPanel
    {
        private const int PanelX = 0x3A;
        private const int PanelY = 0xB4;
        private const int PanelWidth = 0xFC;
        private const int PanelV = 0x50;
        private const int PanelHeight = 0x86;

        private const int NumberU = 0x100;
        private const int NumberV = 0x60;
        private const int NumberWidth = 0xC;
        private const int NumberHeight = 0xE;

        /// <summary>
        /// The window of the figure (MGSetWindowRect), and the strip of the panel over its bottom, clear at the top and full at the bottom.
        /// </summary>
        private const int WindowX = PanelX + 0x82;
        private const int WindowY = 0xBA;
        private const int WindowWidth = 0x76;
        private const int WindowHeight = 0x7E;
        private const int StripX = PanelX + 0x7E;
        private const int StripY = PanelY + 0x6F;
        private const int StripU = 0x7E;
        private const int StripV = 0xBE;
        private const int StripWidth = 0x7E;
        private const int StripHeight = 0x17;

        /// <summary>
        /// MGSetProjection(800) for a picture of 448 lines, whose middle is the line 224, as on the weapon page.
        /// </summary>
        private const float ProjectionDistance = 800f;
        private const float ScreenCentreX = BrightSkyInterface.ScreenWidth / 2f;
        private const float ScreenCentreY = 224f;
        private const float NearDistance = 1f;
        private const float FarDistance = 1000f;

        /// <summary>
        /// ItemMenuMainKey steps a figure four times before it shows it.
        /// </summary>
        private const int FigureDelayTicks = 4;
        private const int RestMotion = 0;
        private const int WeakMotion = 1;
        private const float TickSeconds = 1f / 60f;
        private const float SlowRate = 0.5f;

        private const float LowRatio = 0.3f;
        private const float VeryLowRatio = 0.15f;
        private const int BarScale = 153;
        private const float FullHP = 200f;
        private const float FullWHP = 99f;
        private const int BarHeight = 0x10;
        private const int BarU = 0x154;
        private const int BarMiddleWidth = 4;
        private const int BarEndWidth = 0xA;
        private const int HPBarEndU = 0x154;
        private const int WHPBarEndU = 0x158;
        private const int FillHeight = 6;
        private const int DigitSize = 12;
        private const int DigitV = 176;
        private const int LowDigitV = 188;
        private const int SlashU = 0x78;
        private const int SlashShift = 11;

        private const int WaterPerDrop = 10;
        private const float WaterPerDropStage = 2.5f;
        private const int DropStep = 0x12;

        private const int TabX = PanelX + 0x10;
        private const int TabY = PanelY - 0x12;
        private const int TabStep = 0xC;
        private const int TabV = 0xD8;
        private const int TabEdgeWidth = 0x1C;
        private const int TabEdgeHeight = 0x13;
        private const int TabBeforeU = 0xA6;
        private const int TabAfterU = 0x8A;
        private const int TabAfterShift = 0x7D;
        private const int ShownTabY = PanelY - 0x15;
        private const int ShownTabHeight = 0x1B;
        private const int NameX = PanelX + 0x60;
        private const int NameY = PanelY - 0x12;

        private readonly BrightSkyInterface Interface;
        private readonly AilmentLabel Label;
        private DungeonPartyMember[] ArrayMember;
        private int MemberIndex;
        private CharacterModel Figure;
        private bool IsFigureWanted;
        private int FigureTicks;
        private int Motion;
        private float MotionSeconds;

        public ItemCharacterPanel(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            Label = new AilmentLabel(Interface);
            ArrayMember = new DungeonPartyMember[0];
        }

        public DungeonPartyMember ShownMember
        {
            get
            {
                return ArrayMember[MemberIndex];
            }
        }

        public int MemberCount
        {
            get
            {
                return ArrayMember.Length;
            }
        }

        /// <summary>
        /// Whether the screen has a figure to draw in the window.
        /// </summary>
        public bool IsFigureShown
        {
            get
            {
                return Figure != null && FigureTicks >= FigureDelayTicks;
            }
        }

        public CharacterModel ShownFigure
        {
            get
            {
                return Figure;
            }
        }

        public void Show(DungeonPartyMember[] ArrayMember, int MemberIndex)
        {
            this.ArrayMember = ArrayMember;
            this.MemberIndex = Math.Max(0, Math.Min(ArrayMember.Length - 1, MemberIndex));
            Figure = null;
            FigureTicks = 0;
            Motion = RestMotion;
            MotionSeconds = 0f;
            IsFigureWanted = ArrayMember.Length > 0 && ShownMember.Character.MenuFigurePath.Length > 0;
        }

        /// <summary>
        /// ChangeMenuChara: the next member of the party, or the one before, around its ends. Returns false when the party has nobody else.
        /// </summary>
        public bool ChangeMember(int Step)
        {
            if (ArrayMember.Length < 2)
            {
                return false;
            }

            Show(ArrayMember, (MemberIndex + Step + ArrayMember.Length) % ArrayMember.Length);
            return true;
        }

        /// <summary>
        /// The file of the figure the panel waits for, empty when it has it already or the member has none.
        /// </summary>
        public string GetWantedFigurePath()
        {
            if (!IsFigureWanted)
            {
                return string.Empty;
            }

            return BrightSkyContent.ModelsPath + ShownMember.Character.MenuFigurePath + BrightSkyContent.ModelExtension;
        }

        public void SetFigure(CharacterModel Figure)
        {
            this.Figure = Figure;
            IsFigureWanted = false;
            FigureTicks = 0;
            if (Figure != null)
            {
                Figure.Pose(Motion, MotionSeconds, true);
                Figure.ClearCloths(GetFigureWorld());
            }
        }

        /// <summary>
        /// MenuCharaPolyDraw's step: the member stands, or bends down when poisoned, fallen or under 30% of its HP. Goo slows it by half; ice and a fall
        /// stop it.
        /// </summary>
        public void Step()
        {
            Label.Step();
            if (Figure == null)
            {
                return;
            }

            DungeonPlayer Status = ShownMember.Player;
            int NextMotion = RestMotion;
            if (Status.HP < LowRatio * Status.MaximumHP || Status.HasAilment(DungeonPlayer.Ailments.Poison))
            {
                NextMotion = WeakMotion;
            }

            if (NextMotion != Motion)
            {
                Motion = NextMotion;
                MotionSeconds = 0f;
            }

            if (Status.HP > 0 && !Status.HasAilment(DungeonPlayer.Ailments.Freeze))
            {
                float Rate = 1f;
                if (Status.HasAilment(DungeonPlayer.Ailments.Goo))
                {
                    Rate = SlowRate;
                }

                MotionSeconds += TickSeconds * Rate;
            }

            ++FigureTicks;
            Figure.Pose(Motion, MotionSeconds, true);
            Figure.StepCloths(GetFigureWorld(), null, false, 0f);
        }

        /// <summary>
        /// SetItemMenuColor: the light around the figure, which takes the last of its ailments' colours.
        /// </summary>
        public Vector3 GetFigureAmbient(Vector3 MenuAmbient)
        {
            DungeonPlayer Status = ShownMember.Player;
            if (Status.HasAilment(DungeonPlayer.Ailments.Stamina))
            {
                return new Vector3(230f, 168f, 92f);
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Curse))
            {
                return new Vector3(171f, 40f, 125f);
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Poison))
            {
                return new Vector3(156f, 122f, 182f);
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Goo))
            {
                return new Vector3(36f, 148f, 195f);
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Freeze))
            {
                return new Vector3(83f, 104f, 95f);
            }

            return MenuAmbient;
        }

        public Matrix GetFigureWorld()
        {
            PlayerCharacter Character = ShownMember.Character;
            return Matrix.CreateScale(Character.MenuFigureScale) * Matrix.CreateTranslation(Character.MenuFigureX, Character.MenuFigureY, 0f);
        }

        /// <summary>
        /// The figure's window on the 640 by 480 screen, which cuts it.
        /// </summary>
        public static Rectangle GetFigureWindow()
        {
            return new Rectangle(WindowX, WindowY, WindowWidth, WindowHeight);
        }

        /// <summary>
        /// The part of the menu's projection that falls in the figure's window.
        /// </summary>
        public static Matrix GetFigureProjection()
        {
            return Matrix.CreatePerspectiveOffCenter((WindowX - ScreenCentreX) / ProjectionDistance, (WindowX + WindowWidth - ScreenCentreX) / ProjectionDistance,
                (ScreenCentreY - WindowY - WindowHeight) / ProjectionDistance, (ScreenCentreY - WindowY) / ProjectionDistance, NearDistance, FarDistance);
        }

        /// <summary>
        /// What lies under the figure: the panel and the defense.
        /// </summary>
        public void DrawBack(CustomSpriteBatch g)
        {
            Interface.DrawStretchedSprite(g, Interface.StatusSheet, new Rectangle(PanelX, PanelY + 1, PanelWidth, PanelHeight - 1), 0, PanelV, PanelWidth, PanelHeight,
                Color.White);
            DrawPlateNumber(g, ShownMember.Player.Defense, PanelX + 0x64, PanelY + 0x24);
        }

        /// <summary>
        /// What lies over the figure. The ailment, the bars and the tabs come in the game's order.
        /// </summary>
        public void DrawFront(CustomSpriteBatch g)
        {
            if (IsFigureShown)
            {
                for (int R = 0; R < StripHeight; ++R)
                {
                    Interface.DrawSprite(g, Interface.StatusSheet, StripX, StripY + R, StripU, StripV + R, StripWidth, 1,
                        BrightSkyInterface.GetAlpha(BrightSkyInterface.FullIntensity * R / StripHeight));
                }
            }

            DungeonPlayer Status = ShownMember.Player;
            Label.Draw(g, PanelX + 0x6E, PanelY + 0x14, Status, BrightSkyInterface.FullIntensity);

            int MaximumHP = Math.Max(1, Status.MaximumHP);
            int HPWidth = (int)(MaximumHP * BarScale / FullHP);
            OwnedWeapon Weapon = Status.Weapon;
            int MaximumWHP = Math.Max(1, Weapon.MaximumWHP);
            int WHPWidth = (int)(BarScale * MaximumWHP / FullWHP);
            DrawBarFrame(g, PanelY + 0x41, HPWidth, HPBarEndU);
            DrawBarFrame(g, PanelY + 0x51, WHPWidth, WHPBarEndU);
            DrawWaterPlaces(g, Status);

            float HPRatio = Status.HP / (float)MaximumHP;
            Color HPLeftColor = BrightSkyInterface.GetPlainColor(0x40, 0xC1, 0x82, BrightSkyInterface.FullIntensity);
            Color HPRightColor = BrightSkyInterface.GetPlainColor(0x00, 0x81, 0xFF, BrightSkyInterface.FullIntensity);
            if (HPRatio < VeryLowRatio)
            {
                HPLeftColor = BrightSkyInterface.GetPlainColor(0xFF, 0x00, 0x00, BrightSkyInterface.FullIntensity);
                HPRightColor = BrightSkyInterface.GetPlainColor(0x3F, 0x00, 0x00, BrightSkyInterface.FullIntensity);
            }
            else if (HPRatio < LowRatio)
            {
                HPLeftColor = BrightSkyInterface.GetPlainColor(0xFF, 0x00, 0xC6, BrightSkyInterface.FullIntensity);
                HPRightColor = BrightSkyInterface.GetPlainColor(0x3F, 0x00, 0x31, BrightSkyInterface.FullIntensity);
            }

            DrawFill(g, PanelY + 0x46, HPWidth, HPRatio, HPLeftColor, HPRightColor);
            DrawValues(g, PanelY + 0x47, HPWidth, Status.HP, MaximumHP, HPRatio);

            float WHPRatio = Weapon.WHP / MaximumWHP;
            DrawFill(g, PanelY + 0x56, WHPWidth, WHPRatio, BrightSkyInterface.GetPlainColor(0xFF, 0x80, 0x00, BrightSkyInterface.FullIntensity),
                BrightSkyInterface.GetPlainColor(0xFF, 0x20, 0x00, BrightSkyInterface.FullIntensity));
            DrawValues(g, PanelY + 0x57, WHPWidth, (int)Math.Ceiling(Weapon.WHP), MaximumWHP, WHPRatio);

            DrawWater(g, Status);
            DrawTabs(g);
            Interface.DrawWeaponIcon(g, Weapon.Definition, PanelX + 0x16, PanelY + 0x10, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
            DrawPlateNumber(g, Weapon.GetTotalAttack(), PanelX + 0x36, PanelY + 0x24);

            string Name = ShownMember.Name;
            Interface.DrawText(g, Name, NameX + TabStep * MemberIndex - Name.Length * GaijiFont.TabNameStyle.CharWidth / 2, NameY, GaijiFont.TabNameStyle,
                BrightSkyInterface.FullIntensity);
        }

        private void DrawPlateNumber(CustomSpriteBatch g, int Value, int RightX, int Y)
        {
            Interface.DrawMenuNumber(g, Interface.StatusSheet, Value, RightX, Y, NumberU, NumberV, NumberWidth, NumberHeight + 1, Color.White);
        }

        private void DrawBarFrame(CustomSpriteBatch g, int Y, int Width, int EndU)
        {
            Interface.DrawStretchedSprite(g, Interface.StatusSheet, new Rectangle(PanelX + 0x22, Y, Width, BarHeight), BarU, 0, BarMiddleWidth, BarHeight, Color.White);
            Interface.DrawSprite(g, Interface.StatusSheet, PanelX + 0x1A + Width, Y, EndU, 0, BarEndWidth, BarHeight);
        }

        private void DrawFill(CustomSpriteBatch g, int Y, int Width, float Ratio, Color LeftColor, Color RightColor)
        {
            Interface.DrawGradient(g, PanelX + 0x1F, Y, (int)(Width * MathHelper.Clamp(Ratio, 0f, 1f)), FillHeight, LeftColor, RightColor);
        }

        /// <summary>
        /// DrawStatusNumberNowAndMax: the stay frame digits, in their second row under 30%, the maximum up to its place right of the bar.
        /// </summary>
        private void DrawValues(CustomSpriteBatch g, int Y, int BarWidth, int Value, int MaximumValue, float Ratio)
        {
            int ShownDigitV = DigitV;
            if (Ratio < LowRatio)
            {
                ShownDigitV = LowDigitV;
            }

            int SlashX = Interface.DrawMenuNumber(g, Interface.StayFrameSheet, MaximumValue, PanelX + 0x3C + BarWidth, Y, 0, ShownDigitV, DigitSize, DigitSize + 1,
                Color.White) - SlashShift;
            Interface.DrawSprite(g, Interface.StayFrameSheet, SlashX, Y, SlashU, ShownDigitV, DigitSize, DigitSize);
            Interface.DrawMenuNumber(g, Interface.StayFrameSheet, Value, SlashX, Y, 0, ShownDigitV, DigitSize, DigitSize + 1, Color.White);
        }

        /// <summary>
        /// One place per 10 of the maximum water, the last one with its end.
        /// </summary>
        private void DrawWaterPlaces(CustomSpriteBatch g, DungeonPlayer Status)
        {
            int PlaceCount = (int)Status.MaximumWater / WaterPerDrop;
            int PlaceX = PanelX + 0x1E;
            for (int P = 0; P < PlaceCount - 1; ++P)
            {
                Interface.DrawStretchedSprite(g, Interface.StatusSheet, new Rectangle(PlaceX, PanelY + 0x64, DropStep, 0x15), 0x154, 0x10, DropStep, 0x14, Color.White);
                PlaceX += DropStep;
            }

            Interface.DrawStretchedSprite(g, Interface.StatusSheet, new Rectangle(PlaceX, PanelY + 0x64, 0x18, 0x15), 0x166, 0x10, 0x18, 0x14, Color.White);
        }

        private void DrawWater(CustomSpriteBatch g, DungeonPlayer Status)
        {
            int DropX = PanelX + 0x20;
            int DropCount = (int)Status.Water / WaterPerDrop;
            for (int D = 0; D < DropCount; ++D)
            {
                Interface.DrawSprite(g, Interface.StatusSheet, DropX, PanelY + 0x60, 0x128, 0x2C, 0x10, 0x14);
                DropX += DropStep;
            }

            int Remainder = (int)Status.Water % WaterPerDrop;
            if (Remainder > 0)
            {
                Interface.DrawSprite(g, Interface.StatusSheet, DropX, PanelY + 0x60, 0x128 + (3 - (int)(Remainder / WaterPerDropStage)) * 0x10, 0x2C, 0x10, 0x14);
            }
        }

        /// <summary>
        /// The edges of the other members' tabs, those before the shown one on its left and those after on its right, then its own.
        /// </summary>
        private void DrawTabs(CustomSpriteBatch g)
        {
            for (int M = 0; M < MemberIndex; ++M)
            {
                Interface.DrawStretchedSprite(g, Interface.StatusSheet, new Rectangle(TabX + TabStep * M, TabY, TabEdgeWidth, TabEdgeHeight), TabBeforeU, TabV,
                    TabEdgeWidth, TabEdgeHeight + 1, Color.White);
            }

            for (int M = ArrayMember.Length - 1; M > MemberIndex; --M)
            {
                Interface.DrawStretchedSprite(g, Interface.StatusSheet, new Rectangle(TabX + TabAfterShift + TabStep * M, TabY, TabEdgeWidth, TabEdgeHeight), TabAfterU, TabV,
                    TabEdgeWidth, TabEdgeHeight + 1, Color.White);
            }

            int ShownX = TabX + TabStep * MemberIndex;
            Interface.DrawStretchedSprite(g, Interface.StatusSheet, new Rectangle(ShownX, ShownTabY, 0x20, ShownTabHeight), 0, TabV, 0x20, ShownTabHeight + 1, Color.White);
            Interface.DrawStretchedSprite(g, Interface.StatusSheet, new Rectangle(ShownX + 0x20, ShownTabY, 0x5E, ShownTabHeight), 0x20, TabV, 0x4A, ShownTabHeight + 1,
                Color.White);
            Interface.DrawStretchedSprite(g, Interface.StatusSheet, new Rectangle(ShownX + 0x7E, ShownTabY, 0x20, ShownTabHeight), 0x6A, TabV, 0x20, ShownTabHeight + 1,
                Color.White);
        }
    }
}
