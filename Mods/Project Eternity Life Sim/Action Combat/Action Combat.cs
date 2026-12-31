using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How a real-time encounter is fought: with blows that hit what they touch, dodges and guards, instead of turns and actions to spend. The rules of the characters stay:
    /// attack rolls against Armor Class, damage, resistances, conditions and deaths go through the Skirmish of the encounter.
    /// A player drives its character with ActionPanelOverworldEncounterAction, and ActionBrain the others.
    /// </summary>
    public sealed class ActionCombat
    {
        // A body fights faster than it strolls: this much, for one with the usual Speed of 25 feet.
        private const float FightingPace = 2.3f;
        private const float UsualSpeedFeet = 25f;
        private const float SlowestShare = .6f;
        private const float FastestShare = 1.6f;
        private const double ImpactSeconds = .06d;
        // The room a person takes in a fight, from its middle: two of them stay about a meter apart, so that each sees the other move.
        private const float PersonRoom = PhysicsManager.CharacterRadius * 2.1f;
        // The head and the legs of a larger creature go far in front of its middle: what its space has more than that of a person counts this many times.
        private const float LargerSpaceShare = 1.3f;
        // A companion left behind runs a little faster than the player who sprints away: it has to get there one day.
        private const float CatchingUpShare = 1.2f;
        // How far a body gives way in a frame, at most.
        private const float LongestPush = PhysicsManager.CharacterRadius * .5f;
        // How much more room than that a creature wants where it goes.
        private const float SpreadShare = 1.2f;

        private readonly OverworldEncounter Encounter;
        private readonly Dictionary<PlayerCharacter, ActionFighter> DicFighterByCombatant;
        private readonly Dictionary<PlayerCharacter, ActionBrain> DicBrainByCombatant;
        private readonly Dictionary<PlayerCharacter, float> DicPaceByCombatant;
        // The Hit Points of each combatant when the last frame ended, to show what it lost or got back since.
        private readonly Dictionary<PlayerCharacter, int> DicHitPointsByCombatant;
        public readonly List<ActionHitText> ListHitText;
        public readonly ActionTeam Team;
        public readonly ActionMorale Morale;
        public readonly ActionReinforcements Reinforcements;
        public readonly ActionPursuit Pursuit;
        // The areas about to go off.
        public readonly List<ActionAreaWarning> ListAreaWarning;
        // A decision takes a moment to think out: one creature decides in a frame.
        private bool IsDecisionTurnTaken;
        // The one that began to think in an earlier frame and comes before the others. Null for none.
        private PlayerCharacter UnfinishedThinker;
        // How long one creature thinks in a frame, in milliseconds. 0 for as long as its decision takes, as in a fight no game shows.
        public double LongestThoughtMilliseconds;

        public ActionCombat(OverworldEncounter Encounter)
        {
            this.Encounter = Encounter;
            DicFighterByCombatant = new Dictionary<PlayerCharacter, ActionFighter>();
            DicBrainByCombatant = new Dictionary<PlayerCharacter, ActionBrain>();
            DicPaceByCombatant = new Dictionary<PlayerCharacter, float>();
            DicHitPointsByCombatant = new Dictionary<PlayerCharacter, int>();
            ListHitText = new List<ActionHitText>();
            ListAreaWarning = new List<ActionAreaWarning>();
            Team = new ActionTeam(Encounter);
            Morale = new ActionMorale(Encounter);
            Reinforcements = new ActionReinforcements(Encounter);
            Pursuit = new ActionPursuit(Encounter);
        }

        // True when a player drives the character itself in a real-time fight.
        public static bool HasPlayer(PlayerCharacter Character)
        {
            if (Character == null || Character.Combat.CombatEncounter == null || !Character.Combat.CombatEncounter.RealTime || Character.Combat.Owner != null)
            {
                return false;
            }

            if (Character.AI.AIControlled || Character.SharedMapContex == null || Character.SharedMapContex.User == null || Character.SharedMapContex.User.Session == null)
            {
                return false;
            }

            return Character.SharedMapContex.User.Session.Controlled == Character;
        }

        // The same, while no condition takes the character from the hands of its player, as confusion does.
        public static bool IsPlayed(PlayerCharacter Character)
        {
            return HasPlayer(Character) && ConditionRules.GetForcedBehaviorName(Character).Length == 0 && ControlledCreature.GetController(Character) == null;
        }

        // True for a character a player drives, and for its allies.
        public bool IsOnPlayersSide(PlayerCharacter Combatant)
        {
            foreach (PlayerCharacter OtherCombatant in Encounter.Fight.Bodies)
            {
                if (HasPlayer(OtherCombatant) && (OtherCombatant == Combatant || Encounter.Fight.Relations.IsAlly(OtherCombatant, Combatant)))
                {
                    return true;
                }
            }

            return false;
        }

        // The fighter of the combatant. One that joins a fight under way gets its own then.
        public ActionFighter GetFighter(PlayerCharacter Combatant)
        {
            ActionFighter Fighter;
            if (!DicFighterByCombatant.TryGetValue(Combatant, out Fighter))
            {
                Fighter = new ActionFighter(this, Combatant);
                DicFighterByCombatant.Add(Combatant, Fighter);
                DicBrainByCombatant.Add(Combatant, new ActionBrain(Encounter, Fighter, DicBrainByCombatant.Count));
                DicHitPointsByCombatant.Add(Combatant, Combatant.CurrentHP);
                DicPaceByCombatant.Add(Combatant, Combatant.Movement.MovePace);
            }

            return Fighter;
        }

        public ActionBrain GetBrain(PlayerCharacter Combatant)
        {
            GetFighter(Combatant);
            return DicBrainByCombatant[Combatant];
        }

        // True for the first creature that asks in a frame, or the one that isn't done thinking: the others decide in the next ones.
        public bool TakeDecisionTurn(PlayerCharacter Thinker)
        {
            if (IsDecisionTurnTaken || (UnfinishedThinker != null && UnfinishedThinker != Thinker))
            {
                return false;
            }

            IsDecisionTurnTaken = true;
            return true;
        }

        // The creature that had the turn to decide keeps it until its thought is over.
        public void KeepDecisionTurn(PlayerCharacter Thinker, bool IsUnfinished)
        {
            UnfinishedThinker = null;
            if (IsUnfinished)
            {
                UnfinishedThinker = Thinker;
            }
        }

        // It is the turn of another fight: nobody decides here in this frame.
        public void SkipDecisionTurn()
        {
            IsDecisionTurnTaken = true;
        }

        // The area about to go off that the combatant stands in and that would touch it. Null when it is safe.
        public ActionAreaWarning GetDanger(PlayerCharacter Combatant)
        {
            foreach (ActionAreaWarning ActiveWarning in ListAreaWarning)
            {
                if (ActiveWarning.Threatens(Combatant) && ActiveWarning.GetArea().Contains(Combatant))
                {
                    return ActiveWarning;
                }
            }

            return null;
        }

        // The hostile bodies the attack touches as it lands each take the blow.
        public void LandAttack(ActionFighter Attacker, Weapon AttackWeapon, StrikeChoice Choice, ChainedBlow LandedBlow)
        {
            List<PlayerCharacter> ListTouchedCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (IsStandingFoe(Attacker.Combatant, OtherCreature) && ActionArc.Reaches(Attacker.Combatant, OtherCreature, AttackWeapon, LandedBlow.ArcDegrees))
                {
                    ListTouchedCreature.Add(OtherCreature);
                }
            }

            if (ListTouchedCreature.Count > 0)
            {
                Attacker.MeetBody(ImpactSeconds);
                Attacker.LastFoe = ListTouchedCreature[0];
                Reinforcements.NoteNoise(Attacker.Combatant, ActionReinforcements.BlowMeters);
            }

            foreach (PlayerCharacter TouchedCreature in ListTouchedCreature)
            {
                Pursuit.NoteBlow(TouchedCreature);
                if (Attacker.Combatant.CurrentHP > 0 && TouchedCreature.CurrentHP > 0)
                {
                    ActionBlow.Land(Encounter, Attacker, GetFighter(TouchedCreature), AttackWeapon, Choice);
                }
            }
        }

        public bool IsStandingFoe(PlayerCharacter Combatant, PlayerCharacter OtherCreature)
        {
            return OtherCreature != Combatant && OtherCreature.CurrentHP > 0 && !OtherCreature.Combat.HiddenFromBattle && Encounter.Fight.Relations.IsHostile(Combatant, OtherCreature);
        }

        public List<PlayerCharacter> GetStandingFoes(PlayerCharacter Combatant)
        {
            List<PlayerCharacter> ListFoe = new List<PlayerCharacter>();
            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (IsStandingFoe(Combatant, OtherCreature))
                {
                    ListFoe.Add(OtherCreature);
                }
            }

            return ListFoe;
        }

        // True when a foe stands right in front of the combatant: a step into the blow goes no farther.
        public bool IsFoeAgainst(PlayerCharacter Combatant)
        {
            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (IsStandingFoe(Combatant, OtherCreature) && ActionArc.GetDistance(Combatant, OtherCreature) <= GetBodyDistance(Combatant, OtherCreature) + PhysicsManager.CharacterRadius
                    && ActionArc.IsInFront(Combatant, OtherCreature, 120f))
                {
                    return true;
                }
            }

            return false;
        }

        // True when another body of the fight stands at the place, in the chunk of the combatant.
        public bool IsTaken(PlayerCharacter Combatant, PlayerCharacter Foe, Vector3 Place)
        {
            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (OtherCreature != Combatant && OtherCreature != Foe && OtherCreature.CurrentHP > 0
                    && Vector3.Distance(CombatFrame.PositionSeenBy(Combatant, OtherCreature), Place) < GetBodyDistance(Combatant, OtherCreature) * SpreadShare)
                {
                    return true;
                }
            }

            return false;
        }

        public void ShowHit(PlayerCharacter Target, string Text, ActionHitText.Kinds Kind)
        {
            float SideShare = -1f;
            if (ListHitText.Count % 2 == 0)
            {
                SideShare = 1f;
            }

            ListHitText.Add(new ActionHitText(Target, Text, Kind, SideShare));
            DicHitPointsByCombatant[Target] = Target.CurrentHP;
        }

        public void Update(double Seconds)
        {
            // Something keeps the thinker from thinking, as a blow it took.
            if (!IsDecisionTurnTaken)
            {
                UnfinishedThinker = null;
            }

            IsDecisionTurnTaken = false;
            for (int H = ListHitText.Count - 1; H >= 0; H--)
            {
                ListHitText[H].ElapsedSeconds += Seconds;
                if (ListHitText[H].ElapsedSeconds >= ActionHitText.ShownSeconds)
                {
                    ListHitText.RemoveAt(H);
                }
            }

            for (int W = ListAreaWarning.Count - 1; W >= 0; W--)
            {
                ListAreaWarning[W].Advance(Seconds);
                if (ListAreaWarning[W].HasEnded())
                {
                    Reinforcements.NoteNoise(ListAreaWarning[W].SpellUser, ActionReinforcements.BlastMeters);
                    ListAreaWarning.RemoveAt(W);
                }
            }

            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                float SpeedShare = PracticeMath.StrideUnits(Combatant) / PracticeMath.ToUnits(UsualSpeedFeet);
                ActionFighter SteppingFighter = GetFighter(Combatant);
                SteppingFighter.AdvanceSteps(Encounter.IsMoving(Combatant), Seconds);
                Combatant.Movement.MovePace = FightingPace * MathHelper.Clamp(SpeedShare, SlowestShare, FastestShare) * GetPaceShare(Combatant);
                if (!IsPlayed(Combatant))
                {
                    Combatant.Movement.MovePace *= SteppingFighter.GetSettingOffShare();
                }

                ShowHitPointChange(Combatant);
                KeepApart(Combatant);
            }

            Morale.Update(Seconds);
        }

        private float GetPaceShare(PlayerCharacter Combatant)
        {
            if (Reinforcements.IsRunningIn(Combatant))
            {
                return ActionCharge.SprintShare;
            }

            if (Team.IsCatchingUp(Combatant))
            {
                return ActionCharge.SprintShare * CatchingUpShare;
            }

            return GetFighter(Combatant).Charge.GetPaceShare() * Pursuit.GetPaceShare(Combatant);
        }

        // The fighters go on with what they are doing once nobody is left to fight.
        public void UpdateFighters(double Seconds)
        {
            foreach (ActionFighter ActiveFighter in DicFighterByCombatant.Values)
            {
                ActiveFighter.Update(Seconds);
            }
        }

        // What no blow of the fight showed yet, as the damage of a spell or a healing.
        private void ShowHitPointChange(PlayerCharacter Combatant)
        {
            int Change = Combatant.CurrentHP - DicHitPointsByCombatant[Combatant];
            if (Change < 0)
            {
                Pursuit.NoteBlow(Combatant);
                ShowHit(Combatant, (-Change).ToString(), ActionHitText.Kinds.Damage);
            }
            else if (Change > 0)
            {
                ShowHit(Combatant, "+" + Change, ActionHitText.Kinds.Healing);
            }
        }

        // The bodies of a fight don't stand in one another: a creature gives way, and the body a player drives holds unless the creature can't move.
        private void KeepApart(PlayerCharacter Combatant)
        {
            if (Combatant.CurrentHP <= 0 || IsPlayed(Combatant))
            {
                return;
            }

            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (OtherCreature == Combatant || OtherCreature.CurrentHP <= 0)
                {
                    continue;
                }

                float Overlap = GetOverlap(Combatant, OtherCreature);
                if (Overlap <= 0f)
                {
                    continue;
                }

                if (Encounter.CanStride(Combatant))
                {
                    Push(Combatant, OtherCreature, Overlap);
                }

                if (IsPlayed(OtherCreature) && GetOverlap(Combatant, OtherCreature) >= Overlap && Encounter.CanStride(OtherCreature))
                {
                    Push(OtherCreature, Combatant, Overlap);
                }
            }
        }

        private static float GetOverlap(PlayerCharacter Combatant, PlayerCharacter OtherCreature)
        {
            return GetBodyDistance(Combatant, OtherCreature) - ActionArc.GetDistance(Combatant, OtherCreature);
        }

        // The creature gives way to the other one, as far as the walls let it.
        private static void Push(PlayerCharacter PushedCreature, PlayerCharacter OtherCreature, float Overlap)
        {
            float Yaw = ActionArc.GetYawTo(OtherCreature, PushedCreature);
            PushedCreature.Movement.StepOverLand(new Vector3(MathF.Sin(Yaw), MathF.Cos(Yaw), 0f) * Math.Min(Overlap, LongestPush));
            PhysicsManager Physics = PushedCreature.Movement.Physics;
            if (Physics != null && Physics.Drives(PushedCreature))
            {
                Physics.Teleport(PushedCreature);
            }
        }

        // How close two bodies come to each other.
        public static float GetBodyDistance(PlayerCharacter Combatant, PlayerCharacter OtherCreature)
        {
            return GetBodyRoom(Combatant) + GetBodyRoom(OtherCreature);
        }

        private static float GetBodyRoom(PlayerCharacter Combatant)
        {
            float PersonRadius = PracticeMath.ToUnits(2.5f);
            float SpaceRadius = Combatant.CreatureSize.GetSpaceRadiusUnits();
            if (SpaceRadius <= PersonRadius)
            {
                return PersonRoom * SpaceRadius / PersonRadius;
            }

            return PersonRoom + (SpaceRadius - PersonRadius) * LargerSpaceShare;
        }

        // The combatant is no longer in the fight.
        public void Dismiss(PlayerCharacter Combatant)
        {
            Morale.Forget(Combatant);
            Reinforcements.Forget(Combatant);
            GetFighter(Combatant).Stop();
            Combatant.Movement.MovePace = DicPaceByCombatant[Combatant];
            DicFighterByCombatant.Remove(Combatant);
            DicBrainByCombatant.Remove(Combatant);
            DicPaceByCombatant.Remove(Combatant);
            DicHitPointsByCombatant.Remove(Combatant);
        }

        public void End()
        {
            foreach (KeyValuePair<PlayerCharacter, ActionFighter> FighterEntry in DicFighterByCombatant)
            {
                FighterEntry.Value.Stop();
                FighterEntry.Key.Movement.MovePace = DicPaceByCombatant[FighterEntry.Key];
            }

            ListHitText.Clear();
            Reinforcements.End();
        }
    }
}
