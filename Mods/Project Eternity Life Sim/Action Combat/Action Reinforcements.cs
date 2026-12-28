using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Who comes to an action fight under way in a dungeon: the creatures of the room next to it that hear it, and those a messenger fetches farther away. One room comes at a time, and
    /// only one the group of the player can still face.
    /// </summary>
    public sealed class ActionReinforcements
    {
        // How far a blow and the spell or the breath that fills an area are heard, along the way.
        public const float BlowMeters = 30f;
        public const float BlastMeters = 45f;
        private const float MessengerMeters = 80f;
        // How close to those it fetches a messenger is understood.
        private const float CallMeters = 5f;
        // They don't listen all the time: the way to each room takes a moment to find.
        private const double ListenSeconds = 3d;
        // How long those who heard something take to set off.
        private const double ReactionSeconds = 1.5d;
        private const double AnsweringSeconds = .6d;
        // They run until they are this close to a foe.
        private const float RunningMeters = 6f;
        // They know the way to the fight for this long.
        private const double LongestRunSeconds = 20d;
        // One that didn't get to the others by then gives up.
        private const double LongestErrandSeconds = 40d;
        // Nobody comes right at the start of a fight, nor right after others did or a messenger was stopped.
        private const double OpeningSeconds = 3d;
        private const double CalmSeconds = 25d;
        private const double AnnouncedSeconds = 4d;

        private readonly OverworldEncounter Encounter;
        // The loudest noise since anybody last listened. Null for none.
        private PlayerCharacter NoiseMaker;
        private float NoiseMeters;
        private double ListenRemaining;
        private double CalmRemaining;
        // Those who are about to come.
        private List<PlayerCharacter> ListComing;
        private double ReactionRemaining;
        // Where in the world they go.
        private Vector3 CalledPlace;
        // The one on its way to fetch others, and them. Null without one.
        private PlayerCharacter Messenger;
        private List<PlayerCharacter> ListHelper;
        private double ErrandRemaining;
        // Those who are on their way from another room.
        private readonly List<PlayerCharacter> ListRunner;
        private double RunRemaining;
        // The last ones who came, shown for a while.
        private List<PlayerCharacter> ListLastArrival;
        private double AnnouncementRemaining;
        // How long the meeting of two fights is still announced.
        private double MeetingRemaining;

        public ActionReinforcements(OverworldEncounter Encounter)
        {
            this.Encounter = Encounter;
            ListComing = new List<PlayerCharacter>();
            ListHelper = new List<PlayerCharacter>();
            ListRunner = new List<PlayerCharacter>();
            ListLastArrival = new List<PlayerCharacter>();
            CalmRemaining = OpeningSeconds;
        }

        public void NoteNoise(PlayerCharacter Source, float Meters)
        {
            if (NoiseMaker == null || Meters > NoiseMeters)
            {
                NoiseMaker = Source;
                NoiseMeters = Meters;
            }
        }

        public bool IsMessenger(PlayerCharacter Combatant)
        {
            return Messenger == Combatant;
        }

        // True for one that comes from another room, until it is there.
        public bool IsRunningIn(PlayerCharacter Combatant)
        {
            return ListRunner.Contains(Combatant);
        }

        // True while a messenger is on its way, or those who come to the fight.
        public bool IsAnybodyOnTheWay()
        {
            return Messenger != null || ListComing.Count > 0 || (ListRunner.Count > 0 && RunRemaining > 0d);
        }

        // The one on its way to fetch others. Null without one.
        public PlayerCharacter GetMessenger()
        {
            return Messenger;
        }

        // Those who just came, empty after a while.
        public List<PlayerCharacter> GetAnnouncedArrivals()
        {
            return ListLastArrival;
        }

        // True just after another fight came to this one.
        public bool IsMeetingAnnounced()
        {
            return MeetingRemaining > 0d;
        }

        // True when the combatant knows others it could fetch, and nobody else is on the way to them.
        public bool HasHelpToFetch(PlayerCharacter Combatant)
        {
            return Encounter.IsOpenToOthers && Messenger == null && ListComing.Count == 0 && CalmRemaining <= 0d && CanBeFaced(GetHelpers(Combatant));
        }

        public void SendMessenger(PlayerCharacter Combatant)
        {
            Messenger = Combatant;
            ListHelper = GetHelpers(Combatant);
            ErrandRemaining = LongestErrandSeconds;
            Encounter.Fight.Report(new CombatLogLine().AddCombatant(Combatant).AddText(" runs to fetch help."));
        }

        // The one the messenger goes to: a way leads there.
        public PlayerCharacter GetCalledHelper()
        {
            return ListHelper[0];
        }

        // The creature is out of the fight.
        public void Forget(PlayerCharacter Leaver)
        {
            ListRunner.Remove(Leaver);
            ListLastArrival.Remove(Leaver);
            if (Messenger == Leaver)
            {
                Messenger = null;
            }
        }

        // They are announced, and give heart to those whose leader fell.
        public void NoteArrival(List<PlayerCharacter> ListArrival)
        {
            ListLastArrival = ListArrival;
            ListRunner.AddRange(ListArrival);
            RunRemaining = LongestRunSeconds;
            AnnouncementRemaining = AnnouncedSeconds;
            CalmRemaining = CalmSeconds;
            Encounter.Action.Morale.WelcomeArrival(ListArrival);
        }

        // Those of another fight are in this one now. They are many enough: nobody else comes for a while.
        public void NoteMeeting(List<PlayerCharacter> ListNewcomer)
        {
            MeetingRemaining = AnnouncedSeconds;
            CalmRemaining = CalmSeconds;
            Encounter.Action.Morale.WelcomeArrival(ListNewcomer);
        }

        public void Update(double Seconds)
        {
            MeetingRemaining -= Seconds;
            RunRemaining -= Seconds;
            AnnouncementRemaining -= Seconds;
            if (AnnouncementRemaining <= 0d && ListLastArrival.Count > 0)
            {
                ListLastArrival = new List<PlayerCharacter>();
            }

            for (int R = ListRunner.Count - 1; R >= 0; R--)
            {
                PlayerCharacter NearestHostile = Encounter.Fight.NearestHostile(ListRunner[R]);
                if (NearestHostile == null || ListRunner[R].CurrentHP <= 0 || CombatFrame.Distance(ListRunner[R], NearestHostile) <= RunningMeters * PracticeMath.UnitsPerMeter)
                {
                    ListRunner.RemoveAt(R);
                }
            }

            FollowMessenger(Seconds);
            if (ListComing.Count > 0)
            {
                ReactionRemaining -= Seconds;
                if (ReactionRemaining <= 0d)
                {
                    List<PlayerCharacter> ListArrival = ListComing;
                    ListComing = new List<PlayerCharacter>();
                    Encounter.TakeIn(ListArrival);
                }

                return;
            }

            CalmRemaining -= Seconds;
            ListenRemaining -= Seconds;
            if (NoiseMaker != null && ListenRemaining <= 0d)
            {
                Listen();
            }
        }

        private void Listen()
        {
            List<PlayerCharacter> ListListener = new List<PlayerCharacter>();
            if (Encounter.IsOpenToOthers && CalmRemaining <= 0d)
            {
                ListListener = WorldStream.DungeonPlaces.GetListeners(NoiseMaker, NoiseMeters * PracticeMath.UnitsPerMeter);
            }

            PlayerCharacter HeardFighter = NoiseMaker;
            NoiseMaker = null;
            ListenRemaining = ListenSeconds;
            if (CanBeFaced(ListListener))
            {
                Call(ListListener, HeardFighter, ReactionSeconds);
            }
        }

        // KnownFighter: one of the fight, whose place they know.
        private void Call(List<PlayerCharacter> ListListener, PlayerCharacter KnownFighter, double Seconds)
        {
            ListComing = ListListener;
            CalledPlace = ArenaGround.GetWorldPosition(KnownFighter);
            ReactionRemaining = Seconds;
        }

        private void FollowMessenger(double Seconds)
        {
            if (Messenger == null)
            {
                return;
            }

            ErrandRemaining -= Seconds;
            PlayerCharacter CalledHelper = GetCalledHelper();
            // Those who heard the fight or saw it are in it already.
            bool HasJoined = CalledHelper.Combat.CombatEncounter == Encounter;
            if (Messenger.CurrentHP <= 0 || CalledHelper.CurrentHP <= 0 || ErrandRemaining <= 0d)
            {
                Messenger = null;
                CalmRemaining = CalmSeconds;
            }
            else if (HasJoined || CombatFrame.Distance(Messenger, CalledHelper) <= CallMeters * PracticeMath.UnitsPerMeter)
            {
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Messenger).AddText(" comes back with help."));
                // It tells them where it left its foes.
                PlayerCharacter ToldFoe = Encounter.Fight.NearestHostile(Messenger);
                Messenger = null;
                if (ToldFoe != null)
                {
                    Call(ListHelper, ToldFoe, AnsweringSeconds);
                }
            }
        }

        private List<PlayerCharacter> GetHelpers(PlayerCharacter Combatant)
        {
            return WorldStream.DungeonPlaces.GetListeners(Combatant, MessengerMeters * PracticeMath.UnitsPerMeter);
        }

        // Those who heard the fight or were fetched, and come too late for it, still go and see.
        public void End()
        {
            foreach (PlayerCharacter Listener in ListComing)
            {
                if (Listener.Combat.CombatEncounter == null && Listener.CurrentHP > 0)
                {
                    CharacterJourney.QueueWalk(Listener, ArenaGround.GetLocalPosition(Listener, CalledPlace), Listener.SharedMapContex.CurrentMapInfo);
                }
            }

            ListComing = new List<PlayerCharacter>();
        }

        // True when those who still stand against the player and these are together no more than a severe fight for its group, less what its wounds take away. Measured on many
        // fights: any more, and a fight that was meant to be fair is lost one time out of four.
        private bool CanBeFaced(List<PlayerCharacter> ListListener)
        {
            if (ListListener.Count == 0)
            {
                return false;
            }

            int CharacterCount = 0;
            int LevelSum = 0;
            float LifeShareSum = 0f;
            List<PlayerCharacter> ListAdversary = new List<PlayerCharacter>(ListListener);
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant.Combat.Owner != null || Combatant.CurrentHP <= 0)
                {
                    continue;
                }

                if (Encounter.Action.IsOnPlayersSide(Combatant))
                {
                    CharacterCount++;
                    LevelSum += Combatant.Level;
                    LifeShareSum += Convert.ToSingle(Combatant.CurrentHP) / Combatant.MaxHP;
                }
                else
                {
                    ListAdversary.Add(Combatant);
                }
            }

            if (CharacterCount == 0)
            {
                return false;
            }

            int GroupLevel = Convert.ToInt32(MathF.Round(LevelSum / Convert.ToSingle(CharacterCount)));
            int Experience = 0;
            foreach (PlayerCharacter Adversary in ListAdversary)
            {
                int CountedLevel = Math.Clamp(Adversary.Level, GroupLevel - EncounterBudget.LevelSpan, GroupLevel + EncounterBudget.LevelSpan);
                Experience += EncounterBudget.GetCreatureExperience(CountedLevel, GroupLevel);
            }

            return Experience <= EncounterBudget.GetExperience(EncounterBudget.Threats.Severe, CharacterCount) * LifeShareSum / CharacterCount;
        }
    }
}
