using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum SocialKind { Talk, Gossip, Flirt, HoldHand, Kiss, Job, Cuddle, More, }

    public class SocialStep : LifeSimStep
    {
        public const int SocialRelief = 25;

        readonly PlayerCharacter Other;
        readonly SocialKind Kind;
        bool Finished;

        public SocialStep(PlayerCharacter Owner, PlayerCharacter Other, SocialKind Kind)
            : base(LabelOf(Kind), Owner, 0.4)
        {
            this.Other = Other;
            this.Kind = Kind;
        }

        protected override void OnFinished()
        {
            if (Finished)
            {
                return;
            }

            Finished = true;
            Apply(Owner, Other, Kind);
        }

        public override bool Update(GameTime gameTime)
        {
            if (Finished || !CanMeet(Owner, Other) || !InReach(Owner, Other))
            {
                Finished = true;
                return false;
            }

            return base.Update(gameTime);
        }

        public override void OnCancel()
        {
            Finished = true;
        }

        protected override AutomatedAction Copy()
        {
            return new SocialStep(Owner, Other, Kind);
        }

        public static bool CanMeet(PlayerCharacter Who, PlayerCharacter Other)
        {
            bool CanStartSocialInteraction = Who != null && Other != null && Who != Other && Available(Who) && Available(Other);

            if (CanStartSocialInteraction)
            {
                MapInfo SelectedMapInfo;
                if (Who.SharedMapContex == null)
                {
                    SelectedMapInfo = null;
                }
                else
                {
                    SelectedMapInfo = Who.SharedMapContex.CurrentMapInfo;
                }
            
                MapInfo SelectedMapInfo2;
                if (Other.SharedMapContex == null)
                {
                    SelectedMapInfo2 = null;
                }
                else
                {
                    SelectedMapInfo2 = Other.SharedMapContex.CurrentMapInfo;
                }
            
                CanStartSocialInteraction = (SelectedMapInfo) == (SelectedMapInfo2);
            }

            return CanStartSocialInteraction;
        }

        static bool Available(PlayerCharacter Who)
        {
            return !Who.Combat.Dead && !Who.Combat.Dying && !Who.Combat.KnockedOut && !Who.Combat.IsInCombat && (Who.CurrentHP > 0 || Who.MaxHP <= 0) && (Who.Life == null || !Who.Life.Away.Busy);
        }

        public static bool InReach(PlayerCharacter Who, PlayerCharacter Other)
        {
            return Vector3.DistanceSquared(Who.Position, Other.Position) <= LifeOrder.Reach * LifeOrder.Reach;
        }

        public static void Apply(PlayerCharacter Who, PlayerCharacter Other, SocialKind Kind)
        {
            if (!CanMeet(Who, Other) || !InReach(Who, Other))
            {
                return;
            }

            Who.Social = System.Math.Max(0, Who.Social - SocialRelief);
            Other.Social = System.Math.Max(0, Other.Social - SocialRelief);
            CharacterRelationship Bond = Who.RelationshipWith(Other);
            CharacterRelationship Back = Other.RelationshipWith(Who);
            if (Kind == SocialKind.Talk)
            {
                Social.Talk(Bond, 8f);
                Social.Talk(Back, 8f);
            }
            else if (Kind == SocialKind.Gossip)
            {
                Social.Talk(Bond, 6f);
                Social.Talk(Back, 6f);
            }
            else if (Kind == SocialKind.Flirt)
            {
                Social.Talk(Bond, 12f);
                Social.Talk(Back, 12f);
                Warm(Bond);
                Warm(Back);
            }
            else if (Kind == SocialKind.HoldHand)
            {
                Social.Talk(Bond, 10f);
                Social.Talk(Back, 10f);
            }
            else if (Kind == SocialKind.Kiss)
            {
                Social.Talk(Bond, 18f);
                Social.Talk(Back, 18f);
                Warm(Bond);
                Warm(Back);
            }
            else if (Kind == SocialKind.Job)
            {
                Social.Talk(Bond, 4f);
                Social.Talk(Back, 4f);
                if (Other.Life != null)
                {
                    Work.StartAway(Other.Life, LifeSkill.Foraging, Other.SimHour);
                }
            }
            else if (Kind == SocialKind.Cuddle)
            {
                Social.Talk(Bond, 20f);
                Social.Talk(Back, 20f);
                Warm(Bond);
                Warm(Back);
            }
            else if (Kind == SocialKind.More)
            {
                Social.Talk(Bond, 30f);
                Social.Talk(Back, 30f);
                Warm(Bond);
                Warm(Back);
                if (Bond.Status == RelationshipStatus.BestFriend)
                {
                    Bond.Status = RelationshipStatus.Lover;
                }

                if (Back.Status == RelationshipStatus.BestFriend)
                {
                    Back.Status = RelationshipStatus.Lover;
                }
            }
        }

        static void Warm(CharacterRelationship Bond)
        {
            if (Bond != null && Bond.Status != RelationshipStatus.Hated)
            {
                Bond.Mood = RelationshipMood.LoveyDovey;
            }
        }

        static string LabelOf(SocialKind Kind)
        {
            if (Kind == SocialKind.HoldHand)
            {
                return "Hold hand";
            }

            if (Kind == SocialKind.Job)
            {
                return "Tell a job";
            }

            return Kind.ToString();
        }
    }

    public class TalkInteraction : LifeInteraction
    {
        public override string Name => "Talk";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            OfferSocial(Context, Choices, "Talk", 10, SocialKind.Talk);
        }

        public static void OfferSocial(InteractionContext Context, List<InteractionChoice> Choices, string Label, int Order, SocialKind Kind)
        {
            if (Context == null || !SocialStep.CanMeet(Context.Actor, Context.Other))
            {
                return;
            }

            if (Kind == SocialKind.Cuddle || Kind == SocialKind.More)
            {
                if (!CharacterRelationship.IsIntimate(Context.Actor.RelationshipWith(Context.Other)) || !FurnitureUse.SharingBed(Context.Actor, Context.Other, Context.Room))
                {
                    return;
                }
            }

            PlayerCharacter Who = Context.Actor;
            PlayerCharacter Other = Context.Other;
            MapInfo Map = Context.Area;
            Choices.Add(new InteractionChoice { Label = Label, Order = Order, Run = () => TalkInteraction.QueueConversation(Who, Other, Map, Label, Kind) });
        }

        public static bool QueueConversation(PlayerCharacter Character, PlayerCharacter Other, MapInfo Map, string Goal, SocialKind Kind)
        {
            List<AutomatedAction> ListSteps = LifePlan.Meet(Character, Other, Kind);
            if (ListSteps.Count == 0)
            {
                return false;
            }

            Character.Orders.GiveOrder(Goal, ListSteps);
            return true;
        }
    }

    public class GossipInteraction : LifeInteraction
    {
        public override string Name => "Gossip";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            TalkInteraction.OfferSocial(Context, Choices, "Gossip", 20, SocialKind.Gossip);
        }
    }

    public class FlirtInteraction : LifeInteraction
    {
        public override string Name => "Flirt";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            TalkInteraction.OfferSocial(Context, Choices, "Flirt", 30, SocialKind.Flirt);
        }
    }

    public class HoldHandInteraction : LifeInteraction
    {
        public override string Name => "HoldHand";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            TalkInteraction.OfferSocial(Context, Choices, "Hold hand", 40, SocialKind.HoldHand);
        }
    }

    public class KissInteraction : LifeInteraction
    {
        public override string Name => "Kiss";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            TalkInteraction.OfferSocial(Context, Choices, "Kiss", 50, SocialKind.Kiss);
        }
    }

    public class TellJobInteraction : LifeInteraction
    {
        public override string Name => "TellJob";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            TalkInteraction.OfferSocial(Context, Choices, "Tell a job", 60, SocialKind.Job);
        }
    }

    public class CuddleInteraction : LifeInteraction
    {
        public override string Name => "Cuddle";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            TalkInteraction.OfferSocial(Context, Choices, "Cuddle", 70, SocialKind.Cuddle);
        }
    }

    public class MoreInteraction : LifeInteraction
    {
        public override string Name => "More";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            TalkInteraction.OfferSocial(Context, Choices, "More", 80, SocialKind.More);
        }
    }
}
