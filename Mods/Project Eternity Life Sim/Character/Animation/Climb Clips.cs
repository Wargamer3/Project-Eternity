using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The motions of Tools/Blender/create_climbing_clips.py, with the moments its script gives them.
    public static class ClimbClips
    {
        public const string HangIdleName = "Ledge Hang Idle";
        public const string FreeIdleName = "Ledge Hang Free Idle";
        public const string HoldIdleName = "Wall Hold Idle";

        public static readonly ClimbClip Catch = new ClimbClip("Ledge Catch", .65f, new LimbSwing(0f, .16f), new LimbSwing(0f, .16f), new LimbSwing(.1f, .24f), new LimbSwing(.1f, .24f), new List<ClimbMoment>
        {
            new ClimbMoment(0f, 0f, 0f, 0f),
            new ClimbMoment(.06f, .42f, .36f, .4f),
            new ClimbMoment(.12f, .78f, .72f, .8f),
            new ClimbMoment(.18f, .95f, .93f, .97f),
            new ClimbMoment(.24f, 1f, 1f, 1f)
        });

        public static readonly ClimbClip LetGo = new ClimbClip("Ledge Let Go", .3f, new LimbSwing(.12f, .22f), new LimbSwing(.12f, .22f), new LimbSwing(.16f, .3f), new LimbSwing(.16f, .3f), new List<ClimbMoment>
        {
            new ClimbMoment(0f, 0f, 0f, 0f),
            new ClimbMoment(.16f, 0f, 0f, 0f),
            new ClimbMoment(.3f, 1f, 1f, 1f)
        });

        public static readonly ClimbClip ClimbOver = new ClimbClip("Ledge Climb Up", 1.55f, new LimbSwing(.93f, 1.12f), new LimbSwing(.9f, 1.06f), new LimbSwing(.4f, .6f), new LimbSwing(.45f, .65f), new List<ClimbMoment>
        {
            new ClimbMoment(0f, 0f, 0f, 0f),
            new ClimbMoment(.22f, .05f, 0f, 0f),
            new ClimbMoment(.46f, .31f, 0f, 0f),
            new ClimbMoment(.72f, .55f, .09f, 0f),
            new ClimbMoment(.92f, .76f, .4f, 0f),
            new ClimbMoment(1.12f, .9f, .73f, 0f),
            new ClimbMoment(1.3f, .98f, .93f, 0f),
            new ClimbMoment(1.55f, 1f, 1f, 1f)
        }, true);

        public static readonly ClimbClip LowerDown = new ClimbClip("Ledge Lower Down", 1.55f, new LimbSwing(.43f, .62f), new LimbSwing(.49f, .65f), new LimbSwing(.96f, 1.16f), new LimbSwing(.91f, 1.11f), new List<ClimbMoment>
        {
            new ClimbMoment(0f, 0f, 0f, 0f),
            new ClimbMoment(.25f, .02f, .07f, 1f),
            new ClimbMoment(.43f, .1f, .27f, 1f),
            new ClimbMoment(.63f, .24f, .6f, 1f),
            new ClimbMoment(.83f, .45f, .91f, 1f),
            new ClimbMoment(1.09f, .69f, 1f, 1f),
            new ClimbMoment(1.33f, .95f, 1f, 1f),
            new ClimbMoment(1.55f, 1f, 1f, 1f)
        }, false);

        public static readonly ClimbClip ShimmyLeft = CreateSidestep("Ledge Shimmy Left", true);
        public static readonly ClimbClip ShimmyRight = CreateSidestep("Ledge Shimmy Right", false);
        public static readonly ClimbClip FreeShimmyLeft = CreateSidestep("Ledge Shimmy Free Left", true);
        public static readonly ClimbClip FreeShimmyRight = CreateSidestep("Ledge Shimmy Free Right", false);
        public static readonly ClimbClip HoldLeft = CreateSidestep("Wall Climb Left", true);
        public static readonly ClimbClip HoldRight = CreateSidestep("Wall Climb Right", false);
        public static readonly ClimbClip OuterCornerLeft = CreateCorner("Ledge Outer Corner Left", true);
        public static readonly ClimbClip OuterCornerRight = CreateCorner("Ledge Outer Corner Right", false);
        public static readonly ClimbClip InnerCornerLeft = CreateCorner("Ledge Inner Corner Left", true);
        public static readonly ClimbClip InnerCornerRight = CreateCorner("Ledge Inner Corner Right", false);

        public static readonly ClimbClip HoldUp = new ClimbClip("Wall Climb Up", 1.2f, new LimbSwing(.72f, 1.2f), new LimbSwing(.12f, .6f), new LimbSwing(.12f, .6f), new LimbSwing(.72f, 1.2f), CreateSteadyWay(1.2f));
        public static readonly ClimbClip HoldDown = new ClimbClip("Wall Climb Down", 1.2f, new LimbSwing(0f, .48f), new LimbSwing(.6f, 1.08f), new LimbSwing(.6f, 1.08f), new LimbSwing(0f, .48f), CreateSteadyWay(1.2f));

        // The hands jump together to the next edge, and the feet follow.
        public static readonly ClimbClip Leap = new ClimbClip("Wall Climb Leap", 1.05f, new LimbSwing(.3f, .52f), new LimbSwing(.3f, .52f), new LimbSwing(.3f, .8f), new LimbSwing(.3f, .8f), new List<ClimbMoment>
        {
            new ClimbMoment(0f, 0f, 0f, 0f),
            new ClimbMoment(.24f, -.05f, 0f, 0f),
            new ClimbMoment(.4f, .38f, .4f, 1f),
            new ClimbMoment(.52f, .78f, .8f, 1f),
            new ClimbMoment(.8f, .98f, 1f, 1f),
            new ClimbMoment(1.05f, 1f, 1f, 1f)
        });

        // To an edge far above, with a foot on the one it leaves.
        public static readonly ClimbClip StepUp = new ClimbClip("Ledge Step Up", 2.2f, new LimbSwing(.95f, 1.42f), new LimbSwing(1.42f, 1.88f), null, null, new List<ClimbMoment>
        {
            new ClimbMoment(0f, 0f, 0f, 0f),
            new ClimbMoment(.24f, .067f, 0f, 0f),
            new ClimbMoment(.5f, .413f, .1f, 0f),
            new ClimbMoment(.72f, .653f, .25f, 0f),
            new ClimbMoment(.96f, .807f, .4f, 0f),
            new ClimbMoment(1.2f, .947f, .6f, 0f),
            new ClimbMoment(1.42f, 1.053f, .85f, 0f),
            new ClimbMoment(1.62f, 1.067f, 1f, 1f),
            new ClimbMoment(1.88f, 1.04f, 1f, 1f),
            new ClimbMoment(2.2f, 1f, 1f, 1f)
        }, new LimbSwing(.6f, .96f), new LimbSwing(1.62f, 1.9f));

        // To an edge below: the body drops along the wall and its hands catch it.
        public static readonly ClimbClip DropDown = new ClimbClip("Ledge Drop Down", .95f, new LimbSwing(.16f, .58f), new LimbSwing(.16f, .58f), new LimbSwing(.16f, .72f), new LimbSwing(.16f, .72f), new List<ClimbMoment>
        {
            new ClimbMoment(0f, 0f, 0f, 0f),
            new ClimbMoment(.16f, -.025f, 0f, 0f),
            new ClimbMoment(.26f, .075f, .2f, 0f),
            new ClimbMoment(.46f, .575f, .7f, 0f),
            new ClimbMoment(.58f, .95f, 1f, 1f),
            new ClimbMoment(.72f, 1.05f, 1f, 1f),
            new ClimbMoment(.95f, 1f, 1f, 1f)
        });

        // Every clip a climb can need.
        public static List<string> GetNames()
        {
            List<string> ListName = new List<string> { HangIdleName, FreeIdleName, HoldIdleName };
            foreach (ClimbClip Clip in new List<ClimbClip> { Catch, LetGo, ClimbOver, LowerDown, ShimmyLeft, ShimmyRight, HoldLeft, HoldRight, OuterCornerLeft, OuterCornerRight, InnerCornerLeft, InnerCornerRight,
                HoldUp, HoldDown, Leap, StepUp, DropDown, FreeShimmyLeft, FreeShimmyRight })
            {
                ListName.Add(Clip.Name);
            }

            return ListName;
        }

        private static ClimbClip CreateSidestep(string Name, bool GoesLeft)
        {
            LimbSwing LeadingHand = new LimbSwing(0f, .374f);
            LimbSwing LeadingFoot = new LimbSwing(.11f, .484f);
            LimbSwing OtherHand = new LimbSwing(.55f, .924f);
            LimbSwing OtherFoot = new LimbSwing(.66f, 1.034f);
            if (GoesLeft)
            {
                return new ClimbClip(Name, 1.1f, LeadingHand, OtherHand, LeadingFoot, OtherFoot, CreateSteadyWay(1.1f));
            }

            return new ClimbClip(Name, 1.1f, OtherHand, LeadingHand, OtherFoot, LeadingFoot, CreateSteadyWay(1.1f));
        }

        private static ClimbClip CreateCorner(string Name, bool GoesLeft)
        {
            LimbSwing LeadingHand = new LimbSwing(.3f, .62f);
            LimbSwing LeadingFoot = new LimbSwing(.44f, .82f);
            LimbSwing OtherHand = new LimbSwing(.82f, 1.18f);
            LimbSwing OtherFoot = new LimbSwing(.98f, 1.38f);
            List<ClimbMoment> ListMoment = new List<ClimbMoment>
            {
                new ClimbMoment(0f, 0f, 0f, 0f),
                new ClimbMoment(.3f, .15f, .15f, .1f),
                new ClimbMoment(1.18f, .86f, .86f, .9f),
                new ClimbMoment(1.6f, 1f, 1f, 1f)
            };
            if (GoesLeft)
            {
                return new ClimbClip(Name, 1.6f, LeadingHand, OtherHand, LeadingFoot, OtherFoot, ListMoment);
            }

            return new ClimbClip(Name, 1.6f, OtherHand, LeadingHand, OtherFoot, LeadingFoot, ListMoment);
        }

        private static List<ClimbMoment> CreateSteadyWay(float Seconds)
        {
            return new List<ClimbMoment> { new ClimbMoment(0f, 0f, 0f, 0f), new ClimbMoment(Seconds, 1f, 1f, 1f) };
        }
    }
}
