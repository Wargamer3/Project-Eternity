using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelBattleIntroPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleIntroPhase";
        private double AnimationTime;
        private int ActivePlayerIndex;
        private Player ActivePlayer;
        protected CreatureCard Invader;

        public ActionPanelBattleIntroPhase(SorcererStreetMap Map)
            : base(Map, PanelName)
        {
        }

        public ActionPanelBattleIntroPhase(SorcererStreetMap Map, int ActivePlayerIndex, CreatureCard Invader)
            : base(Map, PanelName)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            this.Invader = Invader;
        }

        public override void OnSelect()
        {
            AnimationTime = 0;
            SorcererStreetAudio.PlayCreatureBattleMusic(Map);
            Map.GlobalSorcererStreetBattleContext.Reset();
            Map.GlobalSorcererStreetBattleContext.EffectActivationPhase = SorcererStreetBattleContext.EffectActivationPhases.Battle;
            BattleCreatureInfo InvaderCreature = new BattleCreatureInfo();
            BattleCreatureInfo DefenderCreature = new BattleCreatureInfo();
            TerrainSorcererStreet ActiveTerrain;
            if (Map.ActiveSpellInvasion != null)
            {
                ActiveTerrain = Map.ActiveSpellInvasion.Destination;
            }
            else
            {
                ActiveTerrain = Map.GetTerrain(ActivePlayer.GamePiece.Position);
            }

            Map.GlobalSorcererStreetBattleContext.SetBattlefield(Map, ActiveTerrain);
            InvaderCreature.Creature = Invader;
            DefenderCreature.Creature = ActiveTerrain.DefendingCreature;

            InvaderCreature.Owner = ActivePlayer;
            InvaderCreature.PlayerIndex = ActivePlayerIndex;
            InvaderCreature.OwnerTeam = Map.DicTeam[ActivePlayer.TeamIndex];
            InvaderCreature.BonusHP = 0;
            InvaderCreature.BonusST = 0;

            DefenderCreature.Owner = ActiveTerrain.PlayerOwner;
            DefenderCreature.PlayerIndex = Map.ListPlayer.IndexOf(ActiveTerrain.PlayerOwner);
            DefenderCreature.OwnerTeam = Map.DicTeam[ActiveTerrain.PlayerOwner.TeamIndex];
            DefenderCreature.BonusHP = 0;
            DefenderCreature.BonusST = 0;

            InvaderCreature.Animation = new SimpleAnimation("Invader", "Invader", Invader.sprCard);
            InvaderCreature.Animation.Position = new Vector2(Constants.Width / 9, Constants.Height / 12);
            InvaderCreature.Animation.Scale = new Vector2(1);

            DefenderCreature.Animation = new SimpleAnimation("Defender", "Defender", ActiveTerrain.DefendingCreature.sprCard);
            int DefenderCardWidth = 0;
            if (DefenderCreature.Animation.StaticSprite != null)
            {
                DefenderCardWidth = DefenderCreature.Animation.StaticSprite.Width;
            }
            DefenderCreature.Animation.Position = new Vector2(Constants.Width - DefenderCardWidth - Constants.Width / 9, Constants.Height / 12);
            DefenderCreature.Animation.Scale = new Vector2(1);

            CreateBattleBackground(Map, ActiveTerrain);
            Map.GlobalSorcererStreetBattleContext.SetBeforeBattle(InvaderCreature, DefenderCreature);
            BattleTerrainBonuses.InitializeTerrainBonuses(Map.GlobalSorcererStreetBattleContext);

            InvaderHPBar = InvaderCreature.FinalHP;
            InvaderSTBar = InvaderCreature.FinalST;
            DefenderHPBar = DefenderCreature.FinalHP;
            DefenderSTBar = DefenderCreature.FinalST;

            SpeakIntroduction();
        }

        private void SpeakIntroduction()
        {
            SorcererStreetAudio.PlayBattleIntroduction(Map, Map.GlobalSorcererStreetBattleContext.InvaderCreature.Creature, Map.GlobalSorcererStreetBattleContext.DefenderCreature.Creature);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (AnimationTime < 8)
            {
                AnimationTime += gameTime.ElapsedGameTime.TotalSeconds;
            }
            else
            {
                RemoveFromPanelList(this);
                ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelBattleItemSelectionPhase(Map, ActivePlayerIndex, BattleAssets));
            }
        }

        public override void UpdatePassive(GameTime gameTime)
        {
            DoUpdate(gameTime);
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

            g.End();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1, 0);
            DrawBattleBackground(g, Map.GlobalSorcererStreetBattleContext);
            DrawIntro(g, BattleAssets, Map.GlobalSorcererStreetBattleContext, AnimationTime);
        }

        public static void DrawIntro(CustomSpriteBatch g, BattleContent BattleAssets, SorcererStreetBattleContext Battle, double AnimationTime)
        {
            if (AnimationTime >= 2)
            {
                if (AnimationTime < 4)
                {
                    IntroduceInvader(g, Battle, AnimationTime);
                }
                else if (AnimationTime < 6)
                {
                    IntroduceInvader(g, Battle, AnimationTime);
                    IntroduceDefender(g, Battle, AnimationTime);
                }
                else
                {
                    IntroduceInvader(g, Battle, AnimationTime);
                    IntroduceDefender(g, Battle, AnimationTime);
                    DisplayVersusText(g, BattleAssets, Battle);
                }
            }
        }

        private static void IntroduceInvader(CustomSpriteBatch g, SorcererStreetBattleContext Battle, double AnimationTime)
        {
            if (Battle.InvaderCreature.Creature.UseCardAnimation)
            {
                //Spin card from the left
                float MaxScale = 1f;
                float AnimationProgress = Convert.ToSingle(AnimationTime) - 2;
                float FinalX = Constants.Width / 9 + Battle.InvaderCreature.Creature.sprCard.Width / 2;
                float StartX = -10;
                float DistanceX = FinalX - StartX;
                float X = StartX + (AnimationProgress) * DistanceX;
                float Y = Constants.Height / 12;
                AnimationProgress *= 5;
                float FinalScale = Convert.ToSingle(Math.Sin(AnimationProgress)) * MaxScale;
                if (X > FinalX)
                {
                    FinalScale = -MaxScale;
                    AnimationProgress = MathHelper.Pi;
                    X = FinalX;
                }

                Texture2D InvaderCard = Battle.InvaderCreature.Creature.sprCard;
                Card.DrawCard(g, InvaderCard, MenuHelper.sprCardBack, Color.White, X, Y, InvaderCard.Width, InvaderCard.Height, FinalScale, MaxScale, AnimationProgress < MathHelper.Pi);
            }
            else if (Battle.InvaderCreature.Animation != null)
            {
                Battle.InvaderCreature.Animation.Draw(g);
            }
        }

        private static void IntroduceDefender(CustomSpriteBatch g, SorcererStreetBattleContext Battle, double AnimationTime)
        {
            //Spin card from the right
            float MaxScale = 1f;
            float AnimationProgress = Convert.ToSingle(AnimationTime) - 4;
            float FinalX = Constants.Width - Constants.Width / 9 - Battle.DefenderCreature.Creature.sprCard.Width / 2;
            float StartX = Constants.Width + 10;
            float DistanceX = FinalX - StartX;
            float X = StartX + (AnimationProgress) * DistanceX;
            float Y = Constants.Height / 12;
            AnimationProgress *= 5;
            float FinalScale = Convert.ToSingle(Math.Sin(AnimationProgress)) * MaxScale;
            if (X < FinalX)
            {
                FinalScale = -MaxScale;
                AnimationProgress = MathHelper.Pi;
                X = FinalX;
            }

            Texture2D DefenderCard = Battle.DefenderCreature.Creature.sprCard;
            Card.DrawCard(g, DefenderCard, MenuHelper.sprCardBack, Color.White, X, Y, DefenderCard.Width, DefenderCard.Height, FinalScale, MaxScale, AnimationProgress < MathHelper.Pi);
        }

        public override void DoRead(ByteReader BR)
        {
            ReadPlayerInfo(BR, Map);
        }

        public override void DoWrite(ByteWriter BW)
        {
            WritePlayerInfo(BW, Map);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattleIntroPhase(Map);
        }
    }
}
