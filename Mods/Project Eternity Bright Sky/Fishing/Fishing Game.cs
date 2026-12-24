using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Fishing in a town (ED_MODE_FISHING): what the town's script prepares (the spot, its fish, the bait), the angler with his line, the fish's
    /// own model as it is landed, and the windows: the buttons' help, the bait lost and the catch, which goes into the records.
    /// </summary>
    public class FishingGame
    {
        /// <summary>
        /// The game's flags of the catch: the count of Garayan caught, and Mardan Eins already exchanged.
        /// </summary>
        public const int GarayanIntFlag = 0x14;
        public const int MardanEinsFlag = 0xCA;
        public const int VoiceSet = 6;
        public const int NoItem = -1;
        private const int GarayanLimit = 10000;
        private const int BaitLostTicks = 180;
        private const int MiddleThird = 1;
        private const int RightThird = 2;
        private const int BottomThird = 2;
        private const float WallMargin = 5f;

        private readonly GraphicsDevice GraphicsDevice;
        private readonly BrightSkyInterface Interface;
        private readonly DungeonDefinition Dungeon;
        private readonly IDungeonEventHost Host;
        private readonly Random Randomizer;
        private readonly byte[] ArrayHelpMessage;

        /// <summary>
        /// The system's messages, which hold the fish's names.
        /// </summary>
        private readonly byte[] ArrayNameMessage;
        private readonly Texture2D RippleSheet;
        private readonly DungeonEventWindow CatchWindow;
        public readonly FishingExchange Exchange;
        public readonly FishingRecordBoard RecordBoard;

        /// <summary>
        /// The angler, or null when nobody fishes; IsActive once the script gave way to him.
        /// </summary>
        public FishingAngler Angler;
        public bool IsActive;
        private FishingSpot Spot;
        private FishingTackle Tackle;
        private DungeonBoxItem BaitItem;
        private int BaitMessageTicks;

        public FishingGame(GraphicsDevice GraphicsDevice, BrightSkyInterface Interface, DungeonDefinition Dungeon, IDungeonEventHost Host, Random Randomizer,
            byte[] ArrayMenuMessage, byte[] ArrayHelpMessage, byte[] ArrayNameMessage, List<string> ListLoadError)
        {
            this.GraphicsDevice = GraphicsDevice;
            this.Interface = Interface;
            this.Dungeon = Dungeon;
            this.Host = Host;
            this.Randomizer = Randomizer;
            this.ArrayHelpMessage = ArrayHelpMessage;
            this.ArrayNameMessage = ArrayNameMessage;
            RippleSheet = Interface.GetCharacterSheet(GraphicsDevice, FishingContent.RippleSheetName, ListLoadError);
            CatchWindow = new DungeonEventWindow();
            Exchange = new FishingExchange(Interface, Interface.GetCharacterSheet(GraphicsDevice, FishingContent.ExchangeSheetName, ListLoadError), ArrayMenuMessage,
                CreateGoods());
            RecordBoard = new FishingRecordBoard(Interface, Interface.GetCharacterSheet(GraphicsDevice, FishingContent.RecordSheetName, ListLoadError),
                ArrayNameMessage);
            Tackle = null;
            End();
        }

        /// <summary>
        /// _LOAD_FISHING_DATA: the spot with its fish, all showing the same shadow (FishingLoadFish).
        /// </summary>
        public void LoadSpot(FishingSpot.Spots NewSpot, float X1, float Z1, float X2, float Z2, float WaterLevel, float GroundLevel)
        {
            Spot = new FishingSpot(NewSpot, Math.Min(X1, X2), Math.Min(Z1, Z2), Math.Max(X1, X2), Math.Max(Z1, Z2), WaterLevel, GroundLevel);
            DungeonEventModel ShadowDefinition = Dungeon.GetEventModel(FishingContent.FishShadowPack, FishingContent.FishConfig);
            if (ShadowDefinition != null)
            {
                CharacterModel ShadowModel = Host.GetEventModel(ShadowDefinition.PackPath, ShadowDefinition.ModelName);
                for (int F = 0; F < Spot.FishCount; ++F)
                {
                    int Kind = Spot.ChooseKind(Host.GetTimePeriod(), Randomizer);
                    Spot.ListFish.Add(new Fish(Kind, new DungeonEventCharacter(ShadowDefinition, ShadowModel), Randomizer));
                }
            }

            if (Tackle == null)
            {
                Tackle = new FishingTackle(GraphicsDevice, GetTackleModel(FishingContent.HookModel), GetTackleModel(FishingContent.FloatModel));
            }

            Tackle.BaitModel = null;
            Angler = null;
        }

        /// <summary>
        /// _INIT_FISH.
        /// </summary>
        public void PlaceFish(float X1, float Z1, float X2, float Z2)
        {
            if (Spot != null)
            {
                Spot.PlaceFish(Math.Min(X1, X2), Math.Min(Z1, Z2), Math.Max(X1, X2), Math.Max(Z1, Z2));
            }
        }

        /// <summary>
        /// _GOTO_FISHING: the character of the script fishes from where it stands, or goes on fishing after a question.
        /// </summary>
        public void Start(DungeonEventCharacter Character)
        {
            if (Spot == null || Character == null)
            {
                return;
            }

            if (Angler == null || Angler.Character != Character)
            {
                Angler = new FishingAngler(Character, Spot, Randomizer);
            }

            Angler.ResetLine();
            IsActive = true;
        }

        /// <summary>
        /// _SET_FISHING_ESA: the item on the hook; any item but a bait leaves it bare.
        /// </summary>
        public void SetBait(int ItemNumber)
        {
            if (Spot == null)
            {
                return;
            }

            Spot.Bait = FishingBait.Find(ItemNumber);
            BaitItem = Dungeon.GetScriptItem(ItemNumber);
            Tackle.BaitModel = null;
            if (BaitItem != null)
            {
                Tackle.BaitModel = Host.GetItemModel(BaitItem);
            }
        }

        /// <summary>
        /// _EXIT_FISHING, or the town left behind.
        /// </summary>
        public void End()
        {
            Spot = null;
            Angler = null;
            BaitItem = null;
            IsActive = false;
            BaitMessageTicks = 0;
            CatchWindow.Close();
        }

        /// <summary>
        /// The share of the town music's volume left while a catch is shown.
        /// </summary>
        public float MusicLevel
        {
            get
            {
                if (Angler == null)
                {
                    return 1f;
                }

                return Angler.MusicLevel;
            }
        }

        /// <summary>
        /// movechara's walls: the angler stays 5 inside the rectangle.
        /// </summary>
        public Vector3 KeepInBounds(Vector3 Position)
        {
            return new Vector3(MathHelper.Clamp(Position.X, Spot.Bounds.Min.X + WallMargin, Spot.Bounds.Max.X - WallMargin), Position.Y,
                MathHelper.Clamp(Position.Z, Spot.Bounds.Min.Z + WallMargin, Spot.Bounds.Max.Z - WallMargin));
        }

        /// <summary>
        /// A tick, the angler standing at Position. PadDown holds the buttons of FishingAngler just pressed; Cross and Circle turn the pages of
        /// the catch's message and close its last one.
        /// </summary>
        public void Step(int PadDown, float StickX, bool IsWalking, Vector3 Position, ref float Facing, DungeonSounds Sounds, DungeonCollision Collision,
            FishingRecords Records)
        {
            if (CatchWindow.IsOpen)
            {
                StepCatchWindow(PadDown);
                PadDown = 0;
            }

            Angler.Character.Position = Position;
            Angler.Step(PadDown, StickX, IsWalking, ref Facing, Sounds, Collision);
            if (Angler.IsBaitLost)
            {
                BaitMessageTicks = BaitLostTicks;
            }
            else if (BaitMessageTicks > 0)
            {
                --BaitMessageTicks;
            }

            if (Angler.IsCharacterNeeded)
            {
                Angler.LandedCharacter = LoadFish(Angler.BattleFish.Kind);
            }

            if (Angler.CaughtFish != null)
            {
                RecordCatch(Angler.CaughtFish, Records);
                Angler.CaughtFish = null;
            }
        }

        /// <summary>
        /// The fish and the line under the water, drawn before its surface.
        /// </summary>
        public void DrawUnderWater(GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            if (Angler != null)
            {
                Tackle.DrawUnderWater(GraphicsDevice, gameTime, ModelEffect, View, Projection, Lighting, Angler);
            }
        }

        /// <summary>
        /// The rings on the water, then the line over it.
        /// </summary>
        public void DrawAboveWater(GameTime gameTime, AlphaTestEffect ModelEffect, BillboardSprite Billboard, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            if (Angler != null)
            {
                Angler.Ripples.Draw(GraphicsDevice, Billboard, View, Projection, RippleSheet);
                Tackle.DrawAboveWater(GraphicsDevice, gameTime, ModelEffect, View, Projection, Lighting, Angler);
            }
        }

        public void DrawWindows(CustomSpriteBatch g)
        {
            if (Angler != null && !Host.IsEventRunning())
            {
                if (Angler.IsHelpShown)
                {
                    int HelpMessage = FishingMessages.WalkHelp;
                    string BaitName = string.Empty;
                    if (Spot.Bait != FishingBait.NoBait && BaitItem != null)
                    {
                        HelpMessage = FishingMessages.WalkHelpWithBait;
                        BaitName = Host.GetItemName(BaitItem);
                    }

                    FishingMessages.DrawPlaced(g, Interface, FishingMessages.Create(ArrayHelpMessage, HelpMessage, BaitName, new int[0]), RightThird, BottomThird,
                        GaijiFont.TownHelpStyle, BrightSkyInterface.FullIntensity);
                }

                if (BaitMessageTicks > 0)
                {
                    FishingMessages.DrawPlaced(g, Interface, FishingMessages.Create(ArrayHelpMessage, FishingMessages.BaitLost, string.Empty, new int[0]), MiddleThird,
                        BottomThird, GaijiFont.TownHelpStyle, BrightSkyInterface.FullIntensity);
                }

                CatchWindow.Draw(g, Interface);
            }

            Exchange.Draw(g);
            RecordBoard.Draw(g);
        }

        private CharacterModel GetTackleModel(string ModelName)
        {
            return Host.GetEventModel(FishingContent.TacklePack, ModelName + FishingContent.TackleExtension);
        }

        private DungeonEventCharacter LoadFish(int Kind)
        {
            DungeonEventModel FishDefinition = Dungeon.GetEventModel(FishingContent.GetFishPack(Kind), FishingContent.FishConfig);
            if (FishDefinition == null)
            {
                return null;
            }

            return new DungeonEventCharacter(FishDefinition, Host.GetEventModel(FishDefinition.PackPath, FishDefinition.ModelName));
        }

        /// <summary>
        /// The end of AngleResult's first step: the points, the record and the message, told in the town's own talk file.
        /// </summary>
        private void RecordCatch(Fish CaughtFish, FishingRecords Records)
        {
            Records.AddCatch(CaughtFish.Kind, CaughtFish.Centimetres, CaughtFish.Points);
            if (FishKind.IsGarayan(CaughtFish.Kind))
            {
                Host.SetGameIntFlag(GarayanIntFlag, Math.Min(GarayanLimit, Host.GetGameIntFlag(GarayanIntFlag) + 1));
            }

            string FishName = FishingMessages.GetLine(ArrayNameMessage, FishKind.GetNameMessage(CaughtFish.Kind));
            DungeonEventMessage CatchMessage = FishingMessages.Create(Host.GetTalkMessages(), FishingMessages.Catch, FishName,
                new int[] { CaughtFish.Centimetres, CaughtFish.Points, Records.Points });
            if (CatchMessage == null)
            {
                Angler.EndCatchMessage();
                return;
            }

            CatchWindow.Open(CatchMessage);
            CatchWindow.IsAtTopLeft = true;
        }

        private void StepCatchWindow(int PadDown)
        {
            CatchWindow.Update();
            if ((PadDown & (FishingAngler.PadCast | FishingAngler.PadQuit)) == 0)
            {
                return;
            }

            if (CatchWindow.IsWaiting)
            {
                CatchWindow.NextPage();
            }
            else if (CatchWindow.IsComplete)
            {
                CatchWindow.Close();
                Angler.EndCatchMessage();
            }
        }

        private ShopGoods[] CreateGoods()
        {
            ShopGoods[] ArrayGoods = new ShopGoods[FishingExchange.ArrayPrizeItem.Length];
            for (int P = 0; P < ArrayGoods.Length; ++P)
            {
                DungeonBoxItem Prize = Dungeon.GetScriptItem(FishingExchange.ArrayPrizeItem[P]);
                if (Prize == null)
                {
                    continue;
                }

                if (Prize.Kind == DungeonBoxItem.BoxItemKinds.Weapon)
                {
                    ArrayGoods[P] = new ShopGoods(OwnedWeapon.CreateFresh(new Weapon(Prize.Path), false, Randomizer));
                }
                else if (Prize.Kind == DungeonBoxItem.BoxItemKinds.Attachment)
                {
                    ArrayGoods[P] = new ShopGoods(new Attachment(Prize.Path));
                }
                else if (Prize.Kind == DungeonBoxItem.BoxItemKinds.Item)
                {
                    ArrayGoods[P] = new ShopGoods(OwnedItem.CreateFresh(new Item(Prize.Path), Randomizer));
                }
            }

            return ArrayGoods;
        }
    }
}
