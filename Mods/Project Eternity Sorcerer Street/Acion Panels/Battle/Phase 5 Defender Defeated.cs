using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelBattleDefenderDefeatedPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "BattleDefenderDefeated";
        public const string RequirementName = "Sorcerer Street Battle Defender Defeated";
        private Player ActivePlayer;
        private double AITimer;

        public ActionPanelBattleDefenderDefeatedPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            this.Map = Map;
        }

        public override void OnSelect()
        {
            ActivePlayer = Map.ListPlayer[Map.ActivePlayerIndex];
            Map.GlobalSorcererStreetBattleContext.SetCreatures(Map.GlobalSorcererStreetBattleContext.InvaderCreature, Map.GlobalSorcererStreetBattleContext.DefenderCreature);
            bool IsBoardInvasion = Map.ActiveSpellInvasion == null;
            ReplaceDeadCreature(Map);
            if (IsBoardInvasion)
            {
                ActionPanelBattleResultPhase.ShowBoardResultQuote(Map);
            }
        }

        public static void ReplaceDeadCreature(SorcererStreetMap Map)
        {
            if (Map.ActiveSpellInvasion != null)
            {
                Map.ActiveSpellInvasion.ApplyOutcome(Map);
                return;
            }

            TerrainSorcererStreet ActiveTerrain = Map.GlobalSorcererStreetBattleContext.BattleTerritory;
            if (ActiveTerrain.DefendingCreature != null)
            {
                if (Map.GlobalSorcererStreetBattleContext.DefenderCreature.DisplacedFromBattle)
                {
                    Map.RemoveSummonedCreature(ActiveTerrain);
                }
                else
                {
                    Map.KillCreature(ActiveTerrain);
                }
            }

            if (Map.GlobalSorcererStreetBattleContext.InvaderCreature.FinalHP <= 0 || Map.GlobalSorcererStreetBattleContext.InvaderCreature.DisplacedFromBattle)
            {
                BattleCreatureRelocation.RelocateDisplacedCreatures(Map);
                Map.UpdateTotalMagic();
                return;
            }

            Map.GlobalSorcererStreetBattleContext.InvaderCreature.Owner.ListSummonedCreature.Add(ActiveTerrain);
            Map.ListSummonedCreature.Add(ActiveTerrain);
            ActiveTerrain.DefendingCreature = Map.GlobalSorcererStreetBattleContext.InvaderCreature.Creature;
            ActiveTerrain.PlayerOwner = Map.GlobalSorcererStreetBattleContext.InvaderCreature.Owner;
            Map.GlobalSorcererStreetBattleContext.InvaderCreature.OwnerTeam.IncreaseChainLevels(ActiveTerrain.TerrainTypeIndex);
            Map.OnCreatureSummon(Map.GlobalSorcererStreetBattleContext.InvaderCreature.Creature, ActiveTerrain);
            Map.RefreshLandBorders();
            CreaturePlacementAnimation.Start(Map, ActiveTerrain, Map.GlobalSorcererStreetBattleContext.InvaderCreature.Creature);
            ActionPanelTerrainChange.ChangeMorphLandElement(Map, ActiveTerrain, Map.GlobalSorcererStreetBattleContext.InvaderCreature.Creature);
            BattleCreatureRelocation.RelocateDisplacedCreatures(Map);
            Map.UpdateTotalMagic();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (CreaturePlacementAnimation.IsPlaying(Map, Map.GlobalSorcererStreetBattleContext.BattleTerritory))
            {
                return;
            }

            if (!ActivePlayer.IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer >= 1)
                {
                    RemoveFromPanelList(this);
                    AddToPanelListAndSelect(new ActionPanelLandChainUpdate(Map));
                }

                return;
            }

            if (InputHelper.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelLandChainUpdate(Map));
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActionPanelBattle.ReadPlayerInfo(BR, Map);
            OnSelect();
        }

        public override void DoWrite(ByteWriter BW)
        {
            ActionPanelBattle.WritePlayerInfo(BW, Map);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattleDefenderDefeatedPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            int Y = Constants.Height - Constants.Height / 4;
            MenuHelper.DrawBox(g, new Vector2(Constants.Width / 4, Y), Constants.Width / 2, Constants.Height / 6);
        //defender achieved chain level
        }
    }
}
