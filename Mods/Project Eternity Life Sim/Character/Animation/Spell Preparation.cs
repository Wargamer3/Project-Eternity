using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell user that gathers its spell and holds it between its hands while the others react to it, until the spell leaves them or is lost.
    public sealed class SpellPreparation
    {
        private const string GatherClipPrefix = "Spell Prepare ";
        private const string HoldClipPrefix = "Spell Hold ";
        private const string BurstClipPrefix = "Spell Interrupted ";

        private static readonly List<string> ListBothHands = new List<string> { "RightHand", "LeftHand" };
        private static readonly List<string> ListLeftHand = new List<string> { "LeftHand" };

        private readonly PlayerCharacter Character;
        // It gathers a spell, and holds it.
        public bool IsHeld { get; private set; }
        // Null for a body without the clip, as that of a creature: it waits as it is.
        private string HeldClip;

        public SpellPreparation(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        // Reads its clips before a fight needs them.
        public void PrepareClips(string HandsName)
        {
            foreach (string ClipPrefix in new string[] { GatherClipPrefix, HoldClipPrefix, BurstClipPrefix })
            {
                Character.Animation.BodyModel.PrepareAnimation(CharacterAnimation.FindClip(Character.Animation.BodyModel, ClipPrefix + HandsName));
            }
        }

        public bool OwnsPose()
        {
            return HeldClip != null && Character.Animation.BodyModel != null && Character.Animation.BodyModel.ActiveAnimationName == HeldClip;
        }

        // Look: null for a spell that isn't seen.
        public void Begin(string HandsName, Spell GatheredSpell, SpellLook Look)
        {
            IsHeld = true;
            string PrepareClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, GatherClipPrefix + HandsName);
            HeldClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, HoldClipPrefix + HandsName);
            if (PrepareClip != null)
            {
                Character.Animation.PlayCombatMotion(PrepareClip);
            }

            List<string> ListFreeHand = ListLeftHand;
            if (HandsName == "Unarmed")
            {
                ListFreeHand = ListBothHands;
            }

            Character.Animation.SpellGlow.Start(ListFreeHand, GatheredSpell, Look);
        }

        // The spell leaves the hands, or is lost: the body goes on with the motion of the spell, or with what it was doing.
        public void End()
        {
            if (!IsHeld)
            {
                return;
            }

            if (OwnsPose())
            {
                Character.Animation.StartCombatTransition();
            }

            IsHeld = false;
            HeldClip = null;
            Character.Animation.SpellGlow.Stop();
        }

        // The spell goes off in the hands that held it, or that were about to.
        public void Burst(string HandsName)
        {
            if (IsHeld)
            {
                Character.Animation.SpellGlow.Flash();
            }

            End();
            string BurstClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, BurstClipPrefix + HandsName);
            if (BurstClip != null)
            {
                Character.Animation.PlayCombatMotion(BurstClip);
            }
        }

        // True while it holds a spell: this motion then picks the clip of the body.
        public bool PlayClip()
        {
            if (!IsHeld)
            {
                return false;
            }

            if (Character.Combat.CombatEncounter == null)
            {
                End();
                return false;
            }

            if (HeldClip == null)
            {
                return false;
            }

            Character.Animation.HoldFightClip(HeldClip);
            return true;
        }
    }
}
