using System.Collections.Generic;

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

        // WatchingCharacter: the one of the player the scene plays for. Lot: the building whose workers the scene names.
        public SceneCast(PlayerCharacter WatchingCharacter, BuildingZone Lot)
        {
            this.WatchingCharacter = WatchingCharacter;
            this.Lot = Lot;
        }

        // Null when nobody answers to the name in the loaded world.
        public PlayerCharacter GetCharacter(string WorldName)
        {
            if (WorldName == PlayerName)
            {
                return WatchingCharacter;
            }

            foreach (TownPerson.Jobs NamedJob in TownPerson.ListJobOrder)
            {
                if (NamedJob != TownPerson.Jobs.None && TownPerson.GetJobName(NamedJob) == WorldName)
                {
                    return WorkSchedule.FindWorkerOnDuty(NamedJob, Lot);
                }
            }

            return WorldStream.Slot.Logic.FindLoadedPerson(new WorldPersonReference(WorldName, string.Empty));
        }

        // Every character the scenes name is there, free, and named only once.
        public bool IsReady(SceneChain Chain)
        {
            HashSet<PlayerCharacter> SetCharacter = new HashSet<PlayerCharacter>();
            foreach (string WorldName in Chain.GetWorldNames())
            {
                PlayerCharacter NamedCharacter = GetCharacter(WorldName);
                if (NamedCharacter == null || !IsFree(NamedCharacter) || !SetCharacter.Add(NamedCharacter))
                {
                    return false;
                }
            }

            return true;
        }

        // Nothing holds the character that a scene couldn't end cleanly.
        private static bool IsFree(PlayerCharacter Character)
        {
            CharacterMovement Movement = Character.Movement;
            bool HasBody = Character.Animation.BodyModel != null && !Character.Animation.LoadingBody;
            bool InFight = Character.Combat.CombatEncounter != null || Character.Combat.InPractice || Character.Combat.Incapacitated;
            bool Elsewhere = Character.SceneHold != null || Character.DungeonMind != null || Character.Life.Away.Busy;
            bool InMotion = Movement.HandingItem || Movement.Pickup.Active || Movement.BedRest.Active || Movement.Swimming.Active;
            bool OffGround = Movement.CurrentPose == Pose.Climb || Movement.CurrentPose == Pose.MidAir;
            return HasBody && !InFight && !Elsewhere && !InMotion && !OffGround;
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
