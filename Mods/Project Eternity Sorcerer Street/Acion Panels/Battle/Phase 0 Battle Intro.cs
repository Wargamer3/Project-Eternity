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
        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private readonly BattleIntroduction Introduction;
        protected CreatureCard Invader;

        public ActionPanelBattleIntroPhase(SorcererStreetMap Map)
            : base(Map, PanelName)
        {
            Introduction = new BattleIntroduction(Map, Map.GlobalSorcererStreetBattleContext, BattleAssets, Map.Content);
        }

        public ActionPanelBattleIntroPhase(SorcererStreetMap Map, int ActivePlayerIndex, CreatureCard Invader)
            : base(Map, PanelName)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            this.Invader = Invader;
            Introduction = new BattleIntroduction(Map, Map.GlobalSorcererStreetBattleContext, BattleAssets, Map.Content);
        }

        public override void OnSelect()
        {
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

            InvaderCreature.Animation = CreatureCardAnimation.CreateStandingCard(Invader, false);
            DefenderCreature.Animation = CreatureCardAnimation.CreateStandingCard(ActiveTerrain.DefendingCreature, true);

            ShowBattleBackground(Map, ActiveTerrain);
            Map.GlobalSorcererStreetBattleContext.SetBeforeBattle(InvaderCreature, DefenderCreature);
            BattleTerrainBonuses.InitializeTerrainBonuses(Map.GlobalSorcererStreetBattleContext);

            InvaderHPBar = InvaderCreature.FinalHP;
            InvaderSTBar = InvaderCreature.FinalST;
            DefenderHPBar = DefenderCreature.FinalHP;
            DefenderSTBar = DefenderCreature.FinalST;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!Introduction.HasEnded)
            {
                Introduction.Update(gameTime);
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
            Map.GlobalSorcererStreetBattleContext.AbilityPlayback.BeginDrawAnimation(g);
            g.End();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1, 0);
            DrawBattleBackground(g, Map.GlobalSorcererStreetBattleContext);
            Introduction.Draw(g);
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
