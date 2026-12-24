using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Finds the characters of the world a scene names: the player, whoever is on duty in the building for a job such as Innkeeper, or one person by the key
    /// the world editor gives, town/&lt;id&gt; or character/&lt;guid&gt;.
    /// </summary>
    public sealed class SceneCast
    {
        private const string PlayerName = "Player";

        private readonly PlayerCharacter WatchingCharacter;
        private readonly BuildingZone Lot;
        // Whoever was found first keeps the role, even once the shift that gave it ends.
        private readonly Dictionary<string, PlayerCharacter> DicCharacterByWorldName;

        // WatchingCharacter: the one of the player the scene plays for. Lot: the building whose workers the scene names, or null outside of one.
        public SceneCast(PlayerCharacter WatchingCharacter, BuildingZone Lot)
        {
            this.WatchingCharacter = WatchingCharacter;
            this.Lot = Lot;
            DicCharacterByWorldName = new Dictionary<string, PlayerCharacter>();
        }

        // Null when nobody answers to the name in the loaded world.
        public PlayerCharacter GetCharacter(string WorldName)
        {
            PlayerCharacter NamedCharacter;
            if (!DicCharacterByWorldName.TryGetValue(WorldName, out NamedCharacter))
            {
                NamedCharacter = FindCharacter(WorldName);
                if (NamedCharacter != null)
                {
                    DicCharacterByWorldName.Add(WorldName, NamedCharacter);
                }
            }

            return NamedCharacter;
        }

        private PlayerCharacter FindCharacter(string WorldName)
        {
            if (WorldName == PlayerName)
            {
                return WatchingCharacter;
            }

            foreach (TownPerson.Jobs NamedJob in TownPerson.ListJobOrder)
            {
                if (NamedJob != TownPerson.Jobs.None && TownPerson.GetJobName(NamedJob) == WorldName)
                {
                    if (Lot == null)
                    {
                        return null;
                    }

                    return WorkSchedule.FindWorkerOnDuty(NamedJob, Lot);
                }
            }

            return WorldStream.Slot.Logic.FindLoadedPerson(new WorldPersonReference(WorldName, string.Empty));
        }

        // The names a scene can use here, for the Scene Workbench to offer: the player, the jobs of the building and whoever is inside.
        public void AddWorldNames(SceneViewCast ViewCast)
        {
            if (WatchingCharacter != null)
            {
                ViewCast.AddWorldName(PlayerName, PlayerName + " (" + WatchingCharacter.Name + " now)");
            }

            if (Lot == null)
            {
                return;
            }

            foreach (TownPerson.Jobs NamedJob in TownPerson.ListJobOrder)
            {
                if (NamedJob != TownPerson.Jobs.None && HasWorker(NamedJob))
                {
                    ViewCast.AddWorldName(TownPerson.GetJobName(NamedJob), TownPerson.GetJobName(NamedJob) + " (whoever is on duty)");
                }
            }

            foreach (ZoneFootprint Footprint in Lot.Footprints)
            {
                foreach (PlayerCharacter Visitor in Footprint.Chunk.People)
                {
                    if (Visitor != WatchingCharacter && Lot.Contains(Footprint.Chunk, Visitor.Position.X, Visitor.Position.Y))
                    {
                        ViewCast.AddWorldName(WorldLogic.GetPersonKey(Visitor), Visitor.Name + " (always this person)");
                    }
                }
            }
        }

        private bool HasWorker(TownPerson.Jobs NamedJob)
        {
            foreach (TownPerson Resident in TownLife.Book.People)
            {
                if (Resident.Job == NamedJob && Resident.WorkLotId == Lot.Id)
                {
                    return true;
                }
            }

            return false;
        }

        // Why the scenes can't play now: someone they name isn't there, is busy, or is named twice. Empty when everyone is ready.
        public string GetRefusal(SceneChain Chain)
        {
            HashSet<PlayerCharacter> SetCharacter = new HashSet<PlayerCharacter>();
            foreach (string WorldName in Chain.GetWorldNames())
            {
                PlayerCharacter NamedCharacter = GetCharacter(WorldName);
                if (NamedCharacter == null)
                {
                    return "Nobody here is " + WorldName + ".";
                }
                if (!IsFree(NamedCharacter))
                {
                    return GetBusyRefusal(NamedCharacter);
                }
                if (!SetCharacter.Add(NamedCharacter))
                {
                    return NamedCharacter.Name + " has two roles in the scene.";
                }
            }

            return string.Empty;
        }

        public static string GetBusyRefusal(PlayerCharacter BusyCharacter)
        {
            return BusyCharacter.Name + " is busy.";
        }

        // Nothing holds the character that a scene couldn't end cleanly. A motion that is about to end by itself doesn't count.
        private static bool IsFree(PlayerCharacter Character)
        {
            CharacterMovement Movement = Character.Movement;
            bool InFight = Character.Combat.CombatEncounter != null || Character.Combat.InPractice || Character.Combat.Incapacitated;
            bool Elsewhere = Character.SceneHold != null || Character.DungeonMind != null || Character.Life.Away.Busy;
            return !InFight && !Elsewhere && !Movement.BedRest.Active && !Movement.Swimming.Active && Movement.CurrentPose != Pose.Climb;
        }

        // The first character of the scenes who is still landing from a jump, handing or picking up an item, or whose body is being read. Null when none is.
        public PlayerCharacter GetCharacterInMotion(SceneChain Chain)
        {
            foreach (string WorldName in Chain.GetWorldNames())
            {
                PlayerCharacter NamedCharacter = GetCharacter(WorldName);
                CharacterMovement Movement = NamedCharacter.Movement;
                bool HasBody = NamedCharacter.Animation.BodyModel != null && !NamedCharacter.Animation.LoadingBody;
                if (!HasBody || Movement.HandingItem || Movement.Pickup.Active || Movement.CurrentPose == Pose.MidAir)
                {
                    return NamedCharacter;
                }
            }

            return null;
        }

        // Which animation of the scenes the body of a character doesn't have. Empty when it has them all.
        public string GetMissingClip(SceneChain Chain)
        {
            foreach (string WorldName in Chain.GetWorldNames())
            {
                PlayerCharacter NamedCharacter = GetCharacter(WorldName);
                foreach (string SceneClip in Chain.GetClips(WorldName))
                {
                    if (SceneClip.Length > 0 && !HasClip(NamedCharacter.Animation.BodyModel, SceneClip))
                    {
                        return NamedCharacter.Name + " has no animation named " + SceneClip + ".";
                    }
                }
            }

            return string.Empty;
        }

        private static bool HasClip(LifeSimModel CharacterBody, string ClipName)
        {
            foreach (string AnimationName in CharacterBody.AnimationNames)
            {
                if (AnimationName == ClipName)
                {
                    return true;
                }
            }

            return false;
        }

        // Starts reading the animations of the scenes in the background. True once they are all read.
        public bool ReadClips(SceneChain Chain)
        {
            bool HasReadClips = true;
            foreach (string WorldName in Chain.GetWorldNames())
            {
                LifeSimModel CharacterBody = GetCharacter(WorldName).Animation.BodyModel;
                foreach (string SceneClip in Chain.GetClips(WorldName))
                {
                    if (!CharacterBody.HasReadAnimation(SceneClip))
                    {
                        CharacterBody.PrepareAnimation(SceneClip);
                        HasReadClips = false;
                    }
                }
            }

            return HasReadClips;
        }
    }
}
