using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The posture a combatant's AI keeps in a fight, as its leader ordered it, the hostile it should strike first and the one-time order it carries out first.
    /// The combat behaviors read it in their preconditions. Nothing in it belongs to the Pathfinder rules, and it is not saved.
    /// </summary>
    public sealed class CombatTactics
    {
        public enum Postures { Free, Charge, Defensive, Retreat, HoldPosition, Follow }

        // How far the combatant may stray from the place it holds, in meters.
        public const float LeashRadiusMeters = 3f;
        // How close the combatant stays to the character it follows, in meters.
        public const float FollowDistanceMeters = 3f;

        private Postures _Posture;
        private Vector3 HeldPlace;
        private MapInfo HeldFrame;
        private PlayerCharacter _FollowedCharacter;
        private PlayerCharacter FocusTarget;
        // The hostile it chose by itself. An order of its leader comes first.
        private PlayerCharacter PickedTarget;
        private CombatOrder PendingOrder;

        public Postures Posture { get { return _Posture; } }
        public PlayerCharacter FollowedCharacter { get { return _FollowedCharacter; } }

        public void OrderPosture(Postures Posture)
        {
            _Posture = Posture;
        }

        public void OrderHoldPosition(Vector3 Place, MapInfo Frame)
        {
            _Posture = Postures.HoldPosition;
            HeldPlace = Place;
            HeldFrame = Frame;
        }

        public void OrderFollow(PlayerCharacter Leader)
        {
            _Posture = Postures.Follow;
            _FollowedCharacter = Leader;
        }

        public void OrderFocus(PlayerCharacter Target)
        {
            FocusTarget = Target;
        }

        public void PickTarget(PlayerCharacter Target)
        {
            PickedTarget = Target;
        }

        public void ClearFocus()
        {
            FocusTarget = null;
            PickedTarget = null;
        }

        // True while the hostile its leader told it to strike first still stands.
        public bool HasFocusTarget()
        {
            return FocusTarget != null && FocusTarget.CurrentHP > 0;
        }

        // The one its leader told it to strike first, or else the one it chose. Null when it has neither.
        public PlayerCharacter GetFocusTarget()
        {
            if (HasFocusTarget())
            {
                return FocusTarget;
            }

            return PickedTarget;
        }

        public void GiveOrder(CombatOrder Order)
        {
            PendingOrder = Order;
        }

        public void CompleteOrder()
        {
            PendingOrder = null;
        }

        public bool HasOrder()
        {
            return PendingOrder != null;
        }

        public CombatOrder GetOrder()
        {
            return PendingOrder;
        }

        // The held place in the frame of Frame, where the combatant stands now.
        public Vector3 GetHeldPlace(MapInfo Frame)
        {
            if (HeldFrame == null || Frame == null || HeldFrame == Frame)
            {
                return HeldPlace;
            }

            return ChunkOrigin.Rebase(HeldPlace, HeldFrame, Frame);
        }

        public float GetLeashRadius()
        {
            return LeashRadiusMeters * PracticeMath.UnitsPerMeter;
        }

        public float GetFollowDistance()
        {
            return FollowDistanceMeters * PracticeMath.UnitsPerMeter;
        }

        // Back to fighting freely, once the fight that needed the orders is over.
        public void Reset()
        {
            _Posture = Postures.Free;
            HeldFrame = null;
            _FollowedCharacter = null;
            FocusTarget = null;
            PickedTarget = null;
            PendingOrder = null;
        }
    }
}
