using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.AnimationScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.UnitTests.SorcererStreetTests
{
    [TestClass]
    public class SorcererStreetMapTests
    {
        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void BombHitsTheThreeByThreeSquareWhenItExplodes(bool OccupiedCenter)
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            TerrainSorcererStreet[,] ArrayOriginalTerritory = Map.LayerManager.ListLayer[0].ArrayTerrain;
            TerrainSorcererStreet[,] ArrayTerritory = new TerrainSorcererStreet[4, 4];
            Map.MapSize = new Point(4, 4);
            Map.LayerManager.ListLayer[0].ArrayTerrain = ArrayTerritory;
            for (int Y = 0; Y < 4; ++Y)
            {
                for (int X = 0; X < 4; ++X)
                {
                    if (Y == 0 && X < 3)
                    {
                        ArrayTerritory[X, Y] = ArrayOriginalTerritory[X, Y];
                    }
                    else
                    {
                        ArrayTerritory[X, Y] = new ElementalTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, 0, Map.LayerHeight, 0, 1);
                        Map.ListArea[0].ListTerrainInArea.Add(ArrayTerritory[X, Y]);
                    }
                }
            }

            for (int Y = 0; Y < 4; ++Y)
            {
                for (int X = 0; X < 4; ++X)
                {
                    TerrainSorcererStreet TargetTerritory = ArrayTerritory[X, Y];
                    if (TargetTerritory.DefendingCreature != null || (!OccupiedCenter && X == 1 && Y == 1))
                    {
                        continue;
                    }
                    Player CreatureOwner = Map.ListPlayer[(X + Y) % 2];
                    CreatureCard TargetCreature = SorcererStreetTestHelper.CreateCreature("Aqualing", 40, 30);
                    TargetCreature.ClearAbilities();
                    TargetTerritory.PlayerOwner = CreatureOwner;
                    TargetTerritory.DefendingCreature = TargetCreature;
                    CreatureOwner.ListSummonedCreature.Add(TargetTerritory);
                    Map.ListSummonedCreature.Add(TargetTerritory);
                    Map.DicTeam[CreatureOwner.TeamIndex].IncreaseChainLevels(TargetTerritory.TerrainTypeIndex);
                    Map.OnCreatureSummon(TargetCreature, TargetTerritory);
                }
            }

            ThrowBombMutator BombMutator = new ThrowBombMutator(Map);
            ThrownBomb Bomb = BombMutator.ThrowBomb(0, ArrayTerritory[1, 1]);
            Assert.IsNull(BombMutator.ThrowBomb(0, ArrayTerritory[2, 2]));
            Assert.AreEqual(Map.ListPlayer[0].GamePiece.Position, Bomb.Position);
            Bomb.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.3)));
            Assert.IsFalse(Bomb.HasExploded);
            Assert.IsTrue(Bomb.Position.Z > 0);
            Assert.AreEqual(40, ArrayTerritory[0, 0].DefendingCreature.CurrentHP);
            Bomb.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1)));
            Assert.IsTrue(Bomb.HasLanded);
            if (!OccupiedCenter)
            {
                Assert.IsFalse(Bomb.HasExploded);
                BombMutator.StartPlayerTurn(1);
                Assert.IsFalse(BombMutator.CanUseCommand(0));
                BombMutator.StartPlayerTurn(0);
                Assert.IsTrue(BombMutator.CanUseCommand(0));
                BombMutator.StartPlayerTurn(1);
                Assert.AreEqual(40, ArrayTerritory[0, 0].DefendingCreature.CurrentHP);
                BombMutator.StartPlayerTurn(0);
            }
            Assert.IsTrue(Bomb.HasExploded);
            Assert.AreEqual(ArrayTerritory[1, 1].WorldPosition + new Vector3(Map.TileSize.X / 2f, Map.TileSize.Y / 2f, 0), Bomb.Position);
            Bomb.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1)));

            for (int Y = 0; Y < 4; ++Y)
            {
                for (int X = 0; X < 4; ++X)
                {
                    if (!OccupiedCenter && X == 1 && Y == 1)
                    {
                        Assert.IsNull(ArrayTerritory[X, Y].DefendingCreature);
                        continue;
                    }
                    int ExpectedHP = 40;
                    if (X < 3 && Y < 3)
                    {
                        ExpectedHP = 20;
                    }
                    Assert.AreEqual(ExpectedHP, ArrayTerritory[X, Y].DefendingCreature.CurrentHP, $"({X}, {Y})");
                }
            }
        }

        [TestMethod]
        public void CornerExplosionAppliesSpellReductionBeforeRemovingDefeatedCreatures()
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            TerrainSorcererStreet CornerTerritory = Map.LayerManager.ListLayer[0].ArrayTerrain[0, 0];
            TerrainSorcererStreet NeighborTerritory = Map.LayerManager.ListLayer[0].ArrayTerrain[1, 0];
            Player CreatureOwner = CornerTerritory.PlayerOwner;
            CornerTerritory.DefendingCreature.CurrentHP = 10;
            CornerTerritory.DefendingCreature.GlobalAbilities.SpellDamageReduction = 10;
            ThrownBomb Bomb = new ThrowBombMutator(Map).ThrowBomb(0, CornerTerritory);
            Bomb.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(2)));
            Map.ListPlayer[0].IsPlayerControlled = false;
            ActionPanel PreviousPanel = Map.ListActionMenuChoice.Last();
            Map.ListActionMenuChoice = new ActionPanelHolder();
            Map.ListActionMenuChoice.Add(PreviousPanel);
            Map.ShowPendingCreatureHPChanges();
            Assert.AreEqual(0, CornerTerritory.DefendingCreature.CurrentHP);
            Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelSpellCreatureHPChangePhase));
            Map.ListActionMenuChoice.Last().DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(2)));
            Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelSpellCreatureDeathPhase));
            Map.ListActionMenuChoice.Last().DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(2)));
            Assert.IsNull(CornerTerritory.DefendingCreature);
            Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelSpellCreatureHPChangePhase));
            Map.ListActionMenuChoice.Last().DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(2)));
            Map.ListActionMenuChoice.Last().DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(2)));
            Assert.AreSame(PreviousPanel, Map.ListActionMenuChoice.Last());
            Assert.IsFalse(CreatureOwner.ListSummonedCreature.Contains(CornerTerritory));
            Assert.IsFalse(Map.ListSummonedCreature.Contains(CornerTerritory));
            Assert.AreEqual(1, Map.TotalCreaturesDestroyed);
            Assert.AreEqual(30, NeighborTerritory.DefendingCreature.CurrentHP);
        }

        [TestMethod]
        public void CreatureSummonPaysForTheCreatureBeforeTheBombHitsIt()
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            TerrainSorcererStreet EmptyTerritory = Map.LayerManager.ListLayer[0].ArrayTerrain[2, 0];
            ThrowBombMutator BombMutator = new ThrowBombMutator(Map);
            Map.ListActiveMutator.Add(BombMutator);
            ThrownBomb PlacedBomb = BombMutator.ThrowBomb(0, EmptyTerritory);
            BombMutator.UpdateBoard(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1)));
            Assert.IsFalse(PlacedBomb.HasExploded);

            Map.ActivePlayerIndex = 1;
            Player ActivePlayer = Map.ListPlayer[1];
            ActivePlayer.GamePiece.SetPosition(EmptyTerritory.WorldPosition + new Vector3(Map.TileSize.X / 2f, Map.TileSize.Y / 2f, 0));
            CreatureCard SummonedCreature = SorcererStreetTestHelper.CreateCreature("Aqualing", 40, 30);
            SummonedCreature.ClearAbilities();
            ActivePlayer.ListCardInHand.Add(SummonedCreature);
            int RemainingGold = ActivePlayer.Gold - ActivePlayer.GetFinalCardCost(SummonedCreature, Map);
            Assert.IsTrue(ActionPanelCreatureSummon.CanSummonCreature(Map, ActivePlayer, SummonedCreature, EmptyTerritory));
            ActionPanelCreatureSummon SummonPanel = new ActionPanelCreatureSummon(Map, 1, SummonedCreature, new List<Card>());
            Map.ListActionMenuChoice.AddToPanelListAndSelect(SummonPanel);
            SummonPanel.DoUpdate(new GameTime());
            Assert.AreSame(SummonedCreature, EmptyTerritory.DefendingCreature);
            Assert.AreEqual(RemainingGold, ActivePlayer.Gold);
            Assert.IsFalse(ActivePlayer.ListCardInHand.Contains(SummonedCreature));
            Assert.IsTrue(PlacedBomb.HasExploded);
            Assert.AreEqual(20, SummonedCreature.CurrentHP);
            Map.ShowPendingCreatureHPChanges();
            Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelSpellCreatureHPChangePhase));
        }

        [TestMethod]
        public void BombCommandShowsItsArcAndReturnsToHandWithTheBombOnTheBoard()
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            Assert.IsTrue(Map.Params.DicMutator.ContainsKey("Throw Bomb"));
            GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1d / 60));
            ActionPanelMainMenuPhase Commands = new ActionPanelMainMenuPhase(Map, 0);
            Map.ListActionMenuChoice.Add(Commands);

            void Press(string InputField)
            {
                FieldInfo Key = typeof(ProjectEternity.Core.ControlHelper.KeyboardHelper).GetField(InputField, BindingFlags.Static | BindingFlags.NonPublic);
                object PreviousStatus = Key.GetValue(null);
                Key.SetValue(null, 1);
                try
                {
                    Map.ListActionMenuChoice.Last().DoUpdate(Frame);
                }
                finally
                {
                    Key.SetValue(null, PreviousStatus);
                }
            }

            Press("InputDownStatus");
            Assert.AreSame(Commands, Map.ListActionMenuChoice.Last());
            Map.SetMutators(new List<GameScreens.BattleMapScreen.Mutator> { Map.Params.DicMutator["Throw Bomb"] });
            SorcererStreetMutator ActiveMutator = Map.ListActiveMutator[0];
            Assert.AreNotSame(Map.Params.DicMutator["Throw Bomb"], ActiveMutator);
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            using RenderTarget2D Surface = new RenderTarget2D(Device, 1600, 1080, false, SurfaceFormat.Color, DepthFormat.Depth24);
            using SpriteBatch Sprites = new SpriteBatch(Device);
            CustomSpriteBatch g = new CustomSpriteBatch(Sprites);
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            int PreviousWidth = Constants.Width;
            int PreviousHeight = Constants.Height;
            FieldInfo PixelTexture = typeof(GameScreen).GetField("_sprPixel", BindingFlags.NonPublic | BindingFlags.Static);
            Dictionary<FieldInfo, object> DicPreviousTexture = new Dictionary<FieldInfo, object>();
            DicPreviousTexture.Add(PixelTexture, PixelTexture.GetValue(null));
            FieldInfo MenuFont = typeof(TextHelper).GetField("_fntShadowFont", BindingFlags.NonPublic | BindingFlags.Static);
            DicPreviousTexture.Add(MenuFont, MenuFont.GetValue(null));
            foreach (FieldInfo MenuTexture in typeof(MenuHelper).GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (MenuTexture.FieldType == typeof(Texture2D))
                {
                    DicPreviousTexture.Add(MenuTexture, MenuTexture.GetValue(null));
                }
            }
            try
            {
                GameScreen.GraphicsDevice = Device;
                Constants.Width = Surface.Width;
                Constants.Height = Surface.Height;
                PixelTexture.SetValue(null, Content.Load<Texture2D>("Pixel"));
                MenuHelper.Init(Content);
                Map.Content = Content;
                Map.fntMenuText = Content.Load<SpriteFont>("Fonts/Arial30");
                MenuFont.SetValue(null, Map.fntMenuText);
                ActiveMutator.LoadContent(Map);
                Assert.AreEqual(154, ActiveMutator.CommandCard.Width);
                TerrainSorcererStreet EmptyTerritory = Map.LayerManager.ListLayer[0].ArrayTerrain[2, 0];
                Vector3 Center = EmptyTerritory.WorldPosition + new Vector3(Map.TileSize.X / 2f, Map.TileSize.Y / 2f, 0);
                Map.ListPlayer[0].GamePiece.SetPosition(Center);
                Map.Camera3D = new DefaultCamera(Device);
                Map.Camera3D.LookAtTarget = new Vector3(Center.X, Center.Z, Center.Y);
                Map.Camera3D.CameraPosition3D = Map.Camera3D.LookAtTarget + new Vector3(0, 100, 100);
                Map.Camera3D.View = Matrix.CreateLookAt(Map.Camera3D.CameraPosition3D, Map.Camera3D.LookAtTarget, Vector3.Up);
                Map.Camera3D.Projection = Matrix.CreateOrthographic(400, 270, 1, 1400);
                Map.ListActionMenuChoice.Remove(Commands);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellCardSelectionPhase(Map, 0));
                Press("InputDownStatus");
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelMainMenuPhase));
                Press("InputDownStatus");
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelMutatorCommands));
                Map.Symbols = new CardSymbols();
                Map.Symbols.sprMenuG = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Text/G");
                Map.Symbols.sprMenuTG = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Icons/Text/TG");
                Map.sprPlayerBlue2 = Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Player Blue 2");
                Device.SetRenderTarget(Surface);
                Device.Clear(Color.Transparent);
                g.Begin();
                Map.ListActionMenuChoice.Last().Draw(g);
                g.End();
                Device.SetRenderTarget(null);
                Press("InputUpStatus");
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelMainMenuPhase));
                Press("InputDownStatus");
                Press("InputConfirmStatus");
                Press("InputCancelStatus");
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelMutatorCommands));
                Assert.IsTrue(ActiveMutator.CanUseCommand(0));
                Press("InputConfirmStatus");
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelThrowBomb));

                Device.SetRenderTarget(Surface);
                Device.Clear(Color.Transparent);
                g.Begin();
                Map.ListActionMenuChoice.Last().Draw(g);
                g.End();
                Device.SetRenderTarget(null);
                Color[] ArrayPixel = new Color[Surface.Width * Surface.Height];
                Surface.GetData(ArrayPixel);
                CollectionAssert.Contains(ArrayPixel, Color.Gold);
                Press("InputConfirmStatus");
                Assert.IsFalse(ActiveMutator.CanUseCommand(0));
                Rectangle DrawBomb(float ClearDepth)
                {
                    Device.SetRenderTarget(Surface);
                    Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Transparent, ClearDepth, 0);
                    Device.DepthStencilState = DepthStencilState.Default;
                    Device.RasterizerState = RasterizerState.CullCounterClockwise;
                    ActiveMutator.DrawBoardModels(Map.Camera3D.View, Map.Camera3D.Projection);
                    Device.SetRenderTarget(null);
                    Surface.GetData(ArrayPixel);
                    int Left = Surface.Width;
                    int Right = -1;
                    int Top = Surface.Height;
                    int Bottom = -1;
                    for (int P = 0; P < ArrayPixel.Length; ++P)
                    {
                        if (ArrayPixel[P].A > 200)
                        {
                            int X = P % Surface.Width;
                            int Y = P / Surface.Width;
                            Left = Math.Min(Left, X);
                            Right = Math.Max(Right, X);
                            Top = Math.Min(Top, Y);
                            Bottom = Math.Max(Bottom, Y);
                        }
                    }
                    if (Right < Left)
                    {
                        return Rectangle.Empty;
                    }
                    return new Rectangle(Left, Top, Right - Left + 1, Bottom - Top + 1);
                }

                ActiveMutator.UpdateBoard(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.3)));
                Rectangle FlyingBounds = DrawBomb(1f);
                Assert.IsTrue(FlyingBounds.Width > 10 && FlyingBounds.Height > 10);
                ActiveMutator.UpdateBoard(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1)));
                Map.ListActionMenuChoice.Last().DoUpdate(Frame);
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelSpellCardSelectionPhase));
                Assert.IsNull(Map.Camera3DOverride);

                Rectangle LandedBounds = DrawBomb(1f);
                Assert.IsTrue(LandedBounds.Width > 10 && LandedBounds.Height > 10);
                Assert.IsTrue(LandedBounds.Center.Y > FlyingBounds.Center.Y);
                Assert.AreEqual(Rectangle.Empty, DrawBomb(0f));
                ActiveMutator.StartPlayerTurn(0);
                Assert.AreEqual(LandedBounds, DrawBomb(1f));
                ActiveMutator.StartPlayerTurn(0);
                Assert.AreEqual(Rectangle.Empty, DrawBomb(1f));
            }
            finally
            {
                Device.SetRenderTarget(null);
                foreach (KeyValuePair<FieldInfo, object> PreviousTexture in DicPreviousTexture)
                {
                    PreviousTexture.Key.SetValue(null, PreviousTexture.Value);
                }
                GameScreen.GraphicsDevice = PreviousDevice;
                Constants.Width = PreviousWidth;
                Constants.Height = PreviousHeight;
            }
        }

        [DataTestMethod]
        [DataRow(0, -1, DirectionUp, false)]
        [DataRow(0, 1, DirectionDown, false)]
        [DataRow(-1, 0, DirectionLeft, false)]
        [DataRow(1, 0, DirectionRight, false)]
        [DataRow(0, -1, DirectionUp, true)]
        [DataRow(0, 1, DirectionDown, true)]
        [DataRow(-1, 0, DirectionLeft, true)]
        [DataRow(1, 0, DirectionRight, true)]
        public void SkippingMovementPreservesTravelDirection(int X, int Y, float Direction, bool MultipleSteps)
        {
            var Animation = new ProjectEternity.GameScreens.BattleMapScreen.MovementAnimations();
            var Unit = new SorcererStreetUnit { Direction = Direction };
            Point TileSize = new Point(48, 32);
            Vector3 Corner = new Vector3(96, 64, 0);
            Vector3 Offset = new Vector3(TileSize.X / 2, TileSize.Y / 2, 0);
            Vector3 Step = new Vector3(X * TileSize.X, Y * TileSize.Y, 0);
            if (MultipleSteps)
                Animation.Add(Unit, Corner + Offset, new List<Vector3> { Corner + Step, Corner + 2 * Step });
            else
                Animation.Add(Unit, Corner + Offset, Corner + Step);
            // Reproduce skipping after the visual has already moved partway toward the tile.
            Animation.DicMovingMapUnitByPosition[Unit] += Step * 0.75f;

            Animation.Skip(TileSize);

            Assert.AreEqual(Direction, Unit.Direction);
            Assert.AreEqual(0, Animation.Count);
            Assert.AreEqual(0, Animation.DicMovingMapUnitByNextPosition.Count);
        }

        [TestMethod]
        public void SkippingVerticalMovementKeepsTheNextDirectionPickerValid()
        {
            SorcererStreetMap Map = CreateDummyMap();
            Player Player = Map.ListPlayer[0];
            Player.GamePiece.Direction = DirectionDown;
            Vector3 Start = new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0);
            Vector3 Destination = new Vector3(0, Map.TileSize.Y, 0);
            Map.MovementAnimation.Add(Player.GamePiece, Start, Destination);
            Map.MovementAnimation.Skip(Map.TileSize);
            Player.GamePiece.SetPosition(Destination + Start);
            var Choices = new Dictionary<float, TerrainSorcererStreet>
            {
                { DirectionUp, Map.LayerManager.ListLayer[0].ArrayTerrain[0, 0] },
                { DirectionDown, Map.LayerManager.ListLayer[0].ArrayTerrain[0, 2] }
            };
            var Picker = new ActionPanelChooseDirection(Map, 0, 2, Choices);

            Picker.OnSelect();

            Assert.AreEqual(DirectionDown, Player.GamePiece.Direction);
            Assert.AreSame(Choices[DirectionDown], Picker.ChosenTerrain);
            Picker.UpdatePassive(new GameTime());
        }

        [DataTestMethod]
        [DataRow(false, false, DirectionUp)]
        [DataRow(true, false, DirectionRight)]
        [DataRow(false, true, DirectionRight)]
        public void RouteForecastUsesTheLandingTollAndForcedStops(bool ExpensiveEndpoint, bool ForcedStop, float ExpectedDirection)
        {
            SorcererStreetMap Map = CreateRouteMap();
            try
            {
                Player Player = Map.ListPlayer[0];
                Player Owner = Map.ListPlayer[1];
                TerrainSorcererStreet[,] ArrayTerrain = Map.LayerManager.ListLayer[0].ArrayTerrain;
                TerrainSorcererStreet UpStep = OpenRouteTile(ArrayTerrain, 2, 1, 100);
                TerrainSorcererStreet UpEnd = OpenRouteTile(ArrayTerrain, 2, 0, 300);
                OpenRouteTile(ArrayTerrain, 3, 2, 100);
                OpenRouteTile(ArrayTerrain, 4, 2, 100);
                Player.ListCardInHand.Add(new CreatureCard(40, 30) { MagicCost = 30 });

                TerrainSorcererStreet TollTerrain = UpStep;
                if (ExpensiveEndpoint)
                {
                    TollTerrain = UpEnd;
                }
                CreatureCard Defender = new CreatureCard(40, 30);
                Map.PlaceSpellCreature(TollTerrain, Owner, Defender);
                TollTerrain.CurrentToll = 500;
                Defender.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).ForceStop = ForcedStop;

                Assert.AreEqual(ExpectedDirection, ChooseRoute(Map, 2));
                Assert.AreEqual(1000, Player.Gold);
                Assert.AreEqual(0, Player.ListPassedCheckpoint.Count);
                Assert.AreSame(Defender, TollTerrain.DefendingCreature);
            }
            finally
            {
                Map.Unload();
            }
        }

        [DataTestMethod]
        [DataRow(60, 1, false, DirectionUp, 5, 800, false)]
        [DataRow(60, 9, false, DirectionRight, 5, 800, false)]
        [DataRow(5, 1, false, DirectionRight, 5, 800, false)]
        [DataRow(60, 1, true, DirectionRight, 5, 800, false)]
        [DataRow(60, 1, false, DirectionUp, 1, 80, true)]
        [DataRow(60, 1, false, DirectionRight, 9, 80, true)]
        public void RouteForecastUsesTheInvasionChoiceAndTollPreference(int InvaderST, int AvoidExpensiveLand,
            bool InvasionProtected, float ExpectedDirection, int InvasionAggressiveness, int Toll, bool DefenderHasArmor)
        {
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = new GraphicsDevice(GraphicsAdapter.DefaultAdapter, GraphicsProfile.HiDef, new PresentationParameters
            {
                DeviceWindowHandle = Window.Handle,
                BackBufferWidth = 320,
                BackBufferHeight = 240,
                DepthStencilFormat = DepthFormat.Depth24
            });
            SorcererStreetMap Map = CreateRouteMap();
            GameScreen.GraphicsDevice = Device;
            try
            {
                Player Invader = Map.ListPlayer[0];
                Player Defender = Map.ListPlayer[1];
                Invader.IsPlayerControlled = false;
                Invader.Inventory.Character.Character.PlayerCharacterAIParameter.InvasionAggressiveness = Convert.ToByte(InvasionAggressiveness);
                if (DefenderHasArmor)
                {
                    SorcererStreetBattleParams Params = Map.SorcererStreetParams;
                    Defender.Gold = 1000;
                    Defender.ListCardInHand.Add(new ItemCard("Saga/Armor/Scale Armor", null, Params.DicRequirement, Params.DicEffect,
                        Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget));
                }
                Invader.Inventory.Character.Character.PlayerCharacterAIParameter.AvoidExpensiveLand = Convert.ToByte(AvoidExpensiveLand);
                Invader.Inventory.Character.Character.PlayerCharacterAIParameter.RemainingMagic = 1;
                CreatureCard InvadingCreature = new CreatureCard(50, InvaderST) { MagicCost = 30 };
                Invader.ListCardInHand.Add(InvadingCreature);
                TerrainSorcererStreet[,] ArrayTerrain = Map.LayerManager.ListLayer[0].ArrayTerrain;
                TerrainSorcererStreet EnemyTerritory = OpenRouteTile(ArrayTerrain, 2, 1, 240);
                OpenRouteTile(ArrayTerrain, 3, 2, 50);
                CreatureCard DefendingCreature = new CreatureCard(40, 30);
                Map.PlaceSpellCreature(EnemyTerritory, Defender, DefendingCreature);
                DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant)
                    .InvasionProtection = InvasionProtected;
                EnemyTerritory.CurrentToll = Toll;

                int DefenderGold = Defender.Gold;
                ActionPanelMovementPhase Movement = new ActionPanelMovementPhase(Map, 0, 1, false);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(Movement);
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelChooseDirection Picker);
                Assert.AreEqual(ExpectedDirection, Invader.GamePiece.Direction);
                Assert.AreEqual(1000, Invader.Gold);
                Assert.AreEqual(DefenderGold, Defender.Gold);
                Assert.AreEqual(40, DefendingCreature.CurrentHP);
                Assert.AreSame(DefendingCreature, EnemyTerritory.DefendingCreature);
                Assert.AreSame(InvadingCreature, Invader.ListCardInHand[0]);

                GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1));
                Picker.DoUpdate(Frame);
                Movement.DoUpdate(Frame);
                if (ExpectedDirection == DirectionUp)
                {
                    Assert.AreSame(EnemyTerritory, Map.GetTerrain(Invader.GamePiece.Position));
                    Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelPayTollPhase TollMenu);
                    TollMenu.DoUpdate(Frame);
                    TollMenu.DoUpdate(Frame);
                    Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelConfirmCreatureSummonBattle));
                }
                else
                {
                    Assert.AreSame(ArrayTerrain[3, 2], Map.GetTerrain(Invader.GamePiece.Position));
                    Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelLandInfoPhase));
                }
            }
            finally
            {
                Map.Unload();
                GameScreen.GraphicsDevice = PreviousDevice;
            }
        }

        [DataTestMethod]
        [DataRow(1, DirectionRight)]
        [DataRow(9, DirectionUp)]
        public void RouteForecastFavorsAnAffordableMatchingElementWhenTheProfileAsksForIt(int ElementToStopOn,
            float ExpectedDirection)
        {
            SorcererStreetMap Map = CreateRouteMap();
            try
            {
                Player Owner = Map.ListPlayer[0];
                Owner.Inventory.Character.Character.PlayerCharacterAIParameter.ElementToStopOn = Convert.ToByte(ElementToStopOn);
                Owner.Inventory.Character.Character.PlayerCharacterAIParameter.RemainingMagic = 1;
                CreatureCard FireCreature = new CreatureCard(40, 30) { MagicCost = 30 };
                FireCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity =
                    new CreatureCard.ElementalAffinity[] { CreatureCard.ElementalAffinity.Fire };
                Owner.ListCardInHand.Add(FireCreature);

                TerrainSorcererStreet[,] ArrayTerrain = Map.LayerManager.ListLayer[0].ArrayTerrain;
                TerrainSorcererStreet FireTerritory = OpenRouteTile(ArrayTerrain, 2, 1, 100);
                TerrainSorcererStreet WaterTerritory = OpenRouteTile(ArrayTerrain, 3, 2, 110);
                FireTerritory.TerrainTypeIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                Map.TerrainHolder.ListTerrainType.Add(TerrainSorcererStreet.FireElement);
                WaterTerritory.TerrainTypeIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                Map.TerrainHolder.ListTerrainType.Add(TerrainSorcererStreet.WaterElement);

                Assert.AreEqual(ExpectedDirection, ChooseRoute(Map, 1));
            }
            finally
            {
                Map.Unload();
            }
        }

        [TestMethod]
        public void RouteForecastCollectsTheMissingCheckpointBeforeReturningToCastle()
        {
            SorcererStreetMap Map = CreateRouteMap();
            try
            {
                TerrainSorcererStreet[,] ArrayTerrain = Map.LayerManager.ListLayer[0].ArrayTerrain;
                Map.MagicGainPerLap = 200;
                Map.ListCheckpoint.Add(SorcererStreetMap.Checkpoints.East);
                byte EastTowerIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                Map.TerrainHolder.ListTerrainType.Add(TerrainSorcererStreet.EastTower);
                byte CastleIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.IndexOf(TerrainSorcererStreet.Castle));
                ArrayTerrain[2, 1] = new TowerTerrain(2, 1, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, EastTowerIndex);
                ArrayTerrain[2, 0] = new CastleTerrain(2, 0, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, CastleIndex);
                ArrayTerrain[3, 2] = new CastleTerrain(3, 2, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, CastleIndex);
                OpenRouteTile(ArrayTerrain, 4, 2, 200);
                Map.ListPlayer[0].ListCardInHand.Add(new CreatureCard(40, 30) { MagicCost = 30 });

                Assert.AreEqual(DirectionUp, ChooseRoute(Map, 2));
                Assert.AreEqual(0, Map.ListPlayer[0].CompletedLaps);
                Assert.AreEqual(0, Map.ListPlayer[0].ListPassedCheckpoint.Count);
            }
            finally
            {
                Map.Unload();
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        [DoNotParallelize]
        public void AIJunctionOnTheLastStepFollowsTheSelectedBranchInBothTravelModes(bool Backward)
        {
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = new GraphicsDevice(GraphicsAdapter.DefaultAdapter, GraphicsProfile.HiDef, new PresentationParameters
            {
                DeviceWindowHandle = Window.Handle,
                BackBufferWidth = 320,
                BackBufferHeight = 240,
                DepthStencilFormat = DepthFormat.Depth24
            });
            SorcererStreetMap Map = CreateRouteMap();
            GameScreen.GraphicsDevice = Device;
            try
            {
                Player Player = Map.ListPlayer[0];
                Player.IsPlayerControlled = false;
                Player.GamePiece.Direction = DirectionRight;
                if (Backward)
                {
                    Player.GamePiece.Direction = DirectionLeft;
                }
                Player.ListCardInHand.Add(new CreatureCard(40, 30) { MagicCost = 30 });
                TerrainSorcererStreet[,] ArrayTerrain = Map.LayerManager.ListLayer[0].ArrayTerrain;
                OpenRouteTile(ArrayTerrain, 3, 2, 100);
                TerrainSorcererStreet BestLanding = OpenRouteTile(ArrayTerrain, 3, 1, 300);
                OpenRouteTile(ArrayTerrain, 4, 2, 100);
                ActionPanelMovementPhase Movement = new ActionPanelMovementPhase(Map, 0, 2, Backward);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(Movement);
                Map.MovementAnimation.Skip(Map.TileSize);
                Movement.DoUpdate(new GameTime());

                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelChooseDirection Picker);
                Assert.AreSame(BestLanding, Picker.ChosenTerrain);
                Picker.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1)));
                Assert.AreSame(Movement, Map.ListActionMenuChoice.Last());
                Movement.DoUpdate(new GameTime());

                Assert.AreSame(BestLanding, Map.GetTerrain(Player.GamePiece.Position));
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelLandInfoPhase));
                Assert.IsFalse(Map.ListActionMenuChoice.GetActionPanels().Contains(Movement));
            }
            finally
            {
                Map.Unload();
                GameScreen.GraphicsDevice = PreviousDevice;
            }
        }

        [DataTestMethod]
        [DataRow(1, DirectionUp)]
        [DataRow(9, DirectionRight)]
        public void RouteForecastUsesTheSameSummonReserveAsTheLandingMenu(int ReserveSetting, float ExpectedDirection)
        {
            SorcererStreetMap Map = CreateRouteMap();
            try
            {
                Player Owner = Map.ListPlayer[0];
                Owner.Gold = 220;
                Owner.Inventory.Character.Character.PlayerCharacterAIParameter.RemainingMagic = Convert.ToByte(ReserveSetting);
                Owner.ListCardInHand.Add(new CreatureCard(40, 30) { MagicCost = 30 });
                TerrainSorcererStreet[,] ArrayTerrain = Map.LayerManager.ListLayer[0].ArrayTerrain;
                OpenRouteTile(ArrayTerrain, 2, 1, 300);
                byte TowerIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                Map.TerrainHolder.ListTerrainType.Add(TerrainSorcererStreet.EastTower);
                ArrayTerrain[3, 2] = new TowerTerrain(3, 2, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, TowerIndex);
                Map.TowerMagicGain = 10;

                Assert.AreEqual(ExpectedDirection, ChooseRoute(Map, 1));
                Assert.AreEqual(220, Owner.Gold);
            }
            finally
            {
                Map.Unload();
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void PassingThroughATempleOpensTheShopAndThenResumesTheRoll()
        {
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = new GraphicsDevice(GraphicsAdapter.DefaultAdapter, GraphicsProfile.HiDef, new PresentationParameters
            {
                DeviceWindowHandle = Window.Handle,
                BackBufferWidth = 320,
                BackBufferHeight = 240,
                DepthStencilFormat = DepthFormat.Depth24
            });
            SorcererStreetMap Map = CreateRouteMap();
            GameScreen.GraphicsDevice = Device;
            try
            {
                Player Owner = Map.ListPlayer[0];
                Owner.IsPlayerControlled = false;
                Owner.Gold = 0;
                Owner.Inventory.Character.Character.PlayerCharacterAIParameter.RemainingMagic = 1;
                Owner.GamePiece.Direction = DirectionRight;
                TerrainSorcererStreet[,] ArrayTerrain = Map.LayerManager.ListLayer[0].ArrayTerrain;
                byte TempleIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                Map.TerrainHolder.ListTerrainType.Add(TerrainSorcererStreet.Temple);
                TempleTerrain Temple = new TempleTerrain(3, 2, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, TempleIndex);
                ArrayTerrain[3, 2] = Temple;
                TerrainSorcererStreet Landing = OpenRouteTile(ArrayTerrain, 4, 2, 100);
                Area Area = new Area("With a temple");
                Area.ListTerrainInArea.Add(Temple);
                Area.ListTerrainInArea.Add(Landing);
                Map.ListArea.Add(Area);

                ActionPanelMovementPhase Move = new ActionPanelMovementPhase(Map, 0, 2, false);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(Move);
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelSymbolShop Shop);
                Assert.AreSame(Temple, Map.GetTerrain(Owner.GamePiece.Position));

                GameTime ShopFrame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1));
                for (int Step = 0; Step < 8 && Map.ListActionMenuChoice.Last() == Shop; Step++)
                {
                    Shop.DoUpdate(ShopFrame);
                }
                Assert.AreSame(Move, Map.ListActionMenuChoice.Last());
                Map.MovementAnimation.Skip(Map.TileSize);
                Move.DoUpdate(new GameTime());

                Assert.AreSame(Landing, Map.GetTerrain(Owner.GamePiece.Position));
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), typeof(ActionPanelLandInfoPhase));
            }
            finally
            {
                Map.Unload();
                GameScreen.GraphicsDevice = PreviousDevice;
            }
        }

        private static float ChooseRoute(SorcererStreetMap Map, int Steps)
        {
            Player Player = Map.ListPlayer[0];
            Player.IsPlayerControlled = false;
            Dictionary<float, TerrainSorcererStreet> DicNextTerrain =
                ActionPanelMovementPhase.GetNextTerrains(Map, Player.GamePiece.Position, DirectionNone, false);
            ActionPanelChooseDirection Picker = new ActionPanelChooseDirection(Map, 0, Steps, DicNextTerrain);
            Picker.OnSelect();
            return Player.GamePiece.Direction;
        }

        private static SorcererStreetMap CreateRouteMap()
        {
            SorcererStreetMap Map = CreateDummyMap();
            Map.TerrainHolder.ListTerrainType.Clear();
            Map.TerrainHolder.ListTerrainType.AddRange(new List<string> { "Void", TerrainSorcererStreet.NeutralElement, TerrainSorcererStreet.Castle });
            Map.ListPlayer[0].Gold = 1000;
            Map.ListPlayer[0].GamePiece.Direction = DirectionNone;
            TerrainSorcererStreet[,] ArrayTerrain = Map.LayerManager.ListLayer[0].ArrayTerrain;
            for (int X = 0; X < Map.MapSize.X; X++)
            {
                for (int Y = 0; Y < Map.MapSize.Y; Y++)
                {
                    ArrayTerrain[X, Y].TerrainTypeIndex = 0;
                }
            }

            TerrainSorcererStreet Start = OpenRouteTile(ArrayTerrain, 2, 2, 100);
            Map.ListPlayer[0].GamePiece.SetPosition(Start.WorldPosition + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0));
            Player Opponent = new Player("Opponent", "Opponent", "Host", false, 1, true, Color.Blue, new List<Card>());
            SorcererStreetTestHelper.GiveCharacter(Opponent);
            Map.AddPlayer(Opponent);
            Team OpponentTeam = new Team(1);
            OpponentTeam.ListPlayer.Add(Opponent);
            Map.DicTeam.Add(1, OpponentTeam);
            return Map;
        }

        private static TerrainSorcererStreet OpenRouteTile(TerrainSorcererStreet[,] ArrayTerrain, int X, int Y, int Value)
        {
            TerrainSorcererStreet Terrain = ArrayTerrain[X, Y];
            Terrain.TerrainTypeIndex = 1;
            Terrain.BaseValue = Value;
            return Terrain;
        }

        [ClassInitialize]
        public static void ClassInit(TestContext context)
        {
        }

        [TestInitialize()]
        public void Initialize()
        {
        }

        [TestMethod]
        public void TestMapCreation()
        {
            CreateDummyMap();
        }

        [TestMethod]
        public void TestGainPhase()
        {
            SorcererStreetMap DummyMap = CreateDummyMap();
            Player DummyPlayer = DummyMap.ListAllPlayer[0];
            ActionPanelCastlePhase GainPhase = new ActionPanelCastlePhase(DummyMap, 0, 1);

            Assert.AreEqual(0, DummyPlayer.Gold);
            GainPhase.OnSelect();
            Assert.AreEqual(100, DummyPlayer.Gold, "The first lap pays the configured base.");
            Assert.AreEqual(1, DummyPlayer.CompletedLaps);
            Assert.AreEqual(100, DummyMap.DicTeam[DummyPlayer.TeamIndex].TotalMagic);
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void CastleVictoryUsesExactGoalAndAwardsTheMatchOnce(bool CompletesLap)
        {
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using Microsoft.Xna.Framework.Content.ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            Microsoft.Xna.Framework.Content.ContentManager PreviousContent = GameScreen.ContentFallback;
            GameScreen.ContentFallback = Content;
            SorcererStreetMap Map = CreateDummyMap();
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            GameScreen.GraphicsDevice = Device;
            try
            {
                Player Visitor = Map.ListPlayer[0];
                Visitor.IsPlayerControlled = false;
                Map.ListCheckpoint.Add(SorcererStreetMap.Checkpoints.East);
                Visitor.Gold = Map.MagicGoal + 1;
                Map.UpdateTotalMagic();
                Map.GameRule.OnTurnEnd(0);
                Assert.IsTrue(Map.Alive);
                Assert.AreEqual(0, Map.ListGameScreen.Count);

                if (CompletesLap)
                {
                    Visitor.Gold = Map.MagicGoal - Map.MagicGainPerLap;
                    Visitor.ListPassedCheckpoint.Add(SorcererStreetMap.Checkpoints.East);
                }

                if (!CompletesLap)
                {
                    Visitor.Gold = Map.MagicGoal;
                }

                CastleTerrain Castle = new CastleTerrain(0, 0, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, 0);
                uint InitialMoney = Visitor.Records.CurrentMoney;
                Castle.OnReached(Map, 0, 2);
                Assert.AreEqual(Map.MagicGoal, Map.DicTeam[Visitor.TeamIndex].TotalMagic);
                Assert.IsTrue(Map.IsMatchOver());
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelMatchAnalysisPhase Analysis);
                Assert.IsTrue(Visitor.Records.CurrentMoney > InitialMoney);
                Assert.AreEqual(CompletesLap, Visitor.CompletedLaps == 1);

                uint FinalMoney = Visitor.Records.CurrentMoney;
                Castle.OnReached(Map, 0, 0);
                Assert.AreSame(Analysis, Map.ListActionMenuChoice.Last());
                Assert.AreEqual(FinalMoney, Visitor.Records.CurrentMoney);
            }
            finally
            {
                Map.Unload();
                GameScreen.GraphicsDevice = PreviousDevice;
                GameScreen.ContentFallback = PreviousContent;
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void FortuneTellerDrawsFirstCardOfTheTypeFavoredByAI(bool FavorsItems)
        {
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            SorcererStreetMap Map = CreateDummyMap();
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            GameScreen.GraphicsDevice = Device;
            try
            {
                Player Visitor = Map.ListPlayer[0];
                Visitor.IsPlayerControlled = false;
                Card FirstCreature = Visitor.ListRemainingCardInDeck[0];
                Card NextCreature = Visitor.ListRemainingCardInDeck[1];
                Card Tool = new ItemCard("Saga/Weapons/Long Sword", null, null, null, null, null);
                Visitor.ListRemainingCardInDeck.Insert(0, Tool);
                TerrainSorcererStreet FortuneTeller = CreateCardLand(Map, TerrainSorcererStreet.FortuneTeller);
                ActionPanel PreviousPanel = Map.ListActionMenuChoice.Last();
                FortuneTeller.OnReached(Map, 0, 1);
                Assert.AreSame(PreviousPanel, Map.ListActionMenuChoice.Last());
                Assert.AreEqual(0, Visitor.ListCardInHand.Count);

                Card ExpectedDraw = FirstCreature;
                if (FavorsItems)
                {
                    PlayerCharacterAIParameters Preferences = Visitor.Inventory.Character.Character.PlayerCharacterAIParameter;
                    Preferences.CreatureCardsImportance = 1;
                    Preferences.ItemCardsImportance = 9;
                    Preferences.SpellCardsImportance = 1;
                    Visitor.ListCardInHand.Add(SorcererStreetTestHelper.CreateCreature("Held creature", 30, 20));
                    Visitor.ListCardInHand.Add(new ItemCard("Saga/Weapons/Long Sword", null, null, null, null, null));
                    Visitor.ListCardInHand.Add(new ItemCard("Saga/Armor/Scale Armor", null, null, null, null, null));
                    Visitor.ListCardInHand.Add(DirectSpellTests.Load(Map, "Teleport"));
                    ExpectedDraw = Tool;
                }
                int HandSize = Visitor.ListCardInHand.Count;

                FortuneTeller.OnReached(Map, 0, 0);
                ActionPanel Choice = Map.ListActionMenuChoice.Last();
                Assert.AreEqual("Special Terrain Book Draw Choice", Choice.Name);
                Choice.DoUpdate(new GameTime());
                Assert.AreEqual(HandSize + 1, Visitor.ListCardInHand.Count);
                Assert.AreSame(ExpectedDraw, Visitor.ListCardInHand[HandSize]);
                if (FavorsItems)
                {
                    Assert.AreSame(FirstCreature, Visitor.ListRemainingCardInDeck[0]);
                }
                else
                {
                    Assert.AreSame(Tool, Visitor.ListRemainingCardInDeck[0]);
                }
                Assert.AreSame(NextCreature, Visitor.ListRemainingCardInDeck[1]);

                Choice.DoUpdate(new GameTime());
                Assert.AreSame(PreviousPanel, Map.ListActionMenuChoice.Last());
            }
            finally
            {
                Map.Unload();
                GameScreen.GraphicsDevice = PreviousDevice;
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void CheckpointIntroRendersAndPlaysTheCorrectTerrainCue(bool IsCastle)
        {
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            using RenderTarget2D Output = new RenderTarget2D(Device, 640, 480);
            using SpriteBatch Sprites = new SpriteBatch(Device);
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            FMOD.SoundSystem PreviousAudio = GameScreen.FMODSystem;
            bool PreviousAudioFound = FMOD.SoundSystem.AudioFound;
            int PreviousWidth = Constants.Width;
            int PreviousHeight = Constants.Height;
            IntPtr Native = NativeLibrary.Load(Path.GetFullPath(Path.Combine("External", "fmod.dll")));
            Dictionary<FieldInfo, object> DicPreviousTexture = new Dictionary<FieldInfo, object>();
            SorcererStreetMap Map = CreateDummyMap();
            Map.Content = Content;
            GameScreen.GraphicsDevice = Device;
            Constants.Width = Output.Width;
            Constants.Height = Output.Height;
            FMOD.SoundSystem Audio = null;
            try
            {
                Audio = new FMOD.SoundSystem();
                if (FMOD.SoundSystem.AudioFound)
                {
                    Assert.AreEqual(FMOD.RESULT.OK, Audio.System.close());
                }
                Assert.AreEqual(FMOD.RESULT.OK, Audio.System.setOutput(FMOD.OUTPUTTYPE.NOSOUND));
                Assert.AreEqual(FMOD.RESULT.OK, Audio.System.init(16, FMOD.INITFLAGS.NORMAL, IntPtr.Zero));
                Assert.AreEqual(FMOD.RESULT.OK, Audio.System.createChannelGroup("Checkpoint test", out Audio.ChannelGroupSFX));
                FMOD.SoundSystem.AudioFound = true;
                GameScreen.FMODSystem = Audio;
                SorcererStreetAudio.Load(Map);
                Map.fntMenuText = Content.Load<SpriteFont>("Fonts/Arial30");
                foreach (string DiceSprite in new List<string> { "Dice Holder", "Dice Holder Effect", "Dice 2" })
                {
                    FieldInfo Texture = typeof(MenuHelper).GetField("spr" + DiceSprite.Replace(" ", ""), BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                    DicPreviousTexture.Add(Texture, Texture.GetValue(null));
                    Texture.SetValue(null, Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Dice/" + DiceSprite));
                }

                ActionPanel PreviousPanel = Map.ListActionMenuChoice.Last();
                if (IsCastle)
                {
                    CastleTerrain Castle = new CastleTerrain(0, 0, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, 0);
                    Castle.OnReached(Map, 0, 2);
                }
                else
                {
                    string CheckpointFolder = "Sorcerer Street/Ressources/Menus/Checkpoints/";
                    Map.sprTowerPopupRing = Content.Load<Texture2D>(CheckpointFolder + "Quarter Ring");
                    Map.sprTowerPopupBackground = Content.Load<Texture2D>(CheckpointFolder + "Inner Ring");
                    Map.sprTowerPopupEast = Content.Load<Texture2D>(CheckpointFolder + "East Tower");
                    byte FortTypeIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                    Map.TerrainHolder.ListTerrainType.Add(TerrainSorcererStreet.EastTower);
                    Map.ListCheckpoint.Add(SorcererStreetMap.Checkpoints.East);
                    TowerTerrain Fort = new TowerTerrain(0, 0, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, FortTypeIndex);
                    Fort.OnReached(Map, 0, 2);
                }

                ActionPanel Checkpoint = Map.ListActionMenuChoice.Last();
                FieldInfo ActiveCheckpoint = typeof(SorcererStreetMap).GetField("ActiveCheckpointAnimation", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                object Intro = ActiveCheckpoint.GetValue(Map);
                FieldInfo AnimationField = Intro.GetType().GetField("IntroAnimation", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Assert.IsInstanceOfType(AnimationField.GetValue(Intro), out WorldAnimation Animation);
                string SoundPath = "Sorcerer Street/Terrain/Fort Checkpoint.wav";
                if (IsCastle)
                {
                    SoundPath = "Sorcerer Street/Terrain/Castle Lap Complete.wav";
                }
                Assert.AreEqual(SoundPath, Animation.ListActiveSFX[0].SFXPath);
                Assert.IsTrue(Animation.IsOneShotSoundPlaying());

                Checkpoint.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.5)));
                Assert.AreEqual(255, Animation.AnimationOrigin.Alpha);
                CustomSpriteBatch g = new CustomSpriteBatch(Sprites);
                Device.SetRenderTarget(Output);
                Device.Clear(Color.Black);
                g.Begin();
                Checkpoint.Draw(g);
                g.End();
                Device.SetRenderTarget(null);
                Color[] ArrayPixel = new Color[80 * 60];
                Output.GetData(0, new Rectangle(280, 210, 80, 60), ArrayPixel, 0, ArrayPixel.Length);
                int LitPixelCount = 0;
                foreach (Color Pixel in ArrayPixel)
                {
                    if (Pixel.R > 80 || Pixel.G > 80 || Pixel.B > 80)
                    {
                        LitPixelCount++;
                    }
                }
                Assert.IsTrue(LitPixelCount > 30, "The checkpoint intro should render in the center of the screen.");
                Checkpoint.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.5)));
                Type AudioType = typeof(SorcererStreetAudio);
                object MapAudio = AudioType.GetField("Audio", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).GetValue(null);
                object Voice = AudioType.GetField("Voice", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(MapAudio);
                object ListNarratorPath = typeof(Narrator).GetField("ListPath", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(Voice);
                Assert.IsInstanceOfType(ListNarratorPath, out List<string> ListCue);
                if (IsCastle)
                {
                    CollectionAssert.AreEqual(new List<string> { Narrator.RewardPath, Narrator.GoodLuckPath }, ListCue);
                }
                else
                {
                    CollectionAssert.AreEqual(new List<string> { Narrator.AimForCastlePath }, ListCue);
                }

                Checkpoint.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(5)));
                Assert.AreSame(PreviousPanel, Map.ListActionMenuChoice.Last());
                Assert.IsNull(ActiveCheckpoint.GetValue(Map));
                Assert.AreEqual(0, Animation.ListActiveSFX.Count);
            }
            finally
            {
                Device.SetRenderTarget(null);
                foreach (KeyValuePair<FieldInfo, object> PreviousTexture in DicPreviousTexture)
                {
                    PreviousTexture.Key.SetValue(null, PreviousTexture.Value);
                }
                SorcererStreetAudio.Unload(Map);
                Map.Unload();
                if (Audio != null)
                {
                    Audio.System.close();
                    Audio.System.release();
                }
                Constants.Width = PreviousWidth;
                Constants.Height = PreviousHeight;
                GameScreen.GraphicsDevice = PreviousDevice;
                GameScreen.FMODSystem = PreviousAudio;
                FMOD.SoundSystem.AudioFound = PreviousAudioFound;
                NativeLibrary.Free(Native);
            }
        }

        [TestMethod]
        public void FortPaysOncePerLapAndPopupUsesTheActualBonus()
        {
            SorcererStreetMap Map = CreateDummyMap();
            try
            {
                Player Visitor = Map.ListPlayer[0];
                Map.TowerMagicGain = 80;
                Visitor.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).CheckpointValueMultiplier = 1.5f;
                byte FortTypeIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                Map.TerrainHolder.ListTerrainType.Add(TerrainSorcererStreet.EastTower);
                TowerTerrain Fort = new TowerTerrain(0, 0, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, FortTypeIndex);
                int StartingGold = Visitor.Gold;
                ActionPanel PreviousPanel = Map.ListActionMenuChoice.Last();
                Type ForecastType = typeof(TowerTerrain).Assembly.GetType(typeof(TowerTerrain).Namespace + ".AIMovementForecast");
                MethodInfo GetLandingValue = ForecastType.GetMethod("GetImmediateLandingValue");
                object BeforeFort = Activator.CreateInstance(ForecastType, Map, 0);
                Assert.AreEqual(120L, GetLandingValue.Invoke(BeforeFort, new object[] { Fort }));

                Fort.OnReached(Map, 0, 2);
                Assert.AreEqual(StartingGold + 120, Visitor.Gold);
                Assert.AreEqual(1, Visitor.ListPassedCheckpoint.Count);
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelTowerCommands Popup);
                FieldInfo Bonus = typeof(ActionPanelTowerCommands).GetField("CheckpointBonus", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Assert.AreEqual(120, Bonus.GetValue(Popup));
                Map.ListActionMenuChoice.Remove(Popup);

                Fort.OnReached(Map, 0, 1);
                Assert.AreEqual(StartingGold + 120, Visitor.Gold);
                Assert.AreSame(PreviousPanel, Map.ListActionMenuChoice.Last());
                object AfterFort = Activator.CreateInstance(ForecastType, Map, 0);
                Assert.AreEqual(0L, GetLandingValue.Invoke(AfterFort, new object[] { Fort }));

                Map.MagicGainPerLap = 200;
                Map.ListCheckpoint.Add(SorcererStreetMap.Checkpoints.East);
                CastleTerrain Castle = new CastleTerrain(0, 0, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, 0);
                Castle.OnReached(Map, 0, 2);
                Assert.AreEqual(StartingGold + 320, Visitor.Gold);
                Assert.AreEqual(0, Visitor.ListPassedCheckpoint.Count);
                Fort.OnReached(Map, 0, 0);
                Assert.AreEqual(StartingGold + 400, Visitor.Gold);
                Castle.OnReached(Map, 0, 2);
                Assert.AreEqual(StartingGold + 620, Visitor.Gold);
            }
            finally
            {
                Map.Unload();
            }
        }

        [DataTestMethod]
        [DataRow(false, false, false)]
        [DataRow(true, false, false)]
        [DataRow(false, true, false)]
        [DataRow(false, true, true)]
        public void FountainCanKeepOrReplaceAnEntireHand(bool KeepHand, bool BookRunsOut, bool TooManyItems)
        {
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            SorcererStreetMap Map = CreateDummyMap();
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            GameScreen.GraphicsDevice = Device;
            try
            {
                Player Visitor = Map.ListPlayer[0];
                Visitor.IsPlayerControlled = false;
                Card FirstDraw = Visitor.ListRemainingCardInDeck[0];
                Card SecondDraw = Visitor.ListRemainingCardInDeck[1];
                if (BookRunsOut)
                {
                    Visitor.ListRemainingCardInDeck.RemoveRange(1, Visitor.ListRemainingCardInDeck.Count - 1);
                }
                Card Tool = new ItemCard("Saga/Weapons/Long Sword", null, null, null, null, null);
                Visitor.ListCardInHand.Add(Tool);
                Card OtherCard = new ItemCard("Saga/Armor/Scale Armor", null, null, null, null, null);
                Visitor.ListCardInHand.Add(OtherCard);
                if (KeepHand)
                {
                    Visitor.ListCardInHand.RemoveAt(1);
                }
                if (KeepHand || TooManyItems)
                {
                    Visitor.ListCardInHand.Add(SorcererStreetTestHelper.CreateCreature("Defender", 30, 20));
                    Visitor.ListCardInHand.Add(DirectSpellTests.Load(Map, "Teleport"));
                }
                if (TooManyItems)
                {
                    Visitor.ListCardInHand.Add(new ItemCard("Saga/Armor/Scale Armor", null, null, null, null, null));
                    Visitor.ListCardInHand.Add(new ItemCard("Saga/Armor/Scale Armor", null, null, null, null, null));
                }
                List<Card> ListOriginalHand = new List<Card>(Visitor.ListCardInHand);
                TerrainSorcererStreet Fountain = CreateCardLand(Map, TerrainSorcererStreet.Fountain);
                ActionPanel PreviousPanel = Map.ListActionMenuChoice.Last();
                Fountain.OnReached(Map, 0, 0);
                ActionPanel Choice = Map.ListActionMenuChoice.Last();

                Choice.DoUpdate(new GameTime());

                if (KeepHand)
                {
                    CollectionAssert.AreEqual(ListOriginalHand, Visitor.ListCardInHand);
                    Assert.AreSame(FirstDraw, Visitor.ListRemainingCardInDeck[0]);
                    Assert.AreSame(PreviousPanel, Map.ListActionMenuChoice.Last());
                }
                else
                {
                    Assert.AreSame(FirstDraw, Visitor.ListCardInHand[0]);
                    Assert.IsFalse(Visitor.ListCardInHand.Contains(Tool));
                    Assert.IsFalse(Visitor.ListCardInHand.Contains(OtherCard));
                    if (BookRunsOut)
                    {
                        Assert.AreEqual(1, Visitor.ListCardInHand.Count);
                        Assert.AreEqual(0, Visitor.ListRemainingCardInDeck.Count);
                    }
                    else
                    {
                        Assert.AreEqual(ListOriginalHand.Count, Visitor.ListCardInHand.Count);
                        Assert.AreSame(SecondDraw, Visitor.ListCardInHand[1]);
                    }
                    Choice.DoUpdate(new GameTime());
                    Assert.AreSame(PreviousPanel, Map.ListActionMenuChoice.Last());
                }
            }
            finally
            {
                Map.Unload();
                GameScreen.GraphicsDevice = PreviousDevice;
            }
        }

        [DataTestMethod]
        [DataRow(false, false)]
        [DataRow(true, false)]
        [DataRow(true, true)]
        public void CardLandPlaysItsMusicAndHandChange(bool UseFountain, bool BookRunsOut)
        {
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            SorcererStreetMap Map = CreateDummyMap();
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            FMOD.SoundSystem PreviousAudio = GameScreen.FMODSystem;
            bool PreviousAudioFound = FMOD.SoundSystem.AudioFound;
            IntPtr Native = NativeLibrary.Load(Path.GetFullPath(Path.Combine("External", "fmod.dll")));
            FMOD.SoundSystem Audio = null;
            GameScreen.GraphicsDevice = Device;
            Map.Content = Content;
            Map.sndBattleThemePath = "Colosseum.mp3";
            try
            {
                Audio = new FMOD.SoundSystem();
                if (FMOD.SoundSystem.AudioFound)
                {
                    Assert.AreEqual(FMOD.RESULT.OK, Audio.System.close());
                }
                Assert.AreEqual(FMOD.RESULT.OK, Audio.System.setOutput(FMOD.OUTPUTTYPE.NOSOUND));
                Assert.AreEqual(FMOD.RESULT.OK, Audio.System.init(16, FMOD.INITFLAGS.NORMAL, IntPtr.Zero));
                Assert.AreEqual(FMOD.RESULT.OK, Audio.System.createChannelGroup("Card terrain test", out Audio.ChannelGroupSFX));
                FMOD.SoundSystem.AudioFound = true;
                GameScreen.FMODSystem = Audio;
                SorcererStreetAudio.Load(Map);
                SorcererStreetAudio.PlayBoardMusic(Map);
                Assert.AreEqual("Colosseum.mp3", Audio.sndActiveBGMName);
                FMOD.FMODSound BoardMusic = Audio.sndActiveBGM;

                Player Visitor = Map.ListPlayer[0];
                Visitor.IsPlayerControlled = false;
                string TerrainType = TerrainSorcererStreet.FortuneTeller;
                if (UseFountain)
                {
                    TerrainType = TerrainSorcererStreet.Fountain;
                    Visitor.ListCardInHand.Add(new ItemCard("Saga/Weapons/Long Sword", null, null, null, null, null));
                }
                if (BookRunsOut)
                {
                    Visitor.ListRemainingCardInDeck.RemoveRange(1, Visitor.ListRemainingCardInDeck.Count - 1);
                }

                TerrainSorcererStreet Land = CreateCardLand(Map, TerrainType);
                Card ExpectedDraw = Visitor.ListRemainingCardInDeck[0];
                ActionPanel PreviousPanel = Map.ListActionMenuChoice.Last();
                Land.OnReached(Map, 0, 0);
                Assert.AreEqual(TerrainType + ".mp3", Audio.sndActiveBGMName);
                Assert.IsTrue(Audio.sndActiveBGM.IsPlaying());
                ActionPanel Choice = Map.ListActionMenuChoice.Last();
                FieldInfo AnimationField = Choice.GetType().BaseType.GetField("HandChangeAnimation", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

                Choice.DoUpdate(new GameTime());
                Assert.AreSame(ExpectedDraw, Visitor.ListCardInHand[0]);
                Assert.IsInstanceOfType(AnimationField.GetValue(Choice), out WorldAnimation HandAnimation);
                GameTime FinishedAnimation = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(2));
                if (UseFountain)
                {
                    Assert.AreEqual("Sorcerer Street/Terrain/Fountain Discard.wav", HandAnimation.ListActiveSFX[0].SFXPath);
                    Assert.IsTrue(HandAnimation.IsOneShotSoundPlaying());
                    Choice.DoUpdate(FinishedAnimation);
                    Assert.AreSame(HandAnimation, AnimationField.GetValue(Choice));
                    HandAnimation.ListActiveSFX[0].SFXSound.Stop();
                    Choice.DoUpdate(new GameTime());
                    if (BookRunsOut)
                    {
                        Assert.IsInstanceOfType(AnimationField.GetValue(Choice), out WorldAnimation BookExhausted);
                        Assert.AreEqual("Sorcerer Street/Terrain/Fountain Book Exhausted.wav", BookExhausted.ListActiveSFX[0].SFXPath);
                        Assert.IsTrue(BookExhausted.IsOneShotSoundPlaying());
                        BookExhausted.ListActiveSFX[0].SFXSound.Stop();
                        Choice.DoUpdate(FinishedAnimation);
                    }
                }
                else
                {
                    Assert.AreEqual(Vector2.One, HandAnimation.AnimationOrigin.ScaleFactor);
                    Choice.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.4)));
                    Assert.AreEqual(new Vector2(-1, 1), HandAnimation.AnimationOrigin.ScaleFactor);
                    Choice.DoUpdate(FinishedAnimation);
                    Type AudioType = typeof(SorcererStreetAudio);
                    object TerrainAudio = AudioType.GetField("Audio", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).GetValue(null);
                    Assert.IsInstanceOfType(AudioType.GetField("MenuConfirmSound", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(TerrainAudio), out FMOD.FMODSound ConfirmSound);
                    Assert.IsTrue(ConfirmSound.IsPlaying());
                }

                Assert.IsNull(AnimationField.GetValue(Choice));
                Assert.AreSame(Choice, Map.ListActionMenuChoice.Last());
                Choice.DoUpdate(new GameTime());
                Assert.AreSame(PreviousPanel, Map.ListActionMenuChoice.Last());
                Assert.AreSame(BoardMusic, Audio.sndActiveBGM);
                Assert.IsTrue(BoardMusic.IsPlaying());
            }
            finally
            {
                SorcererStreetAudio.Unload(Map);
                Map.Unload();
                if (Audio != null)
                {
                    Audio.System.close();
                    Audio.System.release();
                }
                GameScreen.GraphicsDevice = PreviousDevice;
                GameScreen.FMODSystem = PreviousAudio;
                FMOD.SoundSystem.AudioFound = PreviousAudioFound;
                NativeLibrary.Free(Native);
            }
        }

        [DataTestMethod]
        [DataRow(false, false)]
        [DataRow(true, false)]
        [DataRow(false, true)]
        [DataRow(true, true)]
        public void CardLandOpensFromBoardMovementAndSpellLanding(bool FromSpell, bool UseFountain)
        {
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using Microsoft.Xna.Framework.Content.ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            using RenderTarget2D Target = new RenderTarget2D(Device, 640, 480);
            using SpriteBatch Sprites = new SpriteBatch(Device);
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            FieldInfo ShadowFont = typeof(TextHelper).GetField("_fntShadowFont", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
            SpriteFont PreviousShadowFont = TextHelper.fntShadowFont;
            int PreviousWidth = Constants.Width;
            int PreviousHeight = Constants.Height;
            SorcererStreetMap Map = CreateDummyMap();
            GameScreen.GraphicsDevice = Device;
            Constants.Width = 640;
            Constants.Height = 480;
            Dictionary<FieldInfo, object> DicPreviousTexture = new Dictionary<FieldInfo, object>();
            try
            {
                Map.fntMenuText = Content.Load<SpriteFont>("Fonts/Arial12");
                ShadowFont.SetValue(null, Map.fntMenuText);
                foreach (string Side in new List<string> { "Left", "Middle", "Right" })
                {
                    FieldInfo MenuTexture = typeof(MenuHelper).GetField("sprMiddle" + Side, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
                    DicPreviousTexture.Add(MenuTexture, MenuTexture.GetValue(null));
                    MenuTexture.SetValue(null, Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Info/Middle " + Side));
                }

                Player Visitor = Map.ListPlayer[0];
                Visitor.IsPlayerControlled = false;
                Map.TerrainHolder.ListTerrainType.Clear();
                Map.TerrainHolder.ListTerrainType.Add("Void");
                Map.TerrainHolder.ListTerrainType.Add(TerrainSorcererStreet.NeutralElement);
                string TerrainType = TerrainSorcererStreet.FortuneTeller;
                if (UseFountain)
                {
                    TerrainType = TerrainSorcererStreet.Fountain;
                    Visitor.ListCardInHand.Add(new ItemCard("Saga/Weapons/Long Sword", null, null, null, null, null));
                }
                Card ExpectedDraw = Visitor.ListRemainingCardInDeck[0];
                TerrainSorcererStreet CardLand = CreateCardLand(Map, TerrainType, 1);
                Map.LayerManager.ListLayer[0].ArrayTerrain[1, 0] = CardLand;
                Vector3 TileCenter = new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0);
                Map.ListActionMenuChoice.RemoveAllActionPanels();
                if (FromSpell)
                {
                    Visitor.GamePiece.SetPosition(CardLand.WorldPosition + TileCenter);
                    ActionPanelSpellLanding Landing = new ActionPanelSpellLanding(Map, 0);
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(Landing);
                    Landing.DoUpdate(new GameTime());
                }
                else
                {
                    Visitor.GamePiece.SetPosition(TileCenter);
                    Visitor.GamePiece.Direction = DirectionRight;
                    Assert.AreSame(CardLand, ActionPanelMovementPhase.GetNextTerrains(Map, Visitor.GamePiece.Position, DirectionRight, false)[DirectionRight]);
                    ActionPanelMovementPhase Movement = new ActionPanelMovementPhase(Map, 0, 1, false);
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(Movement);
                }

                Assert.AreEqual(1, Map.ListActionMenuChoice.GetActionPanels().Count);
                Assert.AreEqual("Special Terrain Book Draw Choice", Map.ListActionMenuChoice.Last().Name);
                ActionPanel Choice = Map.ListActionMenuChoice.Last();
                CustomSpriteBatch g = new CustomSpriteBatch(Sprites);
                Device.SetRenderTarget(Target);
                Device.Clear(Color.Black);
                g.Begin();
                Choice.Draw(g);
                g.End();
                Device.SetRenderTarget(null);
                Color[] ArrayPixel = new Color[Target.Width * Target.Height];
                Target.GetData(ArrayPixel);
                int VisibleTextPixels = 0;
                foreach (Color Pixel in ArrayPixel)
                {
                    if (Pixel.R > 240 && Pixel.G > 240 && Pixel.B > 240)
                    {
                        VisibleTextPixels++;
                    }
                }
                Assert.IsTrue(VisibleTextPixels > 20);

                if (UseFountain)
                {
                    Choice.DoUpdate(new GameTime());
                }
                else
                {
                    using Texture2D DrawnCardArt = new Texture2D(Device, 1, 1);
                    DrawnCardArt.SetData(new Color[] { Color.Magenta });
                    ExpectedDraw.sprCard = DrawnCardArt;
                    Texture2D PreviousCardBack = MenuHelper.sprCardBack;
                    MenuHelper.sprCardBack = Content.Load<Texture2D>("Sorcerer Street/Ressources/Card Back");
                    Map.Content = Content;
                    try
                    {
                        Choice.DoUpdate(new GameTime());
                        Choice.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.4)));
                        Device.SetRenderTarget(Target);
                        Device.Clear(Color.Black);
                        g.Begin();
                        Choice.Draw(g);
                        g.End();
                        Device.SetRenderTarget(null);
                        Target.GetData(ArrayPixel);
                        Assert.AreEqual(Color.Magenta, ArrayPixel[200 * Target.Width + 320], "The reveal must display the selected card's artwork.");
                        Choice.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1)));
                    }
                    finally
                    {
                        MenuHelper.sprCardBack = PreviousCardBack;
                        ExpectedDraw.sprCard = null;
                        Map.Content = null;
                    }
                }

                Choice.DoUpdate(new GameTime());
                Assert.AreEqual(1, Visitor.ListCardInHand.Count);
                Assert.AreSame(ExpectedDraw, Visitor.ListCardInHand[0]);
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelTerritoryMenuPhase _);
            }
            finally
            {
                Device.SetRenderTarget(null);
                foreach (KeyValuePair<FieldInfo, object> PreviousTexture in DicPreviousTexture)
                {
                    PreviousTexture.Key.SetValue(null, PreviousTexture.Value);
                }
                GameScreen.GraphicsDevice = PreviousDevice;
                ShadowFont.SetValue(null, PreviousShadowFont);
                Constants.Width = PreviousWidth;
                Constants.Height = PreviousHeight;
                Map.Unload();
            }
        }

        [TestMethod]
        public void CardLandForecastFavorsStoppingAtFortuneTeller()
        {
            SorcererStreetMap Map = CreateRouteMap();
            try
            {
                TerrainSorcererStreet[,] ArrayTerrain = Map.LayerManager.ListLayer[0].ArrayTerrain;
                byte FortuneIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                Map.TerrainHolder.ListTerrainType.Add(TerrainSorcererStreet.FortuneTeller);
                byte FountainIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                Map.TerrainHolder.ListTerrainType.Add(TerrainSorcererStreet.Fountain);
                byte TowerIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                Map.TerrainHolder.ListTerrainType.Add(TerrainSorcererStreet.EastTower);
                ArrayTerrain[2, 1] = new FortuneTellerTerrain(2, 1, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, FortuneIndex);
                ArrayTerrain[3, 2] = new FountainTerrain(3, 2, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, FountainIndex);
                OpenRouteTile(ArrayTerrain, 2, 0, 100);
                ArrayTerrain[4, 2] = new TowerTerrain(4, 2, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, TowerIndex);
                Map.TowerMagicGain = 4;

                Assert.AreEqual(DirectionUp, ChooseRoute(Map, 1));
                Assert.AreEqual(DirectionRight, ChooseRoute(Map, 2));
            }
            finally
            {
                Map.Unload();
            }
        }

        [TestMethod]
        public void CardLandsLoadAsTheirOwnTerrainTypes()
        {
            SorcererStreetMap Map = new SorcererStreetMap();
            Map.MapSize = new Point(2, 1);
            Map.TerrainHolder.ListTerrainType.Clear();
            Map.TerrainHolder.ListTerrainType.AddRange(new List<string> { "Void", TerrainSorcererStreet.FortuneTeller, TerrainSorcererStreet.Fountain });
            MapLayer OriginalLayer = new MapLayer(Map, 0);
            OriginalLayer.ArrayTerrain[0, 0].TerrainTypeIndex = 1;
            OriginalLayer.ArrayTerrain[1, 0].TerrainTypeIndex = 2;

            using MemoryStream Stream = new MemoryStream();
            using BinaryWriter Writer = new BinaryWriter(Stream, System.Text.Encoding.UTF8, true);
            OriginalLayer.Save(Writer);
            Writer.Flush();
            Stream.Position = 0;
            using BinaryReader Reader = new BinaryReader(Stream);
            MapLayer LoadedLayer = new MapLayer(Map, Reader, 0);

            Assert.IsInstanceOfType<FortuneTellerTerrain>(LoadedLayer.ArrayTerrain[0, 0]);
            Assert.IsInstanceOfType<FountainTerrain>(LoadedLayer.ArrayTerrain[1, 0]);
        }

        [DataTestMethod]
        [DataRow("Neutral")]
        [DataRow("Morph")]
        [DataRow("Multi-Element")]
        public void ClaimableLandLoadsWithNormalTerritoryBehavior(string TerrainType)
        {
            SorcererStreetMap Map = new SorcererStreetMap();
            Map.MapSize = new Point(1, 1);
            Map.TerrainHolder.LoadData();
            int TerrainTypeIndex = Map.TerrainHolder.ListTerrainType.IndexOf(TerrainType);
            Assert.IsTrue(TerrainTypeIndex >= 0);
            MapLayer OriginalLayer = new MapLayer(Map, 0);
            OriginalLayer.ArrayTerrain[0, 0].TerrainTypeIndex = Convert.ToByte(TerrainTypeIndex);

            using MemoryStream Stream = new MemoryStream();
            using BinaryWriter Writer = new BinaryWriter(Stream, System.Text.Encoding.UTF8, true);
            OriginalLayer.Save(Writer);
            Writer.Flush();
            Stream.Position = 0;
            using BinaryReader Reader = new BinaryReader(Stream);
            MapLayer LoadedLayer = new MapLayer(Map, Reader, 0);

            Assert.IsInstanceOfType<ElementalTerrain>(LoadedLayer.ArrayTerrain[0, 0]);
            Assert.IsTrue(TerrainSorcererStreet.IsCreatureLand(TerrainType));
        }

        [DataTestMethod]
        [DataRow(TerrainSorcererStreet.Warp, 1, 4)]
        [DataRow(TerrainSorcererStreet.Warp, 2, 2)]
        [DataRow(TerrainSorcererStreet.ForcedWarpCircle, 1, 4)]
        [DataRow(TerrainSorcererStreet.ForcedWarpCircle, 2, 5)]
        [DataRow(TerrainSorcererStreet.Bridge, 1, 4)]
        [DataRow(TerrainSorcererStreet.Bridge, 2, 5)]
        public void LinkedTerrainMovementUsesTheSavedDestination(string TerrainType, int Roll, int FinalX)
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            // A move that ends on the destination opens the territory menu, which measures its text.
            FieldInfo ShadowFont = typeof(TextHelper).GetField("_fntShadowFont", BindingFlags.NonPublic | BindingFlags.Static);
            SpriteFont PreviousShadowFont = TextHelper.fntShadowFont;
            try
            {
                ShadowFont.SetValue(null, new SpriteFont(null, new List<Rectangle> { new Rectangle(0, 0, 1, 1) },
                    new List<Rectangle> { new Rectangle(0, 0, 1, 1) }, new List<char> { '?' }, 1, 0,
                    new List<Vector3> { new Vector3(0, 1, 0) }, '?'));

                Map.MapSize = new Point(6, 1);
                Map.TerrainHolder.LoadData();
                byte TransportType = Convert.ToByte(Map.TerrainHolder.ListTerrainType.IndexOf(TerrainType));
                byte RoadType = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                Map.TerrainHolder.ListTerrainType.Add("Road");

                MapLayer OriginalLayer = new MapLayer(Map, 0);
                OriginalLayer.ArrayTerrain[0, 0].TerrainTypeIndex = RoadType;
                OriginalLayer.ArrayTerrain[1, 0].TerrainTypeIndex = TransportType;
                OriginalLayer.ArrayTerrain[2, 0].TerrainTypeIndex = RoadType;
                OriginalLayer.ArrayTerrain[4, 0].TerrainTypeIndex = TransportType;
                OriginalLayer.ArrayTerrain[5, 0].TerrainTypeIndex = RoadType;
                OriginalLayer.ListTeleportPoint.Add(new ProjectEternity.GameScreens.BattleMapScreen.TeleportPoint(new Vector3(1, 0, 0), "Out", 0, 0, 0)
                {
                    OtherMapEntryPoint = new Point(4, 0)
                });
                OriginalLayer.ListTeleportPoint.Add(new ProjectEternity.GameScreens.BattleMapScreen.TeleportPoint(new Vector3(4, 0, 0), "Back", 0, 0, 0)
                {
                    OtherMapEntryPoint = new Point(1, 0)
                });

                using MemoryStream Stream = new MemoryStream();
                using BinaryWriter Writer = new BinaryWriter(Stream, System.Text.Encoding.UTF8, true);
                OriginalLayer.Save(Writer);
                Writer.Flush();
                Stream.Position = 0;
                using BinaryReader Reader = new BinaryReader(Stream);
                MapLayer LoadedLayer = new MapLayer(Map, Reader, 0);
                Map.LayerManager.ListLayer[0] = LoadedLayer;

                if (TerrainType == TerrainSorcererStreet.Bridge)
                {
                    Assert.IsInstanceOfType<BridgeTerrain>(LoadedLayer.ArrayTerrain[1, 0]);
                }
                else
                {
                    Assert.IsInstanceOfType<WarpCircleTerrain>(LoadedLayer.ArrayTerrain[1, 0]);
                }

                Player Visitor = Map.ListPlayer[0];
                Visitor.GamePiece.Direction = DirectionRight;
                Visitor.GamePiece.SetPosition(new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0));
                ActionPanelMovementPhase Movement = new ActionPanelMovementPhase(Map, 0, Roll, false);
                Map.ListActionMenuChoice.Set(new ActionPanel[] { Movement });
                Movement.OnSelect();
                Assert.AreSame(LoadedLayer.ArrayTerrain[1, 0], Map.GetTerrain(Visitor.GamePiece.Position));
                GameTime Frame = new GameTime();
                Movement.DoUpdate(Frame);
                Assert.AreSame(LoadedLayer.ArrayTerrain[1, 0], Map.GetTerrain(Visitor.GamePiece.Position));

                Map.MovementAnimation.Skip(Map.TileSize);
                Movement.DoUpdate(Frame);
                if (FinalX == 5)
                {
                    Assert.AreSame(LoadedLayer.ArrayTerrain[4, 0], Map.GetTerrain(Visitor.GamePiece.Position));
                    Movement.DoUpdate(Frame);
                }
                Assert.AreSame(LoadedLayer.ArrayTerrain[FinalX, 0], Map.GetTerrain(Visitor.GamePiece.Position));
                if (TerrainType == TerrainSorcererStreet.Bridge)
                {
                    Assert.AreEqual(DirectionRight, Visitor.GamePiece.Direction);
                }
            }
            finally
            {
                ShadowFont.SetValue(null, PreviousShadowFont);
                Map.Unload();
            }
        }

        [DataTestMethod]
        [DataRow(TerrainSorcererStreet.Warp, 1, 4)]
        [DataRow(TerrainSorcererStreet.Warp, 2, 2)]
        [DataRow(TerrainSorcererStreet.ForcedWarpCircle, 2, 5)]
        [DataRow(TerrainSorcererStreet.Bridge, 1, 4)]
        [DataRow(TerrainSorcererStreet.Bridge, 2, 5)]
        public void LinkedTerrainPresentationsPlayTheirCuesAndResumeTheRoll(string TerrainType, int Roll, int FinalX)
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            using RenderTarget2D Output = new RenderTarget2D(Device, 320, 240, false, SurfaceFormat.Color, DepthFormat.Depth24);
            using BasicEffect ProjectionEffect = new BasicEffect(Device);
            FieldInfo ShadowFont = typeof(TextHelper).GetField("_fntShadowFont", BindingFlags.NonPublic | BindingFlags.Static);
            SpriteFont PreviousShadowFont = TextHelper.fntShadowFont;
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            FMOD.SoundSystem PreviousSystem = GameScreen.FMODSystem;
            bool PreviousAudio = FMOD.SoundSystem.AudioFound;
            IntPtr Native = NativeLibrary.Load(Path.GetFullPath(Path.Combine("External", "fmod.dll")));
            FMOD.SoundSystem Audio = null;
            GameScreen.GraphicsDevice = Device;
            Map.Content = Content;
            try
            {
                ShadowFont.SetValue(null, Content.Load<SpriteFont>("Fonts/Arial12"));
                Audio = new FMOD.SoundSystem();
                if (FMOD.SoundSystem.AudioFound)
                {
                    Assert.AreEqual(FMOD.RESULT.OK, Audio.System.close());
                }
                Assert.AreEqual(FMOD.RESULT.OK, Audio.System.setOutput(FMOD.OUTPUTTYPE.NOSOUND));
                Assert.AreEqual(FMOD.RESULT.OK, Audio.System.init(16, FMOD.INITFLAGS.NORMAL, IntPtr.Zero));
                Assert.AreEqual(FMOD.RESULT.OK, Audio.System.createChannelGroup("Transport test", out Audio.ChannelGroupSFX));
                FMOD.SoundSystem.AudioFound = true;
                GameScreen.FMODSystem = Audio;

                Map.MapSize = new Point(6, 1);
                MapLayer Layer = new MapLayer(Map, 0);
                Map.LayerManager.ListLayer[0] = Layer;
                Layer.ArrayTerrain[0, 0].TerrainTypeIndex = 1;
                Layer.ArrayTerrain[2, 0].TerrainTypeIndex = 1;
                Layer.ArrayTerrain[4, 0].TerrainTypeIndex = 1;
                Layer.ArrayTerrain[5, 0].TerrainTypeIndex = 1;
                bool CrossingBridge = TerrainType == TerrainSorcererStreet.Bridge;
                if (CrossingBridge)
                {
                    Layer.ArrayTerrain[1, 0] = new BridgeTerrain(1, 0, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, 1);
                }
                else
                {
                    Layer.ArrayTerrain[1, 0] = new WarpCircleTerrain(1, 0, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, 1, TerrainType == TerrainSorcererStreet.ForcedWarpCircle);
                }
                Layer.ListTeleportPoint.Add(new ProjectEternity.GameScreens.BattleMapScreen.TeleportPoint(new Vector3(1, 0, 0), "Out", 0, 0, 0)
                {
                    OtherMapEntryPoint = new Point(4, 0)
                });

                Player Visitor = Map.ListPlayer[0];
                Visitor.GamePiece.Direction = DirectionRight;
                Visitor.GamePiece.SetPosition(new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0));
                Visitor.GamePiece.GltfPath = "Content/Sorcerer Street/Models/Characters/Saga/Dirham/Dirham.glb";
                Visitor.GamePiece.UnitGltfModel = new ProjectEternity.Core.Rendering.Animated3DModel(Device, Content, Visitor.GamePiece.GltfPath);
                Assert.IsNotNull(Visitor.GamePiece.UnitGltfModel);

                ActionPanelMovementPhase Movement = new ActionPanelMovementPhase(Map, 0, Roll, false);
                Map.ListActionMenuChoice.Set(new ActionPanel[] { Movement });
                Movement.OnSelect();
                Movement.DoUpdate(new GameTime());
                Assert.AreSame(Movement, Map.ListActionMenuChoice.Last());
                Map.MovementAnimation.Skip(Map.TileSize);
                Movement.DoUpdate(new GameTime());
                if (TerrainType == TerrainSorcererStreet.Warp && Roll > 1)
                {
                    Assert.IsFalse(Map.ListActionMenuChoice.HasMainPanel);
                    Assert.AreSame(Layer.ArrayTerrain[FinalX, 0], Map.GetTerrain(Visitor.GamePiece.Position));
                    return;
                }

                ActionPanel Presentation = Map.ListActionMenuChoice.Last();
                Assert.AreEqual("Terrain Transport", Presentation.Name);
                Assert.AreSame(Layer.ArrayTerrain[1, 0], Map.GetTerrain(Visitor.GamePiece.Position));

                FieldInfo AnimationField = Presentation.GetType().GetField("Animation", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                PropertyInfo Position = Presentation.GetType().GetProperty("DisplayPosition");
                Assert.IsInstanceOfType(AnimationField.GetValue(Presentation), out WorldAnimation Animation);
                string SoundPath = "Sorcerer Street/Spells/Card Movement.wav";
                if (CrossingBridge)
                {
                    SoundPath = "Sorcerer Street/Narrator/Cross over to a new land.wav";
                }
                Assert.AreEqual(SoundPath, Animation.ListActiveSFX[0].SFXPath);
                Assert.IsTrue(Animation.IsOneShotSoundPlaying());
                Animation.ListActiveSFX[0].SFXSound.Stop();
                Presentation.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.5)));
                Assert.IsInstanceOfType(Position.GetValue(Presentation), out Vector3 VisiblePosition);
                Assert.AreSame(Layer.ArrayTerrain[1, 0], Map.GetTerrain(Visitor.GamePiece.Position));
                if (CrossingBridge)
                {
                    Assert.IsTrue(VisiblePosition.X > Visitor.GamePiece.Position.X && VisiblePosition.X < Layer.ArrayTerrain[4, 0].WorldPosition.X);
                    Assert.AreEqual(Vector2.One, Animation.AnimationOrigin.ScaleFactor);
                }
                else
                {
                    Assert.AreEqual(Visitor.GamePiece.Position, VisiblePosition);
                    Assert.AreEqual(0.04f, Animation.AnimationOrigin.ScaleFactor.X, 0.015f);
                    Assert.AreEqual(5f, Animation.AnimationOrigin.ScaleFactor.Y, 0.01f);
                }

                int ExpectedClipIndex = 0;
                if (CrossingBridge)
                {
                    ExpectedClipIndex = 1;
                }
                AssertTransportRendersFromBothAngles(Map, Device, Output, ProjectionEffect, Visitor, VisiblePosition);
                Assert.AreEqual(ExpectedClipIndex, Visitor.GamePiece.UnitGltfModel.SelectedAnimationIndex);

                if (!CrossingBridge)
                {
                    Presentation.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.25)));
                    Assert.AreEqual(Vector2.Zero, Animation.AnimationOrigin.ScaleFactor);
                    Assert.AreSame(Layer.ArrayTerrain[1, 0], Map.GetTerrain(Visitor.GamePiece.Position));
                    Presentation.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.5)));
                    Assert.AreSame(Layer.ArrayTerrain[4, 0], Map.GetTerrain(Visitor.GamePiece.Position));
                    Assert.IsInstanceOfType(AnimationField.GetValue(Presentation), out WorldAnimation Arrival);
                    Assert.AreEqual("Sorcerer Street/Shrines/Shrine Travel.wav", Arrival.ListActiveSFX[0].SFXPath);
                    Assert.IsTrue(Arrival.IsOneShotSoundPlaying());
                    Arrival.ListActiveSFX[0].SFXSound.Stop();
                    Presentation.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.5)));
                    Assert.IsTrue(Arrival.AnimationOrigin.ScaleFactor.X > 1);
                    AssertTransportRendersFromBothAngles(Map, Device, Output, ProjectionEffect, Visitor, Visitor.GamePiece.Position);
                }

                Presentation.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(3)));
                Assert.AreSame(Layer.ArrayTerrain[4, 0], Map.GetTerrain(Visitor.GamePiece.Position));
                Assert.AreSame(Movement, Map.ListActionMenuChoice.Last());
                Movement.DoUpdate(new GameTime());
                if (Roll > 1)
                {
                    Movement.DoUpdate(new GameTime());
                }
                Assert.AreSame(Layer.ArrayTerrain[FinalX, 0], Map.GetTerrain(Visitor.GamePiece.Position));
            }
            finally
            {
                Device.SetRenderTarget(null);
                ShadowFont.SetValue(null, PreviousShadowFont);
                Map.Unload();
                if (Audio != null)
                {
                    Audio.System.close();
                    Audio.System.release();
                }
                FMOD.SoundSystem.AudioFound = PreviousAudio;
                GameScreen.FMODSystem = PreviousSystem;
                GameScreen.GraphicsDevice = PreviousDevice;
                NativeLibrary.Free(Native);
            }
        }

        [TestMethod]
        public void CopiedCreatureUsesLoadedBoardModelWithItsOwnReactionTime()
        {
            using Form Window = new Form();
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            SorcererStreetBattleParams BattleParams = Map.SorcererStreetParams;
            CreatureCard OriginalCreature = new CreatureCard("Saga/Water/Aqualing", Content, BattleParams.DicRequirement, BattleParams.DicEffect, BattleParams.DicAutomaticSkillTarget, BattleParams.DicManualSkillTarget);
            CreatureCard CopiedCreature = new CreatureCard(OriginalCreature, BattleParams.DicRequirement, BattleParams.DicEffect, BattleParams.DicAutomaticSkillTarget, BattleParams.DicManualSkillTarget);
            SorcererStreetUnit OriginalPiece = OriginalCreature.GamePiece;
            SorcererStreetUnit CopiedPiece = CopiedCreature.GamePiece;
            Assert.IsNotNull(OriginalPiece.UnitGltfModel);
            Assert.AreSame(OriginalPiece.UnitGltfModel, CopiedPiece.UnitGltfModel);
            using ContentManager OtherContent = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            Assert.IsInstanceOfType(Card.FromType(CreatureCard.CreatureCardType, OriginalCreature.Path, Content, BattleParams.DicRequirement, BattleParams.DicEffect, BattleParams.DicAutomaticSkillTarget, BattleParams.DicManualSkillTarget), out CreatureCard CachedCreature);
            Assert.AreSame(OriginalPiece.UnitGltfModel, CachedCreature.GamePiece.UnitGltfModel);
            Assert.IsInstanceOfType(Card.FromType(CreatureCard.CreatureCardType, OriginalCreature.Path, OtherContent, BattleParams.DicRequirement, BattleParams.DicEffect, BattleParams.DicAutomaticSkillTarget, BattleParams.DicManualSkillTarget), out CreatureCard ReloadedCreature);
            Assert.AreNotSame(CachedCreature.GamePiece.UnitGltfModel, ReloadedCreature.GamePiece.UnitGltfModel);
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            GameScreen.GraphicsDevice = Device;
            try
            {
                OriginalPiece.BoardAnimation.PlaySpellReaction();
                OriginalPiece.BoardAnimation.SetAnimationSeconds(0.05);
                CopiedPiece.BoardAnimation.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.1)));
                Matrix View = Matrix.CreateLookAt(new Vector3(0, 4, 10), Vector3.Zero, Vector3.Up);
                Matrix Projection = Matrix.CreateOrthographic(20, 15, 0.1f, 100);
                CopiedPiece.DrawBoardModel(View, Projection, Matrix.Identity);
                Assert.AreEqual(1, CopiedPiece.UnitGltfModel.SelectedAnimationIndex);
                OriginalPiece.DrawBoardModel(View, Projection, Matrix.Identity);
                Assert.AreEqual(0, OriginalPiece.UnitGltfModel.SelectedAnimationIndex);
                Assert.AreEqual(0.05, OriginalPiece.UnitGltfModel.AnimationSeconds, 0.0001);
                Assert.AreEqual(BoardModelAnimation.Clips.CreatureIdle, CopiedPiece.BoardAnimation.ActiveClip);
                CopiedPiece.DrawBoardModel(View, Projection, Matrix.Identity);
                Assert.AreEqual(0.1, CopiedPiece.UnitGltfModel.AnimationSeconds, 0.0001);
                OriginalPiece.DrawBoardModel(View, Projection, Matrix.Identity);
                Assert.AreEqual(0.05, OriginalPiece.UnitGltfModel.AnimationSeconds, 0.0001);
                Assert.AreEqual(0, OriginalPiece.UnitGltfModel.TextureSeconds, 0.0001);
                OriginalPiece.BoardAnimation.PlayCreatureIdle();
                Assert.AreEqual(BoardModelAnimation.Clips.CreatureIdle, OriginalPiece.BoardAnimation.ActiveClip);
            }
            finally
            {
                GameScreen.GraphicsDevice = PreviousDevice;
            }
        }

        [TestMethod]
        public void SpriteCharacterRendersOnTheBoardWithoutLoadingAModelAtImpact()
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            using Form Window = new Form();
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            using RenderTarget2D Output = new RenderTarget2D(Device, 320, 240, false, SurfaceFormat.Color, DepthFormat.Depth24);
            using BasicEffect ProjectionEffect = new BasicEffect(Device);
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            GameScreen.GraphicsDevice = Device;
            try
            {
                Map.Content = Content;
                Player ActivePlayer = new Player("Ishara", "Ishara", "Host", false, 0, true, Color.Blue, new List<Card>());
                SorcererStreetBattleParams BattleParams = Map.SorcererStreetParams;
                PlayerCharacter SpriteCharacter = new PlayerCharacter("Begins/Ishara", Content, BattleParams.DicRequirement, BattleParams.DicEffect, BattleParams.DicAutomaticSkillTarget, BattleParams.DicManualSkillTarget);
                ActivePlayer.Inventory.Character = new PlayerCharacterInfo(SpriteCharacter);
                Map.AddPlayer(ActivePlayer);
                SorcererStreetUnit PlayerPiece = ActivePlayer.GamePiece;
                Assert.IsNotNull(PlayerPiece.Unit3DSprite);
                Assert.IsNull(PlayerPiece.BoardAnimation);
                AssertTransportRendersFromBothAngles(Map, Device, Output, ProjectionEffect, ActivePlayer, PlayerPiece.Position);
                Assert.IsNull(PlayerPiece.UnitGltfModel);
            }
            finally
            {
                GameScreen.GraphicsDevice = PreviousDevice;
            }
        }

        private static void AssertTransportRendersFromBothAngles(SorcererStreetMap Map, GraphicsDevice Device, RenderTarget2D Output, BasicEffect ProjectionEffect, Player Visitor, Vector3 VisiblePosition)
        {
            Assert.IsInstanceOfType(System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Map3DDrawable)), out Map3DDrawable Drawable);
            typeof(Map3DDrawable).GetField("Map", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(Drawable, Map);
            typeof(Map3DDrawable).GetField("PolygonEffect", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(Drawable, ProjectionEffect);
            ProjectionEffect.Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, 4f / 3, 1, 1000);
            MethodInfo DrawPlayer = typeof(Map3DDrawable).GetMethod("DrawPlayer", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Vector3 Focus = new Vector3(VisiblePosition.X, VisiblePosition.Z + 18, VisiblePosition.Y);
            Matrix[] ArrayView = new Matrix[]
            {
                Matrix.CreateLookAt(Focus + new Vector3(55, 30, 90), Focus, Vector3.Up),
                Matrix.CreateLookAt(Focus + new Vector3(-80, 48, -66), Focus, Vector3.Up)
            };
            Color[] ArrayPixel = new Color[Output.Width * Output.Height];
            foreach (Matrix View in ArrayView)
            {
                Device.SetRenderTarget(Output);
                Device.Clear(Color.Black);
                DrawPlayer.Invoke(Drawable, new object[] { null, View, Visitor, Vector3.Zero, 1f });
                Device.SetRenderTarget(null);
                Output.GetData(ArrayPixel);
                int VisiblePixels = 0;
                foreach (Color Pixel in ArrayPixel)
                {
                    if (Pixel.R + Pixel.G + Pixel.B > 18)
                    {
                        VisiblePixels++;
                    }
                }
                Assert.IsTrue(VisiblePixels > 20, "The moving Cepter must render at the presentation position.");
            }
        }

        [TestMethod]
        public void ShrineTypesKeepTheirOwnUsedEventsAndResetWhenExhausted()
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            try
            {
                ShrineEventDraw EventDraw = new ShrineEventDraw();
                for (int E = 1; E <= 28; E++)
                {
                    Assert.AreEqual(E, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.Shrine, 0));
                }
                Assert.AreEqual(1, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.Shrine, 0));

                Assert.AreEqual(65, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.LightShrine, 18));
                Assert.AreEqual(65, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.DarkShrine, 18));
                Assert.AreEqual(66, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.LightShrine, 18));
                Assert.AreEqual(66, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.DarkShrine, 18));
                Assert.AreEqual(29, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.LightShrine, 0));
                Assert.AreEqual(47, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.DarkShrine, 0));
                EventDraw.Reset();
                Assert.AreEqual(65, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.LightShrine, 18));
            }
            finally
            {
                Map.Unload();
            }
        }

        [TestMethod]
        public void DarkShrineSkipsImprisonmentWhenTheLastFreePlayerCouldBeTaken()
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            try
            {
                for (int P = 1; P < Map.ListPlayer.Count; P++)
                {
                    Map.GlobalPlayerContext.SetPlayer(P, Map.ListPlayer[P]);
                    Map.SorcererStreetParams.DicEffect["Sorcerer Street Enchant Imprisonment"].Copy().ExecuteEffect();
                    EnchantHelper.ReapplyPlayerEnchant(Map, Map.ListPlayer[P]);
                }

                ShrineEventDraw EventDraw = new ShrineEventDraw();
                Assert.AreEqual(48, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.DarkShrine, 0));
                for (int E = 49; E <= 80; E++)
                {
                    Assert.AreEqual(E, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.DarkShrine, 1));
                }

                Assert.AreEqual(48, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.DarkShrine, 0));
                Map.ListPlayer[1].Enchant = null;
                Map.ListPlayer[1].ClearAbilities();
                Assert.AreEqual(47, DrawShrineEvent(Map, EventDraw, TerrainSorcererStreet.DarkShrine, 0));
            }
            finally
            {
                Map.Unload();
            }
        }

        [DataTestMethod]
        [DataRow(TerrainSorcererStreet.Shrine)]
        [DataRow(TerrainSorcererStreet.LightShrine)]
        [DataRow(TerrainSorcererStreet.DarkShrine)]
        public void ShrineTilesLoadAndOnlyActWhenMovementStops(string TerrainType)
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            try
            {
                Map.TerrainHolder.LoadData();
                MapLayer OriginalLayer = new MapLayer(Map, 0);
                OriginalLayer.ArrayTerrain[0, 0].TerrainTypeIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.IndexOf(TerrainType));

                using MemoryStream Stream = new MemoryStream();
                using BinaryWriter Writer = new BinaryWriter(Stream, System.Text.Encoding.UTF8, true);
                OriginalLayer.Save(Writer);
                Writer.Flush();
                Stream.Position = 0;
                using BinaryReader Reader = new BinaryReader(Stream);
                MapLayer Layer = new MapLayer(Map, Reader, 0);
                Assert.IsInstanceOfType(Layer.ArrayTerrain[0, 0], out ShrineTerrain Shrine);
                Assert.AreEqual(TerrainType, Map.TerrainHolder.ListTerrainType[Shrine.TerrainTypeIndex]);

                ActionPanelRollDicePhase Roll = new ActionPanelRollDicePhase(Map);
                Map.ListActionMenuChoice.Set(new ActionPanel[] { Roll });
                Shrine.OnReached(Map, 0, 1);
                Assert.AreSame(Roll, Map.ListActionMenuChoice.Last());
                Shrine.OnReached(Map, 0, 0);
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), GetShrineRuntimeType("ShrineEventMenu"));
            }
            finally
            {
                Map.Unload();
            }
        }

        [TestMethod]
        public void ShrineForeknowledgeDrawsTheSelectedTopCardWithoutChargingGold()
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            try
            {
                Player Visitor = Map.ListPlayer[0];
                Visitor.ListCardInHand.Clear();
                Visitor.ListRemainingCardInDeck.Clear();
                Card First = SorcererStreetTestHelper.CreateCreature("First", 20, 20);
                Card Second = SorcererStreetTestHelper.CreateCreature("Second", 20, 20);
                Card Third = SorcererStreetTestHelper.CreateCreature("Third", 20, 20);
                Visitor.ListRemainingCardInDeck.AddRange(new[] { First, Second, Third });
                Map.ListActionMenuChoice.Set(new ActionPanel[] { new ActionPanelRollDicePhase(Map) });
                Assert.IsInstanceOfType(CreateShrineEventMenu(Map, 29, true), out ActionPanelSpellChoice Event);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(Event);
                int Gold = Visitor.Gold;
                Event.Confirm(0);
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelSpellChoice Choice);
                Choice.Confirm(1);
                Assert.AreSame(Second, Visitor.ListCardInHand[0]);
                CollectionAssert.AreEqual(new[] { First, Third }, Visitor.ListRemainingCardInDeck);
                Assert.AreEqual(Gold, Visitor.Gold);
            }
            finally
            {
                Map.Unload();
            }
        }

        [TestMethod]
        public void ShrineKnownRewardsAndModifiersUseTheNormalPlayerAndCreatureRules()
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            try
            {
                Player Visitor = Map.ListPlayer[0];
                Player Other = Map.ListPlayer[1];
                int Gold = Visitor.Gold;
                ApplyShrineEvent(Map, 0, 43);
                Assert.AreEqual(Gold + 200, Visitor.Gold);
                ApplyShrineEvent(Map, 0, 72);
                Player.PlayerAbilities VisitorAbilities = Visitor.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
                Assert.AreEqual(1, VisitorAbilities.DiceValueMin);
                Assert.AreEqual(3, VisitorAbilities.DiceValueMax);

                ApplyShrineEvent(Map, 0, 47);
                MethodInfo ReleasePrisoner = GetShrineRuntimeType("ShrinePlayerEnchantment").GetMethod("ReleaseImprisonedPlayers", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                Player Prisoner = Visitor;
                if (Other.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Imprisoned)
                {
                    Prisoner = Other;
                }
                ReleasePrisoner.Invoke(null, new object[] { Map, 3 });
                Assert.IsTrue(Prisoner.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Imprisoned);
                ReleasePrisoner.Invoke(null, new object[] { Map, 4 });
                Assert.IsFalse(Prisoner.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Imprisoned);

                ApplyShrineEvent(Map, 0, 67);
                Assert.IsNull(Visitor.Enchant);
                Assert.IsNull(Other.Enchant);

                ApplyShrineEvent(Map, 0, 38);
                string TurnLifetime = ProjectEternity.Core.Effects.SkillEffect.LifetimeTypeTurns + 0;
                EnchantHelper.UpdateLifetime(Visitor, TurnLifetime);
                Assert.IsNotNull(Visitor.Enchant);
                MethodInfo StartMove = GetShrineRuntimeType("ShrinePlayerEnchantment").GetMethod("StartTollMovement", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                StartMove.Invoke(null, new object[] { Visitor, 0 });
                Assert.IsNotNull(Visitor.Enchant);
                EnchantHelper.UpdateLifetime(Visitor, TurnLifetime);
                Assert.IsNull(Visitor.Enchant);
            }
            finally
            {
                Map.Unload();
            }
        }

        [TestMethod]
        public void ShrineExecutesEveryImmediateEventThroughTheSameBoardState()
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            try
            {
                for (int E = 1; E <= 77; E++)
                {
                    if (E != 29)
                    {
                        ApplyShrineEvent(Map, 0, E);
                    }
                }
            }
            finally
            {
                Map.Unload();
            }
        }

        [DataTestMethod]
        [DataRow(78)]
        [DataRow(79)]
        public void ShrineTransportReachesAnotherTileAndQueuesLanding(int EventNumber)
        {
            SorcererStreetMap Map = TransportSpellTests.CreateMap("Escape");
            try
            {
                Player Visitor = Map.ListPlayer[0];
                Vector3 Before = Visitor.GamePiece.Position;
                TerrainSorcererStreet Origin = Map.GetTerrain(Before);
                byte ShrineTypeIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                Map.TerrainHolder.ListTerrainType.Add(TerrainSorcererStreet.Shrine);
                Map.LayerManager.ListLayer[Origin.LayerIndex].ArrayTerrain[Origin.GridPosition.X, Origin.GridPosition.Y] =
                    new ShrineTerrain(Origin.GridPosition.X, Origin.GridPosition.Y, Map.TileSize.X, Map.TileSize.Y, Origin.LayerIndex, Map.LayerHeight, Origin.Height, ShrineTypeIndex);
                Assert.IsInstanceOfType(CreateShrineEventMenu(Map, EventNumber, true), out ActionPanelSpellChoice Event);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(Event);
                Event.Confirm(0);
                Assert.AreNotEqual(Before, Visitor.GamePiece.Position);
                Assert.IsInstanceOfType<ActionPanelSpellLanding>(Map.ListActionMenuChoice.Last());
                if (EventNumber == 78)
                {
                    Assert.IsNull(Map.GetTerrain(Visitor.GamePiece.Position).DefendingCreature);
                }
            }
            finally
            {
                Map.Unload();
            }
        }

        [TestMethod]
        public void ShrineDoorPresentsSevenDistinctEventsFromTheSharedShrineType()
        {
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            try
            {
                Assert.IsInstanceOfType(CreateShrineEventMenu(Map, 80, true), out ActionPanelSpellChoice Event);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(Event);
                Event.Confirm(0);
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelSpellChoice Door);
                FieldInfo Options = Door.GetType().GetField("ListOption", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Assert.IsInstanceOfType(Options.GetValue(Door), out List<ShrineEvent> ListOption);
                Assert.AreEqual(7, ListOption.Count);
                Assert.AreEqual(7, new HashSet<ShrineEvent>(ListOption).Count);
                foreach (ShrineEvent Option in ListOption)
                {
                    int EventNumber = GetShrineEventNumber(Option);
                    Assert.IsTrue(EventNumber >= 65 && EventNumber <= 79);
                }
                Door.Confirm(0);
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), GetShrineRuntimeType("ShrineEventMenu"));
            }
            finally
            {
                Map.Unload();
            }
        }

        [DataTestMethod]
        [DataRow(1, TerrainSorcererStreet.Shrine, 0, 91, "Shrine Forest Green Oracle")]
        [DataRow(8, TerrainSorcererStreet.Shrine, 7, 102, "Shrine Azure Oracle")]
        [DataRow(15, TerrainSorcererStreet.Shrine, 14, 89, "Shrine Crimson Oracle")]
        [DataRow(22, TerrainSorcererStreet.Shrine, 21, 89, "Shrine Twilight Gold Oracle")]
        [DataRow(30, TerrainSorcererStreet.LightShrine, 1, 61, "Light Shrine Oracle")]
        [DataRow(50, TerrainSorcererStreet.DarkShrine, 3, 70, "Dark Shrine Oracle")]
        [DataRow(66, TerrainSorcererStreet.LightShrine, 19, 61, "Shrine Shared Oracle")]
        [DataRow(78, TerrainSorcererStreet.LightShrine, 31, 65, "Shrine Travel")]
        [DataRow(79, TerrainSorcererStreet.DarkShrine, 32, 65, "Shrine Travel")]
        public void ShrineLandingPlaysTheAuthoredOracleAtTheVisitor(int EventNumber, string TerrainType, int PoolIndex, int Frames, string AnimationName)
        {
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            using RenderTarget2D Output = new RenderTarget2D(Device, 320, 240, false, SurfaceFormat.Color, DepthFormat.Depth24);
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            bool PreviousAudio = FMOD.SoundSystem.AudioFound;
            SorcererStreetMap Map = CreateDummyMap();
            GameScreen.GraphicsDevice = Device;
            FMOD.SoundSystem.AudioFound = false;
            Map.Content = Content;
            try
            {
                Map.ShrineEventDraw.DrawEvent(Map, 0, TerrainType, 0);
                object EventDraw = typeof(SorcererStreetMap).GetField("ShrineEventDraw", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(Map);
                FieldInfo UsedEvents = EventDraw.GetType().GetField("DicUsedEventByShrineName", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Assert.IsInstanceOfType(UsedEvents.GetValue(EventDraw), out Dictionary<string, List<bool>> DicUsedEventByShrineName);
                List<bool> ListUsedEvent = DicUsedEventByShrineName[TerrainType];
                for (int O = 0; O < ListUsedEvent.Count; O++)
                {
                    ListUsedEvent[O] = O != PoolIndex;
                }
                byte TerrainTypeIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
                Map.TerrainHolder.ListTerrainType.Add(TerrainType);
                ShrineTerrain Shrine = new ShrineTerrain(3, 4, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, TerrainTypeIndex);
                Map.LayerManager.ListLayer[0].ArrayTerrain[3, 4] = Shrine;
                Player Visitor = Map.ListPlayer[0];
                Vector3 Position = Shrine.WorldPosition + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0);
                Visitor.GamePiece.SetPosition(Position);

                Shrine.OnReached(Map, 0, 0);
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelSpellChoice Oracle);
                Assert.IsInstanceOfType(Oracle.GetType().GetField("ActiveEvent", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(Oracle), out ShrineEvent ActiveEvent);
                Assert.AreEqual(EventNumber, GetShrineEventNumber(ActiveEvent));
                Oracle.Confirm(0);
                ActionPanel Presentation = Map.ListActionMenuChoice.Last();
                Assert.AreEqual("Shrine Event", Presentation.Name);
                if (EventNumber == 78 || EventNumber == 79)
                {
                    Presentation.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(4)));
                    ActionPanel Travel = Map.ListActionMenuChoice.Last();
                    Assert.AreNotSame(Presentation, Travel);
                    Assert.AreEqual("Shrine Event", Travel.Name);
                    Presentation = Travel;
                    Position = Visitor.GamePiece.Position;
                    Assert.AreNotSame(Shrine, Map.GetTerrain(Position));
                }
                Assert.IsInstanceOfType(Presentation.GetType().GetField("Animation", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(Presentation), out WorldAnimation Animation);
                Assert.AreEqual(Frames / 60.0, Animation.Duration, 0.00001);
                MethodInfo Draw = Presentation.GetType().GetMethod("DrawEffect");
                Vector3 Focus = new Vector3(Position.X, Position.Z + 12, Position.Y);
                Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, 4f / 3, 1, 1000);
                Matrix[] ArrayView = new Matrix[]
                {
                    Matrix.CreateLookAt(Focus + new Vector3(55, 35, 90), Focus, Vector3.Up),
                    Matrix.CreateLookAt(Focus + new Vector3(-80, 48, -66), Focus, Vector3.Up)
                };
                int[] ArrayPeak = new int[ArrayView.Length];
                int[] ArrayBlend = new int[ArrayView.Length];
                int[] ArrayCenter = new int[ArrayView.Length];
                string CaptureFolder = Environment.GetEnvironmentVariable("SHRINE_RENDER_CAPTURE");
                Color Background = new Color(63, 95, 123);
                Color[] ArrayBlack = new Color[Output.Width * Output.Height];
                Color[] ArrayColor = new Color[ArrayBlack.Length];
                for (int F = 0; F < Frames; F++)
                {
                    if (F > 0)
                    {
                        Presentation.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromTicks(166667)));
                    }
                    Assert.AreSame(Presentation, Map.ListActionMenuChoice.Last());
                    if (F % 3 != 0)
                    {
                        continue;
                    }

                    for (int V = 0; V < ArrayView.Length; V++)
                    {
                        DrawShrineFrame(Device, Output, Draw, Presentation, ArrayView[V], Projection, Color.Black, 1, ArrayBlack);
                        DrawShrineFrame(Device, Output, Draw, Presentation, ArrayView[V], Projection, Background, 1, ArrayColor);
                        int VisibleCount = 0;
                        int BlendCount = 0;
                        int CenterCount = 0;
                        for (int P = 0; P < ArrayBlack.Length; P++)
                        {
                            Color OnBlack = ArrayBlack[P];
                            Color OnColor = ArrayColor[P];
                            if (OnBlack.R + OnBlack.G + OnBlack.B < 18)
                            {
                                continue;
                            }
                            VisibleCount++;
                            if (OnColor != OnBlack && OnColor != Background)
                            {
                                BlendCount++;
                            }
                            if (Math.Abs(P % Output.Width - Output.Width / 2) < 50 && Math.Abs(P / Output.Width - Output.Height / 2) < 65)
                            {
                                CenterCount++;
                            }
                        }
                        ArrayCenter[V] = Math.Max(ArrayCenter[V], CenterCount);
                        if (VisibleCount > ArrayPeak[V])
                        {
                            ArrayPeak[V] = VisibleCount;
                            ArrayBlend[V] = BlendCount;
                            if (!string.IsNullOrEmpty(CaptureFolder))
                            {
                                string FilePath = Path.Combine(CaptureFolder, AnimationName + " angle " + V + ".png");
                                using FileStream Stream = File.Create(FilePath);
                                Output.SaveAsPng(Stream, Output.Width, Output.Height);
                            }
                            DrawShrineFrame(Device, Output, Draw, Presentation, ArrayView[V], Projection, Background, 0, ArrayColor);
                            foreach (Color OccludedPixel in ArrayColor)
                            {
                                Assert.AreEqual(Background, OccludedPixel, "Map depth must hide the effect.");
                            }
                        }
                    }
                }

                for (int V = 0; V < ArrayView.Length; V++)
                {
                    Console.WriteLine(AnimationName + " angle " + V + " visible " + ArrayPeak[V] + " blended " + ArrayBlend[V] + " center " + ArrayCenter[V]);
                    Assert.IsTrue(ArrayPeak[V] > 20, AnimationName + " must be visible at angle " + V);
                    Assert.IsTrue(ArrayBlend[V] > 10, AnimationName + " must blend with the board at angle " + V);
                    Assert.IsTrue(ArrayCenter[V] > 10, AnimationName + " must overlap the visitorÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¾ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢s projected position.");
                }
                Presentation.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromTicks(166667)));
                Assert.AreNotSame(Presentation, Map.ListActionMenuChoice.Last(), "The event must apply once the animation finishes.");
                if (EventNumber == 78 || EventNumber == 79)
                {
                    Assert.IsInstanceOfType<ActionPanelSpellLanding>(Map.ListActionMenuChoice.Last());
                }
            }
            finally
            {
                Device.SetRenderTarget(null);
                Map.Unload();
                GameScreen.GraphicsDevice = PreviousDevice;
                FMOD.SoundSystem.AudioFound = PreviousAudio;
            }
        }

        [TestMethod]
        public void ShrinePioneerSkipsOwnedAndOccupiedTilesAndKeepsNearestTies()
        {
            SorcererStreetMap Map = CreateDummyMap();
            try
            {
                TerrainSorcererStreet[,] ArrayTerrain = Map.LayerManager.ListLayer[0].ArrayTerrain;
                TerrainSorcererStreet Origin = ArrayTerrain[2, 0];
                TerrainSorcererStreet Owned = ArrayTerrain[1, 0];
                TerrainSorcererStreet Occupied = ArrayTerrain[3, 0];
                Owned.PlayerOwner = Map.ListPlayer[0];
                Occupied.DefendingCreature = SorcererStreetTestHelper.CreateCreature("Occupied", 20, 20);
                TerrainSorcererStreet Isolated = ArrayTerrain[12, 12];
                Isolated.TerrainTypeIndex = 1;
                MethodInfo GetPioneerDestinations = Map.SorcererStreetParams.DicEffect["Sorcerer Street Move To Nearest Vacant Land"].GetType().GetMethod("GetDestinations");
                Assert.IsInstanceOfType(GetPioneerDestinations.Invoke(null, new object[] { Map, Origin }), out List<TerrainSorcererStreet> ListPioneer);
                CollectionAssert.AreEquivalent(new List<TerrainSorcererStreet> { ArrayTerrain[0, 0], ArrayTerrain[4, 0] }, ListPioneer);

                MethodInfo GetWanderingJourneyDestinations = Map.SorcererStreetParams.DicEffect["Sorcerer Street Move To Random Land"].GetType().GetMethod("GetDestinations");
                Assert.IsInstanceOfType(GetWanderingJourneyDestinations.Invoke(null, new object[] { Map }), out List<TerrainSorcererStreet> ListWanderingJourney);
                CollectionAssert.Contains(ListWanderingJourney, Origin);
                CollectionAssert.Contains(ListWanderingJourney, Occupied);
                CollectionAssert.Contains(ListWanderingJourney, Isolated);
                CollectionAssert.DoesNotContain(ListWanderingJourney, ArrayTerrain[12, 13]);
            }
            finally
            {
                Map.Unload();
            }
        }

        [DataTestMethod]
        [DataRow(29, 3)]
        [DataRow(80, 7)]
        public void ShrineCPUChoosesOneRandomOptionAndKeepsItWhileNavigating(int EventNumber, int ChoiceCount)
        {
            SorcererStreetMap Map = CreateDummyMap();
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            GameScreen.GraphicsDevice = Device;
            Random PreviousRandom = RandomHelper.SetThreadRandom(new Random(7));
            try
            {
                Map.ListPlayer[0].IsPlayerControlled = false;
                Assert.IsInstanceOfType(CreateShrineEventMenu(Map, EventNumber, false), out ActionPanelSpellChoice Oracle);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(Oracle);
                Oracle.Confirm(0);
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelSpellChoice Choice);
                FieldInfo ChoiceField = Choice.GetType().GetField("AIChoiceIndex", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Assert.IsInstanceOfType(ChoiceField.GetValue(Choice), out int AIChoiceIndex);
                Assert.IsTrue(AIChoiceIndex > 0 && AIChoiceIndex < ChoiceCount);
                MethodInfo GetAIChoice = Choice.GetType().GetMethod("GetPreferredChoiceIndex", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Assert.AreEqual(AIChoiceIndex, GetAIChoice.Invoke(Choice, null));
                Assert.AreEqual(AIChoiceIndex, GetAIChoice.Invoke(Choice, null));
            }
            finally
            {
                RandomHelper.SetThreadRandom(PreviousRandom);
                Map.Unload();
                GameScreen.GraphicsDevice = PreviousDevice;
            }
        }

        [DataTestMethod]
        [DataRow(3)]
        [DataRow(4)]
        public void ShrineImprisonmentReleaseShowsThePrisonerBeforeMovement(int Roll)
        {
            SorcererStreetMap Map = CreateDummyMap();
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            GameScreen.GraphicsDevice = Device;
            Map.Content = Content;
            try
            {
                Player Visitor = Map.ListPlayer[0];
                // Alone on the map, the visitor is the last free player: the Imprisonment event would not apply.
                ShrineEventDraw.InitializeVisitorContext(Map, 0);
                Map.SorcererStreetParams.DicEffect["Sorcerer Street Enchant Imprisonment"].Copy().ExecuteEffect();
                EnchantHelper.StartPlayerEnchantLifetimes(Visitor, 0);
                EnchantHelper.ReapplyPlayerEnchant(Map, Visitor);
                Visitor.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).DiceValue = Roll;
                ActionPanelRollDicePhase Dice = new ActionPanelRollDicePhase(Map, 0);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(Dice);
                Dice.RollDice();
                if (Roll % 2 == 0)
                {
                    Assert.IsNull(Visitor.Enchant);
                    Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelSpellChoice Result);
                    FieldInfo PromptLines = typeof(ActionPanelSpellChoice).GetField("ArrayPromptLine", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    Assert.AreEqual("The effect of Imprisonment on\n" + Visitor.Name + " ended", GetShrineResultText(PromptLines, Result));
                    Result.Confirm(0);
                }
                else
                {
                    Assert.IsNotNull(Visitor.Enchant);
                }
                bool MovementStarted = false;
                foreach (ActionPanel Panel in Map.ListActionMenuChoice.GetActionPanels())
                {
                    if (Panel is ActionPanelMovementPhase)
                    {
                        MovementStarted = true;
                        break;
                    }
                }
                Assert.IsTrue(MovementStarted);
            }
            finally
            {
                Map.Unload();
                GameScreen.GraphicsDevice = PreviousDevice;
            }
        }

        private static void DrawShrineFrame(GraphicsDevice Device, RenderTarget2D Output, MethodInfo Draw, ActionPanel Presentation,
            Matrix View, Matrix Projection, Color Background, float Depth, Color[] ArrayPixel)
        {
            Device.SetRenderTarget(Output);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Background, Depth, 0);
            Draw.Invoke(Presentation, new object[] { Device, View, Projection });
            Device.SetRenderTarget(null);
            Output.GetData(ArrayPixel);
        }

        [DataTestMethod]
        [DataRow(1, "ShrineOpeningSound", "Sorcerer Street/Shrines/Shrine Forest Green Oracle.wav")]
        [DataRow(3, "ShrineOminousOpeningSound", "Sorcerer Street/Shrines/Shrine Forest Green Oracle.wav")]
        [DataRow(8, "ShrineOpeningSound", "Sorcerer Street/Spells/Reinforce Cast.wav")]
        [DataRow(15, "ShrineOpeningSound", "Sorcerer Street/Shrines/Shrine Crimson Oracle.wav")]
        [DataRow(22, "ShrineOpeningSound", "Sorcerer Street/Shrines/Shrine Twilight Gold Oracle.wav")]
        [DataRow(30, "ShrineOpeningSound", "Sorcerer Street/Shrines/Light Shrine Oracle.wav")]
        [DataRow(50, "ShrineOminousOpeningSound", "Sorcerer Street/Shrines/Dark Shrine Oracle.wav")]
        [DataRow(66, "ShrineOpeningSound", "Sorcerer Street/Shrines/Shrine Shared Oracle.wav")]
        [DataRow(78, "ShrineOpeningSound", "Sorcerer Street/Shrines/Shrine Shared Oracle.wav")]
        [DataRow(79, "ShrineOpeningSound", "Sorcerer Street/Shrines/Shrine Shared Oracle.wav")]
        public void ShrinePlaysTheOpeningChimeThenTheAuthoredEventSound(int EventNumber, string ChimeField, string SoundPath)
        {
            IntPtr Native = NativeLibrary.Load(Path.GetFullPath(Path.Combine("External", "fmod.dll")));
            bool PreviousAudio = FMOD.SoundSystem.AudioFound;
            FMOD.SoundSystem PreviousSystem = GameScreen.FMODSystem;
            SorcererStreetMap Map = CreateDummyMap();
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            GameScreen.GraphicsDevice = Device;
            Map.Content = Content;
            FMOD.SoundSystem System = null;
            try
            {
                System = new FMOD.SoundSystem();
                if (FMOD.SoundSystem.AudioFound)
                {
                    Assert.AreEqual(FMOD.RESULT.OK, System.System.close());
                }
                Assert.AreEqual(FMOD.RESULT.OK, System.System.setOutput(FMOD.OUTPUTTYPE.NOSOUND));
                Assert.AreEqual(FMOD.RESULT.OK, System.System.init(16, FMOD.INITFLAGS.NORMAL, IntPtr.Zero));
                Assert.AreEqual(FMOD.RESULT.OK, System.System.createChannelGroup("Shrine test", out System.ChannelGroupSFX));
                FMOD.SoundSystem.AudioFound = true;
                GameScreen.FMODSystem = System;
                SorcererStreetAudio.Load(Map);

                Assert.IsInstanceOfType(CreateShrineEventMenu(Map, EventNumber, true), out ActionPanelSpellChoice Oracle);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(Oracle);
                Type AudioType = typeof(SorcererStreetAudio);
                object Audio = AudioType.GetField("Audio", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).GetValue(null);
                Assert.IsInstanceOfType(AudioType.GetField(ChimeField, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(Audio), out FMOD.FMODSound Chime);
                Assert.IsTrue(Chime.IsPlaying());

                Oracle.Confirm(0);
                ActionPanel Presentation = Map.ListActionMenuChoice.Last();
                Assert.IsInstanceOfType(Presentation.GetType().GetField("Animation", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(Presentation), out WorldAnimation Animation);
                Assert.AreEqual(1, Animation.ListActiveSFX.Count);
                Assert.AreEqual(SoundPath, Animation.ListActiveSFX[0].SFXPath);
                Assert.IsTrue(Animation.IsOneShotSoundPlaying(), "Frame zero must start the native event WAV.");

                GameTime FinishedVisual = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(Animation.Duration + 0.01));
                Presentation.DoUpdate(FinishedVisual);
                Assert.AreSame(Presentation, Map.ListActionMenuChoice.Last(), "The event must wait while the sound is still playing.");
                Animation.ListActiveSFX[0].SFXSound.Stop();
                Presentation.DoUpdate(new GameTime());
                Assert.AreNotSame(Presentation, Map.ListActionMenuChoice.Last());
                Assert.AreEqual(0, Animation.ListActiveSFX.Count);
                if (EventNumber == 78 || EventNumber == 79)
                {
                    ActionPanel Travel = Map.ListActionMenuChoice.Last();
                    Assert.IsInstanceOfType(Travel.GetType().GetField("Animation", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(Travel), out WorldAnimation TravelAnimation);
                    Assert.AreEqual(1, TravelAnimation.ListActiveSFX.Count);
                    Assert.AreEqual("Sorcerer Street/Shrines/Shrine Travel.wav", TravelAnimation.ListActiveSFX[0].SFXPath);
                    Assert.IsTrue(TravelAnimation.IsOneShotSoundPlaying());
                    Travel.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(2)));
                    Assert.AreSame(Travel, Map.ListActionMenuChoice.Last());
                    TravelAnimation.ListActiveSFX[0].SFXSound.Stop();
                    Travel.DoUpdate(new GameTime());
                    Assert.IsInstanceOfType<ActionPanelSpellLanding>(Map.ListActionMenuChoice.Last());
                }
            }
            finally
            {
                Map.Unload();
                if (System != null)
                {
                    System.System.close();
                    System.System.release();
                }
                GameScreen.GraphicsDevice = PreviousDevice;
                GameScreen.FMODSystem = PreviousSystem;
                FMOD.SoundSystem.AudioFound = PreviousAudio;
                NativeLibrary.Free(Native);
            }
        }

        [TestMethod]
        public void ShrineEnchantmentsReuseExistingIconsOnTheirRecipients()
        {
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            using RenderTarget2D Output = new RenderTarget2D(Device, 320, 240);
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            ContentManager PreviousContent = GameScreen.ContentFallback;
            IconHolder PreviousIcons = IconHolder.Icons;
            bool PreviousAudio = FMOD.SoundSystem.AudioFound;
            GameScreen.GraphicsDevice = Device;
            GameScreen.ContentFallback = Content;
            FMOD.SoundSystem.AudioFound = false;
            Map.Content = Content;
            try
            {
                IconHolder.Load(Content);
                IconHolder Icons = IconHolder.Icons;
                Dictionary<int, Texture2D> DicPlayerIconByEvent = new Dictionary<int, Texture2D>
                {
                    { 38, Icons.sprPlayerToll }, { 39, Icons.sprPlayerAntiMagic }, { 40, Icons.sprPlayerWaste }, { 41, Icons.sprPlayerDreamTerrain },
                    { 42, Icons.sprPlayerHighPriceIncrease }, { 57, Icons.sprPlayerToll }, { 58, Icons.sprPlayerWaste }, { 59, Icons.sprPlayerSilence }, { 60, Icons.sprPlayerSinkingSong },
                    { 62, Icons.sprPlayerToll }, { 63, Icons.sprPlayerToll }, { 64, Icons.sprPlayerFear }, { 71, Icons.sprPlayerTerritory },
                    { 72, Icons.sprPlayerMovement }, { 73, Icons.sprPlayerMovement }, { 75, Icons.sprPlayerTriumph }, { 76, Icons.sprPlayerTriumph }
                };
                Player Visitor = Map.ListPlayer[0];
                Player Other = Map.ListPlayer[1];
                foreach (KeyValuePair<int, Texture2D> EventIcon in DicPlayerIconByEvent)
                {
                    Visitor.Enchant = null;
                    ConfirmShrineAndFinishOracle(Map, EventIcon.Key);
                    Assert.IsNotNull(Visitor.Enchant);
                    Assert.AreSame(EventIcon.Value, Visitor.Enchant.sprIcon, "Event " + EventIcon.Key);
                    Assert.IsNull(Other.Enchant);
                    if (EventIcon.Value != null)
                    {
                        AssertShrineIconRenders(Device, Output, Visitor.Enchant);
                    }
                }

                Visitor.Enchant = null;
                ConfirmShrineAndFinishOracle(Map, 61);
                CreatureCard VisitorCreature = Visitor.ListSummonedCreature[0].DefendingCreature;
                Assert.AreSame(Icons.sprCreatureParalysis, VisitorCreature.Enchant.sprIcon);
                AssertShrineIconRenders(Device, Output, VisitorCreature.Enchant);
                Assert.IsNull(Other.ListSummonedCreature[0].DefendingCreature.Enchant);
                Assert.IsNull(Visitor.Enchant);
                Assert.IsNull(Other.Enchant);

                ConfirmShrineAndFinishOracle(Map, 47);
                Player Prisoner = Visitor;
                Player FreePlayer = Other;
                if (Other.Enchant != null)
                {
                    Prisoner = Other;
                    FreePlayer = Visitor;
                }
                Assert.AreEqual("Sorcerer Street Enchant Imprisonment", Prisoner.Enchant.Skill.Name);
                Assert.AreSame(Icons.sprPlayerImprisonment, Prisoner.Enchant.sprIcon);
                AssertShrineIconRenders(Device, Output, Prisoner.Enchant);
                Assert.IsNull(FreePlayer.Enchant);
            }
            finally
            {
                Device.SetRenderTarget(null);
                Map.Unload();
                typeof(IconHolder).GetProperty(nameof(IconHolder.Icons)).SetValue(null, PreviousIcons);
                GameScreen.ContentFallback = PreviousContent;
                GameScreen.GraphicsDevice = PreviousDevice;
                FMOD.SoundSystem.AudioFound = PreviousAudio;
            }
        }

        [TestMethod]
        public void ShrineResultShowsTheAffectedPlayerAndAppliesCurseOneCreatureAtATime()
        {
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            using RenderTarget2D Output = new RenderTarget2D(Device, 640, 480);
            using SpriteBatch Sprites = new SpriteBatch(Device);
            SorcererStreetMap Map = DirectSpellTests.CreateMap();
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            Random PreviousRandom = RandomHelper.SetThreadRandom(null);
            bool PreviousAudio = FMOD.SoundSystem.AudioFound;
            int PreviousWidth = Constants.Width;
            int PreviousHeight = Constants.Height;
            Dictionary<FieldInfo, object> DicPreviousTexture = new Dictionary<FieldInfo, object>();
            GameScreen.GraphicsDevice = Device;
            FMOD.SoundSystem.AudioFound = false;
            Constants.Width = Output.Width;
            Constants.Height = Output.Height;
            Map.Content = Content;
            try
            {
                Map.fntMenuText = Content.Load<SpriteFont>("Fonts/Arial12");
                foreach (string Side in new List<string> { "Left", "Middle", "Right" })
                {
                    FieldInfo MenuTexture = typeof(MenuHelper).GetField("sprMiddle" + Side, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
                    DicPreviousTexture.Add(MenuTexture, MenuTexture.GetValue(null));
                    MenuTexture.SetValue(null, Content.Load<Texture2D>("Sorcerer Street/Ressources/Menus/Info/Middle " + Side));
                }

                Player Visitor = Map.ListPlayer[0];
                Player Other = Map.ListPlayer[1];
                RandomHelper.SetThreadRandom(new Random(0));
                FieldInfo PromptLines = typeof(ActionPanelSpellChoice).GetField("ArrayPromptLine", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                ActionPanelSpellChoice PrisonResult = OpenShrineResult(Map, 47);
                Assert.AreEqual(Other.Name + "\nEnchanted with Imprisonment\nuntil an even die roll is made.", GetShrineResultText(PromptLines, PrisonResult));
                Assert.AreEqual("Sorcerer Street Enchant Imprisonment", Other.Enchant.Skill.Name);
                Assert.IsNull(Visitor.Enchant);
                FieldInfo Controller = PrisonResult.GetType().GetField("RecipientController", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Assert.AreEqual(-1, Controller.GetValue(PrisonResult));
                FieldInfo Results = PrisonResult.GetType().GetField("ListResult", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                ProjectEternity.GameScreens.BattleMapScreen.GameplayTypes PreviousGameplay = Other.GameplayType;
                Other.GameplayType = ProjectEternity.GameScreens.BattleMapScreen.GameplayTypes.Controller2;
                object ControllerResult = Activator.CreateInstance(PrisonResult.GetType(), Map, 0, Results.GetValue(PrisonResult), 0);
                Other.GameplayType = PreviousGameplay;
                Assert.AreEqual(1, Controller.GetValue(ControllerResult));

                CustomSpriteBatch g = new CustomSpriteBatch(Sprites);
                Device.SetRenderTarget(Output);
                Device.Clear(Color.Black);
                g.Begin();
                PrisonResult.Draw(g);
                g.End();
                Device.SetRenderTarget(null);
                Color[] ArrayPixel = new Color[Output.Width * Output.Height];
                Output.GetData(ArrayPixel);
                int TextBands = 0;
                bool WasTextRow = false;
                for (int Y = 0; Y < Output.Height; Y++)
                {
                    bool IsTextRow = false;
                    for (int X = 0; X < Output.Width; X++)
                    {
                        Color Pixel = ArrayPixel[Y * Output.Width + X];
                        if (Pixel.R > 240 && Pixel.G > 240 && Pixel.B > 240)
                        {
                            IsTextRow = true;
                            break;
                        }
                    }
                    if (IsTextRow && !WasTextRow)
                    {
                        TextBands++;
                    }
                    WasTextRow = IsTextRow;
                }
                Assert.IsTrue(TextBands >= 4, "Render the three result lines and Continue without overlap.");
                PrisonResult.Confirm(0);
                Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelPlayerDefault TurnPanel);

                Other.Enchant = null;
                Other.ClearAbilities();
                TerrainSorcererStreet FirstTerritory = Visitor.ListSummonedCreature[0];
                TerrainSorcererStreet SecondTerritory = Map.LayerManager.ListLayer[0].ArrayTerrain[2, 0];
                SecondTerritory.PlayerOwner = Visitor;
                SecondTerritory.DefendingCreature = SorcererStreetTestHelper.CreateCreature("Second creature", 30, 30);
                SecondTerritory.DefendingCreature.Name = "Second creature";
                Visitor.ListSummonedCreature.Add(SecondTerritory);
                Map.ListSummonedCreature.Add(SecondTerritory);

                ActionPanelSpellChoice CurseResult = OpenShrineResult(Map, 61);
                Assert.AreEqual(Visitor.Name + "\nCreatures enchanted with Curse\nfor 1 round.", GetShrineResultText(PromptLines, CurseResult));
                Assert.AreEqual("Sorcerer Street Enchant Curse", FirstTerritory.DefendingCreature.Enchant.Skill.Name);
                Assert.AreEqual("Sorcerer Street Enchant Curse", SecondTerritory.DefendingCreature.Enchant.Skill.Name);
                Assert.IsTrue(SecondTerritory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).EnchantParalysis);
                Assert.IsNull(Other.ListSummonedCreature[0].DefendingCreature.Enchant);
                CurseResult.Confirm(0);
                Assert.AreSame(TurnPanel, Map.ListActionMenuChoice.Last());
            }
            finally
            {
                Device.SetRenderTarget(null);
                Map.Unload();
                foreach (KeyValuePair<FieldInfo, object> PreviousTexture in DicPreviousTexture)
                {
                    PreviousTexture.Key.SetValue(null, PreviousTexture.Value);
                }
                Constants.Width = PreviousWidth;
                Constants.Height = PreviousHeight;
                RandomHelper.SetThreadRandom(PreviousRandom);
                GameScreen.GraphicsDevice = PreviousDevice;
                FMOD.SoundSystem.AudioFound = PreviousAudio;
            }
        }

        [TestMethod]
        public void BoardRumbleUsesTenFrameMotorStepsAndStopsAfterFortyFrames()
        {
            Type Rumble = GetShrineRuntimeType("BoardRumble");
            MethodInfo GetStep = Rumble.GetMethod("GetStep");
            MethodInfo GetSpeeds = Rumble.GetMethod("GetMotorSpeeds");
            float Low = 0x6000 / 65535f;
            float High = 0x8000 / 65535f;
            Vector2[] ArrayExpectedSpeeds = new Vector2[] { new Vector2(Low, Low), new Vector2(Low, High), new Vector2(Low, Low), new Vector2(Low, High), Vector2.Zero };
            for (int F = 0; F <= 40; F++)
            {
                object Step = GetStep.Invoke(null, new object[] { F / 60.0 });
                Assert.AreEqual(F / 10, Step);
                Assert.AreEqual(ArrayExpectedSpeeds[F / 10], GetSpeeds.Invoke(null, new object[] { Step }));
            }
        }

        private static string GetShrineResultText(FieldInfo PromptLines, ActionPanelSpellChoice Result)
        {
            Assert.IsInstanceOfType(PromptLines.GetValue(Result), out string[] ArrayPromptLine);
            return string.Join("\n", ArrayPromptLine);
        }

        private static void ConfirmShrineAndFinishOracle(SorcererStreetMap Map, int EventNumber)
        {
            OpenShrineResult(Map, EventNumber).Confirm(0);
        }

        private static ActionPanelSpellChoice OpenShrineResult(SorcererStreetMap Map, int EventNumber)
        {
            Assert.IsInstanceOfType(CreateShrineEventMenu(Map, EventNumber, true), out ActionPanelSpellChoice Oracle);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(Oracle);
            Oracle.Confirm(0);
            ActionPanel Presentation = Map.ListActionMenuChoice.Last();
            Assert.AreEqual("Shrine Event", Presentation.Name);
            Assert.IsNull(Map.ListPlayer[0].Enchant);
            Assert.IsNull(Map.ListPlayer[1].Enchant);
            Presentation.DoUpdate(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(3)));
            Assert.AreNotSame(Presentation, Map.ListActionMenuChoice.Last());
            Assert.IsInstanceOfType(Map.ListActionMenuChoice.Last(), out ActionPanelSpellChoice Result);
            return Result;
        }

        private static void AssertShrineIconRenders(GraphicsDevice Device, RenderTarget2D Output, Enchant Status)
        {
            Status.Unit3DSprite.SetViewMatrix(Matrix.CreateLookAt(new Vector3(0, 0, 45), Vector3.Zero, Vector3.Up));
            Status.Unit3DSprite.SetPosition(0, 0, 0);
            Device.SetRenderTarget(Output);
            Device.Clear(Color.Black);
            Device.BlendState = BlendState.AlphaBlend;
            Device.RasterizerState = RasterizerState.CullNone;
            Status.Unit3DSprite.Draw(Device);
            Device.SetRenderTarget(null);
            Color[] ArrayPixel = new Color[Output.Width * Output.Height];
            Output.GetData(ArrayPixel);
            foreach (Color Pixel in ArrayPixel)
            {
                if (Pixel != Color.Black)
                {
                    return;
                }
            }
            Assert.Fail("Shrine enchantment icon must render.");
        }

        private static Type GetShrineRuntimeType(string ClassName)
        {
            return typeof(ShrineTerrain).Assembly.GetType(typeof(ShrineTerrain).Namespace + "." + ClassName);
        }

        private static int DrawShrineEvent(SorcererStreetMap Map, ShrineEventDraw EventDraw, string ShrineName, int StartIndex)
        {
            return GetShrineEventNumber(EventDraw.DrawEvent(Map, 0, ShrineName, StartIndex));
        }

        // The Saga event numbers these tests were written with, kept here after the game stopped numbering its shrine events.
        private static readonly string[] ArrayShrineVariantName = new[]
        {
            "Foreknowledge", "Hope", "Compassion", "Compassion", "Encouragement", "Encouragement", "Felicity", "Celebration", "Eminent Domain",
            "Clemency", "Magic Resistance", "Deduction", "Margin", "High Price Increase", "Good Fortune", "Blessing", "Reward", "Tax",
            "Imprisonment", "Theft", "Separation", "Misfortune", "Hardship", "Panic", "Disaster", "Disaster", "Disease", "Disease", "Penalty",
            "Inflation", "Silence", "Break", "Curse", "Fall", "Dissolution", "Fear", "Purging Storm", "Time of Peace", "Purifying Light",
            "Fruits of Labor", "Harvest Festival", "Scales of Balance", "Voice of the Emperor", "Clinging Mud", "Wings of the Dragon", "Nature's Bounty",
            "Victory Feast", "Rewards of Service", "Global Treaty", "Pioneer", "Wandering Journey", "Door of Decision"
        };
        private static readonly string[] ArrayShrineElementName = new[] { "Forest Green", "Azure", "Crimson", "Twilight Gold" };
        private static readonly string[] ArrayShrineRegularEffectName = new[] { "Prosperity", "Tranquility", "Calamity", "Emaciation", "Glory", "Decadence", "Blessing" };

        public static int GetShrineEventNumber(ShrineEvent EventNumber)
        {
            for (int O = 1; O <= 80; O++)
            {
                if (GetShrineEventPath(O) == EventNumber.Path)
                {
                    return O;
                }
            }

            return 0;
        }

        public static string GetShrineEventPath(int EventNumber)
        {
            if (EventNumber <= 28)
            {
                int Group = (EventNumber - 1) / 7;
                int Effect = (EventNumber - 1) % 7;
                if (Effect == 2 || Effect == 3 || Effect == 5)
                {
                    int[] ArrayOpposingGroup = new[] { 3, 2, 1, 0 };
                    Group = ArrayOpposingGroup[Group];
                }
                return "Saga/Shrine/" + ArrayShrineElementName[Group] + " " + ArrayShrineRegularEffectName[Effect];
            }

            string FolderPath = "Saga/Shared/";
            if (EventNumber <= 46)
            {
                FolderPath = "Saga/Light Shrine/";
            }
            else if (EventNumber <= 64)
            {
                FolderPath = "Saga/Dark Shrine/";
            }

            string Name = ArrayShrineVariantName[EventNumber - 29];
            if (EventNumber == 31 || EventNumber == 33 || EventNumber == 53 || EventNumber == 55)
            {
                return FolderPath + Name + " (Fire and Earth)";
            }
            if (EventNumber == 32 || EventNumber == 34 || EventNumber == 54 || EventNumber == 56)
            {
                return FolderPath + Name + " (Water and Air)";
            }
            return FolderPath + Name;
        }

        private static object CreateShrineEventMenu(SorcererStreetMap Map, int EventNumber, bool PlayOracleAnimation)
        {
            ShrineEvent LoadedEvent = Map.ShrineEventDraw.GetEvent(Map, GetShrineEventPath(EventNumber));
            return Activator.CreateInstance(GetShrineRuntimeType("ShrineEventMenu"), Map, 0, LoadedEvent, PlayOracleAnimation);
        }

        private static void ApplyShrineEvent(SorcererStreetMap Map, int PlayerIndex, int EventNumber)
        {
            ShrineEvent LoadedEvent = Map.ShrineEventDraw.GetEvent(Map, GetShrineEventPath(EventNumber));
            new ShrineEventMenu(Map, PlayerIndex, LoadedEvent, false).ApplyEvent();
        }

        private static GraphicsDevice CreateLandTestDevice(Form Window)
        {
            return new GraphicsDevice(GraphicsAdapter.DefaultAdapter, GraphicsProfile.HiDef, new PresentationParameters
            {
                DeviceWindowHandle = Window.Handle,
                BackBufferWidth = 320,
                BackBufferHeight = 240,
                DepthStencilFormat = DepthFormat.Depth24
            });
        }

        private static TerrainSorcererStreet CreateCardLand(SorcererStreetMap Map, string LandType, int X = 0)
        {
            byte TerrainTypeIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.Count);
            Map.TerrainHolder.ListTerrainType.Add(LandType);
            if (LandType == TerrainSorcererStreet.FortuneTeller)
            {
                return new FortuneTellerTerrain(X, 0, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, TerrainTypeIndex);
            }
            return new FountainTerrain(X, 0, Map.TileSize.X, Map.TileSize.Y, 0, 0, 0, TerrainTypeIndex);
        }

        [TestMethod]
        public void TestDrawCardPhase()
        {
            SorcererStreetMap DummyMap = CreateDummyMap();
            Player DummyPlayer = DummyMap.ListAllPlayer[0];
            ActionPanelDrawCardPhase DrawCardPhase = new ActionPanelDrawCardPhase(DummyMap, 0);

            Assert.AreEqual(3, DummyPlayer.ListRemainingCardInDeck.Count);
            Assert.AreEqual(0, DummyPlayer.ListCardInHand.Count);
            DrawCardPhase.OnSelect();
            Assert.AreEqual(2, DummyPlayer.ListRemainingCardInDeck.Count);
            Assert.AreEqual(1, DummyPlayer.ListCardInHand.Count);
        }

        [TestMethod]
        public void TestRefillDeckPhase()
        {
            SorcererStreetMap DummyMap = CreateDummyMap();
            Player DummyPlayer = DummyMap.ListAllPlayer[0];
            ActionPanelRefillDeckPhase RefillDeckPhase = new ActionPanelRefillDeckPhase(DummyMap, 0);

            DummyPlayer.ListRemainingCardInDeck.Clear();
            Assert.AreEqual(0, DummyPlayer.ListRemainingCardInDeck.Count);
            RefillDeckPhase.OnSelect();
            Assert.AreEqual(3, DummyPlayer.ListRemainingCardInDeck.Count);
        }

        [TestMethod]
        public void TestSpellSelectionPhase()
        {
            SorcererStreetMap DummyMap = CreateDummyMap();
            Player DummyPlayer = DummyMap.ListAllPlayer[0];
            ActionPanelCardSelectionPhase SpellSelectionPhase = new ActionPanelSpellCardSelectionPhase(DummyMap, 0);

            DummyPlayer.ListCardInHand.Add(new CreatureCard(20, 20));
            DummyPlayer.ListCardInHand.Add(new CreatureCard(20, 20));
            DummyPlayer.ListCardInHand.Add(new CreatureCard(20, 20));
            DummyPlayer.ListCardInHand.Add(new CreatureCard(20, 20));

            SpellSelectionPhase.OnSelect();
        }

        [TestMethod]
        public void TestRollDicePhaseGoingRight()
        {
            SorcererStreetMap DummyMap = CreateDummyMap();
            Player DummyPlayer = DummyMap.ListAllPlayer[0];
            DummyPlayer.GamePiece.Direction = DirectionRight;
            ActionPanelRollDicePhase RollDicePhase = new ActionPanelRollDicePhase(DummyMap, 0);
            DummyPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).DiceValue = 3;
            DummyMap.ListActionMenuChoice.AddToPanelListAndSelect(RollDicePhase);
            RollDicePhase.RollDice();

            Assert.IsInstanceOfType(DummyMap.ListActionMenuChoice.Last(), typeof(ActionPanelMovementPhase));
        }

        [TestMethod]
        public void TestRollDicePhaseWithoutDirection()
        {
            SorcererStreetMap DummyMap = CreateDummyMap();
            Player DummyPlayer = DummyMap.ListPlayer[0];
            DummyPlayer.GamePiece.Direction = DirectionNone;
            DummyPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).DiceValue = 3;
            ActionPanelRollDicePhase RollDicePhase = new ActionPanelRollDicePhase(DummyMap, 0);
            DummyMap.ListActionMenuChoice.AddToPanelListAndSelect(RollDicePhase);
            RollDicePhase.RollDice();

            Assert.IsInstanceOfType(DummyMap.ListActionMenuChoice.Last(), typeof(ActionPanelChooseDirection));
        }

        [TestMethod]
        public void TestPlayerMovementPhase()
        {
            SorcererStreetMap DummyMap = CreateDummyMap();
            Player DummyPlayer = DummyMap.ListAllPlayer[0];
            DummyPlayer.GamePiece.Direction = DirectionRight;
            ActionPanelMovementPhase MovementPhase = new ActionPanelMovementPhase(DummyMap, 0, 3, false);

            DummyMap.ListActionMenuChoice.AddToPanelListAndSelect(MovementPhase);

            Assert.IsTrue(DummyMap.ListActionMenuChoice.HasMainPanel);
            Assert.AreEqual(1f, DummyMap.GetTerrain(DummyPlayer.GamePiece.Position).GridPosition.X);

            DummyMap.MovementAnimation.Skip(DummyMap.TileSize);
            MovementPhase.DoUpdate(new GameTime());

            Assert.AreEqual(2f, DummyMap.GetTerrain(DummyPlayer.GamePiece.Position).GridPosition.X);

            DummyMap.MovementAnimation.Skip(DummyMap.TileSize);
            MovementPhase.DoUpdate(new GameTime());

            Assert.AreEqual(3f, DummyMap.GetTerrain(DummyPlayer.GamePiece.Position).GridPosition.X);
            Assert.IsInstanceOfType(DummyMap.ListActionMenuChoice.Last(), typeof(ActionPanelLandInfoPhase));
        }

        [TestMethod]
        public void TestDiscardCardPhase()
        {
            Player DummyPlayer = new Player("Player 1", "Human", "Host", false, 0, true, Color.Blue, new List<Card>());
            SorcererStreetMap DummyMap = CreateDummyMap();
            SorcererStreetTestHelper.GiveCharacter(DummyPlayer);
            DummyMap.AddPlayer(DummyPlayer);
            ActionPanelDiscardCardPhase DiscardCardPhase = new ActionPanelDiscardCardPhase(DummyMap, 0, 6);
            
            DiscardCardPhase.OnSelect();
        }

        [TestMethod]
        public void TurnIntroductionRendersBeforeTheCardIsDrawn()
        {
            using Form Window = new Form { ShowInTaskbar = false };
            using GraphicsDevice Device = CreateLandTestDevice(Window);
            using ContentManager Content = SorcererStreetTestHelper.CreateRenderingContent(Device, Path.GetFullPath("Content"));
            using RenderTarget2D Output = new RenderTarget2D(Device, 1280, 720, false, SurfaceFormat.Color, DepthFormat.Depth24);
            using SpriteBatch Sprites = new SpriteBatch(Device);
            SorcererStreetMap Map = CreateDummyMap();
            Player ActivePlayer = Map.ListPlayer[Map.ActivePlayerIndex];
            ActivePlayer.IsPlayerControlled = false;
            QuoteSetVersus Introduction = ActivePlayer.Inventory.Character.Character.Introduction.ListMapQuote[0].ListQuoteVersus[0];
            Introduction.ListQuote.Add(new ProjectEternity.GameScreens.AnimationScreen.CharacterQuote("Let the match begin."));
            Map.Content = Content;
            Map.fntDefaultText = Content.Load<SpriteFont>("Fonts/Arial12");
            Map.fntFinlanderFont = Map.fntDefaultText;
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            GameScreen.GraphicsDevice = Device;
            Map.DialogBox = new DialogBox(Content);
            int PreviousWidth = Constants.Width;
            int PreviousHeight = Constants.Height;
            Constants.Width = Output.Width;
            Constants.Height = Output.Height;

            try
            {
                ActionPanelPlayerDefault TurnPanel = new ActionPanelPlayerDefault(Map);
                Map.ListActionMenuChoice.RemoveAllActionPanels();
                Map.ListActionMenuChoice.Add(TurnPanel);
                int StartingHandSize = ActivePlayer.ListCardInHand.Count;
                TurnPanel.ConfirmStartOfTurn();

                ActionPanel Dialog = Map.ListActionMenuChoice.Last();
                Assert.IsInstanceOfType<ActionPanelDialogPhase>(Dialog);
                Assert.AreEqual(StartingHandSize, ActivePlayer.ListCardInHand.Count);
                CustomSpriteBatch g = new CustomSpriteBatch(Sprites);
                Color[] ArrayHiddenQuotePixel = DrawTurnQuote(Device, Output, g, Dialog);
                Dialog.DoUpdate(new GameTime(TimeSpan.FromSeconds(40d / 60d), TimeSpan.FromSeconds(40d / 60d + 0.001)));
                Color[] ArrayRevealedQuotePixel = DrawTurnQuote(Device, Output, g, Dialog);
                CollectionAssert.AreNotEqual(ArrayHiddenQuotePixel, ArrayRevealedQuotePixel);
                Assert.AreSame(Dialog, Map.ListActionMenuChoice.Last());
                Assert.AreEqual(StartingHandSize, ActivePlayer.ListCardInHand.Count);

                Dialog.DoUpdate(new GameTime(TimeSpan.FromSeconds(80d / 60d), TimeSpan.FromSeconds(40d / 60d + 0.001)));
                Assert.AreSame(TurnPanel, Map.ListActionMenuChoice.Last());
                TurnPanel.DoUpdate(new GameTime());
                Assert.IsInstanceOfType<ActionPanelDrawCardPhase>(Map.ListActionMenuChoice.Last());
                Assert.AreEqual(StartingHandSize + 1, ActivePlayer.ListCardInHand.Count);
            }
            finally
            {
                Constants.Width = PreviousWidth;
                Constants.Height = PreviousHeight;
                Map.Unload();
                GameScreen.GraphicsDevice = PreviousDevice;
            }
        }

        private static Color[] DrawTurnQuote(GraphicsDevice Device, RenderTarget2D Output, CustomSpriteBatch g, ActionPanel Dialog)
        {
            Device.SetRenderTarget(Output);
            Device.Clear(Color.Black);
            g.Begin();
            Dialog.Draw(g);
            g.End();
            Device.SetRenderTarget(null);
            Color[] ArrayPixel = new Color[Output.Width * Output.Height];
            Output.GetData(ArrayPixel);
            return ArrayPixel;
        }

        [TestMethod]
        public void TestMapBehavior()
        {
            SorcererStreetMap DummyMap = CreateDummyMap();
            Player DummyPlayer = DummyMap.ListAllPlayer[0];
            DummyPlayer.GamePiece.Direction = DirectionNone;
            DummyPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).DiceValue = 3;

            DummyMap.Update(new GameTime());

            Assert.IsInstanceOfType(DummyMap.ListActionMenuChoice.Last(), typeof(ActionPanelPlayerDefault));
            Assert.IsFalse(DummyMap.ListActionMenuChoice.HasSubPanels);

            ActionPanelPlayerDefault PlayerDefault = (ActionPanelPlayerDefault)DummyMap.ListActionMenuChoice.Last();
            PlayerDefault.ConfirmStartOfTurn();

            Assert.IsInstanceOfType(DummyMap.ListActionMenuChoice.Last(), typeof(ActionPanelDrawCardPhase));
            Assert.IsFalse(DummyMap.ListActionMenuChoice.HasSubPanels);

            ActionPanelDrawCardPhase DrawCardPhase = (ActionPanelDrawCardPhase)DummyMap.ListActionMenuChoice.Last();
            DrawCardPhase.FinishPhase();

            Assert.IsInstanceOfType(DummyMap.ListActionMenuChoice.Last(), typeof(ActionPanelCardSelectionPhase));
            Assert.IsFalse(DummyMap.ListActionMenuChoice.HasSubPanels);

            ActionPanelCardSelectionPhase CardSelectionPhase = (ActionPanelCardSelectionPhase)DummyMap.ListActionMenuChoice.Last();
            CardSelectionPhase.PrepareToRollDice();

            Assert.IsInstanceOfType(DummyMap.ListActionMenuChoice.Last(), typeof(ActionPanelRollDicePhase));
            Assert.IsFalse(DummyMap.ListActionMenuChoice.HasSubPanels);

            ActionPanelRollDicePhase RollDicePhase = (ActionPanelRollDicePhase)DummyMap.ListActionMenuChoice.Last();
            RollDicePhase.RollDice();

            Assert.IsInstanceOfType(DummyMap.ListActionMenuChoice.Last(), typeof(ActionPanelChooseDirection));
            Assert.IsTrue(DummyMap.ListActionMenuChoice.HasSubPanels);

            ActionPanelChooseDirection ChooseDirection = (ActionPanelChooseDirection)DummyMap.ListActionMenuChoice.Last();
            DummyPlayer.GamePiece.Direction = DirectionRight;
            ChooseDirection.FinalizeChoice();

            Assert.IsInstanceOfType(DummyMap.ListActionMenuChoice.Last(), typeof(ActionPanelMovementPhase));
            Assert.IsFalse(DummyMap.ListActionMenuChoice.HasSubPanels);

            for (int Tick = 0; Tick < 8 && DummyMap.ListActionMenuChoice.Last() is ActionPanelMovementPhase; Tick++)
            {
                DummyMap.MovementAnimation.Skip(DummyMap.TileSize);
                DummyMap.ListActionMenuChoice.Last().DoUpdate(new GameTime());
            }

            Assert.IsInstanceOfType(DummyMap.ListActionMenuChoice.Last(), typeof(ActionPanelLandInfoPhase));
            Assert.AreEqual(3f, DummyMap.GetTerrain(DummyPlayer.GamePiece.Position).GridPosition.X);
        }

        [TestMethod]
        public void DiceImmediateConfirmationHasAValidInitialRoll()
        {
            var Map = CreateDummyMap();
            var Panel = new ActionPanelRollDicePhase(Map, 0);
            Panel.OnSelect();
            int Roll = VisibleRoll(Panel);
            Assert.IsTrue(Roll >= Map.LowestDieRoll && Roll <= Map.HighestDieRoll);
        }

        [DataTestMethod]
        [DataRow(0)]
        [DataRow(3)]
        public void DiceImmediateConfirmationHonorsForcedRollIncludingZero(int Roll)
        {
            var Map = CreateDummyMap();
            Map.ListPlayer[0].GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).DiceValue = Roll;
            var Panel = new ActionPanelRollDicePhase(Map, 0);
            Panel.OnSelect();
            Assert.AreEqual(Roll, VisibleRoll(Panel));
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void DiceAnimationHonorsBothInclusiveBounds(bool Passive)
        {
            var Map = CreateDummyMap(); Map.LowestDieRoll = 2; Map.HighestDieRoll = 3;
            var Panel = new ActionPanelRollDicePhase(Map, 0);
            typeof(ActionPanelRollDicePhase).GetField("Random", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)
                .SetValue(Panel, new Random(17));
            Panel.OnSelect();
            var Seen = new HashSet<int>();
            for (int Tick = 0; Tick < 32; Tick++)
            {
                var Time = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.1));
                if (Passive) Panel.UpdatePassive(Time); else Panel.DoUpdate(Time);
                int Roll = VisibleRoll(Panel);
                Assert.IsTrue(Roll >= 2 && Roll <= 3);
                Seen.Add(Roll);
            }
            CollectionAssert.AreEquivalent(new[] { 2, 3 }, new List<int>(Seen));
        }

        [TestMethod]
        public void BoardMusicChangesAtHalfTheMagicGoalAndStaysThere()
        {
            SorcererStreetMap Map = new SorcererStreetMap();
            Map.MagicGoal = 10000;
            Map.sndBattleThemePath = "Colosseum.mp3";
            Team Behind = new Team(0);
            Team Ahead = new Team(1);
            Behind.TotalMagic = 4999;
            Ahead.TotalMagic = 4999;
            Map.DicTeam.Add(0, Behind);
            Map.DicTeam.Add(1, Ahead);

            Map.UpdateSelectedBoardMusic();
            Assert.AreEqual("Colosseum.mp3", Map.GetRememberedBoardMusicPath());

            Ahead.TotalMagic = 5000;
            Map.UpdateSelectedBoardMusic();

            Assert.AreEqual(1, Map.BoardMusicSlot);
            Assert.AreEqual("Colosseum 2.mp3", Map.GetRememberedBoardMusicPath());
            Assert.AreEqual("Colosseum Battle.mp3", SorcererStreetAudio.GetCreatureBattleMusicPath(Map.sndBattleThemePath));

            Ahead.TotalMagic = 0;
            Map.UpdateSelectedBoardMusic();

            Assert.AreEqual("Colosseum 2.mp3", Map.GetRememberedBoardMusicPath());
        }

        private static int VisibleRoll(ActionPanelRollDicePhase Panel)
            => (int)typeof(ActionPanelRollDicePhase).GetField("VisibleDiceValue", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).GetValue(Panel);

        private static SorcererStreetMap CreateDummyMap()
        {
            SorcererStreetMap DummyMap = new SorcererStreetMap();
            DummyMap.MapSize = new Point(20, 20);
            DummyMap.MagicGainPerLap = 100;
            DummyMap.MagicGoal = 10000;
            DummyMap.LayerManager.ListLayer.Add(new MapLayer(DummyMap, 0));
            DummyMap.ListGameScreen = new List<GameScreens.GameScreen>();
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain = new TerrainSorcererStreet[20, 20];
            for (int X = 0; X < 20; ++X)
            {
                for (int Y = 0; Y < 20; ++Y)
                {
                    DummyMap.LayerManager.ListLayer[0].ArrayTerrain[X, Y] = new ElementalTerrain(X, Y, DummyMap.TileSize.X, DummyMap.TileSize.Y, 0, 0, 0, 0);
                }
            }

            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[0, 0].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[1, 0].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[2, 0].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[3, 0].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[4, 0].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[4, 1].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[4, 2].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[4, 3].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[4, 4].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[4, 5].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[3, 5].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[2, 5].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[1, 5].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[0, 5].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[0, 4].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[0, 3].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[0, 2].TerrainTypeIndex = 1;
            DummyMap.LayerManager.ListLayer[0].ArrayTerrain[0, 1].TerrainTypeIndex = 1;
            // A match needs a spawn for the first team.
            DummyMap.LayerManager.ListLayer[0].ListMultiplayerSpawns.Add(new ProjectEternity.GameScreens.BattleMapScreen.EventPoint(Vector3.Zero, "1", 255, 255, 255));

            Player DummyPlayer = new Player("Player 1", "Human", "Host", false, 0, true, Color.Blue, new List<Card>()
            {
                SorcererStreetTestHelper.CreateCreature("Dummy A", 20, 20),
                SorcererStreetTestHelper.CreateCreature("Dummy B", 20, 20),
                SorcererStreetTestHelper.CreateCreature("Dummy C", 20, 20)
            });
            SorcererStreetTestHelper.GiveCharacter(DummyPlayer);
            DummyMap.AddPlayer(DummyPlayer);

            SorcererStreetTestHelper.UseDeathmatchRule(DummyMap);
            DummyMap.Init();
            // The inventory constructor stores the book; turn-phase tests need a prepared draw pile.
            DummyPlayer.Refill(DummyMap.SorcererStreetParams);
            DummyMap.ListActionMenuChoice.RemoveAllActionPanels();
            DummyMap.ListActionMenuChoice.Add(new ActionPanelPlayerDefault(DummyMap));

            DummyMap.SorcererStreetParams.Map = DummyMap;
            return DummyMap;
        }

        [TestMethod]
        public void CrossingATowerAimsAtTheNextGoal()
        {
            Assert.AreEqual(Narrator.AimForFortPath, Narrator.CheckpointPath(false));
            Assert.AreEqual(Narrator.AimForCastlePath, Narrator.CheckpointPath(true));
            Assert.AreEqual(Narrator.AimForFortPath, Narrator.CastlePassPath(false));
            Assert.AreEqual(Narrator.RewardPath, Narrator.CastlePassPath(true));
        }

        [TestMethod]
        public void StoppingOnLandNamesTheOwner()
        {
            Assert.AreEqual(Narrator.OraclePath, Narrator.LandArrivalPath(TerrainSorcererStreet.Shrine));
            Assert.AreEqual(Narrator.GuidancePath, Narrator.LandArrivalPath(TerrainSorcererStreet.FortuneTeller));
            Assert.AreEqual(Narrator.OfferingPath, Narrator.LandArrivalPath(TerrainSorcererStreet.Temple));
            Assert.AreEqual(Narrator.PurifyingWatersPath, Narrator.LandArrivalPath(TerrainSorcererStreet.Fountain));
            Assert.AreEqual(Narrator.WarpPath, Narrator.LandArrivalPath(TerrainSorcererStreet.Warp));
            Assert.AreEqual("", Narrator.LandArrivalPath(TerrainSorcererStreet.FireElement));
            Assert.AreEqual(Narrator.OwnTerritoryPath, Narrator.TerritoryPath(true, false));
            Assert.AreEqual(Narrator.AllyTerritoryPath, Narrator.TerritoryPath(false, true));
            Assert.AreEqual(Narrator.EnemyTerritoryPath, Narrator.TerritoryPath(false, false));

            List<string> ListCue = Narrator.LandStop(true, Narrator.EnemyTerritoryPath);
            Assert.AreEqual(2, ListCue.Count);
            Assert.AreEqual(Narrator.UnableToMovePath, ListCue[0]);
            Assert.AreEqual(Narrator.EnemyTerritoryPath, ListCue[1]);

            Assert.AreEqual(Narrator.DrawPath, Narrator.BattleResultPath(true, true));
            Assert.AreEqual(Narrator.DefenceWithstoodPath, Narrator.BattleResultPath(false, true));
            Assert.AreEqual(Narrator.OffenceVanquishedPath, Narrator.BattleResultPath(true, false));
            Assert.AreEqual(Narrator.NoOneSurvivedPath, Narrator.BattleResultPath(false, false));
        }

        [TestMethod]
        public void CardVoiceSitsBesideTheCardFile()
        {
            string Expected = Path.Combine("Content", "Sorcerer Street", "Creature Cards", "Saga", "Neutral", "Goblin.mp3");
            Assert.AreEqual(Expected, Narrator.CardVoiceRelativePath(new CreatureCard("Saga/Neutral/Goblin")));
            Assert.AreEqual("Creature Cards", Narrator.CardFolder(CreatureCard.CreatureCardType));
            Assert.AreEqual("Spell Cards", Narrator.CardFolder(SpellCard.SpellCardType));
            Assert.AreEqual("Item Cards", Narrator.CardFolder(ItemCard.ItemCardType));
        }

        [TestMethod]
        public void BattleIntroductionPlaysLeftVersusRight()
        {
            string Folder = Path.Combine(Path.GetTempPath(), "sorcerer-narrator-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Folder);
            string Left = Path.Combine(Folder, "Left.wav");
            string Versus = Path.Combine(Folder, "Versus.wav");
            string Right = Path.Combine(Folder, "Right.wav");
            File.WriteAllBytes(Left, new byte[] { 0 });
            File.WriteAllBytes(Versus, new byte[] { 0 });
            File.WriteAllBytes(Right, new byte[] { 0 });

            List<string> ListCue = Narrator.KeepExisting(Narrator.BattleIntroductionPaths(Left, Versus, Right));
            Assert.AreEqual(3, ListCue.Count);
            Assert.AreEqual(Left, ListCue[0]);
            Assert.AreEqual(Versus, ListCue[1]);
            Assert.AreEqual(Right, ListCue[2]);

            List<string> ListWithoutLeft = Narrator.KeepExisting(Narrator.BattleIntroductionPaths(Path.Combine(Folder, "Missing.wav"), Versus, Right));
            Assert.AreEqual(2, ListWithoutLeft.Count);
            Assert.AreEqual(Versus, ListWithoutLeft[0]);
            Assert.AreEqual(Right, ListWithoutLeft[1]);

            List<string> ListIntroduction = Narrator.BattleIntroduction(null, null);
            Assert.AreEqual(Narrator.PrepareForBattlePath, ListIntroduction[0]);
            Assert.AreEqual(Narrator.VersusPath, ListIntroduction[2]);

            List<string> ListCheckpoint = Narrator.Checkpoint(false);
            Assert.AreEqual(Narrator.AimForFortPath, ListCheckpoint[0]);
            Assert.AreEqual(1, ListCheckpoint.Count);

            List<string> ListMatchEnd = Narrator.MatchEnd(true, false);
            Assert.AreEqual(Narrator.JudgementPath, ListMatchEnd[0]);
            Assert.AreEqual(Narrator.TrueVictorPath, ListMatchEnd[1]);
            Assert.AreEqual(Narrator.VictorPath, ListMatchEnd[2]);
            Assert.AreEqual(Narrator.CurtainPath, ListMatchEnd[3]);
            Assert.AreEqual(Narrator.GoodLuckPath, ListMatchEnd[4]);
            Assert.AreEqual("", Narrator.RoundLine(0, 6));
            Assert.AreEqual(Narrator.FiveRoundsPath, Narrator.RoundLine(10, 6));
            Assert.AreEqual(Narrator.FinalRoundPath, Narrator.RoundLine(10, 10));
            Assert.AreEqual(Narrator.CurtainPath, Narrator.RoundLine(10, 11));

            Directory.Delete(Folder, true);
        }
    }
}
