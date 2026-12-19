using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Shows an encounter to a player who watches it without a combatant: the camera looks down on the combatant whose turn it is,
    /// and the panel lists the latest results. Escape stops watching.
    /// It is not an OverworldEncounterPanel, so the panels of the turn do not take it for one of theirs.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSpectator : ActionPanelLifeSimPlayer
    {
        private const int LogHeight = 640;
        private const double CameraFollowSpeed = 4d;

        public readonly OverworldEncounter Encounter;

        public ActionPanelOverworldEncounterSpectator(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter)
            : base("OverworldEncounterSpectator", Owner, MapManager, Panels, false)
        {
            this.Encounter = Encounter;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Owner.CancelPressed())
            {
                MapManager.Encounters.ListSpectator.Remove(Owner);
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            LookDownOnActiveCombatant(gameTime);
            Owner.EndKeys();
        }

        // The same top-down view a fighting player gets, from higher up so the combatants around the active one stay in sight.
        private void LookDownOnActiveCombatant(GameTime gameTime)
        {
            PlayerCharacter ActiveCombatant = Encounter.Fight.Acting;
            if (ActiveCombatant == null || ActiveCombatant.SharedMapContex == null || ActiveCombatant.SharedMapContex.CurrentMapInfo == null || Owner.Camera == null)
            {
                return;
            }

            Vector3 RenderPosition = new Vector3(ActiveCombatant.Position.X, ActiveCombatant.Position.Z, ActiveCombatant.Position.Y);
            Vector3 Target = ChunkOrigin.Camera(ActiveCombatant.SharedMapContex.CurrentMapInfo, RenderPosition);
            Vector3 CameraPosition = Target + new Vector3(0f, 260f, 200f);
            float CameraTransition = 1f - (float)Math.Exp(-CameraFollowSpeed * gameTime.ElapsedGameTime.TotalSeconds);
            if (Owner.Camera.CameraPosition3D == Vector3.Zero)
            {
                CameraTransition = 1f;
            }

            Owner.Camera.CameraPosition3D = Vector3.Lerp(Owner.Camera.CameraPosition3D, CameraPosition, CameraTransition);
            Owner.Camera.LookAtTarget = Vector3.Lerp(Owner.Camera.LookAtTarget, Target, CameraTransition);
            WorldAnchor.Look(Owner.Camera);
            Owner.Camera.CameraRotation = Owner.Camera.View;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Skirmish Fight = Encounter.Fight;
            int StandingHeroCount = 0;
            int StandingMonsterCount = 0;
            foreach (PlayerCharacter Combatant in Fight.Order)
            {
                if (Combatant.CurrentHP > 0 && Combatant.Combat.Side == SkirmishSide.Hero)
                {
                    StandingHeroCount++;
                }
                else if (Combatant.CurrentHP > 0)
                {
                    StandingMonsterCount++;
                }
            }

            // The right column, clear of the cursor panel's lines on the left, which stay drawn under this one.
            EncounterLogText.DrawHeader(g, "Watching    Round " + Fight.Round, 80);
            if (!Encounter.RealTime && Fight.Acting != null)
            {
                EncounterLogText.DrawHeader(g, Fight.Acting.Name + "'s turn, " + Fight.Acting.Combat.ActionsLeft + " actions left", 104);
            }

            EncounterLogText.DrawHeader(g, "Heroes " + StandingHeroCount + ", monsters " + StandingMonsterCount + " standing", 128);
            EncounterLogText.DrawHeader(g, "Escape stops watching", 152);
            EncounterLogText.Draw(g, Fight, 188, LogHeight);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSpectator(Owner, MapManager, ListActionMenuChoice, Encounter);
        }
    }
}
