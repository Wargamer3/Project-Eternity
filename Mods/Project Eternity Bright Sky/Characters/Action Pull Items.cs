using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CPullItemManager with the dungeon's 72 pickups (DNG_PULL_ITEM_NUM), the 16 lines behind the weapon orbs (afterWire) and the little
    /// sparks a picked item leaves (CMiniEffPrimMan, 64). A pickup falls and bounces on the floor, lies there a while and fades; once it can be
    /// had and the player comes within 20 times its range, it flies to him: coins add to the party's money, items go into its bag with a
    /// message, a weapon orb gives its experience to the weapons (AddExpWeaponParam). They are drawn from the dungeon's keyetc picture.
    /// </summary>
    public class ActionPullItems
    {
        public const int ItemCount = 72;
        public const int WireCount = 16;
        public const int SparkCount = 64;

        /// <summary>
        /// The battle bank's sounds of a coin and of an orb that reach the player, the system bank's of an item that starts flying and of
        /// a weapon's level.
        /// </summary>
        public const int SoundMoney = 3;
        public const int SoundWeaponExp = 4;
        public const int SystemSoundItem = 18;
        public const int SystemSoundLevelUp = 0x1E;

        /// <summary>
        /// MsgTaskMan.Print's time and slot for an item picked up or left (the bottom centre).
        /// </summary>
        public const int GotItemMessageTime = 45;
        public const int FullBagMessageTime = 90;
        public const int MessageSlot = 8;

        public const string GotItemMessage = "You found {0}.";
        public const string FullBagMessage = "{0} inside. \n But you can't carry any more items!";

        /// <summary>
        /// dung_progtxt_gkey_get, dung_progtxt_steal, dung_progtxt_badge_get and dung_progtxt_badge_already, English row, and how long
        /// they stay.
        /// </summary>
        public const string GateKeyMessage = "You got the '{0}'.";
        public const string StolenMessage = "Stolen '{0}' from the enemy.";
        public const string BadgeMessage = "You got a Monster Transformation ({0}) Badge.";
        public const string BadgeHeldMessage = "You got a Monster Transformation ({0}) Badge,\nbut you already have it.";
        public const int KeyMessageTime = 90;
        public const int BadgeMessageTime = 60;

        /// <summary>
        /// mons_attr_tbl2: the monster families the badges are named after, by badge number.
        /// </summary>
        private static readonly string[] ArrayFamilyName = { "", "Beast", "Windup", "Aquatic", "Flora", "Magical Creature", "Darkling",
            "Reptile Family", "Spirit", "Undead", "Card" };

        private const float BoxSize = 60f;
        private const float WallBounce = -0.6f;
        private const float Gravity = 0.3f;
        private const float FallSpeedLimit = -3f;
        private const float GroundProbeAbove = 5f;
        private const float GroundProbeBelow = 20f;
        private const float GroundSnap = 1f;
        private const float GroundBounce = -0.6f;
        private const float LandSpeed = 1f;
        private const int FadeTicks = 30;
        private const float FadeStep = 128f / 30f;
        private const float GotAngleLimit = 3f * MathHelper.PiOver4;
        private const float GotAngleStep = MathHelper.Pi / 24f;
        private const float FloatAngleStep = MathHelper.Pi / 15f;
        private const float CollectAngleStep = MathHelper.Pi / 20f;
        private const float CollectSpeed = 2.5f;
        private const float CollectReach = 5f;
        private const float PullStep = 0.2f;
        private const float PullLift = 2.5f;
        private const float GetRangeScale = 20f;
        private const int GotDelay = 60;
        private const float GotBob = 30f;
        private const int FullBagDelay = 60;
        private const int FullBagWait = 300;
        private const int AnimationFrameCount = 16;

        /// <summary>
        /// The glow behind an orb or a key: tex 0x61, 1 to 0x7F, 0x1F, grown by sin of a phase that goes up by a fifteenth of a turn to pi.
        /// </summary>
        private static readonly Rectangle GlowSource = new Rectangle(0x61, 1, 0x7F - 0x61, 0x1F - 1);
        private const float GlowPhaseStep = MathHelper.Pi / 15f;

        /// <summary>
        /// CAfterWire::DrawWire: CreatSmoothPass with 4 points to a span, a line in 0x50 0x50 0xFF that brightens from the oldest end.
        /// </summary>
        private const int WireDivision = 4;
        private const int WireSmoothMinimum = 3;
        private static readonly Vector3 WireColor = new Vector3(0x50 / 128f, 0x50 / 128f, 0xFF / 128f);

        /// <summary>
        /// CMiniEffPrim: green sparks (0x80 0xB4 0x80) of effect00 (0x20, 0x40 to 0x2F, 0x4F), 1 to 3 large, sinking 0.5 a tick and gone
        /// after 16.
        /// </summary>
        private static readonly Rectangle SparkSource = new Rectangle(0x20, 0x40, 0xF, 0xF);

        /// <summary>
        /// CGiftMark::Draw: the Gift Capsule's mark of TEX_SystemEffect1, 8 across.
        /// </summary>
        private static readonly Rectangle GiftMarkSource = new Rectangle(0xE1, 0x41, 0xFC - 0xE1, 0x62 - 0x41);
        private const float GiftMarkSize = 8f;
        private static readonly Vector3 SparkColor = new Vector3(1f, 0xB4 / 128f, 1f);
        private const float SparkSpread = 10f;
        private const float SparkDrop = 3f;
        private const float FallenDistance = 100000f;
        private const float SparkFade = 0.0625f;
        private const float SparkSink = 0.5f;
        private const float SparkSizeBase = 1f;
        private const float SparkSizeRange = 2f;

        public readonly ActionPullItem[] ArrayItem;
        private readonly ActionAfterWire[] ArrayWire;
        private readonly Random PullRandom;
        private readonly Vector3[] ArraySparkPosition;
        private readonly float[] ArraySparkAlpha;
        private readonly float[] ArraySparkSize;
        private readonly Vector3[][] ArrayRingBySize;
        private readonly Vector3[] ArraySmoothPoint;
        private readonly VertexPositionTexture[] ArrayQuad;
        private readonly VertexPositionColor[] ArrayLine;
        private DungeonCollision Collision;
        private Texture2D KeyTexture;
        private Texture2D SparkTexture;
        private BasicEffect SpriteEffect;
        private BasicEffect LineEffect;
        private float GlowPhase;

        public ActionPullItems()
        {
            ArrayItem = new ActionPullItem[ItemCount];
            for (int I = 0; I < ItemCount; ++I)
            {
                ArrayItem[I] = new ActionPullItem();
            }

            ArrayWire = new ActionAfterWire[WireCount];
            for (int W = 0; W < WireCount; ++W)
            {
                ArrayWire[W] = new ActionAfterWire();
            }

            ArrayRingBySize = new Vector3[ActionAfterWire.PointCount + 1][];
            for (int S = 0; S <= ActionAfterWire.PointCount; ++S)
            {
                ArrayRingBySize[S] = new Vector3[S];
            }

            PullRandom = new Random();
            ArraySparkPosition = new Vector3[SparkCount];
            ArraySparkAlpha = new float[SparkCount];
            ArraySparkSize = new float[SparkCount];
            ArraySmoothPoint = new Vector3[ActionAfterWire.PointCount * WireDivision];
            ArrayQuad = new VertexPositionTexture[6];
            ArrayLine = new VertexPositionColor[ActionAfterWire.PointCount * WireDivision];
            Collision = null;
            KeyTexture = null;
            SparkTexture = null;
            SpriteEffect = null;
            LineEffect = null;
            GlowPhase = 0f;
        }

        /// <summary>
        /// The floor's collision, the dungeon's keyetc picture and effect00 for the sparks; every pickup is cleared (CPullItemManager::Clear).
        /// </summary>
        public void SetFloor(GraphicsDevice g, DungeonCollision FloorCollision, string KeyTexturePath, List<string> ListLoadError)
        {
            Collision = FloorCollision;
            if (KeyTexture != null)
            {
                KeyTexture.Dispose();
            }

            KeyTexture = BrightSky2Interface.LoadSheet(g, KeyTexturePath, ListLoadError);
            if (SparkTexture == null)
            {
                SparkTexture = BrightSky2Interface.LoadSheet(g, BrightSky2Content.GetTexturePath(BrightSky2Content.SystemTextureFolder, "effect00"), ListLoadError);
            }

            if (SpriteEffect == null)
            {
                SpriteEffect = new BasicEffect(g);
                SpriteEffect.TextureEnabled = true;
                SpriteEffect.VertexColorEnabled = false;
                SpriteEffect.LightingEnabled = false;
                SpriteEffect.World = Matrix.Identity;

                LineEffect = new BasicEffect(g);
                LineEffect.TextureEnabled = false;
                LineEffect.VertexColorEnabled = true;
                LineEffect.LightingEnabled = false;
                LineEffect.World = Matrix.Identity;
            }

            Clear();
        }

        public void Clear()
        {
            foreach (ActionPullItem ActiveItem in ArrayItem)
            {
                ActiveItem.State = ActionPullItem.States.Free;
                ActiveItem.WireIndex = -1;
            }

            foreach (ActionAfterWire ActiveWire in ArrayWire)
            {
                ActiveWire.SetMode(false);
            }

            for (int S = 0; S < SparkCount; ++S)
            {
                ArraySparkAlpha[S] = 0f;
            }
        }

        public int GetActiveCount()
        {
            int Count = 0;
            foreach (ActionPullItem ActiveItem in ArrayItem)
            {
                if (ActiveItem.State != ActionPullItem.States.Free)
                {
                    ++Count;
                }
            }

            return Count;
        }

        /// <summary>
        /// iRand: a whole number from 0 to under Limit.
        /// </summary>
        public int GetRandomInteger(int Limit)
        {
            return PullRandom.Next(Limit);
        }

        /// <summary>
        /// fRand: a number from 0 to Limit.
        /// </summary>
        public float GetRandom(float Limit)
        {
            return Limit * (float)PullRandom.NextDouble();
        }

        /// <summary>
        /// GetList(Start) then SetItem: the first free pickup from Start set off from Position at Velocity, a weapon orb with the first free
        /// line behind it. Null when every pickup is taken.
        /// </summary>
        public ActionPullItem SetItem(int Start, Vector3 Position, Vector3 Velocity, ActionPullItem.Kinds Kind)
        {
            ActionPullItem FreeItem = null;
            for (int I = Start; I < ItemCount; ++I)
            {
                if (ArrayItem[I].State == ActionPullItem.States.Free)
                {
                    FreeItem = ArrayItem[I];
                    break;
                }
            }

            if (FreeItem == null)
            {
                return null;
            }

            FreeItem.Set(Position, Velocity, Kind, GetRandomInteger(AnimationFrameCount));
            if (Kind == ActionPullItem.Kinds.WeaponExp)
            {
                for (int W = 0; W < WireCount; ++W)
                {
                    if (!ArrayWire[W].IsOn)
                    {
                        ArrayWire[W].SetMode(true);
                        FreeItem.WireIndex = W;
                        break;
                    }
                }
            }

            return FreeItem;
        }

        /// <summary>
        /// The coins' and the orbs' spread of _SET_DEAD_START and _SET_DEAD_OFF: 0.3 to 0.9 to each side, chosen at random, and 2 to 5 up.
        /// </summary>
        public Vector3 GetScatterVelocity()
        {
            Vector3 Velocity = new Vector3(0.3f + GetRandom(0.6f), 2f + GetRandom(3f), 0.3f + GetRandom(0.6f));
            if (GetRandomInteger(100) < 50)
            {
                Velocity.X = -Velocity.X;
            }

            if (GetRandomInteger(100) < 50)
            {
                Velocity.Z = -Velocity.Z;
            }

            return Velocity;
        }

        /// <summary>
        /// Whose each pickup is: the experience of a weapon goes to the character that won it, anything else to the nearest player until one picks it.
        /// </summary>
        public void ChooseTakers(List<ActionCharacter> ListPlayer)
        {
            foreach (ActionPullItem ActiveItem in ArrayItem)
            {
                if (ActiveItem.State == ActionPullItem.States.Free)
                {
                    continue;
                }

                bool IsPicked = ActiveItem.State == ActionPullItem.States.Collect || ActiveItem.State == ActionPullItem.States.Got;
                if (!IsPicked || !ListPlayer.Contains(ActiveItem.Taker))
                {
                    ActiveItem.Taker = GetNearestPlayer(ListPlayer, ActiveItem.Position);
                }

                foreach (ActionCharacter ActivePlayer in ListPlayer)
                {
                    if (ActiveItem.Kind == ActionPullItem.Kinds.WeaponExp && ActivePlayer.Character.Number == ActiveItem.ExpOwner)
                    {
                        ActiveItem.Taker = ActivePlayer;
                    }
                }
            }
        }

        private static ActionCharacter GetNearestPlayer(List<ActionCharacter> ListPlayer, Vector3 Position)
        {
            ActionCharacter NearestPlayer = null;
            float NearestDistance = float.MaxValue;
            foreach (ActionCharacter ActivePlayer in ListPlayer)
            {
                float Distance = Vector3.Distance(ActivePlayer.Position, Position);
                if (ActivePlayer.HP <= 0)
                {
                    // Only when nobody stands.
                    Distance += FallenDistance;
                }

                if (NearestPlayer == null || Distance < NearestDistance)
                {
                    NearestPlayer = ActivePlayer;
                    NearestDistance = Distance;
                }
            }

            return NearestPlayer;
        }

        /// <summary>
        /// CPullItem::Step of every pickup that is Player's; what is picked goes to Bag or to Player's weapons.
        /// </summary>
        public void Step(ActionCharacter Player, ActionSounds Sounds, string BattleBank, string SystemBank, PartyBag Bag, DarkCloud2ItemTable ItemTable,
            ActionMessageTasks Messages, ActionLevelUpInfo LevelUpInfo)
        {
            if (Player != null)
            {
                foreach (ActionPullItem ActiveItem in ArrayItem)
                {
                    if (ActiveItem.State != ActionPullItem.States.Free && ActiveItem.Taker == Player)
                    {
                        StepItem(ActiveItem, Player, Sounds, BattleBank, SystemBank, Bag, ItemTable, Messages, LevelUpInfo);
                    }
                }
            }
        }

        /// <summary>
        /// The sparks of the pickups (CMiniEffPrimMan::Step).
        /// </summary>
        public void StepSparks()
        {
            for (int S = 0; S < SparkCount; ++S)
            {
                if (ArraySparkAlpha[S] > 0f)
                {
                    ArraySparkAlpha[S] -= SparkFade;
                    ArraySparkPosition[S].Y -= SparkSink;
                }
            }
        }

        private void StepItem(ActionPullItem ActiveItem, ActionCharacter Player, ActionSounds Sounds, string BattleBank, string SystemBank, PartyBag Bag,
            DarkCloud2ItemTable ItemTable, ActionMessageTasks Messages, ActionLevelUpInfo LevelUpInfo)
        {
            Vector3 PlayerPosition = Player.Position;
            Vector3 CollectPosition = PlayerPosition + new Vector3(0f, Player.BodyHeight, 0f);

            if (ActiveItem.Kind == ActionPullItem.Kinds.Money || ActiveItem.Kind == ActionPullItem.Kinds.WeaponExp)
            {
                ++ActiveItem.AnimationFrame;
                if (ActiveItem.AnimationFrame >= AnimationFrameCount)
                {
                    ActiveItem.AnimationFrame = 0;
                }
            }

            if (ActiveItem.CanGet && ActiveItem.GetDelay > 0)
            {
                --ActiveItem.GetDelay;
            }

            if (ActiveItem.State == ActionPullItem.States.Fall)
            {
                StepFall(ActiveItem);
            }

            if (ActiveItem.State == ActionPullItem.States.Land)
            {
                if (ActiveItem.WaitTime > 0)
                {
                    --ActiveItem.WaitTime;
                }

                if (ActiveItem.WaitTime == 0)
                {
                    ActiveItem.WaitTime = FadeTicks;
                    ActiveItem.State = ActionPullItem.States.Fade;
                }
            }

            if (ActiveItem.State == ActionPullItem.States.Fade)
            {
                --ActiveItem.WaitTime;
                ActiveItem.Alpha -= FadeStep;
                if (ActiveItem.WaitTime <= 0)
                {
                    FreeItem(ActiveItem);
                }
            }

            if (ActiveItem.State == ActionPullItem.States.Got)
            {
                ActiveItem.Position = CollectPosition;
                --ActiveItem.GetDelay;
                if (ActiveItem.GetDelay <= 0)
                {
                    ActiveItem.State = ActionPullItem.States.Free;
                }

                if (ActiveItem.Angle < GotAngleLimit)
                {
                    ActiveItem.Angle += GotAngleStep;
                }
            }

            if (ActiveItem.State == ActionPullItem.States.Float)
            {
                if (ActiveItem.GetDelay > 0)
                {
                    --ActiveItem.GetDelay;
                    ActiveItem.Angle += FloatAngleStep;
                    if (ActiveItem.Angle >= MathHelper.Pi)
                    {
                        ActiveItem.Angle -= MathHelper.TwoPi;
                    }
                }
                else
                {
                    ActiveItem.CanGet = true;
                    ActiveItem.Angle = 0f;
                }
            }

            if (ActiveItem.State == ActionPullItem.States.Collect)
            {
                StepCollect(ActiveItem, Player, PlayerPosition, CollectPosition, Sounds, BattleBank, SystemBank, Bag, ItemTable, Messages, LevelUpInfo);
            }

            if (ActiveItem.WireIndex >= 0)
            {
                ArrayWire[ActiveItem.WireIndex].SetPosition(ActiveItem.Position);
            }

            ActiveItem.DrawPosition = GetDrawCenter(ActiveItem);
            if (ActiveItem.State != ActionPullItem.States.Free)
            {
                if (GlowPhase > MathHelper.Pi)
                {
                    GlowPhase = 0f;
                }
                else
                {
                    GlowPhase += GlowPhaseStep;
                }
            }
        }

        /// <summary>
        /// The fall: a wall on the way turns it back at 0.6 of its speed, it falls by 0.3 a tick down to 3, and once the floor is within 1
        /// under it, it can be had and bounces at 0.6 of its speed until it lies there. 300 ticks of falling and it fades.
        /// </summary>
        private void StepFall(ActionPullItem ActiveItem)
        {
            Vector3 HitPosition;
            if (GetSurfaceHit(ActiveItem.Position, ActiveItem.Velocity, out HitPosition))
            {
                ActiveItem.Position.X = HitPosition.X;
                ActiveItem.Position.Z = HitPosition.Z;
                ActiveItem.Velocity.X *= WallBounce;
                ActiveItem.Velocity.Z *= WallBounce;
            }

            ActiveItem.Position += ActiveItem.Velocity;
            if (ActiveItem.Velocity.Y > FallSpeedLimit)
            {
                ActiveItem.Velocity.Y -= Gravity;
            }

            Vector3 ProbeStart = ActiveItem.Position + new Vector3(0f, GroundProbeAbove, 0f);
            if (GetSurfaceHit(ProbeStart, new Vector3(0f, -(GroundProbeAbove + GroundProbeBelow), 0f), out HitPosition))
            {
                float GroundDistance = ActiveItem.Position.Y - HitPosition.Y;
                if (GroundDistance <= GroundSnap)
                {
                    ActiveItem.CanGet = true;
                    ActiveItem.Velocity.Y *= GroundBounce;
                    if (GroundDistance <= 0f)
                    {
                        ActiveItem.Position.Y = HitPosition.Y;
                    }

                    if (ActiveItem.Velocity.Y < LandSpeed)
                    {
                        ActiveItem.State = ActionPullItem.States.Land;
                    }
                }
            }

            --ActiveItem.FallTime;
            if (ActiveItem.FallTime <= 0)
            {
                ActiveItem.State = ActionPullItem.States.Fade;
                ActiveItem.WaitTime = FadeTicks;
            }
        }

        /// <summary>
        /// The flight to the player once picked.
        /// </summary>
        private void StepCollect(ActionPullItem ActiveItem, ActionCharacter Player, Vector3 PlayerPosition, Vector3 CollectPosition, ActionSounds Sounds,
            string BattleBank, string SystemBank, PartyBag Bag, DarkCloud2ItemTable ItemTable, ActionMessageTasks Messages, ActionLevelUpInfo LevelUpInfo)
        {
            switch (ActiveItem.Kind)
            {
                case ActionPullItem.Kinds.Money:
                case ActionPullItem.Kinds.MoneyLarge:
                    ActiveItem.Angle += CollectAngleStep;
                    ActiveItem.Position += GetDirection(ActiveItem.Position, PlayerPosition) * CollectSpeed;
                    if (ActiveItem.Angle >= MathHelper.Pi || Vector3.Distance(PlayerPosition, ActiveItem.Position) <= CollectReach)
                    {
                        Bag.AddMoney(ActiveItem.ItemNumber);
                        ActiveItem.State = ActionPullItem.States.Free;
                        PlaySound(Sounds, BattleBank, SoundMoney);
                    }

                    break;

                case ActionPullItem.Kinds.Item:
                case ActionPullItem.Kinds.Item2:
                    StepCollectItem(ActiveItem, PlayerPosition, CollectPosition, Bag, ItemTable, Messages);
                    break;

                case ActionPullItem.Kinds.Badge:
                    StepCollectBadge(ActiveItem, Bag, Messages);
                    break;

                case ActionPullItem.Kinds.GateKey:
                case ActionPullItem.Kinds.Stolen:
                    if (PullTowards(ActiveItem, CollectPosition))
                    {
                        string KeyMessage = StolenMessage;
                        if (ActiveItem.Kind == ActionPullItem.Kinds.GateKey)
                        {
                            KeyMessage = GateKeyMessage;
                        }

                        Messages.Print(string.Format(KeyMessage, ItemTable.GetName(ActiveItem.ItemNumber)), KeyMessageTime, MessageSlot, 0);
                        Bag.GetItem(ActiveItem.ItemNumber, 1, ItemTable);
                        ActiveItem.State = ActionPullItem.States.Got;
                        ActiveItem.GetDelay = GotDelay;
                        ActiveItem.BobHeight = GotBob;
                    }

                    break;

                case ActionPullItem.Kinds.WeaponExp:
                    if (PullTowards(ActiveItem, CollectPosition))
                    {
                        int LevelSlot = Player.AddWeaponExp(ActiveItem.Exp, ActiveItem.ExpOwner, ActiveItem.ItemNumber);
                        if (LevelSlot >= 0 && LevelUpInfo != null)
                        {
                            LevelUpInfo.Set(0x100, BrightSky2Interface.ScreenHeight / 2, LevelSlot);
                            PlaySound(Sounds, SystemBank, SystemSoundLevelUp);
                        }

                        PlaySound(Sounds, BattleBank, SoundWeaponExp);
                        FreeItem(ActiveItem);
                    }

                    break;
            }
        }

        /// <summary>
        /// A transformation badge: one already in the Badge Box is told and gone; a new one turns half a turn in place, leaving sparks, and is
        /// put in the box.
        /// </summary>
        private void StepCollectBadge(ActionPullItem ActiveItem, PartyBag Bag, ActionMessageTasks Messages)
        {
            string FamilyName = string.Empty;
            if (ActiveItem.ItemNumber >= 0 && ActiveItem.ItemNumber < ArrayFamilyName.Length)
            {
                FamilyName = ArrayFamilyName[ActiveItem.ItemNumber];
            }

            if (Bag.HasBadge(ActiveItem.ItemNumber))
            {
                Messages.Print(string.Format(BadgeHeldMessage, FamilyName), KeyMessageTime, MessageSlot, 0);
                FreeItem(ActiveItem);
                return;
            }

            ActiveItem.Angle += CollectAngleStep;
            if (ActiveItem.Angle >= MathHelper.Pi)
            {
                Messages.Print(string.Format(BadgeMessage, FamilyName), BadgeMessageTime, MessageSlot, 0);
                Bag.AddBadge(ActiveItem.ItemNumber);
                FreeItem(ActiveItem);
            }

            Vector3 Spark = GetDrawCenter(ActiveItem);
            Spark.X += GetRandom(SparkSpread) - SparkSpread / 2f;
            Spark.Y -= GetRandom(SparkDrop);
            Spark.Z += GetRandom(SparkSpread) - SparkSpread / 2f;
            CreateSpark(Spark);
        }

        /// <summary>
        /// An item comes to the player until it is within 5 of his chest, leaving sparks, and is his after half a turn: into the bag with
        /// "You found", or, when the party holds all of it it can, left lying with "But you can't carry any more items!".
        /// </summary>
        private void StepCollectItem(ActionPullItem ActiveItem, Vector3 PlayerPosition, Vector3 CollectPosition, PartyBag Bag, DarkCloud2ItemTable ItemTable,
            ActionMessageTasks Messages)
        {
            if (Vector3.Distance(CollectPosition, ActiveItem.Position) > CollectReach)
            {
                ActiveItem.Angle += CollectAngleStep;
                ActiveItem.Position += GetDirection(ActiveItem.Position, PlayerPosition) * CollectSpeed;
            }

            Vector3 Spark = GetDrawCenter(ActiveItem);
            Spark.X += GetRandom(SparkSpread) - SparkSpread / 2f;
            Spark.Y -= GetRandom(SparkDrop);
            Spark.Z += GetRandom(SparkSpread) - SparkSpread / 2f;
            CreateSpark(Spark);

            if (ActiveItem.Angle < MathHelper.Pi)
            {
                return;
            }

            ActiveItem.Angle = 0f;
            string Name = ItemTable.GetName(ActiveItem.ItemNumber);
            if (Bag.GetRoom(ActiveItem.ItemNumber, 1, ItemTable) < 1)
            {
                Messages.Print(string.Format(FullBagMessage, Name), FullBagMessageTime, MessageSlot, 0);
                ActiveItem.State = ActionPullItem.States.Land;
                ActiveItem.CanGet = true;
                ActiveItem.GetDelay = FullBagDelay;
                ActiveItem.WaitTime = FullBagWait;
            }
            else
            {
                Messages.Print(string.Format(GotItemMessage, Name), GotItemMessageTime, MessageSlot, 0);
                Bag.GetItem(ActiveItem.ItemNumber, 1, ItemTable);
                ActiveItem.State = ActionPullItem.States.Free;
            }
        }

        /// <summary>
        /// A key's, a stolen item's or an orb's pull: faster each tick by its acceleration and 0.2, lifted by 2.5. True once it is within
        /// 5 and its speed of the chest.
        /// </summary>
        private static bool PullTowards(ActionPullItem ActiveItem, Vector3 CollectPosition)
        {
            if (Vector3.Distance(CollectPosition, ActiveItem.Position) <= CollectReach + ActiveItem.PullSpeed)
            {
                return true;
            }

            ActiveItem.PullSpeed += ActiveItem.PullAcceleration + PullStep;
            Vector3 Pull = GetDirection(ActiveItem.Position, CollectPosition) * ActiveItem.PullSpeed;
            Pull.Y += PullLift;
            ActiveItem.Position += Pull;
            return false;
        }

        /// <summary>
        /// CPullItem::IsGet for every pickup: a key or a stolen item flies as soon as it can be had; anything else once the player is within
        /// 20 times its range (an item or a badge with a sound).
        /// </summary>
        public void CheckGet(ActionCharacter Player, ActionSounds Sounds, string SystemBank)
        {
            foreach (ActionPullItem ActiveItem in ArrayItem)
            {
                if (ActiveItem.State == ActionPullItem.States.Free || !ActiveItem.CanGet || ActiveItem.GetDelay > 0)
                {
                    continue;
                }

                if (ActiveItem.Kind == ActionPullItem.Kinds.GateKey || ActiveItem.Kind == ActionPullItem.Kinds.Stolen)
                {
                    ActiveItem.CanGet = false;
                    ActiveItem.State = ActionPullItem.States.Collect;
                    continue;
                }

                if (Vector3.Distance(Player.Position, ActiveItem.Position) < GetRangeScale * ActiveItem.GetRange)
                {
                    ActiveItem.Taker = Player;
                    ActiveItem.State = ActionPullItem.States.Collect;
                    ActiveItem.CanGet = false;
                    if (ActiveItem.Kind == ActionPullItem.Kinds.Item || ActiveItem.Kind == ActionPullItem.Kinds.Badge)
                    {
                        PlaySound(Sounds, SystemBank, SystemSoundItem);
                    }
                }
            }
        }

        private void FreeItem(ActionPullItem ActiveItem)
        {
            ActiveItem.State = ActionPullItem.States.Free;
            if (ActiveItem.WireIndex >= 0)
            {
                ArrayWire[ActiveItem.WireIndex].SetMode(false);
                ActiveItem.WireIndex = -1;
            }
        }

        private void CreateSpark(Vector3 Position)
        {
            for (int S = 0; S < SparkCount; ++S)
            {
                if (ArraySparkAlpha[S] <= 0f)
                {
                    ArraySparkPosition[S] = Position;
                    ArraySparkAlpha[S] = 1f;
                    ArraySparkSize[S] = SparkSizeBase + GetRandom(SparkSizeRange);
                    return;
                }
            }
        }

        private bool GetSurfaceHit(Vector3 Start, Vector3 Movement, out Vector3 HitPosition)
        {
            HitPosition = Start;
            if (Collision == null || Movement.LengthSquared() <= 0f)
            {
                return false;
            }

            int PieceNumber;
            Vector3 HitNormal;
            return Collision.GetSurfaceHit(Start, Movement, ActionCharacter.ShotCollisionMode, out HitPosition, out PieceNumber, out HitNormal);
        }

        private static Vector3 GetDirection(Vector3 From, Vector3 To)
        {
            Vector3 Direction = To - From;
            if (Direction.LengthSquared() > 0f)
            {
                Direction.Normalize();
            }

            return Direction;
        }

        /// <summary>
        /// CPullItem::Draw's centre: half its height up, bobbing by the sine of its angle.
        /// </summary>
        private static Vector3 GetDrawCenter(ActionPullItem ActiveItem)
        {
            return ActiveItem.Position + new Vector3(0f, ActiveItem.Height / 2f + ActiveItem.BobHeight * (float)Math.Sin(ActiveItem.Angle), 0f);
        }

        private static void PlaySound(ActionSounds Sounds, string Bank, int SoundNumber)
        {
            if (Sounds != null && !string.IsNullOrEmpty(Bank))
            {
                Sounds.Play(Bank, SoundNumber);
            }
        }

        /// <summary>
        /// The pickups (CPullItem::Draw: a glowing one's added halo, then its picture blended normally at its alpha, each a sprite of its
        /// world size facing the camera, tested against the depth without writing it), the orbs' lines (CAfterWire::DrawWire) and the sparks
        /// (CMiniEffPrimMan::Draw, added).
        /// </summary>
        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection)
        {
            if (SpriteEffect == null)
            {
                return;
            }

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            g.DepthStencilState = DepthStencilState.DepthRead;
            g.RasterizerState = RasterizerState.CullNone;
            SpriteEffect.View = View;
            SpriteEffect.Projection = Projection;
            Matrix CameraWorld = Matrix.Invert(View);

            if (KeyTexture != null)
            {
                float GlowGrowth = (float)Math.Sin(GlowPhase);
                foreach (ActionPullItem ActiveItem in ArrayItem)
                {
                    if (ActiveItem.State == ActionPullItem.States.Free)
                    {
                        continue;
                    }

                    float ItemAlpha = Math.Max(0f, ActiveItem.Alpha / 128f);
                    if (ActiveItem.IsGlowing)
                    {
                        g.BlendState = BlendState.Additive;
                        DrawSprite(g, KeyTexture, CameraWorld, ActiveItem.DrawPosition, ActiveItem.Width + ActiveItem.Width * GlowGrowth,
                            ActiveItem.Height + ActiveItem.Height * GlowGrowth, GlowSource, Vector3.One, ItemAlpha);
                    }

                    int ColumnU = ActiveItem.TextureU + ActiveItem.AnimationFrame / 4 * 16;
                    Rectangle Source = new Rectangle(ColumnU, ActiveItem.TextureV, ActiveItem.TextureWidth, ActiveItem.TextureHeight);
                    g.BlendState = BlendState.AlphaBlend;
                    DrawSprite(g, KeyTexture, CameraWorld, ActiveItem.DrawPosition, ActiveItem.Width, ActiveItem.Height, Source, Vector3.One, ItemAlpha);
                }
            }

            DrawWires(g, View, Projection);

            if (SparkTexture != null)
            {
                g.BlendState = BlendState.Additive;
                for (int S = 0; S < SparkCount; ++S)
                {
                    if (ArraySparkAlpha[S] > 0f)
                    {
                        DrawSprite(g, SparkTexture, CameraWorld, ArraySparkPosition[S], ArraySparkSize[S], ArraySparkSize[S], SparkSource, SparkColor,
                            ArraySparkAlpha[S]);
                    }
                }
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
        }

        /// <summary>
        /// CGiftMark::Draw: each mark a sprite of the system effect picture facing the camera, tested against the depth without writing it.
        /// </summary>
        public void DrawGiftMarks(GraphicsDevice g, Matrix View, Matrix Projection, List<Vector3> ListPosition)
        {
            if (SpriteEffect == null || SparkTexture == null || ListPosition.Count == 0)
            {
                return;
            }

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            g.DepthStencilState = DepthStencilState.DepthRead;
            g.RasterizerState = RasterizerState.CullNone;
            g.BlendState = BlendState.AlphaBlend;
            SpriteEffect.View = View;
            SpriteEffect.Projection = Projection;
            Matrix CameraWorld = Matrix.Invert(View);
            foreach (Vector3 MarkPosition in ListPosition)
            {
                DrawSprite(g, SparkTexture, CameraWorld, MarkPosition, GiftMarkSize, GiftMarkSize, GiftMarkSource, Vector3.One, 1f);
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
        }

        /// <summary>
        /// A sprite of Width by Height facing the camera. The sheets are premultiplied, so the colour is scaled by the alpha too: normal blending
        /// then covers by it and adding adds it.
        /// </summary>
        private void DrawSprite(GraphicsDevice g, Texture2D Sheet, Matrix CameraWorld, Vector3 Center, float Width, float Height, Rectangle Source,
            Vector3 Tint, float Alpha)
        {
            Vector3 Right = CameraWorld.Right * (Width / 2f);
            Vector3 Up = CameraWorld.Up * (Height / 2f);
            float Left = Source.Left / (float)Sheet.Width;
            float RightU = Source.Right / (float)Sheet.Width;
            float Top = Source.Top / (float)Sheet.Height;
            float Bottom = Source.Bottom / (float)Sheet.Height;

            ArrayQuad[0] = new VertexPositionTexture(Center - Right + Up, new Vector2(Left, Top));
            ArrayQuad[1] = new VertexPositionTexture(Center + Right + Up, new Vector2(RightU, Top));
            ArrayQuad[2] = new VertexPositionTexture(Center - Right - Up, new Vector2(Left, Bottom));
            ArrayQuad[3] = ArrayQuad[2];
            ArrayQuad[4] = ArrayQuad[1];
            ArrayQuad[5] = new VertexPositionTexture(Center + Right - Up, new Vector2(RightU, Bottom));

            SpriteEffect.Texture = Sheet;
            SpriteEffect.DiffuseColor = Tint * Alpha;
            SpriteEffect.Alpha = Alpha;
            SpriteEffect.CurrentTechnique.Passes[0].Apply();
            g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayQuad, 0, 2);
        }

        /// <summary>
        /// CAfterWire::DrawWire: once a line has 3 places, a smooth strip through them, added, its alpha rising from 0 at the oldest end.
        /// </summary>
        private void DrawWires(GraphicsDevice g, Matrix View, Matrix Projection)
        {
            LineEffect.View = View;
            LineEffect.Projection = Projection;
            LineEffect.DiffuseColor = WireColor;
            g.BlendState = BlendState.Additive;

            foreach (ActionAfterWire ActiveWire in ArrayWire)
            {
                if (!ActiveWire.IsOn || ActiveWire.ShownCount < WireSmoothMinimum)
                {
                    continue;
                }

                Vector3[] ArrayRing = ArrayRingBySize[ActiveWire.ShownCount];
                ActiveWire.GetOrderedPoints(ArrayRing);
                int SmoothCount = ActionGunShots.CreateSmoothPath(ArrayRing, 0, WireDivision, ArraySmoothPoint);
                if (SmoothCount < 2)
                {
                    continue;
                }

                float LineAlpha = 0f;
                for (int P = 0; P < SmoothCount; ++P)
                {
                    ArrayLine[P] = new VertexPositionColor(ArraySmoothPoint[P], new Color(1f, 1f, 1f, Math.Min(1f, LineAlpha)));
                    LineAlpha += 1f / SmoothCount;
                }

                LineEffect.CurrentTechnique.Passes[0].Apply();
                g.DrawUserPrimitives(PrimitiveType.LineStrip, ArrayLine, 0, SmoothCount - 1);
            }
        }

        public void Unload()
        {
            Clear();
            if (KeyTexture != null)
            {
                KeyTexture.Dispose();
                KeyTexture = null;
            }

            if (SparkTexture != null)
            {
                SparkTexture.Dispose();
                SparkTexture = null;
            }
        }
    }
}
