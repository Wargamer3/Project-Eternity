using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a body holds itself between the blows of an action fight: its fists raised once it struck with them, and its guard, with its weapon or its bare hands.
    // A shield has a pose of its own (WeaponLocomotion).
    public sealed class ActionGuardPose
    {
        public const string GuardClipPrefix = "Guard ";
        public const string RaisedFistsClipPrefix = "Raised Fists ";
        private const float GuardBlendRate = 18f;
        private const float RaisedFistsBlendRate = 9f;
        // A body that sprints lets its arms swing.
        private const float SprintingShare = .5f;

        private readonly PlayerCharacter Character;
        private readonly ActionHeldPose RaisedFists;
        private readonly ActionHeldPose Guard;

        public ActionGuardPose(PlayerCharacter Character)
        {
            this.Character = Character;
            RaisedFists = new ActionHeldPose(RaisedFistsBlendRate);
            Guard = new ActionHeldPose(GuardBlendRate);
        }

        public void PoseBody(GltfModel BodyModel, string HandsName, float Seconds)
        {
            bool RaisesFists = KeepsFistsRaised() && Character.Movement.Locomotion.SprintBlend < SprintingShare;
            RaisedFists.PoseBody(BodyModel, RaisedFistsClipPrefix + HandsName, RaisesFists, 1f - Character.Movement.Locomotion.MovingBlend, Seconds);
            Guard.PoseBody(BodyModel, GuardClipPrefix + HandsName, IsGuardingWithoutShield(), 0f, Seconds);
        }

        // While a blow owns the whole body: it ends with its fists raised.
        public void FollowBlow()
        {
            RaisedFists.Settle(KeepsFistsRaised());
        }

        private bool KeepsFistsRaised()
        {
            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            return Encounter != null && Encounter.RealTime && Encounter.Action.GetFighter(Character).KeepsFistsRaised();
        }

        private bool IsGuardingWithoutShield()
        {
            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            return Encounter != null && Encounter.RealTime && !Character.Combat.HasShield && Encounter.Action.GetFighter(Character).IsGuarding;
        }
    }
}
