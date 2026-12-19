using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Attacks;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Characters;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.AnimationScreen;
using ProjectEternity.GameScreens.BattleMapScreen;
using static ProjectEternity.GameScreens.BattleMapScreen.BattleMap;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class AnimationScreen : AnimationClass
    {
        public enum BattleAnimationTypes { RightAttackLeft, RightConteredByLeft, LeftAttackRight, LeftConteredByRight }
        public class AnimationUnitStats
        {
            public int RightUnitHP;
            public int RightUnitHPMax;
            public int LeftUnitHP;
            public int LeftUnitHPMax;

            public int RightUnitEN;
            public int RightUnitENMax;
            public int LeftUnitEN;
            public int LeftUnitENMax;

            public AnimationUnitStats(Squad ActiveSquad, Squad EnemySquad, bool IsActiveSquadOnRight)
            {
                if (IsActiveSquadOnRight)
                {
                    RightUnitHP = ActiveSquad.CurrentLeader.HP;
                    RightUnitHPMax = ActiveSquad.CurrentLeader.MaxHP;
                    LeftUnitHP = EnemySquad.CurrentLeader.HP;
                    LeftUnitHPMax = EnemySquad.CurrentLeader.MaxHP;

                    RightUnitEN = ActiveSquad.CurrentLeader.EN;
                    RightUnitENMax = ActiveSquad.CurrentLeader.MaxEN;
                    LeftUnitEN = EnemySquad.CurrentLeader.EN;
                    LeftUnitENMax = EnemySquad.CurrentLeader.MaxEN;
                }
                else
                {
                    RightUnitHP = EnemySquad.CurrentLeader.HP;
                    RightUnitHPMax = EnemySquad.CurrentLeader.MaxHP;
                    LeftUnitHP = ActiveSquad.CurrentLeader.HP;
                    LeftUnitHPMax = ActiveSquad.CurrentLeader.MaxHP;

                    RightUnitEN = EnemySquad.CurrentLeader.EN;
                    RightUnitENMax = EnemySquad.CurrentLeader.MaxEN;
                    LeftUnitEN = ActiveSquad.CurrentLeader.EN;
                    LeftUnitENMax = ActiveSquad.CurrentLeader.MaxEN;
                }
            }
        }

        public enum QuoteTypes { BattleStart, Dodge, Damaged, Destroyed, SupportAttack, SupportDefend };

        private DeathmatchMap Map;
        private AnimationUnitStats UnitStats;
        public Squad AttackingSquad;
        public Squad EnemySquad;
        private Squad RightSquad;
        private Squad LeftSquad;
        private Attack ActiveAttack;
        public BattleMap.SquadBattleResult BattleResult;
        private string ExtraText;
        public bool IsLeftAttacking;

        private Random Random;
        private SpriteFont fntFinlanderFont;
        private Texture2D sprBarExtraLargeBackground;
        private Texture2D sprBarExtraLargeEN;
        private Texture2D sprBarExtraLargeHP;
        private Texture2D sprInfinity;
        private bool IsLoaded;
        private QuotePlayback PlayingQuote;
        private Dictionary<string, Timeline> DicQuoteTimelineByType;

        public AnimationScreen(string AnimationPath, DeathmatchMap Map, Squad AttackingSquad, Squad EnemySquad, Attack ActiveAttack,
            BattleMap.SquadBattleResult BattleResult, AnimationUnitStats UnitStats, AnimationBackground ActiveAnimationBackground, AnimationBackground ActiveAnimationForeground, string ExtraText, bool IsLeftAttacking)
            : base(AnimationPath)
        {
            RequireFocus = false;
            RequireDrawFocus = false;
            IsOnTop = false;
            Random = new Random();
            IsLoaded = false;

            this.Map = Map;
            this.AttackingSquad = AttackingSquad;
            this.EnemySquad = EnemySquad;
            this.ActiveAttack = ActiveAttack;
            this.BattleResult = BattleResult;
            this.UnitStats = UnitStats;
            this.ActiveAnimationBackground = ActiveAnimationBackground;
            this.ActiveAnimationForeground = ActiveAnimationForeground;
            this.ExtraText = ExtraText;
            this.IsLeftAttacking = IsLeftAttacking;

            RightSquad = AttackingSquad;
            LeftSquad = EnemySquad;

            if (IsLeftAttacking)
            {
                RightSquad = EnemySquad;
                LeftSquad = AttackingSquad;
            }
        }

        public CharacterQuote GetQuote(QuoteTypes QuoteType, Character ActivePilot, Character EnemyPilot, bool UseRandomIndex, ref int QuoteIndex)
        {
            Character.QuoteSet PilotQuotes = ActivePilot.ArrayBaseQuoteSet[Convert.ToInt32(QuoteType)];
            if (ActivePilot.ListQuoteSetVersusName.Contains(EnemyPilot.Name))
            {
                int VersusWeight = Convert.ToInt32(Math.Floor(PilotQuotes.ListQuoteVersus.Count * 2.5f));
                int RandomQuoteIndex = Random.Next(PilotQuotes.ListQuote.Count + VersusWeight);
                if (RandomQuoteIndex >= PilotQuotes.ListQuote.Count && PilotQuotes.ListQuoteVersus.Count > 0)
                {
                    return SelectQuote(PilotQuotes.ListQuoteVersus, UseRandomIndex, ref QuoteIndex);
                }
            }

            return SelectQuote(PilotQuotes.ListQuote, UseRandomIndex, ref QuoteIndex);
        }

        public CharacterQuote GetAttackQuote(string AttackQuoteSetName, Character ActivePilot, Character EnemyPilot, bool UseRandomIndex, ref int QuoteIndex)
        {
            if (!ActivePilot.DicAttackQuoteSet.TryGetValue(AttackQuoteSetName, out Character.QuoteSet AttackQuotes))
            {
                return null;
            }

            if (ActivePilot.ListQuoteSetVersusName.Contains(EnemyPilot.Name))
            {
                return SelectQuote(AttackQuotes.ListQuoteVersus, UseRandomIndex, ref QuoteIndex);
            }

            return SelectQuote(AttackQuotes.ListQuote, UseRandomIndex, ref QuoteIndex);
        }

        private CharacterQuote SelectQuote(List<CharacterQuote> ListAvailableQuote, bool UseRandomIndex, ref int QuoteIndex)
        {
            if (ListAvailableQuote.Count == 0)
            {
                return null;
            }

            if (UseRandomIndex)
            {
                QuoteIndex = Random.Next(ListAvailableQuote.Count);
            }
            else if (QuoteIndex >= ListAvailableQuote.Count)
            {
                QuoteIndex = 0;
            }

            return ListAvailableQuote[QuoteIndex];
        }

        public override void Load()
        {
            if (IsLoaded)
                return;

            IsLoaded = true;

            fntFinlanderFont = Content.Load<SpriteFont>("Fonts/Finlander Font");
            sprBarExtraLargeBackground = Content.Load<Texture2D>("Deathmatch/Battle Menu/Bars/Extra Long Bar");
            sprBarExtraLargeEN = Content.Load<Texture2D>("Deathmatch/Battle Menu/Bars/Extra Long Energy");
            sprBarExtraLargeHP = Content.Load<Texture2D>("Deathmatch/Battle Menu/Bars/Extra Long Health");
            sprInfinity = Content.Load<Texture2D>("Deathmatch/Battle Menu/Infinity");

            foreach (KeyValuePair<string, Timeline> Timeline in LoadTimelines(typeof(CoreTimeline)))
            {
                if (Timeline.Value is AnimationOriginTimeline)
                    continue;

                DicTimeline.Add(Timeline.Key, Timeline.Value);
            }

            foreach (KeyValuePair<string, Timeline> Timeline in LoadTimelines("Deathmatch Map", this, Content))
            {
                DicTimeline.Add(Timeline.Key, Timeline.Value);
            }

            DicTimeline["Damage"] = new DeathmatchDamageTimeline(this, Content);
            DicQuoteTimelineByType = LoadAllTimelines();

            base.Load();

            InitRessources();

            LoadPilotQuotes(AttackingSquad.CurrentLeader.Pilot, EnemySquad.CurrentLeader.Pilot);
            for (int L = ListAnimationLayer.Count - 1; L >= 0; L--)
            {
                InitMarkers(ListAnimationLayer[L], AttackingSquad, EnemySquad);
                ListAnimationLayer[L].renderTarget = new RenderTarget2D(GraphicsDevice, ScreenWidth, ScreenHeight);
            }
        }

        private void LoadPilotQuotes(Character AttackingPilot, Character DefendingPilot)
        {
            foreach (QuoteSetTimeline.QuoteSetKeyFrame ActiveKeyFrame in ((QuoteSetTimeline)ListAnimationLayer.EngineLayer.DicTimelineEvent[0][1]).DicAnimationKeyFrame.Values)
            {
                Quote ActiveQuote = ActiveKeyFrame.QuoteSet;
                ActiveQuote.SelectedQuoteSet = Random.Next(ActiveQuote.ListQuoteSet.Count);
                QuoteSet ActiveQuoteSet = ActiveQuote.ActiveQuoteSet;
                Character SpeakingPilot = AttackingPilot;
                Character OpposingPilot = DefendingPilot;
                if (ActiveQuote.Target == Quote.Targets.Defender)
                {
                    SpeakingPilot = DefendingPilot;
                    OpposingPilot = AttackingPilot;
                }

                bool UseRandomIndex = !ActiveQuoteSet.QuoteSetUseLast && ActiveQuoteSet.QuoteSetChoice == QuoteSet.QuoteSetChoices.Random;
                int QuoteIndex = 0;
                if (ActiveQuoteSet.QuoteSetChoice == QuoteSet.QuoteSetChoices.Fixed)
                {
                    QuoteIndex = ActiveQuoteSet.QuoteSetChoiceValue;
                }

                CharacterQuote SelectedQuote = null;
                switch (ActiveQuoteSet.QuoteStyle)
                {
                    case QuoteSet.QuoteStyles.Reaction:
                        QuoteTypes Reaction = QuoteTypes.Damaged;
                        if (BattleResult.ArrayResult[0].AttackMissed)
                        {
                            Reaction = QuoteTypes.Dodge;
                        }

                        SelectedQuote = GetQuote(Reaction, SpeakingPilot, OpposingPilot, UseRandomIndex, ref QuoteIndex);
                        break;

                    case QuoteSet.QuoteStyles.QuoteSet:
                        SelectedQuote = GetAttackQuote(ActiveQuoteSet.QuoteSetName, SpeakingPilot, OpposingPilot, UseRandomIndex, ref QuoteIndex);
                        break;

                    case QuoteSet.QuoteStyles.Custom:
                        SelectedQuote = new CharacterQuote(ActiveQuoteSet.CustomText);
                        break;

                    case QuoteSet.QuoteStyles.BattleStart:
                        SelectedQuote = GetQuote(QuoteTypes.BattleStart, SpeakingPilot, OpposingPilot, UseRandomIndex, ref QuoteIndex);
                        break;
                }

                if (SelectedQuote != null)
                {
                    ActiveQuote.SelectedCharacterQuote = SelectedQuote;
                    ActiveQuote.ActiveText = TextHelper.FitToWidth(fntFinlanderFont, SelectedQuote.Text, 500);
                    if (ActiveQuoteSet.QuoteStyle != QuoteSet.QuoteStyles.Custom)
                    {
                        ActiveQuote.ActiveCharacterName = SpeakingPilot.Name;
                    }
                }
            }
        }

        public override void ShowQuote(Quote ActiveQuote)
        {
            base.ShowQuote(ActiveQuote);
            if (PlayingQuote != null)
            {
                PlayingQuote.Unload();
                PlayingQuote = null;
            }

            CharacterQuote SelectedQuote = ActiveQuote.SelectedCharacterQuote;
            if (SelectedQuote != null)
            {
                string PortraitPath = SelectedQuote.PortraitPath;
                if (string.IsNullOrEmpty(PortraitPath))
                {
                    PortraitPath = ActiveQuote.PortraitPath;
                }

                PlayingQuote = new QuotePlayback(Content, PortraitPath, SelectedQuote.AnimationPath, DicQuoteTimelineByType);
                PlayingQuote.PlayVoice(SelectedQuote.VoicePath);
            }
        }

        private void InitMarkers(AnimationLayer ActiveLayer, Squad AttackingSquad, Squad EnemySquad)
        {
            Unit ActiveUnit = AttackingSquad.CurrentLeader;
            Unit EnemyUnit = EnemySquad.CurrentLeader;

            foreach (List<Timeline> ListActiveEvent in ActiveLayer.DicTimelineEvent.Values)
            {
                foreach (Timeline ActiveTimeline in ListActiveEvent)
                {
                    MarkerTimeline ActiveMarkerEvent = ActiveTimeline as MarkerTimeline;
                    if (ActiveMarkerEvent == null)
                        continue;

                    string AnimationPath;

                    switch (ActiveMarkerEvent.MarkerType)
                    {
                        case "Support Stand":
                        case "Support Standing":
                        case "Enemy Standing":
                        case "Enemy Stand":
                        case "Enemy Default":
                            ActiveMarkerEvent.AnimationMarker = new AnimationClass(EnemyUnit.Animations.Default.AnimationName);

                            ActiveMarkerEvent.AnimationMarker.DicTimeline = DicTimeline;
                            ActiveMarkerEvent.AnimationMarker.Load();

                            for (int L = ActiveMarkerEvent.AnimationMarker.ListAnimationLayer.Count - 1; L >= 0; --L)
                            {
                                InitMarkers(ActiveMarkerEvent.AnimationMarker.ListAnimationLayer[L], EnemySquad, AttackingSquad);
                            }
                            break;

                        case "Enemy Wingman A Standing":
                        case "Enemy Wingman 1 Standing":
                            if (EnemySquad.UnitsAliveInSquad > 1)
                            {
                                ActiveMarkerEvent.AnimationMarker = new AnimationClass(EnemySquad[1].Animations.Default.AnimationName);

                                ActiveMarkerEvent.AnimationMarker.DicTimeline = DicTimeline;
                                ActiveMarkerEvent.AnimationMarker.Load();

                                for (int L = ActiveMarkerEvent.AnimationMarker.ListAnimationLayer.Count - 1; L >= 0; --L)
                                {
                                    InitMarkers(ActiveMarkerEvent.AnimationMarker.ListAnimationLayer[L], EnemySquad, AttackingSquad);
                                }
                            }
                            break;

                        case "Enemy Wingman B Standing":
                        case "Enemy Wingman 2 Standing":
                            if (EnemySquad.UnitsAliveInSquad > 2)
                            {
                                ActiveMarkerEvent.AnimationMarker = new AnimationClass(EnemySquad[2].Animations.Default.AnimationName);

                                ActiveMarkerEvent.AnimationMarker.DicTimeline = DicTimeline;
                                ActiveMarkerEvent.AnimationMarker.Load();

                                for (int L = ActiveMarkerEvent.AnimationMarker.ListAnimationLayer.Count - 1; L >= 0; --L)
                                {
                                    InitMarkers(ActiveMarkerEvent.AnimationMarker.ListAnimationLayer[L], EnemySquad, AttackingSquad);
                                }
                            }
                            break;

                        case "Enemy Hit":
                            if (BattleResult.ArrayResult[0].AttackMissed)
                            {
                                AnimationPath = EnemyUnit.Animations.Default.AnimationName;
                            }
                            else
                            {
                                AnimationPath = EnemyUnit.Animations.Hit.AnimationName;
                            }
                            if (File.Exists("Content/Animations/" + AnimationPath + ".pea"))
                            {
                                ActiveMarkerEvent.AnimationMarker = new AnimationClass(AnimationPath);
                            }
                            else
                            {
                                ActiveMarkerEvent.AnimationMarker = new AnimationClass(EnemyUnit.Animations.Default.AnimationName);
                            }

                            ActiveMarkerEvent.AnimationMarker.DicTimeline = DicTimeline;
                            ActiveMarkerEvent.AnimationMarker.Load();

                            for (int L = ActiveMarkerEvent.AnimationMarker.ListAnimationLayer.Count - 1; L >= 0; --L)
                            {
                                InitMarkers(ActiveMarkerEvent.AnimationMarker.ListAnimationLayer[L], EnemySquad, AttackingSquad);
                            }
                            break;

                        case "Player Stand":
                        case "Player Standing":
                        case "Player Default":
                            ActiveMarkerEvent.AnimationMarker = new AnimationClass(ActiveUnit.Animations.Default.AnimationName);

                            ActiveMarkerEvent.AnimationMarker.DicTimeline = DicTimeline;
                            ActiveMarkerEvent.AnimationMarker.Load();

                            for (int L = ActiveMarkerEvent.AnimationMarker.ListAnimationLayer.Count - 1; L >= 0; --L)
                            {
                                InitMarkers(ActiveMarkerEvent.AnimationMarker.ListAnimationLayer[L], AttackingSquad, EnemySquad);
                            }
                            break;

                        default:
                            AnimationPath = EnemyUnit.Animations.Default.AnimationName;
                            if (ActiveMarkerEvent.MarkerType.StartsWith("Player "))
                            {
                                AnimationPath = ActiveMarkerEvent.MarkerType.Split(new string[] { "Player " }, StringSplitOptions.RemoveEmptyEntries)[0];
                            }
                            ActiveMarkerEvent.AnimationMarker = new AnimationClass(AnimationPath);

                            ActiveMarkerEvent.AnimationMarker.DicTimeline = DicTimeline;
                            ActiveMarkerEvent.AnimationMarker.Load();

                            for (int L = ActiveMarkerEvent.AnimationMarker.ListAnimationLayer.Count - 1; L >= 0; --L)
                            {
                                InitMarkers(ActiveMarkerEvent.AnimationMarker.ListAnimationLayer[L], AttackingSquad, EnemySquad);
                            }
                            break;
                    }
                }
            }
        }

        public override void Update(GameTime gameTime)
        {
            if (PlayingQuote != null)
            {
                PlayingQuote.Update(gameTime);
            }

            base.Update(gameTime);

            if (ActiveKeyFrame >= LoopEnd)
            {
                RemoveScreen(this);
            }

            if (KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.Escape))
            {
                RemoveScreen(this);
            }
        }

        public override void Unload()
        {
            if (PlayingQuote != null)
            {
                PlayingQuote.Unload();
                PlayingQuote = null;
            }

            base.Unload();
        }

        public void DamageEnemyUnit(int Damage)
        {
            if (IsLeftAttacking)
            {
                UnitStats.RightUnitHP -= Damage;
            }
            else
            {
                UnitStats.LeftUnitHP -= Damage;
            }
        }

        public void ConsumeEN(int EN)
        {
            if (IsLeftAttacking)
            {
                UnitStats.RightUnitHP -= EN;
            }
            else
            {
                UnitStats.LeftUnitHP -= EN;
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            GraphicsDevice.Clear(Color.Black);

            base.BeginDraw(g);

            g.End();

            for (int L = 0; L < ListAnimationLayer.BasicLayerCount; L++)
            {
                if (ListAnimationLayer[L].renderTarget.Width != ScreenWidth ||
                    ListAnimationLayer[L].renderTarget.Height != ScreenHeight)
                {
                    ListAnimationLayer[L].renderTarget = new RenderTarget2D(
                        GraphicsDevice,
                        ScreenWidth,
                        ScreenHeight);
                }

                for (int M = 0; M < ListAnimationLayer[L].ListActiveMarker.Count; M++)
                {
                    AnimationClass ActiveMarkerAnimation = ListAnimationLayer[L].ListActiveMarker[M].AnimationMarker;

                    for (int i = 0; i < ActiveMarkerAnimation.ListAnimationLayer.Count; i++)
                    {
                        if (ActiveMarkerAnimation.ListAnimationLayer[i].renderTarget == null ||
                            ActiveMarkerAnimation.ListAnimationLayer[i].renderTarget.Width != ScreenWidth ||
                            ActiveMarkerAnimation.ListAnimationLayer[i].renderTarget.Height != ScreenHeight)
                        {
                            ActiveMarkerAnimation.ListAnimationLayer[i].renderTarget = new RenderTarget2D(
                                GraphicsDevice,
                                ScreenWidth,
                                ScreenHeight);
                        }
                    }
                }

                for (int M = 0; M < ListAnimationLayer[L].ListActiveMarker.Count; M++)
                {
                    AnimationClass ActiveMarkerAnimation = ListAnimationLayer[L].ListActiveMarker[M].AnimationMarker;

                    for (int i = 0; i < ActiveMarkerAnimation.ListAnimationLayer.BasicLayerCount; i++)
                    {
                        GraphicsDevice.SetRenderTarget(ActiveMarkerAnimation.ListAnimationLayer[i].renderTarget);
                        GraphicsDevice.Clear(Color.Transparent);
                        //Draw submarkers.
                        DrawLayer(g, ActiveMarkerAnimation.ListAnimationLayer[i], true, false, null, true);
                    }
                }

                GraphicsDevice.SetRenderTarget(ListAnimationLayer[L].renderTarget);
                GraphicsDevice.Clear(Color.Transparent);

                DrawLayer(g, ListAnimationLayer[L], false, true, null, true);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (ActiveAnimationBackground != null)
            {
                g.End();
                ActiveAnimationBackground.Draw(g, Constants.Width, Constants.Height);
                g.Begin();
            }

            for (int A = 0; A < ListAnimationLayer.BasicLayerCount; A++)
            {
                if (ListAnimationLayer[A].ListPolygonCutter.Count > 0)
                {
                    PolygonEffect.Texture = ListAnimationLayer[A].renderTarget;
                    PolygonEffect.CurrentTechnique.Passes[0].Apply();

                    GraphicsDevice.RasterizerState = RasterizerState.CullNone;

                    for (int P = 0; P < ListAnimationLayer[A].ListPolygonCutter.Count; P++)
                        ListAnimationLayer[A].ListPolygonCutter[P].Draw(g, false);
                }
                else
                {
                    if (IsLeftAttacking)
                    {
                        g.Draw(ListAnimationLayer[A].renderTarget, new Rectangle(Constants.Width / 2, Constants.Height / 2, Constants.Width, Constants.Height), null, Color.White, 0, new Vector2(ScreenWidth / 2, ScreenHeight / 2), SpriteEffects.FlipHorizontally, 0);
                    }
                    else
                    {
                        g.Draw(ListAnimationLayer[A].renderTarget, new Rectangle(0, 0, Constants.Width, Constants.Height), null, Color.White);
                    }
                }

                if (A == 0 && ActiveAnimationForeground != null)
                {
                    if (ActiveAnimationForeground != null)
                    {
                        g.End();
                        ActiveAnimationForeground.Draw(g, Constants.Width, Constants.Height);
                        g.Begin();
                    }
                }
            }
        }

        public void DrawUI(CustomSpriteBatch g)
        {
            g.End();
            g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);

            DrawBox(g, new Vector2(0, 0), ScreenWidth / 2, 84, Color.Red);
            int PosX = 0;
            DrawBar(g, sprBarExtraLargeBackground, sprBarExtraLargeHP, new Vector2(PosX + 75, 30), UnitStats.LeftUnitHP, UnitStats.LeftUnitHPMax);
            DrawBar(g, sprBarExtraLargeBackground, sprBarExtraLargeEN, new Vector2(PosX + 75, 50), UnitStats.LeftUnitEN, UnitStats.LeftUnitENMax);
            g.DrawString(fntFinlanderFont, "HP", new Vector2(PosX + 40, 20), Color.Yellow);
            g.DrawStringRightAligned(fntFinlanderFont, UnitStats.LeftUnitHP + "/" + UnitStats.LeftUnitHPMax, new Vector2(PosX + 242, 17), Color.White);
            g.DrawString(fntFinlanderFont, "EN", new Vector2(PosX + 40, 40), Color.Yellow);
            g.DrawStringRightAligned(fntFinlanderFont, UnitStats.LeftUnitEN + "/" + UnitStats.LeftUnitENMax, new Vector2(PosX + 242, 37), Color.White);
            g.Draw(LeftSquad.CurrentLeader.SpriteMap, new Rectangle(PosX + 7, 30, 32, 32), new Rectangle(0, 0, LeftSquad.CurrentLeader.SpriteMap.Width, LeftSquad.CurrentLeader.SpriteMap.Height), Color.White);

            PosX = ScreenWidth / 2 + 68;
            DrawBox(g, new Vector2(ScreenWidth / 2, 0), ScreenWidth / 2, 84, Color.Blue);
            DrawBar(g, sprBarExtraLargeBackground, sprBarExtraLargeHP, new Vector2(PosX + 75, 30), UnitStats.RightUnitHP, UnitStats.RightUnitHPMax);
            DrawBar(g, sprBarExtraLargeBackground, sprBarExtraLargeEN, new Vector2(PosX + 75, 50), UnitStats.RightUnitEN, UnitStats.RightUnitENMax);
            g.DrawString(fntFinlanderFont, "HP", new Vector2(PosX + 40, 20), Color.Yellow);
            g.DrawStringRightAligned(fntFinlanderFont, UnitStats.RightUnitHP + "/" + UnitStats.RightUnitHPMax, new Vector2(PosX + 242, 17), Color.White);
            g.DrawString(fntFinlanderFont, "EN", new Vector2(PosX + 40, 40), Color.Yellow);
            g.DrawStringRightAligned(fntFinlanderFont, UnitStats.RightUnitEN + "/" + UnitStats.RightUnitENMax, new Vector2(PosX + 242, 37), Color.White);
            g.Draw(RightSquad.CurrentLeader.SpriteMap, new Rectangle(PosX + 7, 30, 32, 32), new Rectangle(0, 0, RightSquad.CurrentLeader.SpriteMap.Width, RightSquad.CurrentLeader.SpriteMap.Height), Color.White);
            g.Draw(sprInfinity, new Vector2((ScreenWidth - sprInfinity.Width) / 2, 15), Color.White);

            DrawBox(g, new Vector2(0, ScreenHeight - VNBoxHeight), ScreenWidth, VNBoxHeight, Color.White);

            if (PlayingQuote != null)
            {
                PlayingQuote.DrawPortrait(g, new Rectangle(20, ScreenHeight - VNBoxHeight + 15, 300, VNBoxHeight - 30), SpriteEffects.FlipHorizontally);
            }

            if (ActiveCharacterName != null)
            {
                g.DrawString(fntFinlanderFont, ActiveCharacterName, new Vector2(105, ScreenHeight - VNBoxHeight + 8), Color.White);

                if (ActiveQuoteSet != null)
                {
                    TextHelper.DrawTextMultiline(g, fntFinlanderFont, ActiveQuoteSet, TextHelper.TextAligns.Left, 360, ScreenHeight - VNBoxHeight + 38, 500, Color.White);
                }
            }
            else if (ActiveQuoteSet != null)
            {
                TextHelper.DrawTextMultiline(g, fntFinlanderFont, ActiveQuoteSet, TextHelper.TextAligns.Left, 360, ScreenHeight - VNBoxHeight + 10, 500, Color.White);
            }

            g.End();
            g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
        }
    }

    public class EndBattleAnimationScreen : GameScreen
    {
        private readonly DeathmatchMap Map;
        private readonly Squad Attacker;
        private readonly SupportSquadHolder ActiveSquadSupport;
        private readonly int AttackerPlayerIndex;
        private readonly Squad TargetSquad;
        private readonly SupportSquadHolder TargetSquadSupport;
        private readonly int DefenderPlayerIndex;
        private readonly SquadBattleResult ResultAttack;
        private readonly SquadBattleResult ResultDefend;

        public EndBattleAnimationScreen(DeathmatchMap Map, Squad Attacker, SupportSquadHolder ActiveSquadSupport, int AttackerPlayerIndex,
            Squad TargetSquad, SupportSquadHolder TargetSquadSupport, int DefenderPlayerIndex, SquadBattleResult ResultAttack, SquadBattleResult ResultDefend)
        {
            this.Map = Map;
            this.Attacker = Attacker;
            this.ActiveSquadSupport = ActiveSquadSupport;
            this.AttackerPlayerIndex = AttackerPlayerIndex;
            this.TargetSquad = TargetSquad;
            this.TargetSquadSupport = TargetSquadSupport;
            this.DefenderPlayerIndex = DefenderPlayerIndex;
            this.ResultAttack = ResultAttack;
            this.ResultDefend = ResultDefend;
        }

        public override void Load()
        {
        }

        public override void Update(GameTime gameTime)
        {
            Map.FinalizeBattle(Attacker, Attacker.CurrentLeader.CurrentAttack, ActiveSquadSupport, AttackerPlayerIndex, TargetSquad, TargetSquadSupport, DefenderPlayerIndex, ResultAttack, ResultDefend);
            RemoveScreen(this);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
