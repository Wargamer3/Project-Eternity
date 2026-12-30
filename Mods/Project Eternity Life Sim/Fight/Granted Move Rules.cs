using System;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a move made without its cost allows, as the Stride that is part of a spell or the Step a reaction gives: the kinds of moves its mover chooses from, how far
    /// it goes and who decides where, what doesn't slow or stop it, and where it can end.
    /// </summary>
    public sealed class GrantedMoveRules
    {
        // Travel: a move along the ground that isn't a Stride, as riding a wave. Carry: the mover is lifted over what is in the way and set down, as by a wind, whatever
        // its Speeds. Burrow: under the ground, at the burrow Speed. Glide: down and forward through the air. Passage: straight through walls and rocks.
        [Flags]
        public enum Moves
        {
            None = 0,
            Stride = 1,
            Step = 2,
            Leap = 4,
            Fly = 8,
            Stand = 16,
            Travel = 32,
            Teleport = 64,
            Carry = 128,
            // Each of these comes from an effect of its own (Spell Move Can Burrow, Spell Move Glides, Spell Move Passes Solids).
            [Browsable(false)]
            Burrow = 256,
            [Browsable(false)]
            Glide = 512,
            [Browsable(false)]
            Passage = 1024
        }

        // How far a move goes. A Step and a Leap have their own distances. Remaining: what the previous move of its mover for the same spell left of its distance.
        public enum Distances { Speed, HalfSpeed, TwiceSpeed, Feet, Remaining }

        // Where a move can end. EnemyInReach: a space from which the mover's melee reach takes in an enemy. Safe: where nothing harms the mover, on a way that brings it no
        // nearer to an enemy (SafeMove). InFollowedDirection: in the direction the creature the move follows went. Downhill: on ground that goes down all the way. AcrossTarget:
        // beside the target, on its other side. AwayFromEnemies: beside no enemy. BehindCover: where something gives cover from
        // an enemy the mover sees.
        public enum Endings { Anywhere, NextToEnemy, NextToTarget, EnemyInReach, OnGround, Safe, InFollowedDirection, Downhill, AcrossTarget, AwayFromEnemies, BehindCover, NearerToTarget }

        // Who makes a move that is part of a spell: its user, each creature it affects, or the images it keeps in the fight.
        public enum Movers { SpellUser, AffectedCreatures, Images }

        // How the destination is decided. Drawn: the mover picks several, one of which is drawn at random. KeptForLater: the ones it picks are kept with the spell, and it
        // doesn't move yet. KeptSpace: the next of those, then the space it left with the first. OutOfTheWay: the nearest space out of that of the creature it leaves. The
        // mover doesn't choose those that come after KeptForLater (GrantedMoveDestination).
        public enum Destinations
        {
            Chosen,
            Drawn,
            KeptForLater,
            KeptSpace,
            StraightUp,
            RandomDirection,
            EndOfArea,
            TowardSpellUser,
            AwayFromSpellUser,
            // Only for the allies that make room (MakingRoom).
            [Browsable(false)]
            OutOfTheWay,
            // Another creature the spell this action goes on with was cast at.
            TowardOtherTarget,
            // The image the spell keeps in the fight, or the middle of its zone, as a treasure or a tree that draws the creature.
            TowardSpellPlace,
            TowardNearestEnemy
        }

        // The creatures whose space the mover can pass through, without ending its move there (SpaceCrossing). EnemiesByAthletics: the enemies on the way whose Fortitude
        // DC its Athletics check meets, up to the first one that stands its ground, before which it stops. OneEnemyByAcrobatics: the first enemy on the way, if its
        // Acrobatics check meets the Reflex DC of that enemy, whose space is difficult terrain for it. AlliesMakingRoom: the allies where the move ends, who Step aside.
        public enum Crossings { Nothing, OneEnemy, EveryCreature, EnemiesByAthletics, OneEnemyByAcrobatics, AlliesMakingRoom }

        public Movers Mover;
        // The move that is part of a spell comes before what the spell does, as a Stride through a creature the spell then acts on.
        public bool ComesBeforeEffects;
        // The spell is lost, or ends, when the move isn't made or doesn't end where it must.
        public bool IsNeeded;
        public Moves AllowedMoves;
        public Distances Distance;
        public int DistanceFeet;
        // How many times the distance goes for one move, as several Strides made as one, and whether the way must be a straight line.
        public int MoveCount;
        public bool IsStraight;
        // How many times faster than its walk the body goes along the ground. 0 for its own pace.
        public float Pace;
        // The Stride goes straight over open ground, and only looks for a way around when something stands in it.
        public bool PrefersStraightWay;
        // The Stride is a Sneak: a Stealth check comes as it ends.
        public bool IsSneak;
        // The move along the ground is a Crawl: its mover makes it prone, and stays prone.
        public bool IsCrawl;
        // The extra feet per foot moved that difficult terrain doesn't cost the mover: 1 for difficult terrain, 2 for greater difficult terrain too. A flight then climbs
        // at no extra cost either.
        public int IgnoredMoveCost;
        // The squares that harm those who move into them, as spikes, don't act on the mover.
        public bool IgnoresHazards;
        public bool IgnoresSpeedPenalties;
        public bool ProvokesReactions;
        public Crossings Crossing;
        // The mover passes through the barriers of spells it can see through.
        public bool CrossesClearBarriers;
        // A mover without a flight of its own can fly for this move, until what gave the move is over.
        public bool GivesFlight;
        // How far down a glide goes.
        public int GlideDescentFeet;
        public Endings Ending;
        // How near an enemy the spell affects the move must end, in feet. Those enemies don't make the move themselves. 0 for a move that ends wherever it wants.
        public int FoeWithinFeet;
        // The move must end in the zone of the spell that grants it.
        public bool EndsInGrantingZone;
        // The enemy the mover springs away from, near which it doesn't count as ending near an enemy, or the ally it makes room for. Null for none.
        public PlayerCharacter LeftCreature;
        public Destinations Destination;
        // How many destinations its mover picks when one is drawn or when they are kept, and how far apart they are.
        public int PickedDestinations;
        public int DestinationSpacingFeet;
        // The area of the spell is around where the move ends, as a splash, instead of around the spell user.
        public bool CentersArea;
        // The creatures that failed their save against the spell are carried along, keeping their places around the mover.
        public bool CarriesCaughtCreatures;
        // Null for a move that allows no Step.
        public EncounterStep Step;
        // Null for a move that allows no Leap.
        public EncounterJump Leap;

        public GrantedMoveRules()
        {
            ProvokesReactions = true;
            MoveCount = 1;
        }

        public bool Allows(Moves Kind)
        {
            return (AllowedMoves & Kind) != Moves.None;
        }

        // How far the mover goes at the Speed, in world units. The distance a previous move left isn't known here (GrantedMove.GetDistanceUnits).
        public float GetDistanceUnits(int SpeedFeet)
        {
            switch (Distance)
            {
                case Distances.HalfSpeed:
                    return PracticeMath.ToUnits(SpeedFeet / 2f);

                case Distances.TwiceSpeed:
                    return PracticeMath.ToUnits(SpeedFeet * 2f);

                case Distances.Feet:
                    return PracticeMath.ToUnits(DistanceFeet);

                default:
                    return PracticeMath.ToUnits(SpeedFeet * MoveCount);
            }
        }
    }
}
