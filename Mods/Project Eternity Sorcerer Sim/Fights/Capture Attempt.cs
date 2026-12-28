using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// One try to take a creature into a blank card. The sorcerer calls it into the card in the open, until the card closes or something breaks the gesture.
    /// </summary>
    public sealed class CaptureAttempt
    {
        private const double GestureSeconds = 2d;
        private const string GestureName = "Capture";
        private const string GestureClip = "Cast One Handed Prepare";
        private const string HandEffect = "Spells/Arcane Gather";
        private const string CreatureEffect = "Spells/Arcane Body";
        private const float HandHeight = 1.4f * PracticeMath.UnitsPerMeter;
        private const float HandReach = 0.6f * PracticeMath.UnitsPerMeter;

        public readonly WildCreature Creature;
        private readonly ActionFighter CapturingFighter;

        public CaptureAttempt(ActionFighter CapturingFighter, WildCreature Creature)
        {
            this.CapturingFighter = CapturingFighter;
            this.Creature = Creature;
            CapturingFighter.Concentrate(GestureName, GestureSeconds, Creature.Body);
            CapturingFighter.Combatant.Animation.PlayActionMotion(GestureClip);
            WorldBursts.Add(HandEffect, GetHandPlace());
            WorldBursts.Add(CreatureEffect, GetEffectPlace(Creature.Body));
        }

        // A heavy blow ended the gesture before the card closed.
        public bool IsBroken()
        {
            return CapturingFighter.IsReleaseLost || (CapturingFighter.IsReleasing() && CapturingFighter.Stage != ActionFighter.Stages.Perform);
        }

        public bool IsOver()
        {
            return !CapturingFighter.IsReleasing();
        }

        // The effects count the height second.
        public static Vector3 GetEffectPlace(PlayerCharacter Body)
        {
            Vector3 WorldPoint = ArenaGround.GetWorldPosition(Body);
            return new Vector3(WorldPoint.X, WorldPoint.Z, WorldPoint.Y);
        }

        private Vector3 GetHandPlace()
        {
            Matrix Turn = CapturingFighter.Combatant.RotationMatrix;
            return GetEffectPlace(CapturingFighter.Combatant) + new Vector3(Turn.M31, 0f, Turn.M33) * HandReach + new Vector3(0f, HandHeight, 0f);
        }
    }
}
