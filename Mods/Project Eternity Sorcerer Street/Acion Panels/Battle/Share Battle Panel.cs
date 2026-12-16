using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class ActionPanelBattle : ActionPanelSorcererStreet
    {

        private const float ItemCardScale = 0.4f;
        protected readonly BattleContent BattleAssets;
        public class BattleContent
        {
            public SpriteFont fntBigText;
            public SpriteFont fntMenuText;
            public Texture2D sprBarBackground;
            public Texture2D sprBlueBar;
            public Texture2D sprGreenBar;
            public Texture2D sprRedBar;
            public Texture2D sprYellowBar;
            public Texture2D sprHP;
            public Texture2D sprST;
            public Texture2D sprBattle;
            public Texture2D sprResult;
            public Texture2D sprVS;

            public BattleContent(ContentManager Content)
            {
                // Headless battles use the same phases without presentation resources.
                if (Content == null)
                {
                    return;
                }

                fntBigText = Content.Load<SpriteFont>("Fonts/Oxanium Bold Bigger");
                fntMenuText = Content.Load<SpriteFont>("Fonts/Arial30");
                sprBarBackground = Content.Load<Texture2D>("Sorcerer Street/Ressources/Battle/Bar Background");
                sprBlueBar = Content.Load<Texture2D>("Sorcerer Street/Ressources/Battle/Blue Bar");
                sprGreenBar = Content.Load<Texture2D>("Sorcerer Street/Ressources/Battle/Green Bar");
                sprRedBar = Content.Load<Texture2D>("Sorcerer Street/Ressources/Battle/Red Bar");
                sprYellowBar = Content.Load<Texture2D>("Sorcerer Street/Ressources/Battle/Yellow Bar");
                sprHP = Content.Load<Texture2D>("Sorcerer Street/Ressources/Battle/HP");
                sprST = Content.Load<Texture2D>("Sorcerer Street/Ressources/Battle/ST");
                sprBattle = Content.Load<Texture2D>("Sorcerer Street/Ressources/Battle/Battle");
                sprResult = Content.Load<Texture2D>("Sorcerer Street/Ressources/Battle/Result");
                sprVS = Content.Load<Texture2D>("Sorcerer Street/Ressources/Battle/VS");
            }
        }

        protected int InvaderHPBar
        {
            get
            {
                return Map.GlobalSorcererStreetBattleContext.InvaderHPBar;
            }

            set
            {
                Map.GlobalSorcererStreetBattleContext.InvaderHPBar = value;
            }
        }

        protected int DefenderHPBar
        {
            get
            {
                return Map.GlobalSorcererStreetBattleContext.DefenderHPBar;
            }

            set
            {
                Map.GlobalSorcererStreetBattleContext.DefenderHPBar = value;
            }
        }

        protected int InvaderSTBar
        {
            get
            {
                return Map.GlobalSorcererStreetBattleContext.InvaderSTBar;
            }

            set
            {
                Map.GlobalSorcererStreetBattleContext.InvaderSTBar = value;
            }
        }

        protected int DefenderSTBar
        {
            get
            {
                return Map.GlobalSorcererStreetBattleContext.DefenderSTBar;
            }

            set
            {
                Map.GlobalSorcererStreetBattleContext.DefenderSTBar = value;
            }
        }

        public ActionPanelBattle(SorcererStreetMap Map, string PanelName, BattleContent BattleAssets = null)
            : base(PanelName, Map, false)
        {
            if (BattleAssets == null)
            {
                this.BattleAssets = new BattleContent(Map.Content);
            }
            else
            {
                this.BattleAssets = BattleAssets;
            }
        }

        public static void CreateBattleBackground(SorcererStreetMap Map, TerrainSorcererStreet Terrain)
        {
            if (Map.GlobalSorcererStreetBattleContext.Background != null)
            {
                return;
            }

            if (Map.Content == null || GameScreen.GraphicsDevice == null)
            {
                return;
            }

            Map.GlobalSorcererStreetBattleContext.Background = new Rendering.BattleBackground(GameScreen.GraphicsDevice, Map.Content, Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex]);
        }

        public static void DrawBattleBackground(CustomSpriteBatch g, SorcererStreetBattleContext Context)
        {
            // The map already rendered this scene before drawing the board. Binding the
            // target again returns to the backbuffer, and a debug device clears that
            // discarded buffer to purple. The battle-end fade would then reveal it.
            Context.Background.Draw(g, Constants.Width, Constants.Height);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            HasFinishedUpdatingBars(gameTime, Map.GlobalSorcererStreetBattleContext);
        }

        public static bool HasFinishedUpdatingBars(GameTime gameTime, SorcererStreetBattleContext Battle)
        {
            // The bars wait for the current ability's intro.
            if (Battle.AbilitySequence.HoldsBars)
            {
                return true;
            }

            if (Battle.InvaderHPBar > Battle.InvaderCreature.FinalHP)
            {
                --Battle.InvaderHPBar;
                return false;
            }
            else if (Battle.InvaderSTBar > Battle.InvaderCreature.FinalST)
            {
                --Battle.InvaderSTBar;
                return false;
            }
            else if (Battle.DefenderHPBar > Battle.DefenderCreature.FinalHP)
            {
                --Battle.DefenderHPBar;
                return false;
            }
            else if (Battle.DefenderSTBar > Battle.DefenderCreature.FinalST)
            {
                --Battle.DefenderSTBar;
                return false;
            }

            if (Battle.InvaderHPBar < Battle.InvaderCreature.FinalHP)
            {
                ++Battle.InvaderHPBar;
                return false;
            }
            else if (Battle.InvaderSTBar < Battle.InvaderCreature.FinalST)
            {
                ++Battle.InvaderSTBar;
                return false;
            }
            else if (Battle.DefenderHPBar < Battle.DefenderCreature.FinalHP)
            {
                ++Battle.DefenderHPBar;
                return false;
            }
            else if (Battle.DefenderSTBar < Battle.DefenderCreature.FinalST)
            {
                ++Battle.DefenderSTBar;
                return false;
            }

            return true;
        }

        public static void UpdateCards(GameTime gameTime, SorcererStreetBattleContext Battle)
        {
            if (Battle.InvaderCreature.Animation != null)
            {
                Battle.InvaderCreature.Animation.Update(gameTime);
            }

            if (Battle.DefenderCreature.Animation != null)
            {
                Battle.DefenderCreature.Animation.Update(gameTime);
            }

            if (Battle.InvaderCreature.EffectAnimation != null)
            {
                Battle.InvaderCreature.EffectAnimation.Update(gameTime);
            }

            if (Battle.DefenderCreature.EffectAnimation != null)
            {
                Battle.DefenderCreature.EffectAnimation.Update(gameTime);
            }
        }

        public static void ReadPlayerInfo(ByteReader BR, SorcererStreetMap Map)
        {
            int InvaderPlayerIndex = BR.ReadInt32();
            string CardType = BR.ReadString();
            string CardPath = BR.ReadString();
            CreatureCard Creature = null;
            Player InvaderPlayer = Map.ListPlayer[InvaderPlayerIndex];
            for (int C = 0; C < InvaderPlayer.ListCardInHand.Count; C++)
            {
                Card HandCard = InvaderPlayer.ListCardInHand[C];
                if (HandCard.CardType == CardType && HandCard.Path == CardPath)
                {
                    Creature = InvaderPlayer.GetCreatureInHand(C);
                    break;
                }
            }

            TerrainSorcererStreet ActiveTerrain = Map.ReadTerritory(BR);
            int InvaderHP = BR.ReadInt32(), InvaderST = BR.ReadInt32();
            int DefenderHP = BR.ReadInt32(), DefenderST = BR.ReadInt32();
            if (Map.GlobalSorcererStreetBattleContext.InvaderCreature == null)
            {
                BattleCreatureInfo InvaderCreature = new BattleCreatureInfo();
                BattleCreatureInfo DefenderCreature = new BattleCreatureInfo();
                InvaderCreature.Creature = Creature;
                InvaderCreature.Owner = Map.ListPlayer[InvaderPlayerIndex];
                InvaderCreature.PlayerIndex = InvaderPlayerIndex;
                DefenderCreature.Creature = ActiveTerrain.DefendingCreature;
                DefenderCreature.Owner = ActiveTerrain.PlayerOwner;
                DefenderCreature.PlayerIndex = Map.ListPlayer.IndexOf(ActiveTerrain.PlayerOwner);
                InvaderCreature.OwnerTeam = Map.DicTeam[InvaderCreature.Owner.TeamIndex];
                DefenderCreature.OwnerTeam = Map.DicTeam[ActiveTerrain.PlayerOwner.TeamIndex];
                Map.GlobalSorcererStreetBattleContext.SetBattleTerritory(ActiveTerrain);
                Map.GlobalSorcererStreetBattleContext.ListSummonedCreature = Map.ListSummonedCreature;
                Map.GlobalSorcererStreetBattleContext.DicCreatureCountByElementType = Map.DicCreatureCountByElementType;
                Map.GlobalSorcererStreetBattleContext.CurrentTurn = Map.GameTurn;
                Map.GlobalSorcererStreetBattleContext.TotalCreaturesDestroyed = Map.TotalCreaturesDestroyed;
                Map.GlobalSorcererStreetBattleContext.ListBoostCreatureTerritory = ActionPanelBattleBoostPhase.GetBoostCreatures(Map.ListSummonedCreature);
                if (!Map.IsServer && Map.Content != null && GameScreen.GraphicsDevice != null)
                {
                    InvaderCreature.Animation = new SimpleAnimation("Invader", "Invader", InvaderCreature.Creature.sprCard);
                    InvaderCreature.Animation.Position = new Vector2(37, 48);
                    InvaderCreature.Animation.Scale = new Vector2(0.6f);
                    DefenderCreature.Animation = new SimpleAnimation("Defender", "Defender", ActiveTerrain.DefendingCreature.sprCard);
                    DefenderCreature.Animation.Position = new Vector2(Constants.Width - 282, 48);
                    DefenderCreature.Animation.Scale = new Vector2(0.6f);
                }

                CreateBattleBackground(Map, ActiveTerrain);
                InvaderCreature.Creature.CurrentHP = InvaderHP;
                InvaderCreature.Creature.CurrentST = InvaderST;
                DefenderCreature.Creature.CurrentHP = DefenderHP;
                DefenderCreature.Creature.CurrentST = DefenderST;
                InvaderCreature.BonusHP = 0;
                DefenderCreature.BonusHP = 0;
                InvaderCreature.BonusST = 0;
                DefenderCreature.BonusST = 0;
                Map.GlobalSorcererStreetBattleContext.InvaderHPBar = InvaderCreature.FinalHP;
                Map.GlobalSorcererStreetBattleContext.InvaderSTBar = InvaderCreature.FinalST;
                Map.GlobalSorcererStreetBattleContext.DefenderHPBar = DefenderCreature.FinalHP;
                Map.GlobalSorcererStreetBattleContext.DefenderSTBar = DefenderCreature.FinalST;
                Map.GlobalSorcererStreetBattleContext.SetBeforeBattle(InvaderCreature, DefenderCreature);
            }

            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            Context.SetCreatures(Context.InvaderCreature, Context.DefenderCreature);
            Context.InvaderCreature.Creature.CurrentHP = InvaderHP;
            Context.InvaderCreature.Creature.CurrentST = InvaderST;
            Context.DefenderCreature.Creature.CurrentHP = DefenderHP;
            Context.DefenderCreature.Creature.CurrentST = DefenderST;
            string InvaderItemCardType = BR.ReadString();
            if (!Context.BattleItemsCommitted)
            {
                Context.InvaderCreature.Item = null;
            }

            if (!string.IsNullOrEmpty(InvaderItemCardType))
            {
                string InvaderItemCardPath = BR.ReadString();
                if (Context.InvaderCreature.Item == null && !Context.BattleItemsCommitted)
                {
                    foreach (Card InvaderHandCard in Map.GlobalSorcererStreetBattleContext.InvaderCreature.Owner.ListCardInHand)
                    {
                        if (InvaderHandCard.CardType == InvaderItemCardType && InvaderHandCard.Path == InvaderItemCardPath)
                        {
                            Map.GlobalSorcererStreetBattleContext.InvaderCreature.Item = InvaderHandCard;
                            break;
                        }
                    }
                }
            }

            string DefenderItemCardType = BR.ReadString();
            if (!Context.BattleItemsCommitted)
            {
                Context.DefenderCreature.Item = null;
            }

            if (!string.IsNullOrEmpty(DefenderItemCardType))
            {
                string DefenderItemCardPath = BR.ReadString();
                if (Context.DefenderCreature.Item == null && !Context.BattleItemsCommitted)
                {
                    foreach (Card DefenderHandCard in Map.GlobalSorcererStreetBattleContext.DefenderCreature.Owner.ListCardInHand)
                    {
                        if (DefenderHandCard.CardType == DefenderItemCardType && DefenderHandCard.Path == DefenderItemCardPath)
                        {
                            Map.GlobalSorcererStreetBattleContext.DefenderCreature.Item = DefenderHandCard;
                            break;
                        }
                    }
                }
            }
        }

        public static void WritePlayerInfo(ByteWriter BW, SorcererStreetMap Map)
        {
            BattleCreatureInfo Invader = Map.GlobalSorcererStreetBattleContext.InvaderCreature;
            BattleCreatureInfo Defender = Map.GlobalSorcererStreetBattleContext.DefenderCreature;
            BW.AppendInt32(Invader.PlayerIndex);
            BW.AppendString(Invader.Creature.CardType);
            BW.AppendString(Invader.Creature.Path);
            Map.WriteTerritory(BW, Map.GlobalSorcererStreetBattleContext.BattleTerritory);
            BW.AppendInt32(Invader.Creature.CurrentHP);
            BW.AppendInt32(Invader.Creature.CurrentST);
            BW.AppendInt32(Defender.Creature.CurrentHP);
            BW.AppendInt32(Defender.Creature.CurrentST);
            if (Invader.Item == null)
            {
                BW.AppendString(string.Empty);
            }
            else
            {
                BW.AppendString(Invader.Item.CardType);
                BW.AppendString(Invader.Item.Path);
            }

            if (Defender.Item == null)
            {
                BW.AppendString(string.Empty);
            }
            else
            {
                BW.AppendString(Defender.Item.CardType);
                BW.AppendString(Defender.Item.Path);
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.GraphicsDevice.Clear(Color.Black);
            if (Map.GlobalSorcererStreetBattleContext.InvaderCreature.Animation != null)
            {
                Map.GlobalSorcererStreetBattleContext.InvaderCreature.Animation.BeginDraw(g);
            }

            if (Map.GlobalSorcererStreetBattleContext.DefenderCreature.Animation != null)
            {
                Map.GlobalSorcererStreetBattleContext.DefenderCreature.Animation.BeginDraw(g);
            }

            if (Map.GlobalSorcererStreetBattleContext.InvaderCreature.EffectAnimation != null)
            {
                Map.GlobalSorcererStreetBattleContext.InvaderCreature.EffectAnimation.BeginDraw(g);
            }

            if (Map.GlobalSorcererStreetBattleContext.DefenderCreature.EffectAnimation != null)
            {
                Map.GlobalSorcererStreetBattleContext.DefenderCreature.EffectAnimation.BeginDraw(g);
            }

            Map.GlobalSorcererStreetBattleContext.AbilityPlayback.BeginDrawAnimation(g);
            g.End();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1, 0);
            DrawBattleBackground(g, Map.GlobalSorcererStreetBattleContext);
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            if (Context.InvaderCreature.Animation != null && Context.DefenderCreature.Animation != null)
            {
                bool DefenderAnimated = Context.DefenderCreature.EffectAnimation != null || (Context.DefenderCreature.Animation != null && Context.DefenderCreature.Animation.IsAnimated);
                bool InvaderAnimated = Context.InvaderCreature.EffectAnimation != null || (Context.InvaderCreature.Animation != null && Context.InvaderCreature.Animation.IsAnimated);
                // The swing is a full-screen picture. Drawing it after the left card hides that card, so the only one left is the one on the right.
                if (DefenderAnimated && !InvaderAnimated)
                {
                    DrawDefenderBattle(g, BattleAssets, Context);
                    DrawInvaderBattle(g, BattleAssets, Context);
                }
                else
                {
                    DrawInvaderBattle(g, BattleAssets, Context);
                    DrawDefenderBattle(g, BattleAssets, Context);
                }
            }

            Context.AbilityPlayback.DrawAnimation(g);
            RedrawCardCoveredByAbility(g, Context);
            Context.AbilityActivationDisplay.Draw(g, Map.fntMenuText);
        }

        private static void RedrawCardCoveredByAbility(CustomSpriteBatch g, SorcererStreetBattleContext Context)
        {
            BattleCreatureInfo EffectCreature = Context.AbilityPlayback.AnimationCreature;
            if (EffectCreature == null)
            {
                return;
            }

            if (EffectCreature != Context.InvaderCreature)
            {
                DrawStandingBattleCard(g, Context.InvaderCreature);
            }

            if (EffectCreature != Context.DefenderCreature)
            {
                DrawStandingBattleCard(g, Context.DefenderCreature);
            }
        }

        private static void DrawStandingBattleCard(CustomSpriteBatch g, BattleCreatureInfo Creature)
        {
            if (Creature.HideBattleCard || Creature.Animation == null || Creature.Animation.IsAnimated)
            {
                return;
            }

            Creature.Animation.Draw(g);
        }

        public static void DrawInvaderBattle(CustomSpriteBatch g, BattleContent BattleAssets, SorcererStreetBattleContext Battle)
        {
            //Left Card
            if (!Battle.InvaderCreature.HideBattleCard && Battle.InvaderCreature.Animation != null)
            {
                Battle.InvaderCreature.Animation.Draw(g);
                if (Battle.InvaderCreature.EffectAnimation != null)
                {
                    Battle.InvaderCreature.EffectAnimation.Draw(g);
                }
            }

            //Item Card
            if (Battle.InvaderCreature.Item != null)
            {
                Card.DrawCardMiniature(g, Battle.InvaderCreature.Item.sprCard, MenuHelper.sprCardBack, Color.White, Constants.Width / 8, Constants.Height / 16, -ItemCardScale, ItemCardScale, false);
            }

            float Ratio = Constants.Height / 720f;
            //ST Bar
            float CurrentY = Convert.ToInt32(Math.Truncate((580 * Ratio)));
            int BarWidth = Convert.ToInt32(Math.Truncate((304 * Ratio)));
            int BarX = Convert.ToInt32(Math.Truncate((80 * Ratio)));
            g.Draw(BattleAssets.sprBarBackground, new Vector2(BarX, CurrentY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
            g.DrawString(BattleAssets.fntBigText, Battle.InvaderCreature.FinalST.ToString(), new Vector2(Convert.ToInt32(Math.Truncate((BarX + 40 * Ratio))), Convert.ToInt32(Math.Truncate((CurrentY + 10 * Ratio)))), SorcererStreetMap.TextColor);
            g.Draw(BattleAssets.sprST, new Vector2(Convert.ToInt32(Math.Truncate((BarX + 130 * Ratio))), Convert.ToInt32(Math.Truncate((CurrentY + 10 * Ratio)))), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
            g.Draw(BattleAssets.sprBlueBar, new Rectangle(Convert.ToInt32(Math.Truncate((BarX + 190 * Ratio))), Convert.ToInt32(Math.Truncate((CurrentY + 12 * Ratio))), Convert.ToInt32(Math.Truncate(Math.Min(BarWidth - 10, (BarWidth - 10) * Battle.InvaderSTBar / 100f))),
                Convert.ToInt32(Math.Truncate((20 * Ratio)))), null, Color.White);
            //HP Bar
            CurrentY += Convert.ToInt32(Math.Truncate((50 * Ratio)));
            g.Draw(BattleAssets.sprBarBackground, new Vector2(BarX, CurrentY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
            g.DrawString(BattleAssets.fntBigText, Battle.InvaderCreature.FinalHP.ToString(), new Vector2(Convert.ToInt32(Math.Truncate((BarX + 40 * Ratio))), Convert.ToInt32(Math.Truncate((CurrentY + 10 * Ratio)))), SorcererStreetMap.TextColor);
            g.Draw(BattleAssets.sprHP, new Vector2(Convert.ToInt32(Math.Truncate((BarX + 130 * Ratio))), Convert.ToInt32(Math.Truncate((CurrentY + 10 * Ratio)))), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
            g.Draw(BattleAssets.sprGreenBar, new Rectangle(Convert.ToInt32(Math.Truncate((BarX + 190 * Ratio))), Convert.ToInt32(Math.Truncate((CurrentY + 12 * Ratio))), Convert.ToInt32(Math.Truncate(Math.Min(BarWidth - 10, (BarWidth - 10) * Battle.InvaderHPBar / 100f))),
                Convert.ToInt32(Math.Truncate((20 * Ratio)))), Color.White);
        }

        public static void DrawDefenderBattle(CustomSpriteBatch g, BattleContent BattleAssets, SorcererStreetBattleContext Battle)
        {
            //Right Card
            if (!Battle.DefenderCreature.HideBattleCard && Battle.DefenderCreature.Animation != null)
            {
                Battle.DefenderCreature.Animation.Draw(g);
                if (Battle.DefenderCreature.EffectAnimation != null)
                {
                    Battle.DefenderCreature.EffectAnimation.Draw(g);
                }
            }

            //Item Card
            if (Battle.DefenderCreature.Item != null)
            {
                Card.DrawCardMiniature(g, Battle.DefenderCreature.Item.sprCard, MenuHelper.sprCardBack, Color.White, Constants.Width - Constants.Width / 8, Constants.Height / 16, -ItemCardScale, ItemCardScale, false);
            }

            float Ratio = Constants.Height / 720f;
            //ST Bar
            float CurrentY = Convert.ToInt32(Math.Truncate((580 * Ratio)));
            int BarWidth = Convert.ToInt32(Math.Truncate((304 * Ratio)));
            int BarX = Convert.ToInt32(Math.Truncate((Constants.Width - BattleAssets.sprBarBackground.Width * Ratio - 80 * Ratio)));
            int STBarWidth = Convert.ToInt32(Math.Truncate(Math.Min(BarWidth - 10, (BarWidth - 10) * Battle.DefenderSTBar / 100f)));
            g.Draw(BattleAssets.sprBarBackground, new Vector2(BarX, CurrentY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
            g.DrawString(BattleAssets.fntBigText, Battle.DefenderCreature.FinalST.ToString(), new Vector2(Convert.ToInt32(Math.Truncate((BarX + 40 * Ratio))), Convert.ToInt32(Math.Truncate((CurrentY + 10 * Ratio)))), SorcererStreetMap.TextColor);
            g.Draw(BattleAssets.sprST, new Vector2(Convert.ToInt32(Math.Truncate((BarX + 130 * Ratio))), Convert.ToInt32(Math.Truncate((CurrentY + 10 * Ratio)))), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
            g.Draw(BattleAssets.sprBlueBar, new Rectangle(Convert.ToInt32(Math.Truncate((BarX + 184 * Ratio))) + BarWidth - STBarWidth, Convert.ToInt32(Math.Truncate((CurrentY + 12 * Ratio))), STBarWidth, Convert.ToInt32(Math.Truncate((20 * Ratio)))), Color.White);
            //HP Bar
            int HPBarWidth = Convert.ToInt32(Math.Truncate(Math.Min(BarWidth - 10, (BarWidth - 10) * Battle.DefenderHPBar / 100f)));
            CurrentY += Convert.ToInt32(Math.Truncate((50 * Ratio)));
            g.Draw(BattleAssets.sprBarBackground, new Vector2(BarX, CurrentY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
            g.DrawString(BattleAssets.fntBigText, Battle.DefenderCreature.FinalHP.ToString(), new Vector2(Convert.ToInt32(Math.Truncate((BarX + 40 * Ratio))), Convert.ToInt32(Math.Truncate((CurrentY + 10 * Ratio)))), SorcererStreetMap.TextColor);
            g.Draw(BattleAssets.sprHP, new Vector2(Convert.ToInt32(Math.Truncate((BarX + 130 * Ratio))), Convert.ToInt32(Math.Truncate((CurrentY + 10 * Ratio)))), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
            g.Draw(BattleAssets.sprGreenBar, new Rectangle(Convert.ToInt32(Math.Truncate((BarX + 184 * Ratio))) + BarWidth - HPBarWidth, Convert.ToInt32(Math.Truncate((CurrentY + 12 * Ratio))), HPBarWidth, Convert.ToInt32(Math.Truncate((20 * Ratio)))), Color.White);
        }

        public static void DisplayVersusText(CustomSpriteBatch g, BattleContent BattleAssets, SorcererStreetBattleContext Battle)
        {
            float Ratio = Constants.Height / 720f;
            int Y = Convert.ToInt32(Math.Truncate((165 * Ratio)));
            int BoxX = Constants.Width / 16;
            int BoxWidth = Constants.Width - Constants.Width / 8;
            g.Draw(BattleAssets.sprBattle, new Vector2(Constants.Width / 2, Y + 16 * Ratio), null, Color.White, 0f, new Vector2(Convert.ToInt32(Math.Truncate((BattleAssets.sprBattle.Width / 2f))), BattleAssets.sprBattle.Height), 1f, SpriteEffects.None, 0f);
            Y += 23;
            MenuHelper.DrawBox(g, new Vector2(BoxX, Y), BoxWidth, Constants.Height / 5, 1);
            Y = Convert.ToInt32(Math.Truncate((190 * Ratio)));
            g.DrawStringMiddleAligned(BattleAssets.fntMenuText, Battle.InvaderCreature.Owner.Name, new Vector2(Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            g.DrawStringMiddleAligned(BattleAssets.fntMenuText, Battle.DefenderCreature.Owner.Name, new Vector2(Constants.Width - Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            Y = Convert.ToInt32(Math.Truncate((225 * Ratio)));
            g.DrawLine(GameScreen.sprPixel, new Vector2(Constants.Width / 12, Y), new Vector2(Constants.Width - Constants.Width / 12, Y), Color.White);
            g.Draw(BattleAssets.sprVS, new Vector2(Constants.Width / 2, Y + 50 * Ratio), null, Color.White, 0f, new Vector2(BattleAssets.sprVS.Width / 2, BattleAssets.sprVS.Height / 2), 1f, SpriteEffects.None, 0f);
            int IconX = BoxX + Convert.ToInt32(Math.Truncate((30 * Ratio)));
            Y = Convert.ToInt32(Math.Truncate((190 * Ratio)));
            foreach (Texture2D ActiveIcon in Battle.InvaderCreature.Creature.GetIcons(CardSymbols.Symbols))
            {
                g.Draw(ActiveIcon, new Vector2(IconX, Y), Color.White);
                IconX += ActiveIcon.Width + 10;
            }

            IconX = BoxX + BoxWidth - Convert.ToInt32(Math.Truncate((30 * Ratio)));
            foreach (Texture2D ActiveIcon in Battle.DefenderCreature.Creature.GetIcons(CardSymbols.Symbols))
            {
                IconX -= ActiveIcon.Width;
                g.Draw(ActiveIcon, new Vector2(IconX, Y), Color.White);
                IconX -= 10;
            }

            Y = Convert.ToInt32(Math.Truncate((230 * Ratio)));
            g.DrawStringMiddleAligned(BattleAssets.fntMenuText, Battle.InvaderCreature.Creature.Name, new Vector2(Constants.Width / 4, Y), SorcererStreetMap.TextColor);
            g.DrawStringMiddleAligned(BattleAssets.fntMenuText, Battle.DefenderCreature.Creature.Name, new Vector2(Constants.Width - Constants.Width / 4, Y), SorcererStreetMap.TextColor);
        }

    }
}
