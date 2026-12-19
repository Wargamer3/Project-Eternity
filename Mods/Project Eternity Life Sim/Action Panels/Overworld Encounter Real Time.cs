using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Shows a real-time encounter to a player with a combatant in it. The fight goes on without turns and the AI plays every combatant,
    /// so the panel shows where the combatant stands and the latest results. The pause key stops the fight to give orders.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterRealTime : OverworldEncounterPanel
    {
        private const int LogHeight = 640;

        public ActionPanelOverworldEncounterRealTime(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterRealTime", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Owner.PausePressed() && Encounter.HasHostilePair())
            {
                Encounter.PauseForOrders();
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterOrders(Owner, MapManager, ListActionMenuChoice, Encounter, Character));
            }

            Owner.EndKeys();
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

            EncounterLogText.DrawHeader(g, "Real time    Round " + Fight.Round, 80);
            EncounterLogText.DrawHeader(g, Character.Name + " " + Character.CurrentHP + "/" + Character.MaxHP + " HP, " + GetActionStatus(), 104);
            EncounterLogText.DrawHeader(g, "Heroes " + StandingHeroCount + ", monsters " + StandingMonsterCount + " standing", 128);
            EncounterLogText.DrawHeader(g, "P pauses to give orders", 152);
            EncounterLogText.Draw(g, Fight, 188, LogHeight);
        }

        private string GetActionStatus()
        {
            if (Character.CurrentHP <= 0)
            {
                return "down";
            }
            if (Character.RealTimeAction.IsActing())
            {
                return "acting";
            }
            if (Character.RealTimeAction.RecoveryRemaining > 0d)
            {
                return "recovering " + Math.Round(Character.RealTimeAction.RecoveryRemaining, 1) + " s";
            }

            return "ready";
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterRealTime(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
