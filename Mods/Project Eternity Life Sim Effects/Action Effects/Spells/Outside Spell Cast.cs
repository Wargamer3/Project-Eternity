using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A way to cast a spell outside a fight: the spell with its option, and the actions that make the most of it. It is cast at its user or at the allies and companions
    /// around it that it sees.
    /// </summary>
    public sealed class OutsideSpellCast
    {
        public readonly CastableSpell SpellToCast;
        public readonly int ActionsSpent;
        private readonly NavMapGameManager MapManager;

        private OutsideSpellCast(NavMapGameManager MapManager, CastableSpell SpellToCast, int ActionsSpent)
        {
            this.MapManager = MapManager;
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
        }

        /// <summary>
        /// The ways to cast the spell now: one for each option it offers, with and without its amp. Empty for a spell that does nothing outside a fight, or has no one to act on.
        /// </summary>
        public static List<OutsideSpellCast> GetCastWays(NavMapGameManager MapManager, CastableSpell SpellToCast)
        {
            List<OutsideSpellCast> ListCastWay = new List<OutsideSpellCast>();
            if (SpellToCast.SpellUser.CurrentHP <= 0 || !SpellToCast.CanCast() || !SpellToCast.CanBeginCasting())
            {
                return ListCastWay;
            }

            AddCastWays(ListCastWay, MapManager, SpellToCast);
            if (SpellToCast.CanAmp())
            {
                AddCastWays(ListCastWay, MapManager, SpellToCast.CreateAmped());
            }

            return ListCastWay;
        }

        private static void AddCastWays(List<OutsideSpellCast> ListCastWay, NavMapGameManager MapManager, CastableSpell SpellToCast)
        {
            List<string> ListCastChoice = SpellToCast.GetCastChoices();
            if (ListCastChoice.Count == 0)
            {
                ListCastChoice.Add(string.Empty);
            }

            foreach (string CastChoice in ListCastChoice)
            {
                CastableSpell ChosenSpell = SpellToCast.CreateWithChoice(CastChoice);
                bool IsAdded = false;
                // More actions make a spell stronger, or give it an area, which needs a place.
                for (int A = ChosenSpell.CastSpell.MaxActions; A >= ChosenSpell.CastSpell.MinActions && !IsAdded; A--)
                {
                    OutsideSpellCast CastWay = new OutsideSpellCast(MapManager, ChosenSpell, A);
                    if (CastWay.CanCast())
                    {
                        ListCastWay.Add(CastWay);
                        IsAdded = true;
                    }
                }
            }
        }

        private bool CanCast()
        {
            if (NeedsTarget())
            {
                return GetTargets(new List<PlayerCharacter>()).Count > 0;
            }

            return SpellToCast.CanCastOutsideEncounter(ActionsSpent);
        }

        public bool NeedsTarget()
        {
            return SpellToCast.NeedsTarget(ActionsSpent);
        }

        public int GetMaxTargets()
        {
            return SpellToCast.GetMaxTargets(ActionsSpent);
        }

        /// <summary>
        /// The creatures the spell can be cast at, besides those already chosen, the nearest first.
        /// </summary>
        public List<PlayerCharacter> GetTargets(List<PlayerCharacter> ListChosenTarget)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter NearbyCreature in GetCreaturesAround())
            {
                if (ListChosenTarget.Contains(NearbyCreature) || !CanTarget(NearbyCreature))
                {
                    continue;
                }

                int Index = 0;
                while (Index < ListTarget.Count && CombatFrame.Distance(SpellToCast.SpellUser, ListTarget[Index]) <= CombatFrame.Distance(SpellToCast.SpellUser, NearbyCreature))
                {
                    Index++;
                }

                ListTarget.Insert(Index, NearbyCreature);
            }

            return ListTarget;
        }

        public bool CanTarget(PlayerCharacter Creature)
        {
            PlayerCharacter SpellUser = SpellToCast.SpellUser;
            if ((Creature.Combat.Dead && !SpellToCast.RaisesDead(ActionsSpent)) || Creature.Combat.CombatEncounter != null)
            {
                return false;
            }

            if (Creature == SpellUser)
            {
                if (!SpellToCast.CanTargetSelf(ActionsSpent))
                {
                    return false;
                }
            }
            else if (!SpellToCast.CanTargetNonHostile(ActionsSpent) || Creature.Combat.HiddenFromBattle || Creature.Combat.InPractice || !ConditionRules.SeesCreature(SpellUser, Creature))
            {
                return false;
            }

            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Creature);
            return SpellToCast.CanTargetOutsideEncounter(CreateFight(ListTarget), Creature, ActionsSpent);
        }

        // Its user, its companions, those of its party and theirs, and its allies among the people of its map.
        private List<PlayerCharacter> GetCreaturesAround()
        {
            PlayerCharacter SpellUser = SpellToCast.SpellUser;
            List<PlayerCharacter> ListCreature = new List<PlayerCharacter>();
            AddWithCompanions(ListCreature, SpellUser);
            foreach (PartyMember ActiveMember in MapManager.Home.Party.Roster)
            {
                if (ActiveMember.Body != null)
                {
                    AddWithCompanions(ListCreature, ActiveMember.Body);
                }
            }

            foreach (PlayerCharacter Resident in SpellUser.SharedMapContex.CurrentMapInfo.People)
            {
                if (!ListCreature.Contains(Resident) && MapManager.Encounters.Relations.IsAlliedForSupport(SpellUser, Resident))
                {
                    ListCreature.Add(Resident);
                }
            }

            return ListCreature;
        }

        private static void AddWithCompanions(List<PlayerCharacter> ListCreature, PlayerCharacter Master)
        {
            if (!ListCreature.Contains(Master))
            {
                ListCreature.Add(Master);
            }

            foreach (CharacterCompanion ActiveCompanion in Master.Companions.ListCompanion)
            {
                if (ActiveCompanion.IsInWorld() && !ListCreature.Contains(ActiveCompanion.Creature))
                {
                    ListCreature.Add(ActiveCompanion.Creature);
                }
            }
        }

        // Those the area of the spell can reach, its user left out.
        private List<PlayerCharacter> GetGatheredAllies()
        {
            List<PlayerCharacter> ListAlly = new List<PlayerCharacter>();
            foreach (PlayerCharacter NearbyCreature in GetCreaturesAround())
            {
                if (NearbyCreature != SpellToCast.SpellUser && !NearbyCreature.Combat.Dead && NearbyCreature.Combat.CombatEncounter == null && !NearbyCreature.Combat.InPractice)
                {
                    ListAlly.Add(NearbyCreature);
                }
            }

            return ListAlly;
        }

        // The rules of a cast need a field: the spell user and those it casts the spell at.
        private Skirmish CreateFight(List<PlayerCharacter> ListTarget)
        {
            Skirmish Fight = new Skirmish(MapManager.Encounters.Relations);
            Fight.Add(SpellToCast.SpellUser);
            foreach (PlayerCharacter SpellTarget in ListTarget)
            {
                Fight.Add(SpellTarget);
            }

            return Fight;
        }

        /// <summary>
        /// The targets are chosen: its user casts the spell at once, or begins the minutes it takes.
        /// </summary>
        public void Begin(List<PlayerCharacter> ListTarget)
        {
            PlayerCharacter SpellUser = SpellToCast.SpellUser;
            if (SpellToCast.GetHoursToCast() > 0d)
            {
                SpellUser.TimedActivity.Begin(new SpellCastActivity(this, ListTarget));
                return;
            }

            SpellUser.TimedActivity.Interrupt();
            Cast(ListTarget);
        }

        public void Cast(List<PlayerCharacter> ListTarget)
        {
            if (SpellToCast.GathersAllies(ActionsSpent))
            {
                SpellToCast.CastOutsideEncounter(CreateFight(GetGatheredAllies()), ListTarget, ActionsSpent);
                return;
            }

            SpellToCast.CastOutsideEncounter(CreateFight(ListTarget), ListTarget, ActionsSpent);
        }
    }
}
