using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public interface ILifeInteractable
    {
        string InteractionName { get; }
        float InteractionWidth { get; }
        float InteractionLength { get; }
        int InteractionFloor { get; }
        bool TryGetInteractionPosition(MapInfo Area, out Vector3 Position);
    }

    /// <summary>
    /// Something near the cursor the interacting character can act on, with the life capabilities it can activate on it.
    /// </summary>
    public class InteractTarget
    {
        public string Label;
        public ILifeInteractable Target;
        public PlayerCharacter Person;
        public DroppedWeapon GroundWeapon;
        public PlayerCharacter PickingCharacter;

        // Who activates the capabilities, and the target as their activation context takes it.
        public PlayerCharacter InteractingCharacter;
        public PlaySession Session;
        public BelievedObject TargetObject;
        public Vector3 TargetUsePosition;
        public GatherNode TargetGatherNode;
        public List<CharacterCapability> ListCapability;

        public InteractTarget()
        {
            ListCapability = new List<CharacterCapability>();
        }

        // Makes a piece of furniture the target, used from where a character stands to use it.
        public void SetFurnitureTarget(MapInfo Area, FurnitureItem TargetFurniture)
        {
            Vector3 FurniturePosition = LifeKnowledge.FurniturePosition(Area, TargetFurniture, TargetFurniture.Position);
            Vector3 UsePosition = TargetFurniture.Beside();
            if (FurnitureUse.IsBed(TargetFurniture))
            {
                UsePosition = BedMotion.Approach(InteractingCharacter, TargetFurniture);
            }

            Target = TargetFurniture;
            TargetUsePosition = ChunkOrigin.PieceToChunk(Area, TargetFurniture, UsePosition);
            TargetObject = new BelievedObject();
            TargetObject.SetFurniture(Area, TargetFurniture, FurniturePosition, TargetUsePosition);
        }

        // Makes this target the one the interacting character activates the capability on.
        public void PrepareCapabilityActivation(CharacterCapability Capability)
        {
            LifeSimCharacterParams CharacterParams = InteractingCharacter.SharedMapContex;

            CharacterParams.ActivationContext.ActivatedAction = Capability;
            CharacterParams.ActivationContext.User = InteractingCharacter;
            CharacterParams.ActivationContext.Session = Session;
            CharacterParams.ActivationContext.Target = Person;
            CharacterParams.ActivationContext.TargetObject = TargetObject;
            CharacterParams.ActivationContext.TargetUsePosition = TargetUsePosition;
            CharacterParams.ActivationContext.TargetGatherNode = TargetGatherNode;
            Capability.Init(CharacterParams);
        }
    }

    public sealed class PassageInteractable : ILifeInteractable
    {
        public readonly MapInfo Area;
        public readonly WorldMarker Marker;

        public string InteractionName
        {
            get
            {
                if (Marker == null)
                {
                    return string.Empty;
                }
                else
                {
                    return Marker.Name;
                }
            }
        }
        public float InteractionWidth
        {
            get
            {
                if (Marker == null || Marker.CutRadius <= 0f)
                {
                    return 16f;
                }
                else
                {
                    return Marker.CutRadius * 2f;
                }
            }
        }
        public float InteractionLength => InteractionWidth;
        public int InteractionFloor
        {
            get
            {
                if (Marker == null)
                {
                    return 0;
                }
                else
                {
                    return BuildFloor.Index(Marker.LocalPosition.Z);
                }
            }
        }

        public PassageInteractable(MapInfo Area, WorldMarker Marker)
        {
            this.Area = Area;
            this.Marker = Marker;
        }

        public bool TryGetInteractionPosition(MapInfo Context, out Vector3 Position)
        {
            if (Marker == null)
            {
                Position = Vector3.Zero;
            }
            else
            {
                Position = ChunkOrigin.Rebase(Marker.LocalPosition, Area, Context);
            }
            return Marker != null && Area != null;
        }
    }
}
