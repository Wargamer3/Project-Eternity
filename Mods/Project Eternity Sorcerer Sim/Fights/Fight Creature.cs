using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Sets a creature of the bestiary against the sorcerer, in real time. It takes the place of the one who lives in the world under its look, who goes back to
    /// its nest meanwhile. The companion of the sorcerer fights beside them. This panel stays under those of the fight and tells how it went once they are gone.
    /// </summary>
    public sealed class ActionPanelFightCreature : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "FightCreature";

        private readonly PlayerCharacter Fighter;
        private readonly BestiaryEntry CreatureEntry;
        private readonly PlayerCharacter Resident;
        private readonly Vector2 Nest;
        private readonly FightRun Run;
        // Null until the panel opens.
        private PlayerCharacter Creature;
        // Null until the creature can be seen.
        private OverworldEncounter Encounter;

        // Nest: in the world.
        public ActionPanelFightCreature(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, PlayerCharacter Fighter, BestiaryEntry CreatureEntry,
            PlayerCharacter Resident, Vector2 Nest, FightRun Run)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            this.Fighter = Fighter;
            this.CreatureEntry = CreatureEntry;
            this.Resident = Resident;
            this.Nest = Nest;
            this.Run = Run;
        }

        public override void OnSelect()
        {
            if (Creature == null)
            {
                BringCreature();
            }
        }

        // Where the resident stands and as it stands.
        private void BringCreature()
        {
            MapInfo ResidentChunk = Resident.SharedMapContex.CurrentMapInfo;
            Creature = new PlayerCharacter(CreatureEntry, MapManager.Content, MapManager, ResidentChunk);
            ResidentChunk.Adopt(Creature);
            Creature.Movement.SetPosition(Resident.Position);
            Creature.RotationMatrix = Resident.RotationMatrix;
            Creature.AI.AIControlled = true;
            // The world starts a fight of its own as soon as two enemies see each other. This one waits until the creature is there to be seen.
            Creature.Combat.HiddenFromBattle = true;
            Creature.AI.SeedBelief();
            Creature.Init();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Encounter == null)
            {
                if (Creature.Animation.BodyModel != null && !PlayingSorcerers.GetSorcerer(Fighter).IsCompanionComing())
                {
                    SendResidentToNest();
                    StartFight();
                }
            }
            else if (Encounter.Ended)
            {
                FinishFight();
            }
        }

        private void SendResidentToNest()
        {
            Vector3 NestGround;
            MapInfo NestChunk = ArenaGround.GetChunkAt(Nest, out NestGround);
            NestChunk.Adopt(Resident);
            Resident.Movement.SetPosition(NestGround);
        }

        private void StartFight()
        {
            Creature.Combat.HiddenFromBattle = false;
            List<PlayerCharacter> ListCombatant = new List<PlayerCharacter>();
            ListCombatant.Add(Fighter);
            PlayerCharacter CompanionBody = PlayingSorcerers.GetSorcerer(Fighter).CompanionBody;
            if (CompanionBody != null)
            {
                ListCombatant.Add(CompanionBody);
            }

            ListCombatant.Add(Creature);
            Encounter = new OverworldEncounter(ListCombatant, MapManager.Encounters.Relations, true);
            MapManager.Encounters.StartEncounter(Encounter);
        }

        // Nothing heals wounds in this world, so the sorcerer gets up with all their strength, whoever won.
        private void FinishFight()
        {
            // Their companion can still win once they are down.
            bool HasWon = Creature.CurrentHP <= 0;
            if (HasWon)
            {
                Sorcerer WinningSorcerer = PlayingSorcerers.GetSorcerer(Fighter);
                WinningSorcerer.BeatenCreature = Creature;
                WinningSorcerer.GainExperience(Experience.GetCreatureEXP(Creature.Level, WinningSorcerer.Level));
            }
            else
            {
                Creature.SharedMapContex.CurrentMapInfo.Drop(Creature);
                if (MapManager.Physics.Drives(Creature))
                {
                    MapManager.Physics.Release(Creature);
                }
            }

            Fighter.Combat.Dead = false;
            Fighter.HealthRecovery.RecoverFully();
            RemoveFromPanelList(this);
            if (HasWon)
            {
                Run.Win();
            }
            else
            {
                Run.Lose();
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelFightCreature(Owner, MapManager, ListActionMenuChoice, Fighter, CreatureEntry, Resident, Nest, Run);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
