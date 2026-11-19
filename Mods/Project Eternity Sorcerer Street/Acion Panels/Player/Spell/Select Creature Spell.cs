using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelSelectCreatureSpell : ActionPanelViewMap
    {
        private ManualSkill EnchantToAdd;
        private bool AllowSelfPlayer;
        private bool AllowEnemyPlayers;
        private double AITimer;
        private bool AIChose;

        private readonly SpellActivationContext SpellContext;

        public ActionPanelSelectCreatureSpell(SorcererStreetMap Map, SpellActivationContext SpellContext, ManualSkill EnchantToAdd, bool AllowSelfPlayer, bool AllowEnemyPlayers)
            : base("Select Creature Spell", Map, true)
        {
            this.SpellContext = SpellContext;
            this.EnchantToAdd = EnchantToAdd;
            this.AllowSelfPlayer = AllowSelfPlayer;
            this.AllowEnemyPlayers = AllowEnemyPlayers;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            Player SpellUser = SpellContext.SpellUser;
            if (!SpellUser.IsPlayerControlled)
            {
                if (AIChose)
                {
                    return;
                }

                TerrainSorcererStreet Planned = PlannedTerrain(SpellUser);
                if (Planned == null || !CanTarget(Planned, SpellUser))
                {
                    AIChose = true;
                    TerritoryAbilityCast TerritoryAbility = SpellContext.TerritoryAbility;
                    if (TerritoryAbility != null)
                    {
                        ActionPanelSpellChoiceMessage.ShowCastFailure(Map, SpellUser, SpellContext.CastingCard, TerritoryAbility, "The selected territory is no longer available.");
                        return;
                    }

                    SorcererStreetAudio.PlaySpellMissed(Map);
                    ActionPanelCardSelectionPhase.AbandonCard(Map, SpellContext.CastingCard);
                    RemoveFromPanelList(this);
                    Map.Camera3DOverride = null;
                    return;
                }

                if (Camera == null)
                {
                    AIChose = true;
                    ActiveTerrain = Planned;
                    ConfirmTerrain(SpellUser);
                    return;
                }

                UpdateCamera();
                SetTarget();
                if (!MoveCursorToTerrain(gameTime, Planned))
                {
                    return;
                }

                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer > 0.6)
                {
                    AIChose = true;
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    ConfirmTerrain(SpellUser);
                }
                return;
            }

            base.DoUpdate(gameTime);

            if (ActiveInputManager.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                ConfirmTerrain(SpellUser);
            }
            else if (ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                RemoveFromPanelList(this);
                Map.Camera3DOverride = null;
            }
        }

        private void ConfirmTerrain(Player SpellUser)
        {
            if (ActiveTerrain != null && CanTarget(ActiveTerrain, SpellUser))
            {
                SorcererStreetBattleParams Params = Map.SorcererStreetParams;
                SpellActivationContext PreviousSpell = Params.GlobalSpellContext;
                Params.GlobalSpellContext = new SpellActivationContext(SpellContext, ActiveTerrain);
                try
                {
                    EnchantToAdd.Target.ActivateSkillFromMenu(EnchantToAdd);
                }
                finally
                {
                    Params.GlobalSpellContext = PreviousSpell;
                }
            }
        }

        private TerrainSorcererStreet PlannedTerrain(Player SpellUser)
        {
            if (SpellContext.TerritoryAbility != null && SpellContext.TerritoryAbility.AITargetTerritory != null)
            {
                return SpellContext.TerritoryAbility.AITargetTerritory;
            }
            if (Map.PendingAISpellContext != null && Map.PendingAISpellContext.Terrain != null)
            {
                return Map.PendingAISpellContext.Terrain;
            }

            List<TerrainSorcererStreet> Targets = EligibleTerrains(SpellUser);
            if (Targets.Count == 0)
            {
                return null;
            }
            return Targets[0];
        }

        private List<TerrainSorcererStreet> EligibleTerrains(Player SpellUser)
        {
            List<TerrainSorcererStreet> Targets = new List<TerrainSorcererStreet>();
            foreach (MapLayer ActiveLayer in Map.LayerManager.ListLayer)
            {
                int Width = ActiveLayer.ArrayTerrain.GetLength(0);
                int Height = ActiveLayer.ArrayTerrain.GetLength(1);
                for (int X = 0; X < Width; X++)
                {
                    for (int Y = 0; Y < Height; Y++)
                    {
                        if (ActiveLayer.ArrayTerrain[X, Y] is TerrainSorcererStreet Terrain && CanTarget(Terrain, SpellUser))
                        {
                            Targets.Add(Terrain);
                        }
                    }
                }
            }

            return Targets;
        }

        private bool CanTarget(TerrainSorcererStreet Terrain, Player SpellUser)
        {
            SpellActivationContext SpellTargets = new SpellActivationContext(SpellContext, Terrain);
            if (!Map.SorcererStreetParams.CanActivateSpellOnTarget(EnchantToAdd, EnchantToAdd.Target, SpellTargets))
            {
                return false;
            }

            if (!AllowSelfPlayer && Terrain.PlayerOwner == SpellUser)
            {
                return false;
            }

            if (!AllowEnemyPlayers && Terrain.PlayerOwner != SpellUser)
            {
                return false;
            }

            return true;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSelectCreatureSpell(Map, SpellContext, EnchantToAdd, AllowSelfPlayer, AllowEnemyPlayers);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);
        }

        public override string ToString()
        {
            return "Select a creature to target. When you use this command, your turn will end.";
        }
    }
}
