using System;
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

    public class InteractionChoice
    {
        public string Label;
        public int Order;
        public Action Run;
    }

    public class InteractionContext
    {
        public PlayerCharacter Actor;
        public PlayerCharacter Other;
        public ILifeInteractable Target;
        public MapInfo Area;
        public HouseholdState Home;
        public PlaySession Session;
        public IList<FurnitureItem> Room;
        public IList<PlayerCharacter> People;
        public Action EnterDungeon;

        public InteractionContext Copy()
        {
            InteractionContext Next = new InteractionContext();
            Next.Actor = Actor;
            Next.Other = Other;
            Next.Target = Target;
            Next.Area = Area;
            Next.Home = Home;
            Next.Session = Session;
            Next.Room = Room;
            Next.People = People;
            Next.EnterDungeon = EnterDungeon;
            return Next;
        }
    }

    public class InteractTarget
    {
        public string Label;
        public ILifeInteractable Target;
        public PlayerCharacter Person;
        public List<InteractionChoice> Choices;

        public InteractTarget()
        {
            Choices = new List<InteractionChoice>();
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

    public sealed class PassageLifeInteraction : LifeInteraction
    {
        public override string Name => "Passage";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            PassageInteractable Passage;
            if (Context == null)
            {
                Passage = null;
            }
            else
            {
                Passage = Context.Target as PassageInteractable;
            }
            PlayerCharacter Actor;
            if (Context == null)
            {
                Actor = null;
            }
            else
            {
                Actor = Context.Actor;
            }
            if (Passage == null || Passage.Marker == null || Passage.Marker.Kind != WorldMarkerKind.Door || Actor == null || Actor.AI.Belief == null)
            {
                return;
            }

            BelievedObject Door = Actor.AI.Belief.FindObject(Passage.Marker.Name);
            if (Door == null || Door.Kind != WorldMarkerKind.Door || Door.Chunk != Passage.Area)
            {
                return;
            }

            if (LifePlan.CanOpen(Actor, Door.Name))
            {
                Choices.Add(new InteractionChoice
                {
                    Label = "Open",
                    Order = 10,
                    Run = () => PassageLifeInteraction.UseDoor(Actor, Door.Name, "Open Door")
                });
            }

            if (LifePlan.CanLock(Actor, Door.Name))
            {
                Choices.Add(new InteractionChoice
                {
                    Label = "Lock",
                    Order = 20,
                    Run = () => PassageLifeInteraction.UseDoor(Actor, Door.Name, "Lock Door")
                });
            }

            if (LifePlan.CanUnlock(Actor, Door.Name))
            {
                Choices.Add(new InteractionChoice
                {
                    Label = "Unlock",
                    Order = 30,
                    Run = () => PassageLifeInteraction.UseDoor(Actor, Door.Name, "Unlock Door")
                });
            }

            if (LifePlan.CanBreak(Actor, Door.Name))
            {
                Choices.Add(new InteractionChoice
                {
                    Label = "Break",
                    Order = 40,
                    Run = () => PassageLifeInteraction.UseDoor(Actor, Door.Name, "Break Door")
                });
            }
        }

        public static bool UseDoor(PlayerCharacter Character, string DoorName, string Interaction)
        {
            if (Character == null)
            {
                return false;
            }

            List<AutomatedAction> ListSteps = LifePlan.UseDoor(Character, DoorName, Interaction);
            if (ListSteps.Count == 0)
            {
                return false;
            }

            Character.Orders.GiveOrder("Door", ListSteps);
            return true;
        }
    }

    /// <summary>
    /// One menu interaction. Reflection builds LifeOrder's dictionary from every concrete subclass,
    /// including ones loaded later from a DLL.
    /// </summary>
    public abstract class LifeInteraction
    {
        public abstract string Name { get; }

        public abstract void Offer(InteractionContext Context, List<InteractionChoice> Choices);
    }
}
