using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The fighting rules of the arena. A swing winds up, then at its impact it removes its weapon's damage from every hostile body its arc reaches.
    // A body at 0 hit points is dead until something brings it back. There are no rolls, no armor and no actions to spend.
    public sealed class ArenaFight
    {
        public readonly List<ArenaFighter> ListFighter;
        public readonly CombatRelations Relations;
        // The bodies whose swing reached its impact during the last update, so what else the swing can break hears of it.
        public readonly List<ArenaFighter> ListImpact;
        private readonly Dictionary<PlayerCharacter, ArenaFighter> DicFighterByCharacter;

        public ArenaFight(CombatRelations Relations)
        {
            this.Relations = Relations;
            ListFighter = new List<ArenaFighter>();
            ListImpact = new List<ArenaFighter>();
            DicFighterByCharacter = new Dictionary<PlayerCharacter, ArenaFighter>();
        }

        // Adds the body to the fight on the team, its combat faction, with the weapon in its hands.
        public ArenaFighter Join(PlayerCharacter Character, string Team, ArenaWeapon StartingWeapon)
        {
            ArenaFighter NewFighter = new ArenaFighter(Character, Team, StartingWeapon);
            ListFighter.Add(NewFighter);
            DicFighterByCharacter.Add(Character, NewFighter);
            Character.Combat.CombatFactionId = Team;
            Character.Combat.Equip(StartingWeapon.CreateHeldWeapon());
            return NewFighter;
        }

        // Takes the body out of the fight: it no longer swings and nothing hits it.
        public void Leave(ArenaFighter Fighter)
        {
            ListFighter.Remove(Fighter);
            DicFighterByCharacter.Remove(Fighter.Character);
        }

        public ArenaFighter GetFighter(PlayerCharacter Character)
        {
            return DicFighterByCharacter[Character];
        }

        public bool IsFighting(PlayerCharacter Character)
        {
            return DicFighterByCharacter.ContainsKey(Character);
        }

        // Starts a swing when the body is alive and done with its last one. Returns whether it swings.
        public bool StartSwing(PlayerCharacter Character)
        {
            ArenaFighter Attacker = DicFighterByCharacter[Character];
            if (Attacker.IsDead() || !Character.RealTimeAction.IsFree())
            {
                return false;
            }

            Character.RealTimeAction.BeginStrike(null, Attacker.Weapon.SwingSeconds);
            return true;
        }

        public void Update(double Seconds)
        {
            ListImpact.Clear();
            foreach (ArenaFighter ActiveFighter in ListFighter)
            {
                CharacterRealTimeAction Action = ActiveFighter.Character.RealTimeAction;
                if (Action.AdvanceWindup(Seconds))
                {
                    Action.EndWindup();
                    HitArc(ActiveFighter);
                    ListImpact.Add(ActiveFighter);
                    Action.FinishStrike();
                }
                else if (!Action.IsWindingUp())
                {
                    Action.AdvanceRecovery(Seconds);
                }

                Action.EndFinishedStrikeAnimation();
            }
        }

        // Every living hostile body the swing reaches loses the weapon's damage, once.
        private void HitArc(ArenaFighter Attacker)
        {
            foreach (ArenaFighter Defender in ListFighter)
            {
                if (Defender == Attacker || Defender.IsDead() || !Relations.IsHostile(Attacker.Character, Defender.Character))
                {
                    continue;
                }

                if (ArenaSwingArc.Reaches(Attacker.Character, Attacker.Weapon, Defender.Character))
                {
                    Hurt(Defender, Math.Max(1, Attacker.Weapon.Damage + Attacker.AuraDamageBonus - Defender.AuraDamageReduction));
                }
            }
        }

        public void Hurt(ArenaFighter Defender, int Damage)
        {
            PlayerCharacter Body = Defender.Character;
            Body.CurrentHP = Math.Max(0, Body.CurrentHP - Damage);
            if (Body.CurrentHP == 0)
            {
                Body.Combat.Dead = true;
                if (Body.RealTimeAction.IsWindingUp())
                {
                    Body.RealTimeAction.CancelWindup();
                }

                Body.RealTimeAction.EndStrikeAnimation();
            }

            Body.Animation.ReactToCombatHit();
        }
    }
}
