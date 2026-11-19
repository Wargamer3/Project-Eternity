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
            ReplaceDeadCreature(Map);
        }

        public static void ReplaceDeadCreature(SorcererStreetMap Map)
        {
            if (Map.ActiveSpellInvasion != null)
            {
                Map.ActiveSpellInvasion.ApplyOutcome(Map);
                return;
            }

            TerrainSorcererStreet ActiveTerrain = Map.GlobalSorcererStreetBattleContext.ActiveTerrain;
            if (ActiveTerrain.DefendingCreature != null)
            {
                if (Map.GlobalSorcererStreetBattleContext.DefenderCreature.DisplacedFromBattle)
                {
                    Map.RemoveSummonedCreature(ActiveTerrain);
                }
                else
                {
                    KillCreature(Map, ActiveTerrain);
                }
            }

            if (Map.GlobalSorcererStreetBattleContext.SelfCreature.FinalHP <= 0 || Map.GlobalSorcererStreetBattleContext.SelfCreature.DisplacedFromBattle)
            {
                Map.ResolveBattleDisplacements();
                Map.UpdateTotalMagic();
                return;
            }

            Map.GlobalSorcererStreetBattleContext.SelfCreature.Owner.ListSummonedCreature.Add(ActiveTerrain);
            Map.ListSummonedCreature.Add(ActiveTerrain);
            ActiveTerrain.DefendingCreature = Map.GlobalSorcererStreetBattleContext.SelfCreature.Creature;
            ActiveTerrain.PlayerOwner = Map.GlobalSorcererStreetBattleContext.SelfCreature.Owner;
            Map.GlobalSorcererStreetBattleContext.SelfCreature.OwnerTeam.IncreaseChainLevels(ActiveTerrain.TerrainTypeIndex);
            Map.OnCreatureSummon(Map.GlobalSorcererStreetBattleContext.SelfCreature.Creature, ActiveTerrain);
            Map.RefreshLandBorders();
            Map.ResolveBattleDisplacements();
            Map.UpdateTotalMagic();
        }

        public static void DestroyDeadCreatures(SorcererStreetMap Map)
        {
            if (Map == null)
            {
                return;
            }

            if (
                Map.GlobalSorcererStreetBattleContext.SelfCreature.FinalHP <= 0 && Map.GlobalSorcererStreetBattleContext.SelfCreature.Creature !=
                Map.GlobalSorcererStreetBattleContext.DeferredDeathCreature)
            {
                TerrainSorcererStreet ActiveTerrain = Map.GetTerrain(Map.GlobalSorcererStreetBattleContext.SelfCreature.Creature.GamePiece.Position);
                if (ActiveTerrain != null && ActiveTerrain.DefendingCreature == Map.GlobalSorcererStreetBattleContext.SelfCreature.Creature)
                {
                    KillCreature(Map, ActiveTerrain);
                }
            }

            if (
                Map.GlobalSorcererStreetBattleContext.OpponentCreature.FinalHP <= 0 && Map.GlobalSorcererStreetBattleContext.OpponentCreature.Creature !=
                Map.GlobalSorcererStreetBattleContext.DeferredDeathCreature)
            {
                TerrainSorcererStreet ActiveTerrain = Map.GetTerrain(Map.GlobalSorcererStreetBattleContext.OpponentCreature.Creature.GamePiece.Position);
                if (ActiveTerrain != null && ActiveTerrain.DefendingCreature == Map.GlobalSorcererStreetBattleContext.OpponentCreature.Creature)
                {
                    KillCreature(Map, ActiveTerrain);
                }
            }

            Map.UpdateTotalMagic();
        }

        public static void KillCreature(SorcererStreetMap Map, TerrainSorcererStreet ActiveTerrain, SpellActivationContext SpellContext = null)
        {
            CreatureCard KilledCreature = ActiveTerrain.DefendingCreature;
            EnchantHelper.ActivateCreatureDestroyedOutsideBattle(Map, ActiveTerrain, SpellContext);
            if (ActiveTerrain.DefendingCreature != KilledCreature)
            {
                return;
            }

            Map.ListSummonedCreature.Remove(ActiveTerrain);
            ActiveTerrain.PlayerOwner.ListSummonedCreature.Remove(ActiveTerrain);
            Map.DicTeam[ActiveTerrain.PlayerOwner.TeamIndex].DecreaseChainLevels(ActiveTerrain.TerrainTypeIndex);
            Map.OnCreatureDeath(ActiveTerrain.DefendingCreature);
            ActiveTerrain.DefendingCreature = null;
            ActiveTerrain.PlayerOwner = null;
            Map.RefreshLandBorders();
        }

        public override void DoUpdate(GameTime gameTime)
        {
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
