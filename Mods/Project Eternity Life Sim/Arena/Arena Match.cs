using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The rules of an Outpost match: the teams of the world's bases fight, the dead come back in their base after a delay,
    // each held outpost earns its team points every second, and the first team to reach PointsToWin wins.
    // A base lays eggs. A fighter who walks into its base picks one up, and carrying it into an empty outpost sets it there.
    // The egg hatches after HatchSeconds while no enemy stands in the outpost; its team then holds the outpost, guarded by
    // the creature that came out. Killing the creature empties the outpost. A team spends its points on deployables, which slows its way to the win.
    public sealed class ArenaMatch
    {
        public readonly ArenaFight Fight;
        public readonly List<ArenaTeam> ListTeam;
        public readonly List<ArenaOutpost> ListOutpost;
        public readonly ArenaDeployments Deployments;
        // Fighters who joined or came back to life, for the game to put in their base.
        public readonly List<ArenaFighter> ListFighterToPlace;
        // Outposts whose egg just hatched, for the game to make their guardian's body.
        public readonly List<ArenaOutpost> ListOutpostToHatch;
        public int PointsToWin = 500;
        public float PointsPerOutpostPerSecond = 1f;
        public double RespawnSeconds = 5d;
        public float SecondsPerEgg = 10f;
        public int MaximumEggsInBase = 3;
        public double HatchSeconds = 10d;
        public double AuraPulseSeconds = 1d;
        private double AuraPulseRemaining;
        private ArenaTeam Winner;

        public ArenaMatch(List<WorldArea> ListArea)
        {
            ListTeam = new List<ArenaTeam>();
            ListOutpost = new List<ArenaOutpost>();
            ListFighterToPlace = new List<ArenaFighter>();
            ListOutpostToHatch = new List<ArenaOutpost>();
            Deployments = new ArenaDeployments();
            AuraPulseRemaining = 0d;
            Winner = null;
            foreach (WorldArea ActiveArea in ListArea)
            {
                if (ActiveArea.Role == WorldArea.Roles.Base && GetTeam(ActiveArea.Team) == null)
                {
                    ListTeam.Add(new ArenaTeam(ActiveArea.Team, ActiveArea));
                }
                else if (ActiveArea.Role == WorldArea.Roles.Outpost)
                {
                    ListOutpost.Add(new ArenaOutpost(ActiveArea));
                }
            }

            CombatRelations Relations = new CombatRelations();
            for (int T = 0; T < ListTeam.Count; T++)
            {
                for (int O = T + 1; O < ListTeam.Count; O++)
                {
                    Relations.SetFactionDisposition(ListTeam[T].Name, ListTeam[O].Name, CombatDisposition.Hostile);
                }
            }

            Fight = new ArenaFight(Relations);
        }

        // Whether the areas hold a base for at least two teams.
        public static bool CanHost(List<WorldArea> ListArea)
        {
            List<string> ListTeamName = new List<string>();
            foreach (WorldArea ActiveArea in ListArea)
            {
                if (ActiveArea.Role == WorldArea.Roles.Base && ActiveArea.Team.Length > 0 && !ListTeamName.Contains(ActiveArea.Team))
                {
                    ListTeamName.Add(ActiveArea.Team);
                }
            }

            return ListTeamName.Count >= 2;
        }

        public ArenaTeam GetTeam(string TeamName)
        {
            foreach (ArenaTeam ActiveTeam in ListTeam)
            {
                if (ActiveTeam.Name == TeamName)
                {
                    return ActiveTeam;
                }
            }

            return null;
        }

        public ArenaTeam GetSmallestTeam()
        {
            ArenaTeam SmallestTeam = ListTeam[0];
            foreach (ArenaTeam ActiveTeam in ListTeam)
            {
                if (ActiveTeam.ListFighter.Count < SmallestTeam.ListFighter.Count)
                {
                    SmallestTeam = ActiveTeam;
                }
            }

            return SmallestTeam;
        }

        // Adds the body to the team at full health. The game puts it in the team's base.
        public ArenaFighter Join(PlayerCharacter Character, ArenaTeam Team, ArenaWeapon StartingWeapon)
        {
            ArenaFighter NewFighter = Fight.Join(Character, Team.Name, StartingWeapon);
            Team.ListFighter.Add(NewFighter);
            Character.Combat.Dead = false;
            Character.CurrentHP = Character.MaxHP;
            ListFighterToPlace.Add(NewFighter);
            return NewFighter;
        }

        // Makes the body the guardian of the outpost its team holds, with the creature's hit points and weapon. It does not come back when killed.
        public ArenaFighter AddGuardian(ArenaOutpost Outpost, PlayerCharacter Body, ArenaWeapon GuardianWeapon, int HitPoints)
        {
            ArenaFighter NewGuardian = Fight.Join(Body, Outpost.GetHolder().Name, GuardianWeapon);
            NewGuardian.Respawns = false;
            NewGuardian.SwingsOnItsOwn = true;
            Body.Combat.Dead = false;
            Body.MaxHP = HitPoints;
            Body.CurrentHP = HitPoints;
            Outpost.SetGuardian(NewGuardian);
            return NewGuardian;
        }

        public Vector2 GetSpawnPoint(ArenaFighter Fighter)
        {
            return GetTeam(Fighter.Team).GetSpawnPoint(Fighter);
        }

        public int CountHeldBy(ArenaTeam Team)
        {
            int Held = 0;
            foreach (ArenaOutpost ActiveOutpost in ListOutpost)
            {
                if (ActiveOutpost.IsHeldBy(Team))
                {
                    Held++;
                }
            }

            return Held;
        }

        public bool HasWinner()
        {
            return Winner != null;
        }

        public ArenaTeam GetWinner()
        {
            return Winner;
        }

        public void Update(double Seconds)
        {
            if (Winner != null)
            {
                return;
            }

            UpdateAbilities(Seconds);
            UpdateAuras(Seconds);
            Fight.Update(Seconds);
            Deployments.Update(Seconds, Fight);
            UpdateGuardians();
            UpdateOwnSwings();
            UpdateRespawns(Seconds);
            UpdateEggs(Seconds);
            foreach (ArenaTeam ActiveTeam in ListTeam)
            {
                ActiveTeam.EarnPoints((float)Seconds, CountHeldBy(ActiveTeam), PointsPerOutpostPerSecond);
                if (Winner == null && ActiveTeam.Points >= PointsToWin)
                {
                    Winner = ActiveTeam;
                }
            }
        }

        // Uses the ability the class gives in the slot, when the body lives and the ability is ready. False when it was not used.
        public bool UseAbility(ArenaFighter User, int Slot)
        {
            if (Winner != null || User.IsDead() || Slot >= User.ListAbility.Count)
            {
                return false;
            }

            ArenaAbility SlotAbility = User.ListAbility[Slot];
            if (!SlotAbility.IsReady())
            {
                return false;
            }

            CharacterCapability Capability = SlotAbility.Capability;
            Capability.Init(User.Character.SharedMapContex);
            if (!Capability.ListActionEffect[0].CanActivate(Capability))
            {
                return false;
            }

            Capability.ActivateFromMenu();
            SlotAbility.StartCooldown();
            return true;
        }

        // Puts the deployable down in front of the body, paid by its team. Null when the match is over or the team cannot pay.
        public ArenaPlacedDeployable PlaceDeployable(ArenaFighter Placer, ArenaDeployable Deployable)
        {
            if (Winner != null)
            {
                return null;
            }

            return Deployments.Place(Placer, GetTeam(Placer.Team), Deployable);
        }

        private void UpdateAbilities(double Seconds)
        {
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                foreach (ArenaAbility ActiveAbility in ActiveFighter.ListAbility)
                {
                    ActiveAbility.AdvanceCooldown(Seconds);
                }
            }
        }

        // Every AuraPulseSeconds the auras start over: each living body's traits give their bonuses to the allies around it.
        private void UpdateAuras(double Seconds)
        {
            AuraPulseRemaining -= Seconds;
            if (AuraPulseRemaining > 0d)
            {
                return;
            }

            AuraPulseRemaining += AuraPulseSeconds;
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                ActiveFighter.AuraDamageBonus = 0;
                ActiveFighter.AuraDamageReduction = 0;
            }

            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            Params.ArenaContext.Match = this;
            foreach (ArenaFighter AuraSource in Fight.ListFighter)
            {
                if (AuraSource.IsDead())
                {
                    continue;
                }

                foreach (BaseAutomaticSkill TraitSkill in AuraSource.Character.GetTraitSkills())
                {
                    Params.BattleContext.Self = AuraSource.Character;
                    Params.BattleContext.Opponent = null;
                    Params.BattleContext.Roll = null;
                    if (TraitSkill.CanAddSkillEffectsToTarget(LifeSimRequirement.ArenaAuraPulseRequirementName))
                    {
                        TraitSkill.AddSkillEffectsToTarget(LifeSimRequirement.ArenaAuraPulseRequirementName);
                    }
                }
            }

            Params.ArenaContext.Match = null;
        }

        // A body that just died starts its wait; one whose wait is over comes back at full health, to be put in its base.
        private void UpdateRespawns(double Seconds)
        {
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                if (!ActiveFighter.IsDead() || !ActiveFighter.Respawns)
                {
                    continue;
                }

                if (!ActiveFighter.AwaitingRespawn)
                {
                    // The egg falls with its carrier and is lost.
                    ActiveFighter.CarriesEgg = false;
                    ActiveFighter.AwaitingRespawn = true;
                    ActiveFighter.RespawnRemaining = RespawnSeconds;
                    continue;
                }

                ActiveFighter.RespawnRemaining -= Seconds;
                if (ActiveFighter.RespawnRemaining <= 0d)
                {
                    Revive(ActiveFighter);
                }
            }
        }

        // A killed guardian leaves the fight and its outpost empty.
        private void UpdateGuardians()
        {
            foreach (ArenaOutpost ActiveOutpost in ListOutpost)
            {
                if (!ActiveOutpost.HasGuardian())
                {
                    continue;
                }

                ArenaFighter Guardian = ActiveOutpost.GetGuardian();
                if (Guardian.IsDead())
                {
                    ActiveOutpost.FallenGuardian = Guardian.Character;
                    ActiveOutpost.Lose();
                    Fight.Leave(Guardian);
                }
            }
        }

        // A body that swings on its own turns to the nearest enemy its weapon reaches and swings.
        private void UpdateOwnSwings()
        {
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                if (!ActiveFighter.SwingsOnItsOwn || ActiveFighter.IsDead() || !ActiveFighter.Character.RealTimeAction.IsFree())
                {
                    continue;
                }

                ArenaFighter Target = GetNearestEnemyInReach(ActiveFighter);
                if (Target != null)
                {
                    ArenaSwingArc.Face(ActiveFighter.Character, Target.Character);
                    Fight.StartSwing(ActiveFighter.Character);
                }
            }
        }

        private ArenaFighter GetNearestEnemyInReach(ArenaFighter Attacker)
        {
            ArenaFighter NearestEnemy = null;
            float NearestDistance = float.MaxValue;
            Vector3 AttackerPosition = ArenaGround.GetWorldPosition(Attacker.Character);
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                if (ActiveFighter.IsDead() || !Fight.Relations.IsHostile(Attacker.Character, ActiveFighter.Character))
                {
                    continue;
                }

                if (!ArenaSwingArc.IsWithinReach(Attacker.Character, Attacker.Weapon, ActiveFighter.Character))
                {
                    continue;
                }

                float Distance = Vector3.DistanceSquared(AttackerPosition, ArenaGround.GetWorldPosition(ActiveFighter.Character));
                if (Distance < NearestDistance)
                {
                    NearestEnemy = ActiveFighter;
                    NearestDistance = Distance;
                }
            }

            return NearestEnemy;
        }

        // Bases lay eggs, fighters pick them up in their base and set them in empty outposts, and uncontested eggs hatch.
        private void UpdateEggs(double Seconds)
        {
            foreach (ArenaTeam ActiveTeam in ListTeam)
            {
                ActiveTeam.ProduceEggs((float)Seconds, SecondsPerEgg, MaximumEggsInBase);
            }

            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                if (ActiveFighter.IsDead() || !ActiveFighter.Respawns)
                {
                    continue;
                }

                ArenaTeam FighterTeam = GetTeam(ActiveFighter.Team);
                if (!ActiveFighter.CarriesEgg)
                {
                    if (FighterTeam.Eggs > 0 && ActiveFighter.IsInside(FighterTeam.Base))
                    {
                        FighterTeam.Eggs--;
                        ActiveFighter.CarriesEgg = true;
                    }

                    continue;
                }

                foreach (ArenaOutpost ActiveOutpost in ListOutpost)
                {
                    if (ActiveOutpost.IsEmpty() && !ActiveOutpost.HasEgg() && ActiveFighter.IsInside(ActiveOutpost.Area))
                    {
                        ActiveOutpost.PlaceEgg(FighterTeam, HatchSeconds);
                        ActiveFighter.CarriesEgg = false;
                        break;
                    }
                }
            }

            foreach (ArenaOutpost ActiveOutpost in ListOutpost)
            {
                if (!ActiveOutpost.HasEgg() || IsContested(ActiveOutpost))
                {
                    continue;
                }

                ActiveOutpost.HatchRemaining -= Seconds;
                if (ActiveOutpost.HatchRemaining <= 0d)
                {
                    ActiveOutpost.Take(ActiveOutpost.GetEggTeam());
                    ActiveOutpost.ClearEgg();
                    ListOutpostToHatch.Add(ActiveOutpost);
                }
            }
        }

        // Whether a living enemy of the egg's team stands in the outpost.
        public bool IsContested(ArenaOutpost Outpost)
        {
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                if (!ActiveFighter.IsDead() && ActiveFighter.Team != Outpost.GetEggTeam().Name && ActiveFighter.IsInside(Outpost.Area))
                {
                    return true;
                }
            }

            return false;
        }

        private void Revive(ArenaFighter Fighter)
        {
            PlayerCharacter Body = Fighter.Character;
            Fighter.AwaitingRespawn = false;
            Fighter.RespawnRemaining = 0d;
            Body.Combat.Dead = false;
            Body.CurrentHP = Body.MaxHP;
            Body.RealTimeAction.RecoveryRemaining = 0d;
            ListFighterToPlace.Add(Fighter);
        }
    }
}
