using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell as a character casts it from the source it knows it from, or from the source of its spell slots, or from an item that holds it, such as a scroll.
    // The skill chain of the spell builds the cast at the Spell Cast moment, and the spell rules of the fight roll what it built.
    public class CastableSpell
    {
        // How far from touching another square of the cast a square can be pointed and still sit flush against it: half a square of the grid.
        private const float AlignmentFeet = 2.5f;
        private const int RoundsPerMinute = 10;
        // What a DC adds to the modifier of the one it belongs to.
        private const int ClassCheckBase = 10;
        // The shortest a spell must last to be worth casting before a fight: 10 minutes.
        private const int LeastRoundsOutsideEncounter = 100;

        public readonly PlayerCharacter SpellUser;
        public readonly Spell CastSpell;
        // The option the spell user chose for the cast, among those the Spell Cast moment offers, such as a damage type. Empty for a spell without options.
        public readonly string Choice;
        // The carried item the spell is cast from, which gives its rank and is spent by the cast. Null for a spell the spell user casts on its own.
        private readonly Item SourceItem;
        // The rank the item casts the spell at, such as the rank of a scroll or the rank a staff lists the spell at. 0 for a cantrip of a staff.
        private readonly int ItemSpellRank;
        // A spontaneous caster casting from a staff spends one charge and one of its spell slots of the spell's rank or higher instead of the spell's rank in charges.
        public readonly bool SpendsSpellSlotWithItem;
        // The space the spell user chose for a teleportation. HasDestination is false until it chooses one.
        public readonly bool HasDestination;
        public readonly Vector3 Destination;
        // The spell user amps the psi cantrip: the cast spends 1 Focus Point and adds the spell's amp.
        public readonly bool Amped;
        // A spell attack cast at a space the spell user guessed for a creature it can't detect (EncounterGuessedSpace). GuessedSpace is in the frame of its chunk.
        public readonly bool AtGuessedSpace;
        public readonly Vector3 GuessedSpace;
        // Where the spell user places the barrier the spell raises. Null until it chooses.
        public readonly BarrierPlacement Placement;
        // The section of a spell's barrier the spell is cast at instead of a creature, as a wall of force it disintegrates. Null for a spell cast otherwise.
        public readonly BarrierSectionTarget SectionTarget;
        // What the spell is aimed at instead of a creature, as the points its areas are placed on. Null for a spell aimed at a creature.
        public readonly SpellAim Aim;
        // The weapon its user chose to cast the spell on. Null until it chooses, and for a spell that isn't cast on a weapon.
        public readonly EnchantedWeapon ChosenWeapon;
        // The spell of the spell user that grants this one while it lasts, as eating fire grants a breath of smoke: it gives the rank and the source, and nothing is spent.
        // Null for a spell cast otherwise.
        public readonly ActiveSpell GrantingSpell;
        // How high its user stood as it started the cast, before the moves that are part of the spell.
        private readonly float StartHeight;
        public readonly SpellOpening Opening;
        // The last Strike its user made when it chose the spell, for one that follows it, as a push after a hit. Null when its last action was something else.
        public readonly StrikeContext FollowedStrike;
        // What its user named besides its target. Empty until it does, and for a spell that asks for nothing.
        public readonly SpellNaming Naming;
        // Its user uses it for free as it rolls initiative (InitiativeActions).
        public bool UsedOnInitiative;
        // It waited for a creature, and takes effect now.
        private bool IsReleased;
        // The creature its user uses it against then. Null for an action without a target.
        public PlayerCharacter InitiativeTarget;
        // The spell is cast as part of another action, which gives it its rank and what it spends. Null for a cast of its own.
        public SpellCastPart Part;
        // The result of the check of an action that shapes a spell (ShapingCheck).
        public StrikeDegree ShapingDegree;
        // It is being prepared at the higher rank its damage has.
        private bool IsRaisingDamage;

        // The ranks an action that shapes a spell adds to the one its user casts next. 0 for none.
        public int ShapedRanks;
        // The spell this action goes on with, as the ray that hit before a beam: its DC and the most damage it dealt are read from it. Null for a cast that follows nothing.
        public ActiveSpell FollowedSpell;

        public CastableSpell(PlayerCharacter SpellUser, Spell CastSpell)
            : this(SpellUser, CastSpell, string.Empty, null, 0, false)
        {
        }

        public CastableSpell(PlayerCharacter SpellUser, Spell CastSpell, string Choice, Item SourceItem, int ItemSpellRank, bool SpendsSpellSlotWithItem)
            : this(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, false, Vector3.Zero, false, false, Vector3.Zero, null, null, null, null, null,
                SpellUser.Position.Z, new SpellOpening(SpellUser, CastSpell), new SpellNaming())
        {
        }

        // A spell another spell of its user grants while it lasts.
        public CastableSpell(PlayerCharacter SpellUser, Spell CastSpell, ActiveSpell GrantingSpell)
            : this(SpellUser, CastSpell, string.Empty, null, 0, false, false, Vector3.Zero, false, false, Vector3.Zero, GrantingSpell, null, null, null, null, SpellUser.Position.Z,
                new SpellOpening(SpellUser, CastSpell), new SpellNaming())
        {
        }

        private CastableSpell(PlayerCharacter SpellUser, Spell CastSpell, string Choice, Item SourceItem, int ItemSpellRank, bool SpendsSpellSlotWithItem, bool HasDestination, Vector3 Destination,
            bool Amped, bool AtGuessedSpace, Vector3 GuessedSpace, ActiveSpell GrantingSpell, BarrierPlacement Placement, BarrierSectionTarget SectionTarget,
            SpellAim Aim, EnchantedWeapon ChosenWeapon, float StartHeight, SpellOpening Opening, SpellNaming Naming)
        {
            this.Naming = Naming;
            this.Opening = Opening;
            FollowedStrike = Opening.FollowedStrike;
            this.StartHeight = StartHeight;
            this.Aim = Aim;
            this.ChosenWeapon = ChosenWeapon;
            this.Placement = Placement;
            this.SectionTarget = SectionTarget;
            this.GrantingSpell = GrantingSpell;
            this.Amped = Amped;
            this.AtGuessedSpace = AtGuessedSpace;
            this.GuessedSpace = GuessedSpace;
            this.SpellUser = SpellUser;
            this.CastSpell = CastSpell;
            this.Choice = Choice;
            this.SourceItem = SourceItem;
            this.ItemSpellRank = ItemSpellRank;
            this.SpendsSpellSlotWithItem = SpendsSpellSlotWithItem;
            this.HasDestination = HasDestination;
            this.Destination = Destination;
        }

        // The copy is still cast as part of the other action, at its rank (SpellCastPart).
        private CastableSpell KeepPart(CastableSpell ChangedSpell)
        {
            ChangedSpell.Part = Part;
            return ChangedSpell;
        }

        public CastableSpell CreateWithChoice(string CastChoice)
        {
            return KeepPart(new CastableSpell(SpellUser, CastSpell, CastChoice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, Aim, ChosenWeapon, StartHeight, Opening, Naming));
        }

        // The spell as an action its user takes shapes it, without the action being used before, as a blow that delivers it. JoinedSpell: another one the same Strikes deliver, or null.
        public CastableSpell CreateShapedBy(CastableSpell ShapingAction, CastableSpell JoinedSpell, int JoinedActions)
        {
            return KeepPart(new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, Aim, ChosenWeapon, StartHeight, new SpellOpening(Opening, ShapingAction, JoinedSpell, JoinedActions), Naming));
        }

        // The spell cast from a slot of the rank whatever spell it holds, that many ranks lower than the slot.
        public CastableSpell CreateFromSlotOfRank(int SlotRank, int RankLoss)
        {
            return KeepPart(new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, Aim, ChosenWeapon, StartHeight, new SpellOpening(Opening, SlotRank, RankLoss), Naming));
        }

        // The action as a being its user called takes it, from where it stands.
        public CastableSpell CreateFromBeing(PlayerCharacter Being)
        {
            return KeepPart(new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, Aim, ChosenWeapon, StartHeight, new SpellOpening(Opening, Being), Naming));
        }

        // The one seen using it: its user, or the being that takes the action.
        public PlayerCharacter GetPerformer()
        {
            if (Opening.Being != null)
            {
                return Opening.Being;
            }

            // A spell around its user doesn't start from its image.
            bool StartsFromImage = SpellUser.Combat.CastingImage != null && !CastSpell.IsAction() && CastSpell.Area != Spell.Areas.Emanation;
            if (StartsFromImage && SpellUser.Combat.CastingImage.CurrentHP > 0)
            {
                return SpellUser.Combat.CastingImage;
            }

            return SpellUser;
        }

        // True when the action that shapes the spell does something to it, cast with these actions.
        public bool IsShaped(int ActionsSpent)
        {
            return Prepare(GetCastRank(), ActionsSpent, null).IsShaped;
        }

        // The spell cast in each of the ways its user knows it and can cast it now, as an innate spell and with a slot.
        public List<CastableSpell> CreateForEachWay()
        {
            List<CastableSpell> ListWayCast = new List<CastableSpell>();
            if (SourceItem != null || GrantingSpell != null || Part != null || CastSpell.IsAction())
            {
                ListWayCast.Add(this);
                return ListWayCast;
            }

            foreach (KnownSpell Way in SpellUser.Spells.GetWaysToCast(CastSpell.RelativePath, SpellUser))
            {
                CastableSpell WayCast = new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped,
                    AtGuessedSpace, GuessedSpace, GrantingSpell, Placement, SectionTarget, Aim, ChosenWeapon, StartHeight, new SpellOpening(Opening, Way), Naming);
                if (WayCast.CanCast())
                {
                    ListWayCast.Add(WayCast);
                }
            }

            if (ListWayCast.Count == 0)
            {
                ListWayCast.Add(this);
            }

            return ListWayCast;
        }

        // The spell cast as its user knows it from a pool of innate spells.
        public CastableSpell CreateFromPool(string PoolName)
        {
            foreach (KnownSpell Way in SpellUser.Spells.GetWaysToCast(CastSpell.RelativePath, SpellUser))
            {
                if (Way.InnateRules != null && Way.InnateRules.PoolName == PoolName)
                {
                    return KeepPart(new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped,
                        AtGuessedSpace, GuessedSpace, GrantingSpell, Placement, SectionTarget, Aim, ChosenWeapon, StartHeight, new SpellOpening(Opening, Way), Naming));
                }
            }

            return this;
        }

        // How its user knows the spell now. Its user learns its spells again each time its statistics change, and a spell that lasts goes on after that.
        private KnownSpell GetOwnSpell()
        {
            return SpellUser.Spells.GetCurrentEntry(CastSpell.RelativePath, Opening.OwnSpell);
        }

        // The rules of the pool the innate spell comes from. Null for another spell.
        private InnateSpellRules GetPoolRules()
        {
            if (!IsInnate())
            {
                return null;
            }

            return GetOwnSpell().InnateRules;
        }

        // The pool the innate spell comes from. Empty for another spell.
        public string GetInnatePoolName()
        {
            InnateSpellRules PoolRules = GetPoolRules();
            if (PoolRules == null)
            {
                return string.Empty;
            }

            return PoolRules.PoolName;
        }

        public CastableSpell CreateWithDestination(Vector3 ChosenDestination)
        {
            return KeepPart(new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, true, ChosenDestination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, Aim, ChosenWeapon, StartHeight, Opening, Naming));
        }

        // The same cast with its barrier placed.
        public CastableSpell CreateWithPlacement(BarrierPlacement ChosenPlacement)
        {
            return KeepPart(new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, ChosenPlacement, SectionTarget, Aim, ChosenWeapon, StartHeight, Opening, Naming));
        }

        // The same cast at a section of a spell's barrier instead of a creature.
        public CastableSpell CreateAtSection(BarrierSectionTarget ChosenSection)
        {
            return KeepPart(new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, ChosenSection, Aim, ChosenWeapon, StartHeight, Opening, Naming));
        }

        // The same cast with the spell's amp, which spends 1 Focus Point.
        public CastableSpell CreateAmped()
        {
            return KeepPart(new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, true, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, Aim, ChosenWeapon, StartHeight, Opening, Naming));
        }

        // The same spell attack cast at a space the spell user guesses, in the frame of its chunk.
        public CastableSpell CreateAtGuessedSpace(Vector3 Point)
        {
            return KeepPart(new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, true, Point,
                GrantingSpell, Placement, SectionTarget, Aim, ChosenWeapon, StartHeight, Opening, Naming));
        }

        // The same spell with its area aimed at a point of the ground, in the frame of its user's chunk, instead of a creature.
        public CastableSpell CreateAimedAt(Vector3 Point)
        {
            List<Vector3> ListPoint = new List<Vector3>();
            ListPoint.Add(Point);
            return CreateAimedAt(ListPoint);
        }

        // The same spell with one area at each of the points, in the frame of its user's chunk.
        public CastableSpell CreateAimedAt(List<Vector3> ListPoint)
        {
            return CreateWithAim(new SpellAim(CombatFrame.FrameOf(SpellUser), ListPoint));
        }

        // The same spell with its lines drawn from creature to creature.
        public CastableSpell CreateAimedAlong(SpellAnchorLines Lines)
        {
            return CreateWithAim(new SpellAim(new SpellAnchorLines(Lines)));
        }

        private CastableSpell CreateWithAim(SpellAim ChosenAim)
        {
            return KeepPart(new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, ChosenAim, ChosenWeapon, StartHeight, Opening, Naming));
        }

        // The same spell cast on the weapon.
        public CastableSpell CreateOnWeapon(EnchantedWeapon SpellWeapon)
        {
            return KeepPart(new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, Aim, SpellWeapon, StartHeight, Opening, Naming));
        }

        // The same cast with what its user named.
        public CastableSpell CreateWithNaming(SpellNaming ChosenNaming)
        {
            return KeepPart(new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, Aim, ChosenWeapon, StartHeight, Opening, ChosenNaming));
        }

        // What the spell asks its user to name.
        public SpellNamingRules GetNamingRules(int ActionsSpent)
        {
            return Prepare(GetCastRank(), ActionsSpent, null).NamingRules;
        }

        // True while its user still has to choose the weapon the spell is cast on.
        public bool NeedsWeapon(int ActionsSpent)
        {
            return ChosenWeapon == null && Prepare(GetCastRank(), ActionsSpent, null).WeaponRules.IsRequested();
        }

        // True when the creature with the chosen weapon is the target of the spell.
        public bool TargetsWeaponHolder(int ActionsSpent)
        {
            return Prepare(GetCastRank(), ActionsSpent, null).WeaponRules.Holder == SpellWeaponRules.Holders.SpellTarget;
        }

        // The weapons in the fight the spell can be cast on.
        public List<EnchantedWeapon> GetWeaponChoices(Skirmish Fight, int ActionsSpent)
        {
            List<EnchantedWeapon> ListChoice = new List<EnchantedWeapon>();
            foreach (PlayerCharacter WeaponHolder in Fight.Bodies)
            {
                if (CanUseWeaponOf(Fight, WeaponHolder, ActionsSpent))
                {
                    ListChoice.AddRange(Prepare(GetCastRank(), ActionsSpent, null).WeaponRules.GetWeapons(WeaponHolder));
                }
            }

            return ListChoice;
        }

        // The weapon of the target follows the rules of the target, and that of an ally must be within the range of the spell.
        private bool CanUseWeaponOf(Skirmish Fight, PlayerCharacter WeaponHolder, int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            if (SpellCastContext.WeaponRules.Holder == SpellWeaponRules.Holders.SpellTarget)
            {
                return CanTarget(Fight, WeaponHolder, ActionsSpent);
            }

            if (WeaponHolder == SpellUser)
            {
                return true;
            }

            return SpellCastContext.WeaponRules.Holder == SpellWeaponRules.Holders.SpellUserOrAlly && WeaponHolder.CurrentHP > 0 && !Fight.Relations.IsHostile(SpellUser, WeaponHolder)
                && OverworldEncounter.IsWithinRange(SpellUser, WeaponHolder, SpellCastContext.RangeFeet) && Fight.HasLineOfEffect(SpellUser, WeaponHolder);
        }

        // Where the next area goes as its user points there, with one placed at each of the points, all in the frame of its user's chunk: a square pointed nearly against
        // others sits flush against them, as squares do side by side on a grid.
        public Vector3 GetAlignedPoint(int ActionsSpent, List<Vector3> ListPlacedPoint, Vector3 PointedPoint)
        {
            if (ListPlacedPoint.Count == 0)
            {
                return PointedPoint;
            }

            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            SpellDamageArea PointedArea = CreateAreaAt(PointedPoint, SpellCastContext);
            if (PointedArea.Shape != SpellDamageArea.Shapes.Cube)
            {
                return PointedPoint;
            }

            List<SpellDamageArea> ListPlacedArea = new List<SpellDamageArea>();
            foreach (Vector3 PlacedPoint in ListPlacedPoint)
            {
                ListPlacedArea.Add(CreateAreaAt(PlacedPoint, SpellCastContext));
            }

            return PointedArea.GetFlushOrigin(ListPlacedArea, PracticeMath.ToUnits(AlignmentFeet));
        }

        // How many areas the cast can place once it has one at each of the points, in the frame of its user's chunk: more when they are all under water for some spells.
        public int GetAreaCount(int ActionsSpent, List<Vector3> ListPoint)
        {
            return GetAreaCount(Prepare(GetCastRank(), ActionsSpent, null), ListPoint);
        }

        private int GetAreaCount(LifeSimSpellCastContext SpellCastContext, List<Vector3> ListPoint)
        {
            if (SpellCastContext.UnderwaterAreaCount == 0 || ListPoint.Count == 0)
            {
                return SpellCastContext.AreaCount;
            }

            MapInfo Frame = CombatFrame.FrameOf(SpellUser);
            foreach (Vector3 AreaPoint in ListPoint)
            {
                if (SpellZoneGround.GetSurface(AreaPoint, Frame) != SurfaceKind.Water)
                {
                    return SpellCastContext.AreaCount;
                }
            }

            return SpellCastContext.AreaCount + SpellCastContext.UnderwaterAreaCount;
        }

        // How many lines the spell draws from creature to creature, and how long each can be. 0 for a spell that draws none.
        public int GetAnchorLineCount(int ActionsSpent)
        {
            return Prepare(GetCastRank(), ActionsSpent, null).AnchorLineCount;
        }

        public int GetAnchorLineFeet(int ActionsSpent)
        {
            return Prepare(GetCastRank(), ActionsSpent, null).AnchorLineFeet;
        }

        // A spell whose area isn't placed on a creature it targets can be aimed at a point of the ground, but not one that draws lines between creatures.
        public bool CanAimAtPoint(int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            return CastSpell.TargetType == Spell.TargetTypes.None && !SpellCastContext.TargetsCorpse && !SpellCastContext.AreaFromTarget && SpellCastContext.AnchorLineCount == 0
                && (IsPlacedArea(SpellCastContext.Area) || IsAimedArea(SpellCastContext.Area));
        }

        // Why the spell can't be aimed as it is: a point too far, out of sight, or whose area runs into another one of the cast, or a line too long. A cone or a line
        // only points toward its point. An area that must take in the creature its user strikes needs one there. Empty when it can.
        public string GetAimError(int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            if (Aim.Lines != null)
            {
                return GetLinesError(SpellCastContext);
            }

            foreach (SpellStrikeRules MadeStrikeRules in SpellCastContext.ListStrike)
            {
                if (MadeStrikeRules.TargetMustBeInArea && SpellStrikeTargets.GetTargets(this, SpellCastContext, MadeStrikeRules, null, new List<PlayerCharacter>()).Count == 0)
                {
                    return "Take in a creature you can Strike.";
                }
            }

            if (IsAimedArea(SpellCastContext.Area))
            {
                return string.Empty;
            }

            List<Vector3> ListPoint = Aim.GetPoints(SpellUser);
            int AreaCount = GetAreaCount(SpellCastContext, ListPoint);
            if (ListPoint.Count > AreaCount)
            {
                return "The spell places only " + AreaCount + ".";
            }

            List<SpellDamageArea> ListArea = new List<SpellDamageArea>();
            foreach (Vector3 AreaPoint in ListPoint)
            {
                string PointError = GetPointError(SpellCastContext, AreaPoint);
                if (PointError.Length > 0)
                {
                    return PointError;
                }

                SpellDamageArea PointArea = CreateAreaAt(AreaPoint, SpellCastContext);
                foreach (SpellDamageArea EarlierArea in ListArea)
                {
                    if (GetExclusiveArea(PointArea, SpellCastContext).Overlaps(GetExclusiveArea(EarlierArea, SpellCastContext)))
                    {
                        return "Choose a point where the areas don't overlap.";
                    }
                }

                ListArea.Add(PointArea);
            }

            return string.Empty;
        }

        // The part of an area no other area of the cast can come into: all of it, or its center for areas that can overlap.
        private static SpellDamageArea GetExclusiveArea(SpellDamageArea PlacedArea, LifeSimSpellCastContext SpellCastContext)
        {
            if (SpellCastContext.AreaCenterFeet == 0)
            {
                return PlacedArea;
            }

            return PlacedArea.CreateWithSize(PracticeMath.ToUnits(SpellCastContext.AreaCenterFeet));
        }

        private string GetPointError(LifeSimSpellCastContext SpellCastContext, Vector3 Point)
        {
            PlayerCharacter Origin = GetOrigin();
            Vector3 OriginPosition = CombatFrame.PositionSeenBy(SpellUser, Origin);
            float RangeUnits = PracticeMath.ToUnits(SpellCastContext.RangeFeet + .5f) + Origin.CreatureSize.GetSpaceRadiusUnits();
            if (Vector3.Distance(Point, OriginPosition) > RangeUnits)
            {
                return "Choose a point within " + SpellCastContext.RangeFeet + " feet.";
            }

            if (IsTooClose(SpellCastContext, Vector3.Distance(Point, OriginPosition)))
            {
                return "Choose a point at least " + SpellCastContext.MinimumRangeFeet + " feet away.";
            }

            if (Opening.Being == null && !RangedCover.HasClearSight(SpellUser, Point))
            {
                return "Choose a point you can see.";
            }

            if (Origin != SpellUser && !RangedCover.HasClearSight(Origin, CombatFrame.PointForCreature(Origin, Point, CombatFrame.FrameOf(SpellUser))))
            {
                return "Choose a point " + Origin.Name + " can see.";
            }

            return string.Empty;
        }

        private static bool IsTooClose(LifeSimSpellCastContext SpellCastContext, float DistanceUnits)
        {
            return SpellCastContext.MinimumRangeFeet > 0 && DistanceUnits < PracticeMath.ToUnits(SpellCastContext.MinimumRangeFeet - .5f);
        }

        // Each anchor of the lines stands within the range of the spell.
        private string GetLinesError(LifeSimSpellCastContext SpellCastContext)
        {
            if (Aim.Lines.ListLine.Count == 0)
            {
                return "Draw a line first.";
            }

            if (Aim.Lines.ListLine.Count > SpellCastContext.AnchorLineCount)
            {
                return "The spell draws only " + SpellCastContext.AnchorLineCount + " lines.";
            }

            MapInfo Frame = CombatFrame.FrameOf(SpellUser);
            foreach (SpellAnchor DrawnAnchor in Aim.Lines.GetAnchors())
            {
                float RangeUnits = PracticeMath.ToUnits(SpellCastContext.RangeFeet + .5f) + SpellUser.CreatureSize.GetSpaceRadiusUnits() + DrawnAnchor.GetSpaceRadiusUnits();
                if (Vector3.Distance(DrawnAnchor.GetPosition(Frame), SpellUser.Position) > RangeUnits)
                {
                    return "Choose a creature or an object within " + SpellCastContext.RangeFeet + " feet of you.";
                }
            }

            return string.Empty;
        }

        // The area of the spell aimed at its point, to show it before the cast.
        public SpellDamageArea GetAimedArea(int ActionsSpent)
        {
            return CreateDamageArea(null, Prepare(GetCastRank(), ActionsSpent, null));
        }

        // Where the spell places its areas, in the frame of the spell user's chunk: the points it was given, or the creature.
        private List<Vector3> GetAimedPositions(PlayerCharacter Target)
        {
            if (Aim != null)
            {
                return Aim.GetPoints(SpellUser);
            }

            List<Vector3> ListPosition = new List<Vector3>();
            ListPosition.Add(CombatFrame.PositionSeenBy(SpellUser, Target));
            return ListPosition;
        }

        // The middle of the areas the cast sends somewhere, in the frame of the spell user's chunk. Empty for one that starts at a creature, as a cone or an emanation.
        public List<Vector3> GetSentAreaPoints(List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            PlayerCharacter AreaAnchor = GetAreaAnchor(ListTarget);
            bool IsSent = IsPlacedArea(SpellCastContext.Area) && !SpellCastContext.AreaAroundTarget && !SpellCastContext.AreaFromTarget;
            if (!IsSent || (Aim == null && AreaAnchor == null))
            {
                return new List<Vector3>();
            }

            return GetAimedPositions(AreaAnchor);
        }

        // Everyone in the fight the area of the cast would do something to, wherever they stand.
        public List<PlayerCharacter> GetThreatenedCreatures(Skirmish Fight, LifeSimSpellCastContext SpellCastContext)
        {
            bool SparesFriends = SparesFriendsInAction(SpellCastContext);
            List<PlayerCharacter> ListThreatened = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (CanAffect(Fight, Combatant) && !(SparesFriends && IsFriend(Fight, Combatant)))
                {
                    ListThreatened.Add(Combatant);
                }
            }

            return ListThreatened;
        }

        // In an action fight, the harmful areas and zones of the players and of their allies leave their own side alone: nobody there has a turn to step out of them.
        private bool SparesFriendsInAction(LifeSimSpellCastContext SpellCastContext)
        {
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            bool IsHarmful = SpellCastContext.ListHealing.Count == 0 && (SpellCastContext.Defense != Spell.Defenses.None || SpellCastContext.ListDamage.Count > 0);
            return Encounter != null && Encounter.RealTime && IsHarmful && Encounter.Action.IsOnPlayersSide(SpellUser);
        }

        private bool IsFriend(Skirmish Fight, PlayerCharacter Combatant)
        {
            return Combatant == SpellUser || Fight.Relations.IsAlly(SpellUser, Combatant);
        }

        // True when nothing says yet where the area of the cast is.
        public bool LacksPlace(List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            return HasArea(SpellCastContext.Area) && GetCastArea(ListTarget, SpellCastContext) == null;
        }

        // The area of the cast as it goes off. Null for one without an area, or when the creature it is placed on is missing.
        public SpellDamageArea GetCastArea(List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            PlayerCharacter AreaAnchor = GetAreaAnchor(ListTarget);
            bool NeedsAnchor = SpellCastContext.AreaAroundTarget || SpellCastContext.AreaFromTarget;
            bool NeedsAim = SpellCastContext.Area != Spell.Areas.Emanation && Aim == null && Placement == null;
            if (!HasArea(SpellCastContext.Area) || (AreaAnchor == null && (NeedsAnchor || NeedsAim)))
            {
                return null;
            }

            return CreateDamageArea(AreaAnchor, SpellCastContext);
        }

        // The same spell, whose area stays where the creature it is aimed at is now: that creature can leave it. The spell itself when its area follows a creature.
        public CastableSpell CreateHoldingAim(List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            PlayerCharacter AreaAnchor = GetAreaAnchor(ListTarget);
            bool IsPointed = IsPlacedArea(SpellCastContext.Area) || IsAimedArea(SpellCastContext.Area);
            if (!IsPointed || Aim != null || Placement != null || AreaAnchor == null || SpellCastContext.AreaAroundTarget || SpellCastContext.AreaFromTarget)
            {
                return this;
            }

            return CreateAimedAt(GetAimedPositions(AreaAnchor));
        }

        // A spell attack at one creature, without an area, can be cast at a guessed space.
        public bool CanCastAtGuessedSpace(int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            return SpellCastContext.IsSpellAttack() && !HasArea(SpellCastContext.Area) && !LimitsToNonHostile() && GetMaxTargets(ActionsSpent) == 1;
        }

        // True when a Medium creature on the point would be within the spell's range, counted from space to space as OverworldEncounter.IsWithinRange does,
        // along a clear line from the spell user. The point is in the frame of the spell user's chunk.
        public bool CanReachGuessedSpace(int ActionsSpent, Vector3 Point)
        {
            Vector3 Offset = Point - SpellUser.Position;
            Offset.Z = 0f;
            float RangeUnits = PracticeMath.ToUnits(Prepare(GetCastRank(), ActionsSpent, null).RangeFeet + .5f);
            return Offset.Length() <= RangeUnits && RangedCover.HasClearSight(SpellUser, Point);
        }

        // Casts the spell at its guessed space: its attack is at the creature the spell user can't detect that stands there within range, and it misses with none there.
        public void CastAtGuessedSpace(Skirmish Fight, int ActionsSpent, int Natural)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            PlayerCharacter GuessedCreature = EncounterGuessedSpace.GetCreatureInSpace(Fight, SpellUser, GuessedSpace);
            if (GuessedCreature != null && OverworldEncounter.IsWithinRange(SpellUser, GuessedCreature, Prepare(GetCastRank(), ActionsSpent, GuessedCreature).RangeFeet))
            {
                ListTarget.Add(GuessedCreature);
            }

            Cast(Fight, ListTarget, ActionsSpent, Natural);
        }

        // True when the spell user knows the spell as a psi cantrip and casts it on its own, not from an item.
        public bool IsPsiCantrip()
        {
            return SourceItem == null && SpellUser.Spells.IsPsiCantrip(CastSpell.RelativePath);
        }

        // A psi cantrip whose skills give it an amp can be amped while its user has a Focus Point left.
        public bool CanAmp()
        {
            return !Amped && IsPsiCantrip() && SpellUser.Combat.Focus.Points > 0 && Prepare(GetCastRank(), 0, null).HasAmp;
        }

        // CanAmp checked with a context of its own, as for a reaction offered while another spell resolves.
        public bool CanAmpAsReaction()
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            bool CanAmpNow = CanAmp();
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return CanAmpNow;
        }

        // The spells it can stand in for. Null for one that doesn't duplicate others.
        public SpellDuplication GetDuplication()
        {
            return Prepare(GetCastRank(), CastSpell.MinActions, null).Outcome.Duplication;
        }

        // The conditions a cast of the spell gives the creatures it helps go to one that takes its share of it while it lasts.
        public void ShareConditions(ActiveSpell LastingSpell, PlayerCharacter Creature)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = Prepare(LastingSpell.CastRank, CastSpell.MaxActions, Creature);
            foreach (RollCondition GivenCondition in SpellCastContext.ListCondition)
            {
                if (FightRoll.ConditionMatches(GivenCondition.When, StrikeDegree.Success))
                {
                    GivenCondition.SourceSpell = LastingSpell;
                    Creature.Combat.TakeCondition(GivenCondition, LastingSpell.SpellUser);
                }
            }

            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
        }

        // True when the spell does something for its user alone, so that another one can keep it until its trigger comes (CompanionSpell).
        public bool CanBeKeptForUser()
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), CastSpell.MaxActions, null);
            bool ReachesUser = CanTargetSelf(SpellCastContext) || CastSpell.TargetType == Spell.TargetTypes.None;
            bool NeedsMore = NeedsEncounterChoice(SpellCastContext);
            SpellCasts.EndNestedCast();
            return ReachesUser && !NeedsMore;
        }

        // True when its cast asks for a place or a creature besides its user.
        private static bool NeedsEncounterChoice(LifeSimSpellCastContext SpellCastContext)
        {
            return SpellCastContext.Teleport.IsRequested() || SpellCastContext.Barrier.IsPlacedByUser() || SpellCastContext.Summon.IsRequested() || SpellCastContext.Travel.IsRequested();
        }

        // GetCastChoices checked with a context of its own, as for a reaction offered while another spell resolves.
        public List<string> GetReactionCastChoices()
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            List<string> ListCastChoice = GetCastChoices();
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return ListCastChoice;
        }

        // True when the spell raises a barrier its user places, as a wall of fire, and not a cage around the creature its save puts in it.
        public bool NeedsPlacement()
        {
            return Prepare(GetCastRank(), 0, null).Barrier.IsPlacedByUser();
        }

        // True when the spell cast with these actions can be cast at a section of a spell's barrier instead of a creature, as one that disintegrates a wall of force,
        // or heals and can mend the section of a living barrier, as a wall of flesh.
        public bool CanTargetBarrierSection(int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            return SpellCastContext.CanTargetBarrierSection || SpellCastContext.ListHealing.Count > 0;
        }

        // The barrier the spell raises, as its effects describe it at the rank it is cast at, for its user to place it.
        public SpellBarrierForm GetBarrierForm()
        {
            return Prepare(GetCastRank(), 0, null).Barrier.Copy();
        }

        // True when the spell teleports its user or its target to a space the spell user chooses.
        public bool NeedsDestination()
        {
            SpellTeleport Teleport = Prepare(GetCastRank(), 0, null).Teleport;
            return Teleport.Mover == SpellTeleport.Movers.SpellUser || Teleport.Mover == SpellTeleport.Movers.Target;
        }

        // The farthest the destination of the spell's teleportation can be from its user.
        public int GetTeleportRangeFeet()
        {
            return GetTeleportRangeFeet(Prepare(GetCastRank(), 0, null).Teleport);
        }

        private int GetTeleportRangeFeet(SpellTeleport Teleport)
        {
            if (Teleport.UsesLandSpeed)
            {
                return SpellUser.Combat.GetSpeedFeet();
            }

            if (Teleport.RangeFeet > 0)
            {
                return Teleport.RangeFeet;
            }

            return GetSpellRangeFeet();
        }

        // How far the spell takes its user outside an encounter. 0 for a spell that does not travel.
        public int GetTravelDistanceFeet()
        {
            return Prepare(GetCastRank(), 0, null).Travel.MaxDistanceFeet;
        }

        public bool CanSetOut()
        {
            return Prepare(GetCastRank(), 0, null).Travel.CanSetOut(SpellUser);
        }

        // The hours of the world its user spends to cast it, then to go there.
        public double GetTravelHours(TownRecord DestinationTown)
        {
            return GetHoursToCast() + Prepare(GetCastRank(), 0, null).Travel.GetHours(SpellUser, DestinationTown);
        }

        // True when the spell, cast with these actions and its option, does something outside an encounter other than travel: it detects what is around its user, such as
        // magic, it lights the item its user chose, it heals, cures or ends something, or it gives something that lasts long enough to be cast ahead of a fight.
        // One that needs a foe, a place or a weapon isn't cast there. Target: the creature it is cast at, which can change what it does, as one that heals the living and hurts
        // the undead. Null for a spell without one.
        private bool ActsOutsideEncounter(int ActionsSpent, PlayerCharacter Target)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, Target);
            if (DrawsChoice(SpellCastContext))
            {
                // Which option it draws isn't known yet: one that does something there is enough.
                foreach (string DrawnChoice in new List<string>(SpellCastContext.ListDrawnChoice))
                {
                    if (CreateWithChoice(DrawnChoice).ActsOutsideEncounter(ActionsSpent, Target))
                    {
                        return true;
                    }
                }

                return false;
            }

            if (SpellCastContext.Travel.IsRequested())
            {
                return false;
            }

            if (ActsOnSurroundings(SpellCastContext) || SpellCastContext.Outcome.HasDeedToDo(SpellUser, Choice))
            {
                return true;
            }

            NoteMoments(SpellCastContext);
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            // Looking from somewhere else is of use anywhere.
            if (LastingSpell.Viewpoint != null && !NeedsEncounter(SpellCastContext))
            {
                return true;
            }

            if (NeedsEncounter(SpellCastContext) || (LastingSpell.HasLastingEffects() && !LastingSpell.OutlastsFight()))
            {
                return false;
            }

            return HelpsAtOnce(SpellCastContext) || (LastingSpell.RoundsLeft >= LeastRoundsOutsideEncounter && LastingSpell.HasLastingEffects());
        }

        // The spell detects what is around its user or lights an item it carries.
        private bool ActsOnSurroundings(LifeSimSpellCastContext SpellCastContext)
        {
            return SpellCastContext.Detection.IsRequested() || (SpellCastContext.ItemLight.IsRequested() && Choice.Length > 0);
        }

        // True for a spell that has nothing to act on without an encounter: it needs a foe, a corpse, a weapon, or a place for its area or for what it moves.
        private static bool NeedsEncounter(LifeSimSpellCastContext SpellCastContext)
        {
            bool NeedsFoe = SpellCastContext.Defense != Spell.Defenses.None || SpellCastContext.ListDamage.Count > 0 || SpellCastContext.ListStrike.Count > 0
                || SpellCastContext.TargetsBothSides || SpellCastContext.TargetsCorpse || ChecksFoes(SpellCastContext.Outcome);
            bool NeedsPlace = (HasArea(SpellCastContext.Area) && !SpellCastContext.GathersAllies) || SpellCastContext.Barrier.IsRequested() || SpellCastContext.Teleport.IsRequested()
                || SpellCastContext.ListGrantedMove.Count > 0 || SpellCastContext.ListFollowUp.Count > 0;
            return NeedsFoe || NeedsPlace || SpellCastContext.WeaponRules.IsRequested();
        }

        private static bool ChecksFoes(SpellOutcomeRules Outcome)
        {
            return Outcome.UserCheck != null && !Outcome.UserCheck.IsForPatient();
        }

        // The spell heals, feeds, cures or ends something as it is cast.
        private bool HelpsAtOnce(LifeSimSpellCastContext SpellCastContext)
        {
            SpellOutcomeRules Outcome = SpellCastContext.Outcome;
            foreach (SpellConditionIncrease ConditionChange in Outcome.ListConditionIncrease)
            {
                if (ConditionChange.Increase < 0)
                {
                    return true;
                }
            }

            // What takes minutes to make ready again is made ready between fights.
            if (Outcome.ListReadiedAbility.Count > 0 && CastSpell.CastingTime == Spell.CastingTimes.Minutes)
            {
                return true;
            }

            return SpellCastContext.ListHealing.Count > 0 || SpellCastContext.Counteract.IsRequested() || Outcome.Stabilizes || Outcome.CaresForCreatures() || Outcome.SwitchesViewpoint
                || SpellCastContext.DeadRaise != null || Outcome.RestNights > 0
                || Outcome.ListPersistentRecovery.Count > 0 || Outcome.ListAfflictionChange.Count > 0 || Outcome.Treatment.GivesSomething();
        }

        // True when the spell hurts what it reaches, whether its target defends against it or not.
        public bool DealsDamage(int ActionsSpent)
        {
            return Prepare(GetCastRank(), ActionsSpent, null).ListDamage.Count > 0;
        }

        // True when the spell does something for a friend that fell, as a healing.
        public bool HelpsFallen(int ActionsSpent)
        {
            return HelpsAtOnce(Prepare(GetCastRank(), ActionsSpent, null));
        }

        // True when the spell can be cast with these actions outside an encounter: a reaction has nothing to answer there.
        public bool HasOutsideVersion(int ActionsSpent)
        {
            return CastSpell.CastingTime != Spell.CastingTimes.Reaction && (CastSpell.MinActions == CastSpell.MaxActions || CanCastWithActions(ActionsSpent));
        }

        // True when a spell that needs no target does something outside an encounter.
        public bool CanCastOutsideEncounter(int ActionsSpent)
        {
            return HasOutsideVersion(ActionsSpent) && ActsOutsideEncounter(ActionsSpent, null);
        }

        // True when the spell can be cast at the creature outside an encounter and does something for it there. One its healing harms, as an undead companion, isn't a target.
        public bool CanTargetOutsideEncounter(Skirmish Fight, PlayerCharacter Target, int ActionsSpent)
        {
            return HasOutsideVersion(ActionsSpent) && ActsOutsideEncounter(ActionsSpent, Target) && CanTarget(Fight, Target, ActionsSpent)
                && !LifeSimCharacterParams.GlobalParams.SpellCastContext.HealingHarm.Harms(Target, CastSpell.RelativePath);
        }

        // True when the spell, outside a fight, is for its user and the allies around.
        public bool GathersAllies(int ActionsSpent)
        {
            return Prepare(GetCastRank(), ActionsSpent, null).GathersAllies;
        }

        // The hours of the world its user spends to cast it. 0 for a spell cast with actions.
        public double GetHoursToCast()
        {
            if (CastSpell.CastingTime == Spell.CastingTimes.Minutes)
            {
                return CastSpell.CastingMinutes / 60d;
            }

            return 0d;
        }

        // A spell cast in minutes needs its user free to spend them.
        public bool CanBeginCasting()
        {
            return GetHoursToCast() <= 0d || SpellUser.TimedActivity.CanBegin();
        }

        // Casts the spell outside an encounter, on its targets or on its user. Fight: its user and its targets, without a foe, so nothing reacts to the cast.
        // A spell that detects something looks among the people of its user's map, and the log of its user tells what it found and what it lit.
        public void CastOutsideEncounter(Skirmish Fight, List<PlayerCharacter> ListTarget, int ActionsSpent)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = PayCast(Fight, ListTarget, ActionsSpent, null);
            if (SpellCastContext != null)
            {
                // A body that sits, swims or is in the air keeps its motion.
                if (JumpMotion.UsesGroundBody(SpellUser) && SpellUser.Movement.CurrentPose != Pose.MidAir)
                {
                    FaceAim(ListTarget);
                    Gesture CastGesture = GetCastGesture(ListTarget, SpellCastContext);
                    if (CastGesture != null)
                    {
                        GestureMotion Motion = CastGesture.GetMotion(SpellUser.Animation.GetHandsName());
                        SpellEffect ShownEffect = SpellEffect.Start(this, ListTarget, SpellCastContext, Motion, SpellUser.Animation.PlaySpellCast(CastGesture));
                        if (ShownEffect != null)
                        {
                            ShownEffect.LandOnRelease();
                        }
                    }
                }

                if (ActsOnSurroundings(SpellCastContext))
                {
                    ActOnSurroundings(SpellCastContext);
                }
                else
                {
                    ApplyCast(Fight, ListTarget, ActionsSpent, RandomHelper.Next(20) + 1, null, SpellCastContext, new List<EncounterSequence>());
                }
            }

            SpellCasts.EndNestedCast();
        }

        // Null for an action without a gesture.
        public Gesture GetCastGesture(List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            return GestureChoice.GetCastGesture(GetPerformer(), SpellCastContext, ListTarget);
        }

        private void ActOnSurroundings(LifeSimSpellCastContext SpellCastContext)
        {
            if (SpellCastContext.Detection.IsRequested())
            {
                SpellUser.Logs.AddLog(CastSpell.Name + " " + SpellCastContext.Detection.Detect(SpellUser, SpellUser.SharedMapContex.CurrentMapInfo.People, SpellCastContext.AreaFeet));
            }

            if (SpellCastContext.ItemLight.IsRequested() && Choice.Length > 0)
            {
                SpellUser.Logs.AddLog(CastSpell.Name + " lights " + SpellCastContext.ItemLight.LightItem(SpellUser, Choice, SpellCastContext.CastRank).Name + ".");
            }
        }

        // Casts the spell outside an encounter to travel to the town: spends its slot or Focus Point, then moves its user, its companions and its party there.
        public void CastTravel(NavMapGameManager Manager, TownRecord DestinationTown)
        {
            int CastRank = GetCastRank();
            SpendCastResource(CastRank);
            LifeSimSpellCastContext SpellCastContext = Prepare(CastRank, 0, null);
            List<PlayerCharacter> ListTraveler = WorldTravel.GetFellowTravelers(Manager, SpellUser);
            Vector3 Feet;
            MapInfo ArrivalChunk = SpellCastContext.Travel.GetArrival(DestinationTown, out Feet);
            WorldTravel.TravelTo(Manager, SpellUser, ArrivalChunk, Feet);
            WorldTravel.BringAlong(ArrivalChunk, Feet, ListTraveler);
            SpellUser.Logs.AddLog("Arrived at " + DestinationTown.Name + ".");
            ListTraveler.Add(SpellUser);
            Skirmish Fight = new Skirmish(Manager.Encounters.Relations);
            foreach (PlayerCharacter Traveler in ListTraveler)
            {
                Fight.Add(Traveler);
                SpellCastContext.Outcome.GiveRest(Traveler, Fight);
                SpellCastContext.Outcome.CareFor(SpellUser, Traveler);
            }
        }

        // True when the spell user can cast from the staff with one charge and one of its spell slots: it casts its slot spells spontaneously.
        public bool CanSpendSpellSlotWithItem()
        {
            return SourceItem != null && SourceItem.IsStaff() && CastSpell.SpellType == Spell.SpellTypes.Spell && SpellUser.Combat.HasSlotSpellcastingSource()
                && !SpellUser.Combat.PreparedSlots.PreparesSlotSpells();
        }

        // The options the Spell Cast moment offers for the cast, whatever the actions spent on it. Empty for a spell without options.
        public List<string> GetCastChoices()
        {
            return GetCastChoices(0);
        }

        // The same with those a cast with that many actions adds, as wings that take two actions to grow.
        public List<string> GetCastChoices(int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            List<string> ListCastChoice = new List<string>(SpellCastContext.ListCastChoice);
            InnateSpellRules PoolRules = GetPoolRules();
            if (PoolRules != null)
            {
                for (int C = ListCastChoice.Count - 1; C >= 0; C--)
                {
                    if (!PoolRules.AllowsChoice(ListCastChoice[C]))
                    {
                        ListCastChoice.RemoveAt(C);
                    }
                }
            }

            return ListCastChoice;
        }

        // How many rounds the spell lasts. One that lasts until the daily preparations of its user, or without a set time, has no count of its own.
        public int GetDurationRounds()
        {
            switch (CastSpell.Duration)
            {
                case Spell.Durations.Rounds:
                    return CastSpell.DurationValue;

                case Spell.Durations.Minutes:
                    return CastSpell.DurationValue * RoundsPerMinute;

                case Spell.Durations.Hours:
                    return CastSpell.DurationValue * 60 * RoundsPerMinute;

                case Spell.Durations.Days:
                    return CastSpell.DurationValue * 24 * 60 * RoundsPerMinute;

                // It lasts through the spell user's next turn and ends with it.
                case Spell.Durations.UntilEndOfNextTurn:
                    return 2;

                case Spell.Durations.UntilStartOfNextTurn:
                    return 1;

                case Spell.Durations.UntilDailyPreparations:
                case Spell.Durations.Unlimited:
                case Spell.Durations.Varies:
                    return int.MaxValue;
            }

            return 0;
        }

        // Empty for a spell that isn't cast from an item.
        public string GetSourceItemPath()
        {
            if (SourceItem == null)
            {
                return string.Empty;
            }

            return SourceItem.RelativePath;
        }

        // The source the spell user knows the spell from. A spell known from the source of the slot spells, or not known, is cast from the source of the spell slots.
        // Empty for an action, which needs none.
        public string GetSourceName()
        {
            if (CastSpell.IsAction())
            {
                return string.Empty;
            }

            if (Part != null && Part.SourceName.Length > 0)
            {
                return Part.SourceName;
            }

            if (SourceItem != null)
            {
                return GetItemSourceName();
            }

            if (GrantingSpell != null)
            {
                return GrantingSpell.SourceCastableSpell.GetSourceName();
            }

            KnownSpell OwnSpell = GetOwnSpell();
            if (OwnSpell != null && OwnSpell.SourceName.Length > 0)
            {
                return OwnSpell.SourceName;
            }

            return SpellUser.Combat.SlotSpellcastingSourceName;
        }

        public int GetCastRank()
        {
            return GetCastRank(true);
        }

        // An action its user took right before changes the rank of a cantrip or of a focus spell, as a form taken weaker to last longer.
        public int GetCastRank(bool SpendsResource)
        {
            int CastRank = GetUnshapedCastRank(SpendsResource);
            bool HasShapedRanks = Opening.Spellshape != null && Opening.Spellshape.ShapedRanks != 0;
            if (CastRank == 0 || !HasShapedRanks || CastSpell.SpellType == Spell.SpellTypes.Spell || CastSpell.IsAction())
            {
                return CastRank;
            }

            return Math.Max(Math.Max(1, (int)CastSpell.Rank), CastRank + Opening.Spellshape.ShapedRanks);
        }

        // The rank before the action that shapes the spell changes it.
        private int GetUnshapedCastRank(bool SpendsResource)
        {
            int CastRank = GetOwnCastRank(SpendsResource);
            if (CastRank > 0 && CastSpell.SpellType != Spell.SpellTypes.Spell && Opening.RankChange != null && Opening.RankChange.Changes(CastSpell))
            {
                return Opening.RankChange.GetChangedRank(CastRank);
            }

            return CastRank;
        }

        // A spell from an item is cast from a source of the spell user whose spell list has the spell: the source of its slot spells first.
        // One it fooled is its own source. Empty when the spell is on none of its lists.
        private string GetItemSourceName()
        {
            CharacterCombat Combat = SpellUser.Combat;
            if (Combat.HasSlotSpellcastingSource() && Combat.HasSpellcastingSource(Combat.SlotSpellcastingSourceName)
                && Combat.IsOnSourceSpellList(Combat.SlotSpellcastingSourceName, CastSpell))
            {
                return Combat.SlotSpellcastingSourceName;
            }

            foreach (string SourceName in Combat.GetSpellcastingSourceNames())
            {
                if (Combat.IsOnSourceSpellList(SourceName, CastSpell))
                {
                    return SourceName;
                }
            }

            if (Combat.HasFooled(SourceItem))
            {
                return TrickedItem.SourceName;
            }

            return string.Empty;
        }

        // A spell from an item is cast at the rank of the item while the spell user carries it and it can be activated today.
        // An innate spell is cast at its innate rank while it has uses left today. A prepared spell is cast at the highest rank of a slot left where it is prepared.
        // A cantrip and a focus spell are heightened to half the level of the spell user rounded up, and a focus spell needs a Focus Point unless the cast spends none,
        // as a stance entered through another capability. A spell of a repertoire is cast at the highest rank it is known at that has a slot left, and a signature spell
        // or a spell outside a repertoire is heightened to the highest slot left from its rank. An action grows with the level of its user, as a cantrip does.
        // 0 means the spell cannot be cast now.
        // The round of the fight its user is in. Out of a fight, each cast is in a round of its own.
        private int GetFightRound()
        {
            if (SpellUser.Combat.CombatEncounter == null)
            {
                return SharedGrantedAction.NoRound;
            }

            return SpellUser.Combat.CombatEncounter.Fight.Round;
        }

        private int GetOwnCastRank(bool SpendsResource)
        {
            if (Part != null)
            {
                return Part.Rank;
            }

            // A granted spell is cast at the rank of the spell that grants it, or the rank that spell gives it, while that spell lasts. One that spends a slot needs
            // a slot of its rank.
            if (GrantingSpell != null)
            {
                if (SpellUser.ActiveSpells.GetGrantingSpell(CastSpell.RelativePath) != GrantingSpell)
                {
                    return 0;
                }

                if (GrantingSpell.SharedGrant != null && !GrantingSpell.SharedGrant.CanUse(GetFightRound()))
                {
                    return 0;
                }

                int GrantedRank = GrantingSpell.CastRank;
                if (GrantingSpell.GrantedSpellRank > 0)
                {
                    GrantedRank = GrantingSpell.GrantedSpellRank;
                }

                if (GrantingSpell.GrantedSpellSpendsSlot && !SpellUser.Combat.HasSlotOfRank(GrantedRank))
                {
                    return 0;
                }

                return GrantedRank;
            }

            int AutomaticRank = PracticeMath.CantripRank(SpellUser.Level);
            // An action that follows a spell has the rank of the spell.
            if (CastSpell.IsAction() && ItemSpellRank > 0)
            {
                return ItemSpellRank;
            }

            // So have those of what a spell made.
            if (CastSpell.IsAction() && SpellUser.Combat.IsImage && SpellUser.ActiveSpells.SummoningSpell != null)
            {
                return SpellUser.ActiveSpells.SummoningSpell.CastRank;
            }

            if (CastSpell.IsAction())
            {
                return AutomaticRank;
            }

            if (Opening.SpentSlotRank > 0)
            {
                int LoweredRank = Opening.SpentSlotRank - Opening.SpentSlotLoss;
                if (LoweredRank < CastSpell.Rank || !SpellUser.Combat.HasSlotOfRank(Opening.SpentSlotRank))
                {
                    return 0;
                }

                return LoweredRank;
            }

            if (SourceItem != null && SourceItem.IsStaff())
            {
                return GetStaffCastRank(AutomaticRank);
            }

            if (SourceItem != null)
            {
                if (SpellUser.Inventory.CarriesItem(SourceItem) && SourceItem.CanBeActivatedToday())
                {
                    return ItemSpellRank;
                }

                return 0;
            }

            if (IsInnate())
            {
                return GetInnateCastRank(AutomaticRank);
            }

            if (IsCastFromPreparedSlots())
            {
                if (CastSpell.SpellType == Spell.SpellTypes.Cantrip)
                {
                    if (SpellUser.Combat.PreparedSlots.HasPreparedCantrip(CastSpell.RelativePath))
                    {
                        return AutomaticRank;
                    }

                    return 0;
                }

                return SpellUser.Combat.PreparedSlots.GetHighestPreparedRank(CastSpell.RelativePath);
            }

            if (CastSpell.SpellType == Spell.SpellTypes.Cantrip)
            {
                return AutomaticRank;
            }

            if (CastSpell.SpellType == Spell.SpellTypes.Focus)
            {
                if ((SpendsResource && SpellUser.Combat.Focus.Points <= 0) || AutomaticRank < CastSpell.Rank)
                {
                    return 0;
                }

                return AutomaticRank;
            }

            KnownSpell OwnSpell = GetOwnSpell();
            if (OwnSpell != null && OwnSpell.ListKnownRank.Count > 0 && !OwnSpell.IsSignature)
            {
                return GetHighestKnownRankWithSlot(OwnSpell);
            }

            return SpellUser.Combat.GetHighestSpellSlotRank(CastSpell.RelativePath, CastSpell.Rank);
        }

        // A cantrip of a staff is cast without charges, heightened as the spell user's cantrips are. Another spell needs a spell user able to cast spells of its rank,
        // and its rank in charges, or one charge and a spell slot of its rank or higher for a spontaneous caster that chose so.
        private int GetStaffCastRank(int AutomaticRank)
        {
            int StaffRank = ItemSpellRank;
            if (!SpellUser.Inventory.CarriesItem(SourceItem))
            {
                return 0;
            }

            if (CastSpell.SpellType == Spell.SpellTypes.Cantrip)
            {
                return AutomaticRank;
            }

            if (SpellUser.Combat.GetHighestDailySpellSlotRank() < StaffRank)
            {
                return 0;
            }

            if (SpendsSpellSlotWithItem)
            {
                if (CanSpendSpellSlotWithItem() && SourceItem.Charges >= 1 && SpellUser.Combat.GetHighestSpellSlotRank(CastSpell.RelativePath, StaffRank) > 0)
                {
                    return StaffRank;
                }

                return 0;
            }

            if (SourceItem.Charges >= StaffRank)
            {
                return StaffRank;
            }

            return 0;
        }

        // Spends what the staff cast costs: nothing for a cantrip, one charge and the lowest spell slot that can hold the spell, or the spell's rank in charges.
        private void SpendStaffCast(int CastRank)
        {
            if (CastSpell.SpellType == Spell.SpellTypes.Cantrip)
            {
                return;
            }

            if (SpendsSpellSlotWithItem)
            {
                SourceItem.Charges--;
                for (int R = CastRank; R < SpellUser.Combat.Slots.Length; R++)
                {
                    if (SpellUser.Combat.HasSpellSlot(CastSpell.RelativePath, R))
                    {
                        SpellUser.Combat.SpendSpellSlot(CastSpell.RelativePath, R);
                        break;
                    }
                }
            }
            else
            {
                SourceItem.Charges -= CastRank;
            }

            SourceItem.RefreshCapabilityNames();
        }

        private bool IsInnate()
        {
            KnownSpell OwnSpell = GetOwnSpell();
            return OwnSpell != null && OwnSpell.IsInnate && SourceItem == null && GrantingSpell == null;
        }

        // What casting the spell spends, or what it comes from.
        public CastKinds GetCastKind()
        {
            if (SourceItem != null)
            {
                return CastKinds.Item;
            }

            if (GrantingSpell != null)
            {
                return CastKinds.Granted;
            }

            if (IsInnate())
            {
                return CastKinds.Innate;
            }

            switch (CastSpell.SpellType)
            {
                case Spell.SpellTypes.Cantrip:
                    return CastKinds.Cantrip;

                case Spell.SpellTypes.Focus:
                    return CastKinds.Focus;

                default:
                    return CastKinds.Slot;
            }
        }

        // An innate spell is cast at its innate rank until it was cast as many times as it can be today.
        private int GetInnateCastRank(int AutomaticRank)
        {
            KnownSpell InnateSpell = GetOwnSpell();
            if (!InnateSpell.HasInnateUseLeft(SpellUser))
            {
                return 0;
            }

            if (InnateSpell.InnateRank > 0)
            {
                return InnateSpell.InnateRank;
            }

            if (CastSpell.SpellType == Spell.SpellTypes.Cantrip)
            {
                return AutomaticRank;
            }

            return CastSpell.Rank;
        }

        // A cantrip or a slot spell cast from the source of the slot spells, when that source prepares them in its slots.
        private bool IsCastFromPreparedSlots()
        {
            if (CastSpell.SpellType == Spell.SpellTypes.Focus || !SpellUser.Combat.PreparedSlots.PreparesSlotSpells())
            {
                return false;
            }

            return string.Equals(GetSourceName(), SpellUser.Combat.SlotSpellcastingSourceName, System.StringComparison.OrdinalIgnoreCase);
        }

        private int GetHighestKnownRankWithSlot(KnownSpell OwnedSpell)
        {
            int HighestRank = 0;
            foreach (int KnownRank in OwnedSpell.ListKnownRank)
            {
                if (KnownRank > HighestRank && SpellUser.Combat.HasSpellSlot(CastSpell.RelativePath, KnownRank))
                {
                    HighestRank = KnownRank;
                }
            }

            return HighestRank;
        }

        public bool CanCast()
        {
            return CanCast(true);
        }

        public bool CanCast(bool SpendsResource)
        {
            if (!CastSpell.IsAction() && !CanCastSpells())
            {
                return false;
            }

            // Its user makes one flourish each turn.
            if (IsFlourish() && SpellUser.Combat.FlourishUsed)
            {
                return false;
            }

            int CastRank = GetCastRank(SpendsResource);
            if (Amped && SpendsResource && SpellUser.Combat.Focus.Points <= 0)
            {
                return false;
            }

            // A spell whose shield blocked, as a shield of force, can't be cast again for a while.
            return CastRank > 0 && MeetsCastRequirements(CastRank) && !IsCastBarred(CastRank) && !IsSpentThisRound(CastRank)
                && !SpellUser.Combat.HasTemporaryImmunity(ShieldBlock.GetRecastKey(CastSpell));
        }

        private bool IsFlourish()
        {
            return SaveEffect.HasTraitName(CastSpell.ListTraitsRelativePath, "Flourish");
        }

        // The user has the source the spell is cast from, and nothing keeps it from casting, as a battle form or a silence.
        private bool CanCastSpells()
        {
            string SourceName = GetSourceName();
            return SourceName.Length > 0 && SpellUser.Combat.HasSpellcastingSource(SourceName) && !SpellUser.BattleForm.PreventsSpellcasting()
                && !ConditionRules.SilencesSpell(SpellUser, CastSpell.ListTraitsRelativePath) && !ConditionRules.PreventsTradition(SpellUser, GetTradition());
        }

        // A spell whose temporary immunity includes its user, as a transposition after which both creatures are immune, can't be cast again by a user immune to it, nor a spell
        // that needs an option while it offers none.
        private bool IsCastBarred(int CastRank)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(CastRank, 0, null);
            if (SpellCastContext.NeedsCastChoice && SpellCastContext.ListCastChoice.Count == 0)
            {
                return true;
            }

            bool WaitsForChoice = SpellCastContext.ListCastChoice.Count > 0 && Choice.Length == 0;
            if (SpellCastContext.Outcome.ListDeed.Count > 0 && !WaitsForChoice && !SpellCastContext.Outcome.HasDeedToDo(SpellUser, Choice))
            {
                return true;
            }

            return SpellCastContext.Outcome.ImmunityIncludesSpellUser && SpellUser.Combat.HasTemporaryImmunity(SpellOutcomeRules.GetImmunityKey(CastSpell));
        }

        // A spell cast at most once each round, as the action another spell gives its user, was already cast this round.
        private bool IsSpentThisRound(int CastRank)
        {
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            return Encounter != null && SpellUser.Combat.HasSpentOncePerRound(CastSpell.RelativePath, Encounter.Fight.Round) && Prepare(CastRank, 0, null).CastsOncePerRound;
        }

        // A spell with skills for the Spell Cast Check moment, such as one that requires a stance, is cast only once one of them allows it. The traits and feats of its
        // user can forbid it, as a second hex in a turn.
        private bool MeetsCastRequirements(int CastRank)
        {
            LifeSimSpellCastContext SpellCastContext = StartContext(CastRank, 0, null, new ActiveSpell(this, CastRank, GetDurationRounds()));
            bool HasCastCheck = false;
            foreach (BaseAutomaticSkill SpellSkill in CastSpell.ListActiveSkill)
            {
                if (LifeSimRequirement.HasRequirement(SpellSkill, LifeSimRequirement.SpellCastCheckRequirementName))
                {
                    HasCastCheck = true;
                    SpellSkill.AddSkillEffectsToTarget(LifeSimRequirement.SpellCastCheckRequirementName);
                }
            }

            ApplyUserSpellTraits(LifeSimRequirement.SpellCastCheckRequirementName);
            return (!HasCastCheck || SpellCastContext.CastAllowed) && !SpellCastContext.CastForbidden;
        }

        // True when a skill of the spell does something at the Spell Cast moment with these actions: a spell whose skills only give the 2-action version is not cast with 1.
        public bool CanCastWithActions(int ActionsSpent)
        {
            int CastRank = GetCastRank();
            StartContext(CastRank, ActionsSpent, null, new ActiveSpell(this, CastRank, GetDurationRounds()));
            foreach (BaseAutomaticSkill SpellSkill in CastSpell.ListActiveSkill)
            {
                if (SpellSkill.CanAddSkillEffectsToTarget(LifeSimRequirement.SpellCastRequirementName))
                {
                    // A version whose own traits a condition forbids, such as a manipulate version while restrained, can't be cast.
                    return !ConditionRules.DisablesActionTraits(SpellUser, Prepare(CastRank, ActionsSpent, null).ListActionTraitPath);
                }
            }

            return false;
        }

        // Why its user can't make the Strikes of the spell with what it has in hand, or the moves it needs. Empty when it can, and for a spell without any.
        public string GetUserActionError(int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            foreach (SpellStrikeRules MadeStrikeRules in SpellCastContext.ListStrike)
            {
                string WeaponError = MadeStrikeRules.GetWeaponError(SpellUser, SpellCastContext.LastingSpell);
                if (WeaponError.Length > 0)
                {
                    return WeaponError;
                }
            }

            foreach (EncounterManeuver MadeManeuver in SpellCastContext.ListManeuver)
            {
                if (!MadeManeuver.CanUse(SpellUser))
                {
                    return "You can't do that now.";
                }
            }

            string WeaponHandlingError = SpellCastContext.WeaponHandling.GetError(SpellUser);
            if (WeaponHandlingError.Length > 0)
            {
                return WeaponHandlingError;
            }

            return SpellMoveChecks.GetMoveError(SpellUser, SpellCastContext);
        }

        // Starts the cast and runs the Spell Cast moment of the spell's skills, which add its damage, conditions and healing to the context.
        public LifeSimSpellCastContext Prepare(int CastRank, int ActionsSpent, PlayerCharacter Target)
        {
            return Prepare(CastRank, ActionsSpent, Target, null);
        }

        // Trigger: what triggered a reaction spell, which the Spell Cast moment reads, as the weapon of the attack a penalty is limited to. Null for a cast with actions,
        // and for the checks made before the trigger is known.
        public LifeSimSpellCastContext Prepare(int CastRank, int ActionsSpent, PlayerCharacter Target, ReactionTrigger Trigger)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            bool IsKept = SpellCasts.KeptCasts.IsKeeping && Target == null && Trigger == null && !IsRaisingDamage;
            if (IsKept)
            {
                LifeSimSpellCastContext KeptContext = SpellCasts.KeptCasts.GetContext(this, CastRank, ActionsSpent);
                if (KeptContext != null)
                {
                    StartBattleContext(Target);
                    SpellCasts.ShowContext(KeptContext);
                    return KeptContext;
                }
            }

            LifeSimSpellCastContext SpellCastContext = StartContext(CastRank, ActionsSpent, Target, new ActiveSpell(this, CastRank, GetDurationRounds()));
            SpellCastContext.LastingSpell.CastTarget = Target;
            SpellCastContext.Trigger = Trigger;
            ApplyCastEffects();
            if (SpellCastContext.Outcome.AddedDamageRanks > 0 && !IsRaisingDamage)
            {
                RaiseDamageRank(SpellCastContext, ActionsSpent, Target, Trigger);
            }

            SpellUser.Combat.SpellSpecialties.RaiseDamage(CastSpell, SpellCastContext.ListDamage);
            MarkNonlethalDamage(SpellCastContext);
            if (IsKept)
            {
                SpellCasts.KeptCasts.Keep(this, SpellCastContext);
            }

            return SpellCastContext;
        }

        // The spell is prepared once more at the higher rank, which gives it its damage and its healing.
        private void RaiseDamageRank(LifeSimSpellCastContext SpellCastContext, int ActionsSpent, PlayerCharacter Target, ReactionTrigger Trigger)
        {
            if (SpellCastContext.ListDamage.Count == 0 && SpellCastContext.ListHealing.Count == 0)
            {
                return;
            }

            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            IsRaisingDamage = true;
            SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext HigherContext = Prepare(SpellCastContext.CastRank + SpellCastContext.Outcome.AddedDamageRanks, ActionsSpent, Target, Trigger);
            List<DamagePacket> ListHigherDamage = new List<DamagePacket>(HigherContext.ListDamage);
            List<DamageExpression> ListHigherHealing = new List<DamageExpression>(HigherContext.ListHealing);
            SpellCasts.EndNestedCast();
            IsRaisingDamage = false;
            SpellCastContext.ListDamage.Clear();
            SpellCastContext.ListDamage.AddRange(ListHigherDamage);
            SpellCastContext.ListHealing.Clear();
            SpellCastContext.ListHealing.AddRange(ListHigherHealing);
        }

        private void ApplyCastEffects()
        {
            foreach (BaseAutomaticSkill SpellSkill in CastSpell.ListActiveSkill)
            {
                SpellSkill.AddSkillEffectsToTarget(LifeSimRequirement.SpellCastRequirementName);
            }

            ApplyUserTraits(LifeSimRequirement.SpellCastRequirementName);
            ApplyUserSpellTraits(LifeSimRequirement.ShapesSpellRequirementName);
            ApplyLastingShapes();
            ApplySpellshape();
        }

        // The spells that affect its user add to a spell too while they last, as a body of flame that feeds its fire.
        private void ApplyLastingShapes()
        {
            if (CastSpell.IsAction())
            {
                return;
            }

            foreach (ActiveSpell AffectingSpell in SpellUser.ActiveSpells.GetAffectingSpells())
            {
                if (!AffectingSpell.ShapesUserSpells)
                {
                    continue;
                }

                foreach (BaseAutomaticSkill ShapeSkill in AffectingSpell.CastSpell.ListActiveSkill)
                {
                    ShapeSkill.AddSkillEffectsToTarget(LifeSimRequirement.ShapesSpellRequirementName);
                }
            }
        }

        // The traits and feats of its user add to a spell too, at the moment an action that shapes it does, as magic that runs in the blood.
        private void ApplyUserSpellTraits(string MomentRequirementName)
        {
            if (CastSpell.IsAction())
            {
                return;
            }

            foreach (BaseAutomaticSkill TraitSkill in SpellUser.GetTraitSkills(LifeSimCharacterParams.GlobalParams.SpellCastContext.LastingSpell))
            {
                TraitSkill.AddSkillEffectsToTarget(MomentRequirementName);
            }
        }

        // The action its user shaped the spell with, right before it chose it, adds to the spell as if it were part of it.
        private void ApplySpellshape()
        {
            if (CastSpell.IsAction() || Opening.Spellshape == null)
            {
                return;
            }

            LifeSimCharacterParams.GlobalParams.SpellCastContext.SpellshapeChoice = Opening.Spellshape.Choice;
            foreach (BaseAutomaticSkill ShapeSkill in Opening.Spellshape.CastSpell.ListActiveSkill)
            {
                if (ShapeSkill.CanAddSkillEffectsToTarget(LifeSimRequirement.ShapesSpellRequirementName))
                {
                    LifeSimCharacterParams.GlobalParams.SpellCastContext.IsShaped = true;
                    ShapeSkill.AddSkillEffectsToTarget(LifeSimRequirement.ShapesSpellRequirementName);
                }
            }
        }

        // The traits and feats of its user change what an action does as it is used and while it lasts, as the instinct of a barbarian changes its rage. Their skills name
        // the action they act on (Life Sim Spell Cast Is). At the moments of a Strike, they act on their own.
        private void ApplyUserTraits(string MomentRequirementName)
        {
            if (!CastSpell.IsAction())
            {
                return;
            }

            foreach (BaseAutomaticSkill TraitSkill in SpellUser.GetTraitSkills(LifeSimCharacterParams.GlobalParams.SpellCastContext.LastingSpell))
            {
                TraitSkill.AddSkillEffectsToTarget(MomentRequirementName);
            }
        }

        // The damage of a spell whose effects say it is nonlethal knocks out instead of killing.
        private static void MarkNonlethalDamage(LifeSimSpellCastContext SpellCastContext)
        {
            if (!SpellCastContext.DealsNonlethalDamage)
            {
                return;
            }

            foreach (DamagePacket SpellDamage in SpellCastContext.ListDamage)
            {
                SpellDamage.Nonlethal = true;
            }
        }

        // The fixed DC an effect of the spell gave it, or the DC of the source it is cast from, 0 when its user has no such source. That of an action is the class DC of its user.
        private int GetDifficultyClass(ActiveSpell LastingSpell)
        {
            if (LastingSpell.FixedDifficulty != null)
            {
                return LastingSpell.FixedDifficulty.GetDifficultyClass(SpellUser);
            }

            if (LastingSpell.DifficultySourceName.Length > 0)
            {
                return SpellUser.Combat.SpellDifficultyClass(LastingSpell.DifficultySourceName);
            }

            if (CastSpell.IsAction())
            {
                return ClassDifficulty.GetClassDC(SpellUser);
            }

            string SourceName = GetSourceName();
            if (!SpellUser.Combat.HasSpellcastingSource(SourceName))
            {
                return 0;
            }

            return SpellUser.Combat.SpellDifficultyClass(SourceName) + SpellUser.Combat.SpellSpecialties.GetDifficultyBonus(CastSpell);
        }

        private void StartBattleContext(PlayerCharacter Target)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = SpellUser;
            BattleContext.Opponent = Target;
            BattleContext.Roll = null;
            if (SpellUser.Combat.CombatEncounter != null)
            {
                BattleContext.Fight = SpellUser.Combat.CombatEncounter.Fight;
            }
        }

        // Starts the context of the spell's skills. Their effects add what lasts to the active spell.
        private LifeSimSpellCastContext StartContext(int CastRank, int ActionsSpent, PlayerCharacter Target, ActiveSpell LastingSpell)
        {
            StartBattleContext(Target);
            string SourceName = GetSourceName();
            LifeSimSpellCastContext SpellCastContext = LifeSimCharacterParams.GlobalParams.SpellCasts.GetReusedContext();
            SpellCastContext.CastSpell = CastSpell;
            SpellCastContext.CastRank = CastRank;
            SpellCastContext.HeightenSteps = CastSpell.GetHeightenSteps(CastRank);
            SpellCastContext.ActionsSpent = ActionsSpent;
            SpellCastContext.SourceName = SourceName;
            SpellCastContext.DifficultyClass = GetDifficultyClass(LastingSpell);
            SpellCastContext.AttackBonus = 0;
            SpellCastContext.Defense = CastSpell.Defense;
            if (SpellUser.Combat.HasSpellcastingSource(SourceName))
            {
                SpellCastContext.AttackBonus = SpellUser.Combat.SpellAttackModifier(SourceName);
            }

            SpellCastContext.Target = Target;
            SpellCastContext.Trigger = null;
            SpellCastContext.StartHeight = StartHeight;
            SpellCastContext.GrantingSpell = GrantingSpell;
            SpellCastContext.CastingSpellContext = null;
            SpellCastContext.RangeFeet = GetSpellRangeFeet();
            SpellCastContext.Area = CastSpell.Area;
            SpellCastContext.AreaFeet = CastSpell.AreaFeet;
            SpellCastContext.MaxTargets = 1;
            SpellCastContext.TargetsCreatures = false;
            SpellCastContext.AreaCubes = 1;
            SpellCastContext.AreaCount = 1;
            SpellCastContext.UnderwaterAreaCount = 0;
            SpellCastContext.AreaCenterFeet = 0;
            SpellCastContext.LineWidthFeet = 0;
            SpellCastContext.AnchorLineCount = 0;
            SpellCastContext.AnchorLineFeet = 0;
            SpellCastContext.AreaAroundTarget = false;
            SpellCastContext.AreaFromTarget = false;
            SpellCastContext.AreaEndsAtPoint = false;
            SpellCastContext.AreaBarrierSpellPath = string.Empty;
            SpellCastContext.CastAllowed = false;
            SpellCastContext.CastForbidden = false;
            SpellCastContext.TargetAllowed = false;
            SpellCastContext.ActsOnReactor = false;
            SpellCastContext.ActsOnHurtSource = false;
            SpellCastContext.ListDamage.Clear();
            SpellCastContext.ListCondition.Clear();
            SpellCastContext.ListHealing.Clear();
            SpellCastContext.ListGrantedMove.Clear();
            SpellCastContext.ListStrike.Clear();
            SpellCastContext.StrikeGroup.Clear();
            SpellCastContext.CombinesStrikeDamage = false;
            SpellCastContext.AddsPrecisionOnce = false;
            SpellCastContext.SavesAfterStrike = false;
            SpellCastContext.StrikeDelivery.Clear();
            SpellCastContext.IgnoredAttacks = 0;
            SpellCastContext.IsShaped = false;
            SpellCastContext.Spread.Clear();
            SpellCastContext.Aftermath.Clear();
            SpellCastContext.ListManeuver.Clear();
            SpellCastContext.ImprovesManeuverSuccess = false;
            SpellCastContext.SparesManeuverPenalty = false;
            SpellCastContext.ManeuversFollowSneakAttack = false;
            SpellCastContext.ListMissManeuver.Clear();
            SpellCastContext.ListFollowUp.Clear();
            SpellCastContext.ShieldRaise.Clear();
            SpellCastContext.WeaponHandling.Clear();
            SpellCastContext.MinimumRangeFeet = 0;
            SpellCastContext.TemporaryHitPoints = 0;
            SpellCastContext.StrikeStatusBonus = 0;
            SpellCastContext.StrikeDiceCount = 0;
            SpellCastContext.StrikeDiceFaces = 0;
            SpellCastContext.ListStrikeDamageType.Clear();
            SpellCastContext.ListActionTraitPath.Clear();
            SpellCastContext.ListLostTraitPath.Clear();
            SpellCastContext.ListEffectTraitPath.Clear();
            SpellCastContext.CastsOncePerRound = false;
            SpellCastContext.NeedsCastChoice = false;
            SpellCastContext.GathersAllies = false;
            SpellCastContext.KeepsUserHidden = false;
            SpellCastContext.Choice = Choice;
            SpellCastContext.SustainChoice = LastingSpell.LastChoice;
            SpellCastContext.ListCastChoice.Clear();
            SpellCastContext.ListDrawnChoice.Clear();
            SpellCastContext.SpellshapeChoice = string.Empty;
            SpellCastContext.TargetsCorpse = false;
            SpellCastContext.DeadRaise = null;
            SpellCastContext.Amped = Amped;
            SpellCastContext.PsiCantrip = IsPsiCantrip();
            SpellCastContext.HasAmp = false;
            SpellCastContext.LastingSpell = LastingSpell;
            SpellCastContext.Counteract.Clear();
            SpellCastContext.Teleport.Clear();
            SpellCastContext.Barrier.Clear();
            SpellCastContext.CanTargetBarrierSection = false;
            SpellCastContext.DestroysBarrierSection = false;
            SpellCastContext.AroundCreatureFeet = 0;
            SpellCastContext.LatestZone = null;
            SpellCastContext.TargetsBothSides = false;
            SpellCastContext.SectionLook = string.Empty;
            SpellCastContext.SectionHardnessReduction = 0;
            SpellCastContext.Shield.Clear();
            SpellCastContext.Travel.Clear();
            SpellCastContext.Summon.Clear();
            SpellCastContext.Incarnate = null;
            SpellCastContext.Images = null;
            SpellCastContext.Detection.Clear();
            SpellCastContext.HealingHarm.Clear();
            SpellCastContext.HostileTargetAllowed = false;
            SpellCastContext.DealsNonlethalDamage = false;
            SpellCastContext.ItemLight.Clear();
            SpellCastContext.WeaponRules.Clear();
            SpellCastContext.NamingRules.Clear();
            SpellCastContext.Outcome.Clear();
            SpellCastContext.Outcome.CastRank = CastRank;
            SpellCastContext.Outcome.Origin = GetOrigin();
            SpellCastContext.Outcome.SourceSpell = LastingSpell;
            LastingSpell.DifficultyClass = SpellCastContext.DifficultyClass;
            if (Part != null)
            {
                SpellCastContext.Outcome.SaveCircumstancePenalty = Part.SavePenalty;
            }

            if (Part != null && Part.HasGivenDegree && Target != null)
            {
                LastingSpell.KeepsSaveResults = true;
                LastingSpell.RememberSaveDegree(Target, Part.GivenDegree);
            }

            return SpellCastContext;
        }

        // The creature the range and the line of effect of the spell start from: its user, the being that takes the action, or the animal its user casts a spell with a range
        // through.
        private PlayerCharacter GetOrigin()
        {
            if (Opening.Being != null)
            {
                return Opening.Being;
            }

            if (Opening.Conduit == null || CastSpell.IsAction() || CastSpell.Range == Spell.Ranges.None)
            {
                return SpellUser;
            }

            return Opening.Conduit;
        }

        private int GetSpellRangeFeet()
        {
            if (CastSpell.Range == Spell.Ranges.Touch)
            {
                return Convert.ToInt32(MeleeReach.GetFeet(SpellUser, null)) + SpellUser.Combat.TouchSpellReachFeet;
            }

            if (CastSpell.Range == Spell.Ranges.Feet)
            {
                return CastSpell.RangeFeet;
            }

            return 0;
        }

        // A spell with a target is aimed at a creature, and so is an area placed on a creature or pointed toward it. An emanation has no target.
        // The area cast with the actions spent counts, as a single target with 1 action and a cone with 2.
        // A spell cast at a guessed space, or whose area is aimed at a point, has no creature to aim at.
        public bool NeedsTarget(int ActionsSpent)
        {
            return !AtGuessedSpace && SectionTarget == null && Aim == null && NeedsTarget(Prepare(GetCastRank(), ActionsSpent, null));
        }

        // An emanation takes every creature around the spell user, as the three-action version of a spell that otherwise targets one creature. An area placed with
        // the barrier the spell raises around a point, as the burst of a stalagmite, takes no target either.
        private bool NeedsTarget(LifeSimSpellCastContext SpellCastContext)
        {
            if (SpellCastContext.AreaAroundTarget || SpellCastContext.AreaFromTarget || GetTargetStrike(SpellCastContext) != null)
            {
                return true;
            }

            if (SpellCastContext.Area == Spell.Areas.Emanation || (SpellCastContext.Barrier.IsPlacedByUser() && SpellBarrierForm.IsAroundPoint(SpellCastContext.Barrier.Shape)))
            {
                return false;
            }

            // An option that gives up the spell's area for one creature, as the assault of a poltergeist, is cast at that creature.
            if (HasArea(CastSpell.Area) && !HasArea(SpellCastContext.Area) && SpellCastContext.Defense != Spell.Defenses.None)
            {
                return true;
            }

            return CastSpell.TargetType != Spell.TargetTypes.None || SpellCastContext.TargetsCreatures || IsPlacedArea(SpellCastContext.Area) || IsAimedArea(SpellCastContext.Area);
        }

        // The Strike the spell user makes against the creature the spell is cast at. Null when it makes none.
        private static SpellStrikeRules GetTargetStrike(LifeSimSpellCastContext SpellCastContext)
        {
            foreach (SpellStrikeRules MadeStrikeRules in SpellCastContext.ListStrike)
            {
                if (MadeStrikeRules.Target == SpellStrikeRules.Targets.CastTarget)
                {
                    return MadeStrikeRules;
                }
            }

            return null;
        }

        // A burst, a cylinder, a cube or a square is centered on the creature the spell is aimed at.
        private static bool IsPlacedArea(Spell.Areas CastArea)
        {
            return CastArea == Spell.Areas.Burst || CastArea == Spell.Areas.Cylinder || CastArea == Spell.Areas.Cube || CastArea == Spell.Areas.Square;
        }

        // A cone or a line starts at the spell user and points toward the creature the spell is aimed at.
        private static bool IsAimedArea(Spell.Areas CastArea)
        {
            return CastArea == Spell.Areas.Cone || CastArea == Spell.Areas.Line;
        }

        public static bool HasArea(Spell.Areas CastArea)
        {
            return IsPlacedArea(CastArea) || IsAimedArea(CastArea) || CastArea == Spell.Areas.Emanation;
        }

        public bool HasArea(int ActionsSpent)
        {
            return HasArea(Prepare(GetCastRank(), ActionsSpent, null).Area);
        }

        // True for a spell cast at a corpse instead of a living creature.
        public bool TargetsCorpse(int ActionsSpent)
        {
            return Prepare(GetCastRank(), ActionsSpent, null).TargetsCorpse;
        }

        // True for a spell that brings the dead it reaches back to life.
        public bool RaisesDead(int ActionsSpent)
        {
            return Prepare(GetCastRank(), ActionsSpent, null).DeadRaise != null;
        }

        // True for an action made of Strikes or of moves: each of them gives its user away, or doesn't, as it is made.
        public bool IsRevealedByItsParts(int ActionsSpent)
        {
            if (!CastSpell.IsAction())
            {
                return false;
            }

            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            return SpellCastContext.ListStrike.Count > 0 || SpellCastContext.ListGrantedMove.Count > 0;
        }

        // True for a cast at the creature that leaves its user as hidden as it is, as strange noises from the bushes.
        public bool KeepsUserHidden(int ActionsSpent, PlayerCharacter Target)
        {
            return Prepare(GetCastRank(), ActionsSpent, Target).KeepsUserHidden;
        }

        // True when the creature ignores the prepared cast for one of its traits, as one immune to fear.
        public bool IsIgnoredBy(PlayerCharacter Creature, LifeSimSpellCastContext SpellCastContext)
        {
            return IsKeptFrom(Creature, SpellCastContext) || GetIgnoredTraitName(Creature, SpellCastContext).Length > 0;
        }

        // True when a globe stopped the part of the cast that would reach the creature, or when time or fate keeps it apart from the spell user.
        private bool IsKeptFrom(PlayerCharacter Creature, LifeSimSpellCastContext SpellCastContext)
        {
            TriggeringSpell CastingSpell = SpellCastContext.Outcome.CastingSpell;
            bool IsShielded = CastingSpell != null && SpellGlobes.Shields(CastingSpell.ListStoppingGlobe, Creature);
            return IsShielded || FightIsolation.Separates(SpellUser, Creature);
        }

        // The name of the trait of the prepared cast the creature is immune to the effects of. Empty for none, and for a healing that harms it instead.
        private string GetIgnoredTraitName(PlayerCharacter Creature, LifeSimSpellCastContext SpellCastContext)
        {
            if (SpellCastContext.ListHealing.Count > 0 && SpellCastContext.HealingHarm.Harms(Creature, CastSpell.RelativePath))
            {
                return string.Empty;
            }

            return EffectImmunity.GetIgnoredTraitName(Creature, GetEffectTraits(SpellCastContext), SpellCastContext.ListDamage);
        }

        // How many creatures the spell targets when cast with the actions: 1, or more for a spell without an area whose Spell Cast moment says so.
        // True for a spell that needs one target on each side of the fight.
        public bool TargetsBothSides(int ActionsSpent)
        {
            return Prepare(GetCastRank(), ActionsSpent, null).TargetsBothSides;
        }

        // True for a spell that jumps from each creature it strikes to the next.
        public bool JumpsBetweenTargets(int ActionsSpent)
        {
            return Prepare(GetCastRank(), ActionsSpent, null).Spread.JumpFeet > 0;
        }

        // True when the creature can join those already chosen for the cast. The main target of one that also catches a creature near it comes first.
        public bool FitsChosenTargets(Skirmish Fight, List<PlayerCharacter> ListChosenTarget, PlayerCharacter AddedTarget, int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            if (SpellCastContext.Spread.SecondTargetFeet > 0)
            {
                if (ListChosenTarget.Count == 0)
                {
                    return CanBeMainTarget(Fight, AddedTarget, ActionsSpent);
                }

                return SpellCastContext.Spread.IsSecondTarget(Fight, SpellUser, ListChosenTarget[0], AddedTarget);
            }

            if (SpellCastContext.Spread.JumpFeet > 0 && ListChosenTarget.Count > 0)
            {
                return SpellCastContext.Spread.IsNextJump(Fight, SpellUser, ListChosenTarget, AddedTarget);
            }

            SpellCastShare OwnShare = SpellCastContext.Outcome.TimedOutcome.GetShareOf(CastSpell);
            if (OwnShare != null && Fight.Relations.IsAllied(SpellUser, AddedTarget))
            {
                return FitsSharingAllies(Fight, ListChosenTarget, OwnShare);
            }

            if (!SpellCastContext.TargetsBothSides)
            {
                return true;
            }

            bool IsAddedHostile = Fight.Relations.IsHostile(SpellUser, AddedTarget);
            foreach (PlayerCharacter ChosenTarget in ListChosenTarget)
            {
                if (Fight.Relations.IsHostile(SpellUser, ChosenTarget) == IsAddedHostile)
                {
                    return false;
                }
            }

            return true;
        }

        // True when the spell its user shares as it is cast can have one more ally among its targets. The first target is one it acts on.
        private bool FitsSharingAllies(Skirmish Fight, List<PlayerCharacter> ListChosenTarget, SpellCastShare OwnShare)
        {
            int AllyCount = 0;
            foreach (PlayerCharacter ChosenTarget in ListChosenTarget)
            {
                if (Fight.Relations.IsAllied(SpellUser, ChosenTarget))
                {
                    AllyCount++;
                }
            }

            return ListChosenTarget.Count > 0 && (OwnShare.MaximumAllies == 0 || AllyCount < OwnShare.MaximumAllies);
        }

        // True for a spell its user can share with an ally as it casts it.
        public bool IsSharedAsCast(int ActionsSpent)
        {
            return Prepare(GetCastRank(), ActionsSpent, null).Outcome.TimedOutcome.GetShareOf(CastSpell) != null;
        }

        // How many creatures must be chosen before the spell can be cast.
        public int GetMinimumTargets(int ActionsSpent)
        {
            if (TargetsBothSides(ActionsSpent))
            {
                return 2;
            }

            return 1;
        }

        public int GetMaxTargets(int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            if (HasArea(SpellCastContext.Area) || !NeedsTarget(SpellCastContext))
            {
                return 1;
            }

            if (SpellCastContext.Spread.SecondTargetFeet > 0)
            {
                return 2;
            }

            return System.Math.Max(1, SpellCastContext.MaxTargets);
        }

        // A spell for 1 creature can target any creature, its user and its allies included, as invisibility or haste; one for willing creatures or allies can too.
        public bool CanTargetNonHostile(int ActionsSpent)
        {
            return TargetsAnyCreature(Prepare(GetCastRank(), ActionsSpent, null)) || LimitsToNonHostile();
        }

        // Any creature includes the spell user, and so do willing creatures. An ally is another creature.
        public bool CanTargetSelf(int ActionsSpent)
        {
            return CanTargetSelf(Prepare(GetCastRank(), ActionsSpent, null));
        }

        private bool CanTargetSelf(LifeSimSpellCastContext SpellCastContext)
        {
            return TargetsAnyCreature(SpellCastContext) || CastSpell.TargetType == Spell.TargetTypes.Willing;
        }

        // A spell its user casts on itself, but that its skills give targets, as one that is heightened, can target any creature its target check allows.
        private bool TargetsAnyCreature(LifeSimSpellCastContext SpellCastContext)
        {
            return CastSpell.TargetType == Spell.TargetTypes.Creature || (CastSpell.TargetType == Spell.TargetTypes.None && SpellCastContext.TargetsCreatures);
        }

        // A spell for willing creatures or allies, which reaches a hostile one only when its target check says so.
        private bool LimitsToNonHostile()
        {
            return CastSpell.TargetType == Spell.TargetTypes.Willing || CastSpell.TargetType == Spell.TargetTypes.Ally;
        }

        private bool HasWeaponForSpell(PlayerCharacter Target, SpellWeaponRules WeaponRules)
        {
            if (ChosenWeapon != null)
            {
                return ChosenWeapon.Holder == Target;
            }

            return WeaponRules.GetWeapons(Target).Count > 0;
        }

        public bool CanTarget(Skirmish Fight, PlayerCharacter Target, int ActionsSpent)
        {
            if (CastSpell.TargetType == Spell.TargetTypes.Ally && Target == SpellUser || !EncounterAwareness.CanTarget(Fight, SpellUser, Target))
            {
                return false;
            }

            // Some innate spells are only for their user, or only for others.
            InnateSpellRules PoolRules = GetPoolRules();
            if (PoolRules != null && !PoolRules.AllowsTarget(SpellUser, Target))
            {
                return false;
            }

            return CanBeMainTarget(Fight, Target, ActionsSpent) || CanBeSecondTarget(Fight, Target, ActionsSpent);
        }

        // True for a creature near one that can be the main target of a cast that catches a second one. Runs after the check of the main target, which prepared the cast.
        private bool CanBeSecondTarget(Skirmish Fight, PlayerCharacter Target, int ActionsSpent)
        {
            SpellSpreadRules Spread = LifeSimCharacterParams.GlobalParams.SpellCastContext.Spread;
            if (Spread.SecondTargetFeet <= 0)
            {
                return false;
            }

            foreach (PlayerCharacter MainTarget in Fight.Bodies)
            {
                if (Spread.IsSecondTarget(Fight, SpellUser, MainTarget, Target) && CanBeMainTarget(Fight, MainTarget, ActionsSpent))
                {
                    return true;
                }
            }

            return false;
        }

        private bool CanBeMainTarget(Skirmish Fight, PlayerCharacter Target, int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, Target);
            if (SpellCastContext.TargetsCorpse && (!Target.Combat.Dead || Target.CreatureSize.GetSize() > SpellCastContext.LargestCorpseSize))
            {
                return false;
            }

            if (SpellCastContext.Defense == Spell.Defenses.AC && Target.ActiveSpells.BarsAttacksOf(SpellUser))
            {
                return false;
            }

            // A spell whose user strikes its target reaches as far as the Strike, or as its range when its user goes next to the target first.
            SpellStrikeRules TargetStrike = GetTargetStrike(SpellCastContext);
            if (TargetStrike != null && !MovesToTargetFirst(SpellCastContext))
            {
                return SpellStrikeTargets.GetTargets(this, SpellCastContext, TargetStrike, Target, new List<PlayerCharacter>()).Count > 0
                    && (HasArea(SpellCastContext.Area) || CanChoose(Fight, Target));
            }

            PlayerCharacter Origin = GetOrigin();
            int RangeFeet = SpellCastContext.RangeFeet;
            if (IsAimedArea(SpellCastContext.Area))
            {
                RangeFeet = SpellCastContext.AreaFeet;
            }

            // What it does with something in its hand, as pouring a potion, can go through an opening (FarHand).
            bool ReachesFromAfar = SourceItem != null && CastSpell.IsAction() && FarHand.Reaches(Origin, Target);
            if (!ReachesFromAfar && (!OverworldEncounter.IsWithinRange(Origin, Target, RangeFeet) || IsTooClose(SpellCastContext, CombatFrame.Distance(Origin, Target))))
            {
                return false;
            }

            // A spell needs a line of effect to its target, or to the point its area is centered on: nothing solid and no barrier that stops effects in between.
            if (Target != Origin && !ReachesFromAfar && !Fight.HasLineOfEffect(Origin, Target))
            {
                return false;
            }

            // The maneuvers that follow a Strike wait for it to hit.
            foreach (EncounterManeuver MadeManeuver in SpellCastContext.ListManeuver)
            {
                if (SpellCastContext.ListStrike.Count == 0 && !MovesToTargetFirst(SpellCastContext) && !MadeManeuver.CanTarget(Fight, SpellUser, Target))
                {
                    return false;
                }
            }

            // A spell cast on the weapon of its target needs one there, and goes to the creature with the weapon once it is chosen.
            if (SpellCastContext.WeaponRules.Holder == SpellWeaponRules.Holders.SpellTarget && !HasWeaponForSpell(Target, SpellCastContext.WeaponRules))
            {
                return false;
            }

            // A corpse is only where the spell starts: the target check is for the creatures it affects.
            if (SpellCastContext.TargetsCorpse)
            {
                return true;
            }

            // A spell for willing creatures or allies reaches a hostile one only when its target check says so, as a heal on an undead foe.
            if (LimitsToNonHostile() && Fight.Relations.IsHostile(SpellUser, Target))
            {
                return CanChoose(Fight, Target) && SpellCastContext.HostileTargetAllowed;
            }

            // An area can be placed on any creature, but one around the target of the spell needs a target it can be cast at.
            return (HasArea(SpellCastContext.Area) && !SpellCastContext.AreaAroundTarget) || CanChoose(Fight, Target);
        }

        // True for a spell whose user goes next to its target before what the spell does.
        private static bool MovesToTargetFirst(LifeSimSpellCastContext SpellCastContext)
        {
            foreach (GrantedMoveRules ApproachRules in SpellCastContext.ListGrantedMove)
            {
                if (ApproachRules.ComesBeforeEffects && ApproachRules.Ending == GrantedMoveRules.Endings.NextToTarget)
                {
                    return true;
                }
            }

            return false;
        }

        // The target check of a creature the spell user chooses, which a spell can ask more of than of those its zones act on, as a trail of fire behind a companion.
        private bool CanChoose(Skirmish Fight, PlayerCharacter Target)
        {
            LifeSimSpellCastContext SpellCastContext = LifeSimCharacterParams.GlobalParams.SpellCastContext;
            SpellCastContext.ChoosesTarget = true;
            bool IsAllowed = CanAffect(Fight, Target);
            SpellCastContext.ChoosesTarget = false;
            return IsAllowed;
        }

        // True for a creature temporarily immune to the spell, whoever cast it, or when its user does.
        private bool IsImmune(PlayerCharacter Creature)
        {
            return Creature.Combat.HasTemporaryImmunity(SpellOutcomeRules.GetImmunityKey(CastSpell))
                || Creature.Combat.HasTemporaryImmunity(SpellOutcomeRules.GetOwnImmunityKey(CastSpell, SpellUser));
        }

        // A spell with skills for the Spell Target Check moment affects a creature only once one of them allows it, such as one for living creatures or enemies only.
        // Runs after Prepare: the creature is the opponent while it is checked, then the target is again.
        public bool CanAffect(Skirmish Fight, PlayerCharacter Creature)
        {
            return !IsImmune(Creature) && SuitsCreature(Fight, Creature);
        }

        // The same whether or not the creature is immune to the spell, as one the spell already lasts on.
        private bool SuitsCreature(Skirmish Fight, PlayerCharacter Creature)
        {
            // Nothing reaches such a creature, except the spell that put it out of reach.
            bool IsOutOfReach = Creature.Combat.HasFlag(ConditionRules.UntargetableFlag) || FightIsolation.Separates(SpellUser, Creature);
            if (Creature != SpellUser && IsOutOfReach && !Creature.ActiveSpells.IsAffectedBy(CastSpell.RelativePath))
            {
                return false;
            }

            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            PlayerCharacter CastTarget = Params.BattleContext.Opponent;
            PlayerCharacter ContextSelf = Params.BattleContext.Self;
            Params.BattleContext.Fight = Fight;
            Params.BattleContext.Self = SpellUser;
            Params.BattleContext.Opponent = Creature;
            Params.SpellCastContext.TargetAllowed = false;
            Params.SpellCastContext.HostileTargetAllowed = false;
            bool HasTargetCheck = false;
            foreach (BaseAutomaticSkill SpellSkill in CastSpell.ListActiveSkill)
            {
                if (LifeSimRequirement.HasRequirement(SpellSkill, LifeSimRequirement.SpellTargetCheckRequirementName))
                {
                    HasTargetCheck = true;
                    SpellSkill.AddSkillEffectsToTarget(LifeSimRequirement.SpellTargetCheckRequirementName);
                }
            }

            // The traits and feats of its user can let it act on more creatures, as a healing that castigates the enemies of a faith.
            if (HasTargetCheck && !Params.SpellCastContext.HostileTargetAllowed && !CastSpell.IsAction())
            {
                foreach (BaseAutomaticSkill TraitSkill in SpellUser.GetTraitSkills(Params.SpellCastContext.LastingSpell))
                {
                    TraitSkill.AddSkillEffectsToTarget(LifeSimRequirement.SpellTargetCheckRequirementName);
                }
            }

            Params.BattleContext.Opponent = CastTarget;
            Params.BattleContext.Self = ContextSelf;
            return !HasTargetCheck || Params.SpellCastContext.TargetAllowed;
        }

        // True when the spell cast at the creature does it what its user wants: it helps an ally, and harms a foe.
        public bool Suits(Skirmish Fight, PlayerCharacter Creature, int ActionsSpent)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(false), ActionsSpent, Creature);
            bool HarmsCreature = SpellCastContext.Defense != Spell.Defenses.None || SpellCastContext.ListDamage.Count > 0;
            if (SpellCastContext.ListHealing.Count > 0)
            {
                HarmsCreature = SpellCastContext.HealingHarm.Harms(Creature, CastSpell.RelativePath);
            }

            bool IsSuited = CanAffect(Fight, Creature) && HarmsCreature == Fight.Relations.IsHostile(SpellUser, Creature);
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return IsSuited;
        }

        // The space the spell affects when it is aimed at the target. The target is null for an emanation.
        // The area of the cast the context prepared, placed on the target or pointed toward it, in the frame of the spell user's chunk. A cast that places several
        // areas has one at each of its points.
        public SpellDamageArea CreateDamageArea(PlayerCharacter Target, LifeSimSpellCastContext SpellCastContext)
        {
            float AreaSize = PracticeMath.ToUnits(SpellCastContext.AreaFeet);
            MapInfo Frame = CombatFrame.FrameOf(SpellUser);
            // An area placed with the barrier the spell raises around a point, as the burst of a stalagmite, is centered on that point.
            if (Target == null && Placement != null && SpellBarrierForm.IsAroundPoint(Placement.Shape) && IsPlacedArea(SpellCastContext.Area))
            {
                return new SpellDamageArea(Placement.Frame, Placement.ListPoint[0], AreaSize);
            }

            if (Aim != null && Aim.Lines != null)
            {
                return Aim.Lines.GetArea(Frame);
            }

            if (!IsPlacedArea(SpellCastContext.Area) && !IsAimedArea(SpellCastContext.Area) && !IsAroundPoints(SpellCastContext))
            {
                PlayerCharacter Center = GetPerformer();
                if (SpellCastContext.AreaAroundTarget)
                {
                    Center = Target;
                }

                return new SpellDamageArea(Frame, CombatFrame.PositionSeenBy(SpellUser, Center), OverworldEncounter.GetEmanationUnits(Center, SpellCastContext.AreaFeet));
            }

            if (SpellCastContext.AreaFromTarget)
            {
                Vector3 TargetPosition = CombatFrame.PositionSeenBy(SpellUser, Target);
                SpellDamageArea.Shapes AreaShape = SpellDamageArea.Shapes.Cone;
                if (SpellCastContext.Area == Spell.Areas.Line)
                {
                    AreaShape = SpellDamageArea.Shapes.Line;
                }

                return new SpellDamageArea(Frame, AreaShape, TargetPosition, TargetPosition - SpellUser.Position, AreaSize, PracticeMath.ToUnits(5));
            }

            List<SpellDamageArea> ListArea = new List<SpellDamageArea>();
            foreach (Vector3 AimedPosition in GetAimedPositions(Target))
            {
                ListArea.Add(CreateAreaAt(AimedPosition, SpellCastContext));
            }

            if (ListArea.Count == 1)
            {
                return ListArea[0];
            }

            return new SpellDamageArea(ListArea);
        }

        // True for an area that spreads from a point: a burst, and an emanation around the points where the moves of the spell user ended, as splashes, instead of around the
        // spell user (GrantedMoveRules.CentersArea). What hides a creature from the point keeps it out of the area.
        private bool IsAroundPoints(LifeSimSpellCastContext SpellCastContext)
        {
            if (SpellCastContext.Area == Spell.Areas.Burst)
            {
                return !SpellCastContext.AreaAroundTarget && !SpellCastContext.AreaFromTarget && (Aim == null || Aim.Lines == null);
            }

            return SpellCastContext.Area == Spell.Areas.Emanation && !SpellCastContext.AreaAroundTarget && Aim != null && Aim.Lines == null;
        }

        // Where the one that uses it stands, in the frame of the spell user's chunk.
        private Vector3 GetStartPosition()
        {
            return CombatFrame.PositionSeenBy(SpellUser, GetPerformer());
        }

        // Where a cone starts, in the frame of the spell user's chunk: the spell user, or the foot of a barrier it raised (AreaBarrierSpellPath).
        private Vector3 GetAimedAreaOrigin(LifeSimSpellCastContext SpellCastContext)
        {
            SpellBarrier StartingBarrier = GetStartingBarrier(SpellCastContext);
            if (StartingBarrier == null)
            {
                return GetStartPosition();
            }

            return CombatFrame.PointForCreature(SpellUser, StartingBarrier.ListSection[0].GetFoot(), StartingBarrier.Frame);
        }

        // Null for an area that doesn't start at a barrier, or once the barrier is gone.
        private SpellBarrier GetStartingBarrier(LifeSimSpellCastContext SpellCastContext)
        {
            if (SpellCastContext.AreaBarrierSpellPath.Length == 0)
            {
                return null;
            }

            foreach (ActiveSpell OwnSpell in SpellUser.ActiveSpells.GetCastSpells())
            {
                if (OwnSpell.CastSpell.RelativePath == SpellCastContext.AreaBarrierSpellPath && OwnSpell.ListBarrier.Count > 0)
                {
                    return OwnSpell.ListBarrier[0];
                }
            }

            return null;
        }

        // True when something solid of the world stands between the edge of the barrier and the creature.
        private static bool IsHiddenFromBarrier(SpellBarrier StartingBarrier, PlayerCharacter Creature)
        {
            if (StartingBarrier == null)
            {
                return false;
            }

            Vector3 Foot = StartingBarrier.ListSection[0].GetFoot();
            Vector3 CreaturePosition = CombatFrame.PositionIn(Creature, StartingBarrier.Frame);
            Vector3 Toward = CreaturePosition - Foot;
            Toward.Z = 0f;
            float EdgeDistance = PracticeMath.ToUnits(StartingBarrier.Form.RadiusFeet + 1f);
            if (Toward.Length() <= EdgeDistance)
            {
                return false;
            }

            Vector3 Edge = Foot + Vector3.Normalize(Toward) * EdgeDistance;
            return RangedCover.IsLineObstructed(StartingBarrier.Frame, Edge + SpellBarrier.LineRise, CreaturePosition + SpellBarrier.LineRise);
        }

        // One area of the cast placed on the position or pointed toward it, in the frame of the spell user's chunk.
        private SpellDamageArea CreateAreaAt(Vector3 AimedPosition, LifeSimSpellCastContext SpellCastContext)
        {
            float AreaSize = PracticeMath.ToUnits(SpellCastContext.AreaFeet);
            MapInfo Frame = CombatFrame.FrameOf(SpellUser);
            switch (SpellCastContext.Area)
            {
                case Spell.Areas.Cone:
                    Vector3 ConeOrigin = GetAimedAreaOrigin(SpellCastContext);
                    return new SpellDamageArea(Frame, SpellDamageArea.Shapes.Cone, ConeOrigin, AimedPosition - ConeOrigin, AreaSize, 0f);

                case Spell.Areas.Emanation:
                    return new SpellDamageArea(Frame, AimedPosition, OverworldEncounter.GetEmanationUnits(SpellUser, SpellCastContext.AreaFeet));

                case Spell.Areas.Line:
                    Vector3 LineOrigin = GetStartPosition();
                    if (SpellCastContext.AreaEndsAtPoint)
                    {
                        AreaSize = Math.Min(AreaSize, Vector3.Distance(LineOrigin, AimedPosition));
                    }

                    // A line 5 feet wide reaches the creatures whose middle is within 5 feet of its own.
                    float LineReachFeet = (5 + Math.Max(5, SpellCastContext.LineWidthFeet)) / 2f;
                    SpellDamageArea LineArea = new SpellDamageArea(Frame, SpellDamageArea.Shapes.Line, LineOrigin, AimedPosition - LineOrigin, AreaSize,
                        PracticeMath.ToUnits(LineReachFeet));
                    if (CastSpell.AreaIncludesSpellUser)
                    {
                        return LineArea.CreateFromBeneath(SpellUser.CreatureSize.GetSpaceRadiusUnits());
                    }

                    return LineArea;

                case Spell.Areas.Cube:
                case Spell.Areas.Square:
                    if (SpellCastContext.AreaCubes > 1)
                    {
                        return CreateCubeRow(Frame, AimedPosition, AreaSize, SpellCastContext.AreaCubes);
                    }

                    return new SpellDamageArea(Frame, SpellDamageArea.Shapes.Cube, AimedPosition, Vector3.UnitX, AreaSize / 2f, 0f);

                default:
                    return new SpellDamageArea(Frame, AimedPosition, AreaSize);
            }
        }

        // Cubes side by side in a row that starts with the one around the position and goes on away from the spell user.
        private SpellDamageArea CreateCubeRow(MapInfo Frame, Vector3 Position, float SideUnits, int CubeCount)
        {
            Vector3 Away = Position - GetStartPosition();
            Away.Z = 0f;
            if (Away.LengthSquared() < .0001f)
            {
                Away = Vector3.UnitX;
            }

            Away = Vector3.Normalize(Away);
            return new SpellDamageArea(Frame, SpellDamageArea.Shapes.Line, Position - Away * (SideUnits * .5f), Away, SideUnits * CubeCount, SideUnits * .5f);
        }

        // In an action fight, a creature that dodges right as a harmful area goes off is spared.
        private bool IsDodging(PlayerCharacter AreaCombatant, LifeSimSpellCastContext SpellCastContext)
        {
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            return Encounter != null && Encounter.RealTime && SpellCastContext.Defense != Spell.Defenses.None && Encounter.Action.GetFighter(AreaCombatant).IsEvading();
        }

        // The creature a placed area is centered on: the first target, or none for an area placed with its barrier, as the burst of a stalagmite.
        private static PlayerCharacter GetAreaAnchor(List<PlayerCharacter> ListTarget)
        {
            if (ListTarget.Count == 0)
            {
                return null;
            }

            return ListTarget[0];
        }

        // The creatures the spell affects: its targets, or the living creatures in the area of the cast the context prepared, placed on the first target. An area that starts
        // at the spell user needs a line of effect from it, and leaves it out unless the spell affects it. One around the target needs a line of effect from the target,
        // and so does one that starts at the target, which leaves it out. An area that heals reaches the creatures that fell in it too.
        // Lines drawn from creature to creature leave out the creatures they connect.
        public List<PlayerCharacter> GetAffectedCreatures(Skirmish Fight, List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            List<PlayerCharacter> ListAffected = new List<PlayerCharacter>();
            // The one that calls a being only says where it appears.
            if (SpellCastContext.Incarnate != null)
            {
                return ListAffected;
            }

            if (!HasArea(SpellCastContext.Area))
            {
                ListAffected.AddRange(ListTarget);
                InnateSpellRules PoolRules = GetPoolRules();
                if (PoolRules != null && PoolRules.Aim == InnateSpellRules.Aims.WithSpellUser && !ListAffected.Contains(SpellUser))
                {
                    if (ListAffected.Count >= SpellCastContext.MaxTargets)
                    {
                        ListAffected.RemoveAt(ListAffected.Count - 1);
                    }

                    ListAffected.Insert(0, SpellUser);
                }

                return ListAffected;
            }

            SpellDamageArea DamageArea = CreateDamageArea(GetAreaAnchor(ListTarget), SpellCastContext);
            bool HasLines = Aim != null && Aim.Lines != null;
            bool StartsAtBarrier = SpellCastContext.AreaBarrierSpellPath.Length > 0;
            bool StartsAtSpellUser = !IsPlacedArea(SpellCastContext.Area) && !SpellCastContext.AreaAroundTarget && !SpellCastContext.AreaFromTarget && !HasLines && !StartsAtBarrier;
            bool SparesFriends = SparesFriendsInAction(SpellCastContext);
            foreach (PlayerCharacter AreaCombatant in Fight.Bodies)
            {
                if ((SparesFriends && IsFriend(Fight, AreaCombatant)) || IsKeptFrom(AreaCombatant, SpellCastContext))
                {
                    continue;
                }

                bool IsReached = AreaCombatant.CurrentHP > 0 || CanHealFallen(Fight, AreaCombatant, SpellCastContext) || (AreaCombatant.Combat.Dead && SpellCastContext.DeadRaise != null);
                if (!IsReached || !DamageArea.Contains(AreaCombatant) || IsDodging(AreaCombatant, SpellCastContext))
                {
                    continue;
                }

                if (HasLines && Aim.Lines.HasAnchor(AreaCombatant))
                {
                    continue;
                }

                if (SpellCastContext.AreaAroundTarget && AreaCombatant != ListTarget[0] && !Fight.HasLineOfEffect(ListTarget[0], AreaCombatant))
                {
                    continue;
                }

                if (SpellCastContext.AreaFromTarget && (AreaCombatant == ListTarget[0] || !Fight.HasLineOfEffect(ListTarget[0], AreaCombatant)))
                {
                    continue;
                }

                if (SpellCastContext.Outcome.SparesSpellUser && AreaCombatant == SpellUser)
                {
                    continue;
                }

                if (StartsAtSpellUser && AreaCombatant == GetPerformer())
                {
                    if (!CastSpell.AreaIncludesSpellUser)
                    {
                        continue;
                    }
                }
                else if (IsAroundPoints(SpellCastContext))
                {
                    if (!SeesCenterOf(DamageArea, AreaCombatant))
                    {
                        continue;
                    }
                }
                else if (StartsAtSpellUser && Fight.GetRangedCover(GetPerformer(), AreaCombatant).Blocked)
                {
                    continue;
                }
                else if (StartsAtBarrier && IsHiddenFromBarrier(GetStartingBarrier(SpellCastContext), AreaCombatant))
                {
                    continue;
                }

                if (CanAffect(Fight, AreaCombatant))
                {
                    ListAffected.Add(AreaCombatant);
                }
            }

            SpareCreatures(Fight, SpellCastContext, ListAffected);
            return ListAffected;
        }

        // The spell leaves alone as many creatures as its user can spare: the allies it would harm, and the foes it would heal.
        private void SpareCreatures(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListAffected)
        {
            int SparedLeft = SpellCastContext.Outcome.SparedCreatureCount;
            for (int C = ListAffected.Count - 1; C >= 0 && SparedLeft > 0; C--)
            {
                PlayerCharacter AffectedCreature = ListAffected[C];
                bool HarmsCreature = SpellCastContext.Defense != Spell.Defenses.None || SpellCastContext.ListDamage.Count > 0;
                if (SpellCastContext.ListHealing.Count > 0)
                {
                    HarmsCreature = SpellCastContext.HealingHarm.Harms(AffectedCreature, CastSpell.RelativePath);
                }

                if (HarmsCreature != Fight.Relations.IsHostile(SpellUser, AffectedCreature))
                {
                    ListAffected.RemoveAt(C);
                    SparedLeft--;
                }
            }
        }

        // True for a creature at 0 Hit Points that the healing of the spell can bring back: one that isn't dead, nor a foe, which its fall took out of the fight.
        private bool CanHealFallen(Skirmish Fight, PlayerCharacter FallenCreature, LifeSimSpellCastContext SpellCastContext)
        {
            return SpellCastContext.ListHealing.Count > 0 && !FallenCreature.Combat.Dead && !Fight.Relations.IsEnemy(SpellUser, FallenCreature)
                && !SpellCastContext.HealingHarm.Harms(FallenCreature, CastSpell.RelativePath);
        }

        // True when nothing solid is between the creature and the center of one of the areas it stands in.
        private static bool SeesCenterOf(SpellDamageArea DamageArea, PlayerCharacter AreaCombatant)
        {
            foreach (SpellDamageArea AreaPiece in DamageArea.GetPieces())
            {
                if (AreaPiece.Contains(AreaCombatant) && RangedCover.IsReachedFrom(AreaPiece.Origin, AreaPiece.Frame, AreaCombatant))
                {
                    return true;
                }
            }

            return false;
        }

        // The foes a hostile cast is aimed at or catches in its area. Empty for a spell that harms nobody. The Strikes of the spell are hostile actions of their own.
        public List<PlayerCharacter> GetThreatenedFoes(Skirmish Fight, List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            List<PlayerCharacter> ListFoe = new List<PlayerCharacter>();
            bool HarmsNobody = SpellCastContext.Defense == Spell.Defenses.None && SpellCastContext.ListDamage.Count == 0 && SpellCastContext.ListCondition.Count == 0;
            if (HarmsNobody || (SpellCastContext.ListStrike.Count > 0 && !HasArea(SpellCastContext.Area)))
            {
                return ListFoe;
            }

            foreach (PlayerCharacter AffectedCreature in GetAffectedCreatures(Fight, ListTarget, SpellCastContext))
            {
                if (AffectedCreature != null && AffectedCreature != SpellUser && Fight.Relations.IsHostile(SpellUser, AffectedCreature))
                {
                    ListFoe.Add(AffectedCreature);
                }
            }

            return ListFoe;
        }

        // Spends the slot or Focus Point and casts the spell at its target, or around its user for an emanation. A disrupted spell spends them and does nothing.
        public EncounterSpellCast Cast(Skirmish Fight, PlayerCharacter Target, int ActionsSpent, int Natural)
        {
            return Cast(Fight, Target, ActionsSpent, Natural, null);
        }

        // Trigger: what triggered a reaction spell, which the spell's target checks read. Null for a cast with actions.
        public EncounterSpellCast Cast(Skirmish Fight, PlayerCharacter Target, int ActionsSpent, int Natural, ReactionTrigger Trigger)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Target);
            return Cast(Fight, ListTarget, ActionsSpent, Natural, Trigger);
        }

        // Casts the spell at each of its targets, the first one first: a spell attack is rolled against each with the multiple attack penalty it had before the first,
        // and against a save the damage is rolled once for all of them. The first target is the one an area is placed on and a teleportation or a counteract aims at.
        public EncounterSpellCast Cast(Skirmish Fight, List<PlayerCharacter> ListTarget, int ActionsSpent, int Natural)
        {
            return Cast(Fight, ListTarget, ActionsSpent, Natural, null);
        }

        // The cost of the cast comes first; the cast then goes on as a sequence (EncounterSpellCast): it starts as an action, which can waste it, the creatures of the fight
        // react to it, then it takes effect (ApplyCast). The cast has a spell context of its own.
        public EncounterSpellCast Cast(Skirmish Fight, List<PlayerCharacter> ListTarget, int ActionsSpent, int Natural, ReactionTrigger Trigger)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = PayCast(Fight, ListTarget, ActionsSpent, Trigger);
            SpellCastContext.LastingSpell.UserPlaceAtCast = FramedPoint.GetPlaceOf(SpellUser);
            EncounterSpellCast SpellCast = new EncounterSpellCast(Fight, this, ListTarget, ActionsSpent, Natural, Trigger, SpellCastContext);
            SpellCasts.EndNestedCast();
            Fight.StartSequence(SpellCast, SpellUser);
            return SpellCast;
        }

        // The action its user takes to cast the spell, or to use what isn't a spell, as a rage, with the traits this version of it adds.
        public CreatureAction CreateCastAction(Skirmish Fight, List<PlayerCharacter> ListTarget, ReactionTrigger Trigger, LifeSimSpellCastContext SpellCastContext)
        {
            CreatureAction.Scopes Scope = CreatureAction.Scopes.Whole;
            if (Trigger != null || CastSpell.CastingTime == Spell.CastingTimes.Reaction)
            {
                Scope = CreatureAction.Scopes.Reaction;
            }

            List<string> ListTraitPath = GetActionTraits();
            ListTraitPath.AddRange(SpellCastContext.ListActionTraitPath);
            foreach (string LostTraitPath in SpellCastContext.ListLostTraitPath)
            {
                ListTraitPath.Remove(LostTraitPath);
            }

            return new CreatureAction(SpellUser, GetActionKind(), Scope, CastSpell.Name, ListTraitPath, GetThreatenedFoes(Fight, ListTarget, SpellCastContext), SpellCastContext.IsSpellAttack());
        }

        // The action its user takes to cast a spell that isn't itself against anyone: a stance, or a spell its Strikes deliver, which are the hostile actions.
        public CreatureAction CreateCastActionWithoutFoe()
        {
            return new CreatureAction(SpellUser, GetActionKind(), CreatureAction.Scopes.Whole, CastSpell.Name, GetActionTraits(), new List<PlayerCharacter>(), false);
        }

        // A spell has the trait of the tradition it is cast from besides its own, as Primal.
        public bool HasTraitOrTradition(string TraitPath)
        {
            return SaveEffect.HasTraitName(GetActionTraits(), TraitPath);
        }

        private List<string> GetActionTraits()
        {
            List<string> ListTraitPath = new List<string>(CastSpell.ListTraitsRelativePath);
            string Tradition = GetTradition();
            if (Tradition.Length > 0 && !CastSpell.IsAction())
            {
                ListTraitPath.Add(Tradition);
            }

            return ListTraitPath;
        }

        private CreatureAction.Kinds GetActionKind()
        {
            if (CastSpell.IsAction())
            {
                return CreatureAction.Kinds.Other;
            }

            return CreatureAction.Kinds.Spell;
        }

        // Pays the cost of the cast, in the spell context of the cast, which it returns.
        private LifeSimSpellCastContext PayCast(Skirmish Fight, List<PlayerCharacter> ListTarget, int ActionsSpent, ReactionTrigger Trigger)
        {
            // A spell cast at a guessed space with no creature in it has no target.
            PlayerCharacter Target = null;
            if (ListTarget.Count > 0)
            {
                Target = ListTarget[0];
            }

            if (IsFlourish())
            {
                SpellUser.Combat.FlourishUsed = true;
            }

            // The offer of a triggered reaction spends it (CharacterReaction).
            if (Trigger == null && CastSpell.CastingTime == Spell.CastingTimes.Reaction)
            {
                Fight.SpendReaction(SpellUser, CastSpell.Name);
            }

            int CastRank = GetCastRank();
            LifeSimSpellCastContext SpellCastContext = Prepare(CastRank, ActionsSpent, Target, Trigger);
            if (SourceItem != null && !SourceItem.IsStaff())
            {
                ReportItemUse(Fight, SpellUser.Inventory.UseItem(SourceItem, RandomHelper.Next(20) + 1));
            }
            else if (!SpellCastContext.Outcome.KeepsSpellSlot || CastSpell.SpellType != Spell.SpellTypes.Spell)
            {
                SpendCastResource(CastRank);
            }

            if (Amped)
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" amps ").AddAction(CastSpell.Name).AddText("."));
            }

            bool CastHasArea = HasArea(SpellCastContext.Area);
            List<PlayerCharacter> ListSpellTarget = new List<PlayerCharacter>();
            if ((!CastHasArea || SpellCastContext.AreaAroundTarget || SpellCastContext.AreaFromTarget) && NeedsTarget(SpellCastContext))
            {
                foreach (PlayerCharacter SpellTarget in ListTarget)
                {
                    if (SpellTarget != null)
                    {
                        ListSpellTarget.Add(SpellTarget);
                    }
                }
            }

            TriggeringSpell CastingSpell = new TriggeringSpell(SpellUser, CastSpell, CastRank, SpellCastContext.DifficultyClass, GetTradition(), ActionsSpent, CastHasArea, ListSpellTarget);
            SpellCastContext.Outcome.CastingSpell = CastingSpell;
            return SpellCastContext;
        }

        // The spell user turns to what the spell is aimed at: the space it guessed, the first point of an area, or its first target.
        public void FaceAim(List<PlayerCharacter> ListTarget)
        {
            if (AtGuessedSpace)
            {
                OverworldEncounter.FacePoint(SpellUser, GuessedSpace);
                return;
            }

            if (Aim != null && Aim.Lines == null)
            {
                OverworldEncounter.FacePoint(GetPerformer(), Aim.GetPoints(GetPerformer())[0]);
                return;
            }

            if (ListTarget.Count > 0 && ListTarget[0] != null && ListTarget[0] != SpellUser)
            {
                OverworldEncounter.FaceStrikeTarget(GetPerformer(), ListTarget[0]);
            }
        }

        // The tradition of the source the spell is cast from, as Arcane. Empty for a source without one.
        public string GetTradition()
        {
            string SourceName = GetSourceName();
            if (!SpellUser.Combat.HasSpellcastingSource(SourceName))
            {
                return "";
            }

            return SpellUser.Combat.GetSpellcastingSource(SourceName).Tradition;
        }

        // The spell as the AI weighs it: with the first of the options it draws at random, which stands for the others. The same spell when it draws none.
        public CastableSpell CreateDrawnAI(int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            if (DrawsChoice(SpellCastContext))
            {
                return CreateWithChoice(SpellCastContext.ListDrawnChoice[0]);
            }

            return this;
        }

        // True for a spell that draws one of its options at random, before it is drawn.
        private bool DrawsChoice(LifeSimSpellCastContext SpellCastContext)
        {
            return Choice.Length == 0 && SpellCastContext.ListDrawnChoice.Count > 0;
        }

        // The cast once the reactions to it are over, in its own context: a counteracted spell does nothing; a spell whose rank a reaction lowered, that a reaction
        // turned back on its user, or whose DC changed, as when its user just got frightened, is prepared again for it. Its user's lasting spells then act on it, and it
        // takes effect, once its user made the Strikes it has it make. The sequences it starts, as those Strikes or the saves against it, join the list.
        public void ApplyCast(Skirmish Fight, List<PlayerCharacter> ListTarget, int ActionsSpent, int Natural, ReactionTrigger Trigger, LifeSimSpellCastContext SpellCastContext,
            List<EncounterSequence> ListStartedSequence)
        {
            TriggeringSpell CastingSpell = SpellCastContext.Outcome.CastingSpell;
            if (CastingSpell.Counteracted)
            {
                Fight.LastDegree = null;
                Fight.LastDamage = 0;
                return;
            }

            if (CastingSpell.IsTurnedOnUser)
            {
                ListTarget = new List<PlayerCharacter>();
                ListTarget.Add(SpellUser);
            }

            if (CastingSpell.TurnedBackFrom != null)
            {
                ListTarget[ListTarget.IndexOf(CastingSpell.TurnedBackFrom)] = SpellUser;
            }

            PlayerCharacter Target = null;
            if (ListTarget.Count > 0)
            {
                Target = ListTarget[0];
            }

            // The target changes too once a move that comes before the effects passed through a creature.
            bool HasNewTarget = CastingSpell.TurnedBackFrom != null || CastingSpell.IsTurnedOnUser || SpellCastContext.Target != Target;
            // And so does the spell, once such moves gave its area its points.
            bool HasNewAim = SpellCastContext.LastingSpell.SourceCastableSpell != this;
            if (CastingSpell.CastRank != SpellCastContext.CastRank || HasNewTarget || HasNewAim || GetDifficultyClass(SpellCastContext.LastingSpell) != SpellCastContext.DifficultyClass)
            {
                FramedPoint UserPlaceAtCast = SpellCastContext.LastingSpell.UserPlaceAtCast;
                SpellCastContext = Prepare(CastingSpell.CastRank, ActionsSpent, Target, Trigger);
                SpellCastContext.Outcome.CastingSpell = CastingSpell;
                SpellCastContext.LastingSpell.UserPlaceAtCast = UserPlaceAtCast;
            }

            if (DrawsChoice(SpellCastContext))
            {
                string DrawnChoice = SpellCastContext.ListDrawnChoice[RandomHelper.Next(SpellCastContext.ListDrawnChoice.Count)];
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText("'s ").AddAction(CastSpell.Name).AddText(" draws ").AddAction(DrawnChoice).AddText("."));
                CastableSpell DrawnSpell = CreateWithChoice(DrawnChoice);
                LifeSimSpellCastContext DrawnContext = DrawnSpell.Prepare(CastingSpell.CastRank, ActionsSpent, Target, Trigger);
                DrawnContext.Outcome.CastingSpell = CastingSpell;
                DrawnSpell.ApplyCast(Fight, ListTarget, ActionsSpent, Natural, Trigger, DrawnContext, ListStartedSequence);
                return;
            }

            // An ally that cast it with its user makes it deal more damage at once.
            if (CastingSpell.DamageBonus > 0 && SpellCastContext.ListDamage.Count > 0 && CastSpell.Duration == Spell.Durations.Instant)
            {
                SpellCastContext.ListDamage[0].Flat += CastingSpell.DamageBonus;
            }

            int CastRank = CastingSpell.CastRank;
            if (SpellCastContext.Outcome.Companion != null)
            {
                SpellCastContext.Outcome.Companion.SpendSlot(SpellUser);
            }

            SpellCastContext.LastingSpell.ListStoppingGlobe.AddRange(CastingSpell.ListStoppingGlobe);
            SpellCastContext.LastingSpell.CastArea = GetCastArea(ListTarget, SpellCastContext);
            SpellUser.ActiveSpells.NoteUserCast(CastSpell);
            if (!CastSpell.IsAction() && CastSpell.CastingTime == Spell.CastingTimes.Actions)
            {
                SpellUser.Combat.LastCast = this;
                SpellUser.Combat.LastCastRecord = new CastRecord(CastSpell, CastRank, SpellCastContext.ListDamage);
                SpellUser.Combat.TurnCastRecord = SpellUser.Combat.LastCastRecord;
            }

            SpellCastContext.Outcome.StartCooldowns(SpellUser);
            if (SpellCastContext.Outcome.WaitingActionPath.Length > 0 && !IsReleased)
            {
                WaitForCreature(Fight, SpellCastContext.Outcome.WaitingActionPath, CastRank, ActionsSpent, ListStartedSequence);
                return;
            }

            if (SpellCastContext.Outcome.ShapesNextSpell)
            {
                SpellUser.Combat.NextSpellshape = this;
                if (SpellCastContext.Outcome.ShapingCheck != null)
                {
                    ShapingDegree = SpellCastContext.Outcome.ShapingCheck.Roll(Fight, SpellUser, Natural);
                }
            }

            if (SpellCastContext.Outcome.NextSpellQuickening != null)
            {
                SpellUser.Combat.NextSpellQuickening = SpellCastContext.Outcome.NextSpellQuickening;
            }

            if (SpellCastContext.Outcome.NextSpellRankChange != null)
            {
                SpellUser.Combat.NextSpellRankChange = SpellCastContext.Outcome.NextSpellRankChange;
            }

            if (SpellCastContext.Outcome.RecoversSpellSlot && Choice.Length > 0)
            {
                SpellUser.Combat.RecoverSpellSlot(Choice);
            }

            SpellUser.Combat.FreeSustainsLeft += SpellCastContext.Outcome.GrantedFreeSustains;
            SpellUser.Combat.Focus.ChangePoints(SpellCastContext.Outcome.UserFocusChange);
            if (Target != null)
            {
                Target.Combat.Focus.ChangePoints(SpellCastContext.Outcome.TargetFocusChange);
            }

            // The spells its user cast before act on this one, as a wheel of thermal energy that adds cold damage to a fire spell.
            if (!CastSpell.IsAction())
            {
                SpellUser.ActiveSpells.PlayUserCastMoments(Fight, SpellCastContext);
                if (SpellCastContext.ListDamage.Count > 0 || SpellCastContext.ListHealing.Count > 0)
                {
                    SpellUser.ActiveSpells.EndSpellsForDamagingCast();
                }
            }

            if (AtGuessedSpace && Target == null)
            {
                // A guess at a space with no creature in it misses, as an attack that counts for the multiple attack penalty and as a hostile action.
                // A zone that damage clears there, as a web, takes the attack instead.
                SpellZoneSquareTarget GuessedSquare = SpellZoneClearing.GetAttackedSquare(Fight, GuessedSpace, CombatFrame.FrameOf(SpellUser));
                if (GuessedSquare != null)
                {
                    SquareAttack.CastAtSquare(Fight, SpellUser, CastSpell.Name, SpellCastContext, GuessedSquare, Natural);
                    return;
                }

                Fight.LastDegree = StrikeDegree.Failure;
                Fight.LastDamage = 0;
                SpellUser.ActiveSpells.NoteHostileAction();
                SpellUser.Combat.StrikesThisTurn++;
                Fight.Report(EncounterGuessedSpace.CreateMissLine(SpellUser, CastSpell.Name));
                return;
            }

            // A spell cast at a section of a barrier acts on that section only (BarrierSpellCast).
            if (SectionTarget != null)
            {
                SpellUser.ActiveSpells.NoteHostileAction();
                BarrierSpellCast.CastAtSection(Fight, SpellUser, CastSpell.Name, SpellCastContext, SectionTarget, Natural);
                return;
            }

            // A barrier that would stand where it can't, as through a creature, loses the spell.
            if (SpellCastContext.Barrier.IsPlacedByUser())
            {
                string PlacementError = BarrierPlacementRules.GetPlacementError(Fight, SpellUser, SpellCastContext.Barrier, Placement, SpellCastContext.RangeFeet);
                if (PlacementError.Length > 0)
                {
                    Fight.LastDegree = null;
                    Fight.LastDamage = 0;
                    Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText("'s ").AddAction(CastSpell.Name).AddText(" is lost: " + PlacementError));
                    return;
                }

                // A barrier that fits the open space shrinks away from what stands in its way, as a bulwark of bones.
                BarrierPlacement RaisedPlacement = Placement;
                if (SpellCastContext.Barrier.FitsOpenSpace)
                {
                    RaisedPlacement = BarrierPlacementRules.FitToOpenSpace(Fight, SpellUser, SpellCastContext.Barrier, Placement);
                    if (RaisedPlacement == null)
                    {
                        Fight.LastDegree = null;
                        Fight.LastDamage = 0;
                        Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText("'s ").AddAction(CastSpell.Name).AddText(" is lost: it has no open space to stand in."));
                        return;
                    }
                }

                RaiseBarrier(SpellCastContext, RaisedPlacement);
                // A barrier that stays, as a wall of stone, lasts until the encounter is over, when it becomes part of the world.
                if (SpellCastContext.Barrier.IsPermanent)
                {
                    SpellCastContext.LastingSpell.RoundsLeft = int.MaxValue;
                }
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" raises ").AddAction(CastSpell.Name).AddText("."));
            }

            if (SpellCastContext.DeadRaise != null)
            {
                RaiseDeadCreatures(Fight, ListTarget, SpellCastContext);
            }

            if (SpellCastContext.Outcome.SharesInitiativeRoll)
            {
                List<PlayerCharacter> ListSharingCreature = new List<PlayerCharacter>(ListTarget);
                ListSharingCreature.Add(SpellUser);
                Fight.ShareInitiativeRoll(ListSharingCreature);
            }

            SpellCastContext.Outcome.DoDeeds(SpellCastContext.LastingSpell);
            StartLastingSpell(Fight, ListTarget, SpellCastContext);
            if (SpellCastContext.LastingSpell.EndsEarlierCast)
            {
                SpellUser.ActiveSpells.EndEarlierCast(SpellCastContext.LastingSpell);
            }

            // Ground evened out by the spell ends the difficult terrain of the spells it counteracts there.
            TerrainLeveling.CounteractTerrain(Fight, SpellCastContext.LastingSpell, CastRank, SpellCastContext.AttackBonus, Natural);
            if (SpellCastContext.HasUserActions())
            {
                Fight.Report(CreateSilentCastLine(ListTarget));
                EncounterSpellStrikes SpellStrikes = new EncounterSpellStrikes(Fight, this, SpellCastContext, ListTarget, Natural, true);
                Fight.StartSequence(SpellStrikes, SpellUser);
                ListStartedSequence.Add(SpellStrikes);
                return;
            }

            ApplyEffects(Fight, ListTarget, Natural, SpellCastContext, new List<SpellStrikeResult>(), ListStartedSequence);
        }

        // The dead the spell reaches live again before the rest of what it does, as its healing.
        private void RaiseDeadCreatures(Skirmish Fight, List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            SpellDeadRaise DeadRaise = SpellCastContext.DeadRaise;
            foreach (PlayerCharacter RaisedCreature in GetReachedCreatures(Fight, ListTarget, SpellCastContext))
            {
                if (RaisedCreature.Combat.Dead)
                {
                    DeadRaise.Raise(RaisedCreature, SpellUser);
                    SpellCastContext.LastingSpell.ListRaisedCreature.Add(RaisedCreature);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(RaisedCreature).AddText(" comes back to life."));
                }
            }
        }

        // The spell waits instead of taking effect: an action of its user keeps its place until a creature comes near.
        private void WaitForCreature(Skirmish Fight, string WaitingActionPath, int CastRank, int ActionsSpent, List<EncounterSequence> ListStartedSequence)
        {
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText("'s ").AddAction(CastSpell.Name).AddText(" waits."));
            SpellUser.Combat.WaitingCast = new WaitingCast(this, CastRank, ActionsSpent);
            CastableSpell WaitingAction = new CastableSpell(SpellUser, new Spell(WaitingActionPath), string.Empty, null, CastRank, false);
            EncounterFollowUpAction Waiting = new EncounterFollowUpAction(Fight, WaitingAction, SpellUser);
            Fight.StartSequence(Waiting, SpellUser);
            ListStartedSequence.Add(Waiting);
        }

        // The spell that waited takes effect on the creatures, with nothing more to spend.
        public void Release(Skirmish Fight, List<PlayerCharacter> ListTarget, int CastRank, int ActionsSpent)
        {
            IsReleased = true;
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = Prepare(CastRank, ActionsSpent, ListTarget[0], null);
            SpellCastContext.Outcome.CastingSpell = new TriggeringSpell(SpellUser, CastSpell, CastRank, SpellCastContext.DifficultyClass, GetTradition(), ActionsSpent,
                HasArea(SpellCastContext.Area), ListTarget);

            ApplyCast(Fight, ListTarget, ActionsSpent, RandomHelper.Next(20) + 1, null, SpellCastContext, new List<EncounterSequence>());
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
        }

        // What the spell does as it takes effect. The degree of the Strikes its user made for it is to a spell without an area what that of a spell attack is; the saves
        // against an area come after them. The sequences it starts, as the saves, join the list.
        public void ApplyEffects(Skirmish Fight, List<PlayerCharacter> ListTarget, int Natural, LifeSimSpellCastContext SpellCastContext, List<SpellStrikeResult> ListStrikeResult,
            List<EncounterSequence> ListStartedSequence)
        {
            int CastRank = SpellCastContext.CastRank;
            SpellCastContext.LastingSpell.ListCastTarget.AddRange(ListTarget);
            if (SpellCastContext.StrikeDelivery.IsRequested)
            {
                DeliverJoinedSpell(Fight, ListStrikeResult, ListStartedSequence);
                ListStrikeResult = SpellCastContext.StrikeDelivery.TakeStrikeResults(ListStrikeResult);
                if (ListStrikeResult.Count == 0)
                {
                    Fight.ReportOutcome(new CombatLogLine().AddAction(CastSpell.Name).AddText(" is lost with the Strike."));
                    SpellUser.ActiveSpells.EndSpell(SpellCastContext.LastingSpell);
                    return;
                }

                if (HasArea(SpellCastContext.Area))
                {
                    SpellCastContext.Outcome.CombineWithStrike(ListStrikeResult[0].StruckCreature, Fight.Strikes.GetDamageByType(ListStrikeResult[0].Context));
                }
            }

            if (SpellCastContext.ListStrike.Count > 0 && !HasArea(SpellCastContext.Area))
            {
                ApplyStrikeResults(Fight, SpellCastContext, ListStrikeResult, ListStartedSequence);
            }
            else if (SpellCastContext.Defense == Spell.Defenses.None)
            {
                if (IsCastUnreported(SpellCastContext))
                {
                    Fight.Report(CreateSilentCastLine(ListTarget));
                }

                // A spell on oneself with nothing to roll, such as a form that lasts, has no target to name. One with an area, such as a healing emanation
                // or a dirge that frightens the enemies around its user, acts on each creature in it.
                if (SpellCastContext.ListHealing.Count > 0 || SpellCastContext.ListDamage.Count > 0 || GivesConditionAlways(SpellCastContext))
                {
                    // The healing is rolled once for every creature it reaches.
                    SpellHealingRoll Healing = RollHealing(SpellCastContext.ListHealing);
                    foreach (PlayerCharacter CastTarget in GetReachedCreatures(Fight, ListTarget, SpellCastContext))
                    {
                        CastWithoutDefense(Fight, SpellCastContext, CastTarget, CreateCastLine(CastTarget), Healing, ListStartedSequence);
                    }
                }
                else
                {
                    ReportIgnoredCast(Fight, SpellCastContext, GetReachedCreatures(Fight, ListTarget, SpellCastContext));
                }

                if (SpellCastContext.Counteract.IsRequested())
                {
                    // A spell on oneself, as one that empties its user of emotions, counteracts what affects its user.
                    PlayerCharacter CounteractedCreature = SpellCastContext.Target;
                    if (CounteractedCreature == null)
                    {
                        CounteractedCreature = SpellUser;
                    }

                    int CheckModifier = SpellCastContext.AttackBonus;
                    if (SpellCastContext.Counteract.IsAthleticsAttack)
                    {
                        CheckModifier = AthleticsManeuverRules.GetAthleticsModifier(SpellUser, null, CastSpell.Name) - AthleticsManeuverRules.GetMultipleAttackPenalty(SpellUser, null);
                        SpellUser.Combat.CountAttack(CounteractedCreature);
                    }

                    int CounteractNatural = Natural;
                    if (SpellCastContext.Counteract.RollsTwice)
                    {
                        CounteractNatural = Math.Max(Natural, RandomHelper.Next(20) + 1);
                    }

                    Fight.Spells.CastCounteract(SpellUser, CounteractedCreature, CreateCastLine(CounteractedCreature), CastRank + SpellCastContext.Counteract.RankOffset, CheckModifier,
                        SpellCastContext.Counteract, CounteractNatural);
                }

                // Without a roll, the creatures the spell reaches get its temporary immunity as it is cast, as a reroll its user can't use again for 10 minutes,
                // what it does to their move, as a wind that carries an ally farther or a familiar that flies to ride on it, and what it does against the damage
                // that triggered it, as a resistance against a fireball, or for a turn. It moves them, as a teleport toward its user, and Disarms them.
                SpellOutcomeRules Outcome = SpellCastContext.Outcome;
                ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
                int CheckNatural = Natural;
                List<string> ListSpentTreatmentName = new List<string>();
                if (Outcome.UserCheck != null)
                {
                    Outcome.UserCheck.StartRolls(Natural);
                }

                foreach (PlayerCharacter ReachedCreature in GetReachedCreatures(Fight, ListTarget, SpellCastContext))
                {
                    if (IsIgnoredBy(ReachedCreature, SpellCastContext))
                    {
                        continue;
                    }

                    // The user's check is against the foes the cast reaches, or for its patients: what depends on its degree is theirs alone.
                    StrikeDegree CastDegree = StrikeDegree.Success;
                    SpellOutcomeRules PatientOutcome = GetPatientOutcome(CastRank, ReachedCreature, SpellCastContext);
                    if (Outcome.DivertsFoesWhen.Length > 0)
                    {
                        Outcome.DivertFoes(SpellUser, ReachedCreature, Fight);
                        continue;
                    }

                    if (Outcome.UserCheck != null)
                    {
                        if (!Outcome.UserCheck.IsForPatient() && !Fight.Relations.IsHostile(SpellUser, ReachedCreature) && ReachedCreature != SpellCastContext.Target)
                        {
                            continue;
                        }

                        CastDegree = Outcome.GetAttackDegree(ReachedCreature, PatientOutcome.UserCheck.Roll(ReachedCreature, Fight, CheckNatural));
                        CheckNatural = RandomHelper.Next(20) + 1;
                        LastingSpell.RememberSaveDegree(ReachedCreature, CastDegree);
                        Outcome.EndSpell(CastDegree);
                        GiveCheckedConditions(SpellCastContext, GetEffectTraits(SpellCastContext), ReachedCreature, CastDegree);
                        if (ChecksFoes(Outcome))
                        {
                            DealCheckedDamage(Fight, SpellCastContext, ReachedCreature, CastDegree, ListStartedSequence);
                        }

                        Outcome.NoteCheckedCreature(SpellUser, ReachedCreature, CastDegree, Fight);
                        Outcome.RaiseSave(CastDegree);
                    }
                    else
                    {
                        Outcome.RememberCreature(SpellUser, ReachedCreature);
                    }

                    Outcome.GrantImmunity(SpellUser, ReachedCreature, CastDegree);
                    Outcome.PropelMovement(SpellUser, ReachedCreature);
                    Outcome.ShelterWithCompanion(SpellUser, ReachedCreature, LastingSpell);
                    Outcome.ProtectFromTriggeringDamage(SpellUser, ReachedCreature, LastingSpell);
                    Outcome.RedirectTargetedAttack(ReachedCreature, CastDegree);
                    Outcome.WasteAction(CastDegree);
                    Outcome.GiveTimedResistance(ReachedCreature, Fight);
                    Outcome.GiveHitPoints(SpellUser, ReachedCreature, Fight);
                    Outcome.GiveSpellUserHitPoints(SpellUser, ReachedCreature, CastDegree, 0, new Dictionary<string, int>(), Fight);
                    StrikeRoll MovementRoll = new StrikeRoll();
                    MovementRoll.Packets.AddRange(SpellCastContext.ListDamage);
                    MovementRoll.Conditions.AddRange(SpellCastContext.ListCondition);
                    Outcome.MoveCreature(SpellUser, ReachedCreature, MovementRoll, CastDegree);
                    MoveAsChosen(Fight, SpellCastContext, ReachedCreature, CastDegree, ListStartedSequence);
                    PatientOutcome.Treatment.ApplyTo(LastingSpell, ReachedCreature, CastDegree, ListSpentTreatmentName, Fight);
                    if (CastDegree >= StrikeDegree.Success)
                    {
                        Outcome.Stabilize(ReachedCreature, Fight);
                    }

                    Outcome.EscapeBindings(ReachedCreature, Fight);
                    Outcome.GiveRest(ReachedCreature, Fight);
                    Outcome.RaiseBarriers(ReachedCreature, CastDegree, Fight);
                    Outcome.CareFor(SpellUser, ReachedCreature);
                    Outcome.HelpRecover(ReachedCreature, CastDegree, Fight);
                    Outcome.IncreaseConditions(SpellUser, ReachedCreature, CastDegree, Fight);
                    if (CastSpell.Duration == Spell.Durations.Instant)
                    {
                        GiveTemporaryHitPoints(Fight, SpellCastContext, ReachedCreature);
                    }

                    Outcome.GiveLastingEffect(ReachedCreature, CastDegree, Fight);
                    Outcome.TieCreature(ReachedCreature, CastDegree);
                    Outcome.GiveTimedOutcome(ReachedCreature, CastDegree, Fight);
                    Outcome.DisarmCreature(ReachedCreature, CastDegree, Fight);
                    if (Outcome.DisarmsIntoSpell && SpellCastContext.Trigger != null && SpellCastContext.Trigger.StrikeWeapon != null
                        && ReachedCreature.Combat.IsHoldingWeapon(SpellCastContext.Trigger.StrikeWeapon))
                    {
                        Fight.Spells.DisarmIntoSpell(SpellUser, ReachedCreature, SpellCastContext.Trigger.StrikeWeapon, SpellCastContext.AttackBonus, LastingSpell);
                    }
                }

                Outcome.DamageSpellUser(SpellUser, StrikeDegree.Success, Fight);
                Outcome.Treatment.Pay(SpellUser, Fight);
                if (Outcome.UserCheck != null)
                {
                    Outcome.UserCheck.OfferResult();
                }

                Outcome.DrawStoredWeapon(SpellUser, GrantingSpell, Fight);
                Outcome.SwitchViewpoint(GrantingSpell);
                SpellCastContext.WeaponHandling.Reload(Fight, SpellUser);
                SpellCastContext.WeaponHandling.SwapWeapons(Fight, SpellUser);
                ReactToTrigger(Fight, SpellCastContext);
                List<PlayerCharacter> ListManeuverTarget = ListTarget;
                if (HasArea(SpellCastContext.Area))
                {
                    ListManeuverTarget = GetReachedCreatures(Fight, ListTarget, SpellCastContext);
                }

                MakeManeuvers(Fight, SpellCastContext, SpellCastContext.LastingSpell, SpellCastContext.ListManeuver, ListManeuverTarget, Natural, ListStartedSequence);
            }
            else if (SpellCastContext.ListDamage.Count == 0 && SpellCastContext.ListCondition.Count == 0 && !SpellCastContext.Outcome.ActsOnResult()
                && !(SpellCastContext.Outcome.GoesOnWithResult && SpellCastContext.Defense != Spell.Defenses.None)
                && !SpellCastContext.CarriesCaughtCreatures() && !HasSkillsForMoment(LifeSimRequirement.SpellCreatureReachedRequirementName))
            {
                // A spell whose zone does everything, such as a storm that hurts the creatures starting their turn in it, has nothing to roll as it is cast.
                Fight.LastDegree = null;
                Fight.LastDamage = 0;
                Fight.Report(CreateCastLine());
            }
            else if (SpellCastContext.Defense == Spell.Defenses.AC)
            {
                int StrikesBefore = Math.Max(0, SpellUser.Combat.StrikesThisTurn - SpellCastContext.IgnoredAttacks);
                int AttackNatural = Natural;
                foreach (PlayerCharacter AttackTarget in ListTarget)
                {
                    AddStartedSequence(ListStartedSequence, Fight.Spells.CastSpellAttack(SpellUser, AttackTarget, SpellCastContext.AttackBonus, SpellCastContext.RangeFeet,
                        SpellCastContext.ListDamage, SpellCastContext.ListCondition, SpellCastContext.Outcome, AttackNatural, StrikesBefore, AtGuessedSpace, CastSpell.Name,
                        GetEffectTraits(SpellCastContext), null));
                    AttackNatural = RandomHelper.Next(20) + 1;
                }
            }
            else
            {
                CastWithSave(Fight, SpellCastContext, ListTarget, Natural, ListStartedSequence);
            }

            if (SpellCastContext.Barrier.StandsInAreas)
            {
                foreach (SpellDamageArea PlacedArea in SpellCastContext.LastingSpell.ListZone[0].GetPlacedArea().GetPieces())
                {
                    List<Vector3> ListCenter = new List<Vector3>();
                    ListCenter.Add(PlacedArea.Origin);
                    RaiseBarrier(SpellCastContext, new BarrierPlacement(PlacedArea.Frame, SpellCastContext.Barrier.Shape, ListCenter, false));
                }
            }

            // A barrier that rises where creatures stand pushes them out once what the spell does to them is rolled, as a stalagmite.
            foreach (SpellBarrier RaisedBarrier in SpellCastContext.LastingSpell.ListBarrier)
            {
                if (RaisedBarrier.Form.PushesOutCreatures)
                {
                    RaisedBarrier.PushOutCreatures(Fight);
                }
            }

            // A zone its user moves as it casts the spell acts on the creatures in its way, as terrain that rolls onto its foes.
            if (SpellCastContext.LastingSpell.SustainRules.MovesOnCast && SpellUser.ActiveSpells.IsLasting(SpellCastContext.LastingSpell))
            {
                EncounterZoneMove ZoneMove = new EncounterZoneMove(Fight, SpellCastContext.LastingSpell);
                Fight.StartSequence(ZoneMove, SpellUser);
                ListStartedSequence.Add(ZoneMove);
            }

            // A teleportation comes after what the spell does where its user stood, such as the blast it leaves behind.
            if (SpellCastContext.Teleport.IsRequested())
            {
                Fight.Spells.CastTeleport(SpellCastContext.LastingSpell, SpellCastContext.Target, SpellCastContext.Teleport, HasDestination, Destination,
                    GetTeleportRangeFeet(SpellCastContext.Teleport));
            }

            if (SpellCastContext.ItemLight.IsRequested() && Choice.Length > 0)
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" lights ").AddAction(SpellCastContext.ItemLight.LightItem(SpellUser, Choice, CastRank).Name).AddText("."));
            }

            if (SpellCastContext.Detection.IsRequested())
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(GetUseWord(" casts ", " uses ")).AddAction(CastSpell.Name)
                    .AddText(" and " + SpellCastContext.Detection.Detect(SpellUser, Fight.Bodies, SpellCastContext.AreaFeet)));
            }

            // The chosen creature appears and uses its 2 actions at once.
            if (SpellCastContext.Summon.IsRequested() && Choice.Length > 0 && SpellUser.Combat.CombatEncounter != null)
            {
                SpellUser.Combat.CombatEncounter.SummonCreature(SpellUser, new BestiaryEntry(Choice), SpellCastContext.LastingSpell, GetSpellRangeFeet());
            }

            if (SpellCastContext.Summon.DuplicateHitPoints > 0 && SpellUser.Combat.CombatEncounter != null && ListTarget.Count > 0)
            {
                int DoubleHitPoints = SpellCastContext.Summon.DuplicateHitPoints;
                if (SpellCastContext.Summon.DuplicateKeepsHitPoints)
                {
                    DoubleHitPoints = ListTarget[0].CurrentHP;
                }

                BestiaryEntry Double = SpellDuplicate.CreateDouble(ListTarget[0], DoubleHitPoints, SpellCastContext.Summon.DuplicateDealsHalfDamage);
                SpellUser.Combat.CombatEncounter.SummonCreature(SpellUser, Double, SpellCastContext.LastingSpell, GetSpellRangeFeet());
            }

            if (SpellCastContext.Summon.LeavesDecoy && SpellUser.Combat.CombatEncounter != null)
            {
                SpellDecoy.Leave(SpellUser.Combat.CombatEncounter, SpellUser, SpellCastContext.LastingSpell);
            }

            // A granted spell that ends the spell granting it once used ends it now, as a breath of smoke ends eating fire.
            if (GrantingSpell != null && GrantingSpell.EndsWhenCast(CastSpell.RelativePath))
            {
                SpellUser.ActiveSpells.EndSpell(GrantingSpell);
            }

            if (GrantingSpell != null && GrantingSpell.SharedGrant != null)
            {
                GrantingSpell.SharedGrant.Use(GetFightRound());
                if (GrantingSpell.SharedGrant.IsOver())
                {
                    GrantingSpell.SpellUser.ActiveSpells.EndSpell(GrantingSpell);
                }
            }

            SpellCastContext.Aftermath.Apply(SpellUser);
        }

        // The spell user chooses which way or where a creature that rolls nothing goes, as an ally it throws.
        private void MoveAsChosen(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, PlayerCharacter MovedCreature, StrikeDegree Degree, List<EncounterSequence> ListStartedSequence)
        {
            List<EncounterSequence> ListChosenMovement = new List<EncounterSequence>();
            SpellCastContext.Outcome.AddChosenMovements(SpellUser, MovedCreature, new StrikeRoll(), Degree, ListChosenMovement);
            foreach (EncounterSequence ChosenMovement in ListChosenMovement)
            {
                Fight.StartSequence(ChosenMovement, SpellUser);
                ListStartedSequence.Add(ChosenMovement);
            }
        }

        // The damage a check of the user's deals: its degree is to it what that of a spell attack is.
        private void DealCheckedDamage(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, PlayerCharacter CheckedCreature, StrikeDegree Degree,
            List<EncounterSequence> ListStartedSequence)
        {
            if (SpellCastContext.ListDamage.Count == 0)
            {
                return;
            }

            StrikeRoll CheckedRoll = new StrikeRoll();
            CheckedRoll.Who = SpellUser;
            CheckedRoll.IsMagical = !CastSpell.IsAction();
            CheckedRoll.Packets.AddRange(SpellCastContext.ListDamage);
            CheckedRoll.ListSpellTraitPath.AddRange(GetEffectTraits(SpellCastContext));
            CheckedRoll.TakeSpellOutcome(SpellCastContext.Outcome);
            AddStartedSequence(ListStartedSequence, Fight.Spells.CastStrikeDamage(CheckedCreature, CastSpell.Name, CheckedRoll, Degree));
            FightRoll.RememberSpellPersistent(CheckedCreature, CheckedRoll, Degree, "Critical");
        }

        // The check and the treatment depend on the patient, as on whether magic healed it: they are prepared again for each patient after the first.
        private SpellOutcomeRules GetPatientOutcome(int CastRank, PlayerCharacter ReachedCreature, LifeSimSpellCastContext SpellCastContext)
        {
            SpellOutcomeRules Outcome = SpellCastContext.Outcome;
            if (Outcome.UserCheck == null || !Outcome.UserCheck.IsForPatient() || SpellCastContext.Target == null || ReachedCreature == SpellCastContext.Target)
            {
                return Outcome;
            }

            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            PlayerCharacter CastTarget = Params.BattleContext.Opponent;
            Params.SpellCasts.BeginNestedCast();
            SpellOutcomeRules PatientOutcome = Prepare(CastRank, SpellCastContext.ActionsSpent, ReachedCreature).Outcome;
            Params.SpellCasts.EndNestedCast();
            Params.BattleContext.Opponent = CastTarget;
            return PatientOutcome;
        }

        // What the spell does to the creatures its user struck for it, on the degree of each Strike as an attack with the spell would. The sequences it starts join the list.
        public void ApplyStrikeResults(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<SpellStrikeResult> ListStrikeResult, List<EncounterSequence> ListStartedSequence)
        {
            foreach (SpellStrikeResult MadeStrikeResult in ListStrikeResult)
            {
                PlayerCharacter StruckCreature = MadeStrikeResult.StruckCreature;
                if (SpellCastContext.StrikeDelivery.IsRequested)
                {
                    if (StruckCreature.CurrentHP <= 0 || IsIgnoredBy(StruckCreature, SpellCastContext))
                    {
                        List<PlayerCharacter> ListSparedCreature = new List<PlayerCharacter>();
                        ListSparedCreature.Add(StruckCreature);
                        ReportIgnoredCast(Fight, SpellCastContext, ListSparedCreature);
                        continue;
                    }

                    if (StruckCreature == MadeStrikeResult.Context.Target)
                    {
                        SpellCastContext.Outcome.CombineWithStrike(StruckCreature, Fight.Strikes.GetDamageByType(MadeStrikeResult.Context));
                    }

                    if (SpellCastContext.Defense != Spell.Defenses.AC)
                    {
                        CastDeliveredSave(Fight, SpellCastContext, StruckCreature, ListStartedSequence);
                        continue;
                    }
                }

                if (SpellCastContext.SavesAfterStrike)
                {
                    if (MadeStrikeResult.IsHit() && StruckCreature.CurrentHP > 0)
                    {
                        SpellCastContext.Outcome.FollowsCriticalStrike = MadeStrikeResult.Degree == StrikeDegree.CriticalSuccess;
                        AddStartedSequence(ListStartedSequence, Fight.Spells.CastSaveSpell(SpellUser, StruckCreature, CreateCastLine(StruckCreature), CastSpell.Name,
                            GetEffectTraits(SpellCastContext), SpellCastContext.Defense.ToString(), SpellCastContext.DifficultyClass, SpellCastContext.ListDamage,
                            SpellCastContext.ListCondition, SpellCastContext.Outcome, RandomHelper.Next(20) + 1, true));
                    }

                    continue;
                }

                StrikeRoll OutcomeRoll = new StrikeRoll();
                OutcomeRoll.Who = SpellUser;
                OutcomeRoll.IsMagical = true;
                OutcomeRoll.Packets.AddRange(SpellCastContext.ListDamage);
                OutcomeRoll.Conditions.AddRange(SpellCastContext.ListCondition);
                OutcomeRoll.ListSpellTraitPath.AddRange(GetEffectTraits(SpellCastContext));
                OutcomeRoll.TakeSpellOutcome(SpellCastContext.Outcome);
                SpellCastContext.LastingSpell.RememberSaveDegree(StruckCreature, MadeStrikeResult.Degree);
                SpellCastContext.Outcome.RaiseSave(MadeStrikeResult.Degree);
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastStrikeDamage(StruckCreature, CastSpell.Name, OutcomeRoll, MadeStrikeResult.Degree));
                FightRoll.RememberSpellPersistent(StruckCreature, OutcomeRoll, MadeStrikeResult.Degree, "Critical");
                FightRoll.ApplyConditions(StruckCreature, OutcomeRoll, MadeStrikeResult.Degree, SpellUser);
                SpellCastContext.Outcome.GrantImmunity(SpellUser, StruckCreature, MadeStrikeResult.Degree);
                SpellCastContext.Outcome.RememberCreature(SpellUser, StruckCreature);
                SpellCastContext.Outcome.ApplyAttackDegree(SpellUser, StruckCreature, OutcomeRoll, MadeStrikeResult.Degree, Fight);
                List<EncounterSequence> ListAftermath = new List<EncounterSequence>();
                SpellAttackAftermath.AddSequences(Fight, SpellUser, StruckCreature, CastSpell.Name, OutcomeRoll, MadeStrikeResult.Degree, ListAftermath);
                foreach (EncounterSequence AftermathSequence in ListAftermath)
                {
                    Fight.StartSequence(AftermathSequence, SpellUser);
                    ListStartedSequence.Add(AftermathSequence);
                }

                List<PlayerCharacter> ListManeuverTarget = new List<PlayerCharacter>();
                ListManeuverTarget.Add(StruckCreature);
                if (SpellCastContext.ManeuversFollowSneakAttack)
                {
                    if (MadeStrikeResult == ListStrikeResult[ListStrikeResult.Count - 1])
                    {
                        MakeSneakAttackManeuvers(Fight, SpellCastContext, ListStrikeResult, ListManeuverTarget, ListStartedSequence);
                    }
                }
                else if (MadeStrikeResult.IsHit())
                {
                    CounteractWithStrike(Fight, SpellCastContext, MadeStrikeResult);
                    MakeManeuvers(Fight, SpellCastContext, null, SpellCastContext.ListManeuver, ListManeuverTarget, RandomHelper.Next(20) + 1, ListStartedSequence);
                }
                else if (MadeStrikeResult.Degree == StrikeDegree.Failure)
                {
                    MakeManeuvers(Fight, SpellCastContext, null, SpellCastContext.ListMissManeuver, ListManeuverTarget, RandomHelper.Next(20) + 1, ListStartedSequence);
                }
            }
        }

        // The creature saves against the spell the Strike delivered to it.
        private void CastDeliveredSave(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, PlayerCharacter StruckCreature, List<EncounterSequence> ListStartedSequence)
        {
            int Natural = RandomHelper.Next(20) + 1;
            if (!HasSkillsForMoment(LifeSimRequirement.SpellCreatureReachedRequirementName))
            {
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastSaveSpell(SpellUser, StruckCreature, CreateCastLine(StruckCreature), CastSpell.Name, GetEffectTraits(SpellCastContext),
                    SpellCastContext.Defense.ToString(), SpellCastContext.DifficultyClass, SpellCastContext.ListDamage, SpellCastContext.ListCondition, SpellCastContext.Outcome, Natural, false));
                return;
            }

            List<PlayerCharacter> ListStruckCreature = new List<PlayerCharacter>();
            ListStruckCreature.Add(StruckCreature);
            Dictionary<PlayerCharacter, LifeSimSpellCastContext> DicContextByCreature = new Dictionary<PlayerCharacter, LifeSimSpellCastContext>();
            List<PlayerCharacter> ListSavingCreature = PrepareReachedCreatures(Fight, SpellCastContext, ListStruckCreature, DicContextByCreature, ListStartedSequence);
            AddStartedSequence(ListStartedSequence, Fight.Spells.CastSaveTargets(SpellUser, CreateCastLine(), CastSpell.Name, GetEffectTraits(SpellCastContext),
                SpellCastContext.Defense.ToString(), SpellCastContext.DifficultyClass, ListSavingCreature, SpellCastContext.ListDamage, SpellCastContext.ListCondition, SpellCastContext.Outcome,
                DicContextByCreature, Natural));
        }

        // The other spell the same Strikes deliver takes effect with this one.
        private void DeliverJoinedSpell(Skirmish Fight, List<SpellStrikeResult> ListStrikeResult, List<EncounterSequence> ListStartedSequence)
        {
            if (Opening.JoinedSpell != null)
            {
                ListStartedSequence.Add(Opening.JoinedSpell.Deliver(Fight, ListStrikeResult, Opening.JoinedActions));
            }
        }

        // Strikes its user already made deliver the spell, which it pays for.
        public EncounterSpellStrikes Deliver(Skirmish Fight, List<SpellStrikeResult> ListStrikeResult, int ActionsSpent)
        {
            List<PlayerCharacter> ListTarget = GetStruckCreatures(ListStrikeResult);
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            EncounterSpellStrikes Delivery = StartDelivery(Fight, ListTarget, ListStrikeResult, PayCast(Fight, ListTarget, ActionsSpent, null));
            SpellCasts.EndNestedCast();
            Fight.StartSequence(Delivery, SpellUser);
            return Delivery;
        }

        // The spell goes on to other creatures once it was cast, at the same rank and without another cost.
        public EncounterSpellStrikes DeliverOnward(Skirmish Fight, List<SpellStrikeResult> ListStrikeResult, int CastRank, int ActionsSpent)
        {
            List<PlayerCharacter> ListTarget = GetStruckCreatures(ListStrikeResult);
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            EncounterSpellStrikes Delivery = StartDelivery(Fight, ListTarget, ListStrikeResult, Prepare(CastRank, ActionsSpent, ListTarget[0]));
            SpellCasts.EndNestedCast();
            Fight.StartSequence(Delivery, SpellUser);
            return Delivery;
        }

        private EncounterSpellStrikes StartDelivery(Skirmish Fight, List<PlayerCharacter> ListTarget, List<SpellStrikeResult> ListStrikeResult, LifeSimSpellCastContext SpellCastContext)
        {
            SpellCastContext.StrikeDelivery.ChainFeet = 0;
            StartLastingSpell(Fight, ListTarget, SpellCastContext);
            return new EncounterSpellStrikes(Fight, this, SpellCastContext, ListTarget, ListStrikeResult);
        }

        private static List<PlayerCharacter> GetStruckCreatures(List<SpellStrikeResult> ListStrikeResult)
        {
            List<PlayerCharacter> ListStruckCreature = new List<PlayerCharacter>();
            foreach (SpellStrikeResult MadeStrikeResult in ListStrikeResult)
            {
                ListStruckCreature.Add(MadeStrikeResult.StruckCreature);
            }

            return ListStruckCreature;
        }

        // Once every Strike of the action is made: its maneuvers when one of them dealt precision damage, without the multiple attack penalty when they all dealt damage.
        private void MakeSneakAttackManeuvers(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<SpellStrikeResult> ListStrikeResult,
            List<PlayerCharacter> ListManeuverTarget, List<EncounterSequence> ListStartedSequence)
        {
            bool HasSneakAttack = false;
            bool AllDealtDamage = ListStrikeResult.Count == SpellCastContext.ListStrike.Count;
            foreach (SpellStrikeResult MadeStrikeResult in ListStrikeResult)
            {
                StrikeRoll MadeRoll = MadeStrikeResult.Context.Roll;
                HasSneakAttack |= MadeRoll.DamageDealt > 0 && MadeRoll.PrecisionDamage > 0;
                AllDealtDamage &= MadeRoll.DamageDealt > 0;
            }

            if (HasSneakAttack)
            {
                EncounterSpellManeuvers MadeManeuvers = new EncounterSpellManeuvers(SpellUser.Combat.CombatEncounter, SpellUser, SpellCastContext.ListManeuver, ListManeuverTarget,
                    RandomHelper.Next(20) + 1, SpellCastContext.ImprovesManeuverSuccess, SpellCastContext.SparesManeuverPenalty, null);
                if (AllDealtDamage)
                {
                    MadeManeuvers.IgnoreEarlierAttacks();
                }

                Fight.StartSequence(MadeManeuvers, SpellUser);
                ListStartedSequence.Add(MadeManeuvers);
            }
        }

        // A blow that tears a spell from the creature it hits: the attack roll is the counteract check.
        private void CounteractWithStrike(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, SpellStrikeResult MadeStrikeResult)
        {
            if (!SpellCastContext.Counteract.IsRequested())
            {
                return;
            }

            StrikeContext MadeStrike = MadeStrikeResult.Context;
            if (SpellCastContext.Counteract.FollowsSneakAttack)
            {
                if (MadeStrike.Roll.DamageDealt > 0 && MadeStrike.Roll.PrecisionDamage > 0)
                {
                    Fight.Spells.CastCounteract(SpellUser, MadeStrikeResult.StruckCreature, CreateCastLine(MadeStrikeResult.StruckCreature),
                        SpellCastContext.CastRank + SpellCastContext.Counteract.RankOffset, ClassDifficulty.GetClassDC(SpellUser) - ClassCheckBase, SpellCastContext.Counteract,
                        RandomHelper.Next(20) + 1);
                }

                return;
            }

            Fight.Spells.CastCounteract(SpellUser, MadeStrikeResult.StruckCreature, CreateCastLine(MadeStrikeResult.StruckCreature),
                SpellCastContext.CastRank + SpellCastContext.Counteract.RankOffset, MadeStrike.Roll.AttackTotal - MadeStrike.Natural, SpellCastContext.Counteract, MadeStrike.Natural);
        }

        // The maneuvers of the spell against each of the creatures.
        // ResultSpell: the spell that keeps the degree of each maneuver for what follows it, or null after Strikes, whose degrees it keeps.
        private void MakeManeuvers(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, ActiveSpell ResultSpell, List<EncounterManeuver> ListManeuver,
            List<PlayerCharacter> ListManeuverTarget, int Natural, List<EncounterSequence> ListStartedSequence)
        {
            if (ListManeuver.Count == 0)
            {
                return;
            }

            EncounterSpellManeuvers MadeManeuvers = new EncounterSpellManeuvers(SpellUser.Combat.CombatEncounter, SpellUser, ListManeuver, ListManeuverTarget, Natural,
                SpellCastContext.ImprovesManeuverSuccess, SpellCastContext.SparesManeuverPenalty, ResultSpell);
            Fight.StartSequence(MadeManeuvers, SpellUser);
            ListStartedSequence.Add(MadeManeuvers);
        }

        // The barrier the context prepared rises where it is placed, for its rounds when it has some (SpellBarrierForm.DurationRounds).
        private static void RaiseBarrier(LifeSimSpellCastContext SpellCastContext, BarrierPlacement RaisedPlacement)
        {
            SpellBarrier RaisedBarrier = new SpellBarrier(SpellCastContext.LastingSpell, SpellCastContext.Barrier.Copy(), RaisedPlacement, SpellCastContext.HeightenSteps);
            RaisedBarrier.RoundsLeft = SpellCastContext.Barrier.DurationRounds;
            SpellCastContext.LastingSpell.ListBarrier.Add(RaisedBarrier);
        }

        // A sequence a cast started joins the ones it waits for. A cast that started none adds nothing.
        private static void AddStartedSequence(List<EncounterSequence> ListStartedSequence, EncounterSequence StartedSequence)
        {
            if (StartedSequence != null)
            {
                ListStartedSequence.Add(StartedSequence);
            }
        }

        // What a reaction spell without a roll does to what triggered it: it holds the triggering attack back until it ends or has a block take it, it has its granted
        // spell cast at once once the triggering damage is dealt, and its earlier cast that granted the same spell ends.
        private void ReactToTrigger(Skirmish Fight, LifeSimSpellCastContext SpellCastContext)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            if (SpellCastContext.Trigger != null && (LastingSpell.DelaysTriggeringAttack || SpellCastContext.Outcome.TriggeringAttackAbsorber != null))
            {
                SpellCastContext.Outcome.HoldBackTriggeringAttack(LastingSpell);
            }

            if (LastingSpell.ListGrantedAction.Count == 0)
            {
                return;
            }

            SpellUser.ActiveSpells.EndEarlierCast(LastingSpell);
            if (SpellCastContext.Outcome.UsesGrantedSpellAtOnce)
            {
                foreach (GrantedSpellAction GivenAction in LastingSpell.ListGrantedAction)
                {
                    CastableSpell GrantedSpell = new CastableSpell(SpellUser, new Spell(GivenAction.SpellPath), LastingSpell);
                    LifeSimCharacterParams.GlobalParams.DamageContext.Reactions.ListFollowUpSequence.Add(new EncounterGrantedSpellAtOnce(Fight, GrantedSpell));
                }
            }
        }

        // What the sheet of a stance gives its user, who just entered it and paid for it. Nothing is rolled.
        public void ApplyStance(Skirmish Fight)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            int CastRank = GetCastRank(false);
            LifeSimSpellCastContext SpellCastContext = Prepare(CastRank, CastSpell.MinActions, null);
            SpellCastContext.Outcome.CastingSpell = new TriggeringSpell(SpellUser, CastSpell, CastRank, SpellCastContext.DifficultyClass, GetTradition(), CastSpell.MinActions, false,
                new List<PlayerCharacter>());
            ApplyCast(Fight, new List<PlayerCharacter>(), CastSpell.MinActions, 0, null, SpellCastContext, new List<EncounterSequence>());
            SpellCasts.EndNestedCast();
        }

        // Pays for a spell that has nothing to roll, such as a stance: its actions and, when the cast spends it, its slot or Focus Point.
        public void PayWithoutRoll(int ActionCost, bool SpendsResource)
        {
            int CastRank = GetCastRank(SpendsResource);
            Prepare(CastRank, ActionCost, null);
            SpellUser.Combat.SpendSpellActions(ActionCost, CastSpell.ListTraitsRelativePath, true);
            if (SpendsResource)
            {
                SpendCastResource(CastRank);
            }

            OfferUserReactions(new TriggeringSpell(SpellUser, CastSpell, CastRank, 0, GetTradition(), ActionCost, false, new List<PlayerCharacter>()));
        }

        // Its user is asked about its reactions to the spell it casts, as one whose qi soothes its wounds.
        public void OfferUserReactions(TriggeringSpell CastingSpell)
        {
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            if (CastSpell.IsAction() || Encounter == null)
            {
                return;
            }

            Encounter.Fight.StartSequence(new EncounterCreatureReactionOffer(Encounter.Fight, CastingSpell), SpellUser);
        }

        // True when the spell can be cast now as the reaction to the moment: its user can cast it, the skill acts at the moment with the trigger the context describes,
        // and the spell has a creature to reach that isn't immune to it. The check uses a context of its own, so a spell resolving meanwhile keeps its own.
        public bool CanCastAsReaction(Skirmish Fight, BaseAutomaticSkill ReactionSkill, string MomentRequirementName, ReactionTrigger Trigger)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            bool CanReact = CanCast();
            if (CanReact)
            {
                StartReactionContext(Trigger, GetReactionTarget(Trigger));
                BattleContext.Self = MomentSelf;
                BattleContext.Opponent = MomentOpponent;
                BattleContext.Roll = MomentRoll;
                CanReact = ReactionSkill.CanAddSkillEffectsToTarget(MomentRequirementName) && HasReactionTargetInContext(Fight, Trigger);
            }

            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return CanReact && HasReactionDestination(Fight, Trigger);
        }

        // A reaction spell that teleports its user can't be cast without a space to move into.
        private bool HasReactionDestination(Skirmish Fight, ReactionTrigger Trigger)
        {
            int RangeFeet = GetReactionTeleportRangeFeet(Trigger);
            Vector3 ChosenSpace;
            return RangeFeet <= 0 || Fight.Spells.FindAISpace(new SpaceChoice(SpellUser, "", SpellUser.Position, RangeFeet, true), out ChosenSpace);
        }

        // How far a reaction spell teleports its user, as an escape out of harm's way, read from its Spell Cast moment with a context of its own. 0 for a spell that
        // doesn't teleport its user.
        public int GetReactionTeleportRangeFeet(ReactionTrigger Trigger)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            SpellTeleport Teleport = Prepare(GetCastRank(), 0, null, Trigger).Teleport;
            int RangeFeet = 0;
            if (Teleport.Mover == SpellTeleport.Movers.SpellUser)
            {
                RangeFeet = GetTeleportRangeFeet(Teleport);
            }

            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return RangeFeet;
        }

        // True for a reaction that harms the creature it is cast at: a spell with a defense, one that damages it or gives it a condition that harms, an action whose user
        // strikes it, wrestles it or rolls against its DC, or one that sends an attack at it.
        public bool HarmsReactionTarget(ReactionTrigger Trigger)
        {
            if (CastSpell.Defense != Spell.Defenses.None)
            {
                return true;
            }

            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext ReactionContext = Prepare(GetCastRank(), 0, null, Trigger);
            SpellUserCheck UserCheck = ReactionContext.Outcome.UserCheck;
            bool HarmsTarget = ReactionContext.ListStrike.Count > 0 || ReactionContext.ListManeuver.Count > 0 || (UserCheck != null && !UserCheck.IsForPatient())
                || ReactionContext.ListDamage.Count > 0 || ReactionContext.Outcome.RedirectsAttackWhen.Length > 0;
            foreach (RollCondition GivenCondition in ReactionContext.ListCondition)
            {
                HarmsTarget |= BattleCondition.Harms(GivenCondition);
            }

            foreach (SpellFollowUp ReactionFollowUp in ReactionContext.ListFollowUp)
            {
                HarmsTarget |= ReactionFollowUp.HarmsTarget();
            }

            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return HarmsTarget;
        }

        // A reaction whose user strikes its target or wrestles it needs to reach it with what it has in hand.
        private bool CanActOnReactionTarget(Skirmish Fight, PlayerCharacter Target, ReactionTrigger Trigger)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext ReactionContext = Prepare(GetCastRank(), 0, Target, Trigger);
            SpellStrikeRules TargetStrike = GetTargetStrike(ReactionContext);
            bool CanAct = TargetStrike == null || MovesUserFirst(ReactionContext) || SpellStrikeTargets.GetTargets(this, ReactionContext, TargetStrike, Target, new List<PlayerCharacter>()).Count > 0;
            foreach (EncounterManeuver MadeManeuver in ReactionContext.ListManeuver)
            {
                // The maneuvers that follow a Strike wait for it to hit.
                CanAct = CanAct && (TargetStrike != null || (MadeManeuver.CanUse(SpellUser) && MadeManeuver.CanTarget(Fight, SpellUser, Target)));
            }

            SpellCasts.EndNestedCast();
            return CanAct;
        }

        // The user moves before the rest of the spell, as in an ambush: what it strikes doesn't have to be in its reach before that.
        private static bool MovesUserFirst(LifeSimSpellCastContext SpellCastContext)
        {
            foreach (GrantedMoveRules MoveRules in SpellCastContext.ListGrantedMove)
            {
                if (MoveRules.ComesBeforeEffects && MoveRules.Mover == GrantedMoveRules.Movers.SpellUser)
                {
                    return true;
                }
            }

            return false;
        }

        // True when all the reaction does is move its user, as a Stride away from a blow that missed.
        public bool OnlyMovesUser(ReactionTrigger Trigger)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext ReactionContext = Prepare(GetCastRank(), 0, Trigger.TriggeringCreature, Trigger);
            bool OnlyMoves = ReactionContext.ListGrantedMove.Count > 0 && CastSpell.Defense == Spell.Defenses.None && ReactionContext.ListDamage.Count == 0
                && ReactionContext.ListCondition.Count == 0 && ReactionContext.ListStrike.Count == 0 && ReactionContext.ListManeuver.Count == 0 && ReactionContext.ListFollowUp.Count == 0
                && !ReactionContext.Outcome.ActsOnResult();
            foreach (GrantedMoveRules MoveRules in ReactionContext.ListGrantedMove)
            {
                OnlyMoves = OnlyMoves && MoveRules.Mover == GrantedMoveRules.Movers.SpellUser;
            }

            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return OnlyMoves;
        }

        // The creatures a reaction spell with a target can be cast at, nearest first: the creatures it can target within its range that its Spell Target Check allows,
        // as the triggering creature, the attacked creature for a spell that protects it, or another creature for a transposition. Its user is among them
        // when the spell can target it, as a spell for you or an ally.
        // Empty for a spell without a target, which reaches the triggering creature or its user (GetReactionTarget).
        public List<PlayerCharacter> GetReactionTargets(Skirmish Fight, ReactionTrigger Trigger)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            StartReactionContext(Trigger, null);
            List<PlayerCharacter> ListReactionTarget = GetReactionTargetsInContext(Fight);
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return ListReactionTarget;
        }

        // True when every effect of the moment's activations says the reaction spell is worth it, as a reroll always is and a flight away only for a creature that
        // fights at range (PreviewForAI). Checked with a context of its own.
        public bool IsReactionWorthAI(Skirmish Fight, BaseAutomaticSkill ReactionSkill, string MomentRequirementName, ReactionTrigger Trigger)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            StartReactionContext(Trigger, GetReactionTarget(Trigger));
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            bool IsWorth = true;
            foreach (BaseSkillActivation MomentActivation in ReactionSkill.GetAvailableActivation(MomentRequirementName))
            {
                foreach (BaseEffect MomentEffect in MomentActivation.ListEffect)
                {
                    IsWorth = IsWorth && MomentEffect.PreviewForAI();
                }
            }

            if (IsWorth && CastSpell.Defense != Spell.Defenses.None)
            {
                IsWorth = IsReactionAreaWorthAI(Fight, Trigger);
            }

            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return IsWorth;
        }

        // A harmful reaction spell with an area is worth it to the AI only when the area holds no more other creatures than foes, its user apart, as one that also spares
        // its user a fall. One without an area is.
        private bool IsReactionAreaWorthAI(Skirmish Fight, ReactionTrigger Trigger)
        {
            PlayerCharacter CastTarget = GetReactionTarget(Trigger);
            if (CastSpell.TargetType != Spell.TargetTypes.None)
            {
                List<PlayerCharacter> ListReactionTarget = GetReactionTargetsInContext(Fight);
                if (ListReactionTarget.Count == 0)
                {
                    return false;
                }

                CastTarget = ListReactionTarget[0];
            }

            LifeSimSpellCastContext AreaContext = Prepare(GetCastRank(), CastSpell.MinActions, CastTarget, Trigger);
            if (!HasArea(AreaContext.Area))
            {
                return true;
            }

            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(CastTarget);
            int FoeCount = 0;
            int OtherCount = 0;
            foreach (PlayerCharacter AffectedCreature in GetAffectedCreatures(Fight, ListTarget, AreaContext))
            {
                if (AffectedCreature == SpellUser)
                {
                    continue;
                }

                if (Fight.Relations.IsHostile(SpellUser, AffectedCreature))
                {
                    FoeCount++;
                }
                else
                {
                    OtherCount++;
                }
            }

            return FoeCount >= OtherCount;
        }

        // Casts the spell as the reaction to the moment once its user spent its reaction. The spell's skills of the moment act first on what triggered it,
        // as a reroll of the save its user failed, then the spell is cast as usual, paid as any cast, at the creature given: one its user chose, or for a spell
        // without a choice the one it reaches (GetReactionTarget, or the only one GetReactionTargets offers).
        // The cast uses a context of its own, so a spell resolving meanwhile, as the one whose save triggered it, keeps its own.
        // ReactsForFree: it costs no reaction, as a free action with a trigger.
        public EncounterSpellCast CastAsReaction(Skirmish Fight, string MomentRequirementName, ReactionTrigger Trigger, PlayerCharacter CastTarget, bool ReactsForFree)
        {
            List<PlayerCharacter> ListCastTarget = new List<PlayerCharacter>();
            ListCastTarget.Add(CastTarget);
            return CastAsReaction(Fight, MomentRequirementName, Trigger, ListCastTarget, ReactsForFree);
        }

        private static string GetReactionWord(bool ReactsForFree)
        {
            if (ReactsForFree)
            {
                return ".";
            }

            return " as a reaction.";
        }

        // A reaction spell cast at several creatures, the first one first, as a barrier around the creatures an area would harm.
        public EncounterSpellCast CastAsReaction(Skirmish Fight, string MomentRequirementName, ReactionTrigger Trigger, List<PlayerCharacter> ListCastTarget, bool ReactsForFree)
        {
            PlayerCharacter CastTarget = null;
            if (ListCastTarget.Count > 0)
            {
                CastTarget = ListCastTarget[0];
            }

            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            StartReactionContext(Trigger, CastTarget);
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(GetUseWord(" casts ", " uses ")).AddAction(CastSpell.Name).AddText(GetReactionWord(ReactsForFree)));
            foreach (BaseAutomaticSkill SpellSkill in CastSpell.ListActiveSkill)
            {
                SpellSkill.AddSkillEffectsToTarget(MomentRequirementName);
            }

            EncounterSpellCast ReactionCast = Cast(Fight, ListCastTarget, 0, RandomHelper.Next(20) + 1, Trigger);
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return ReactionCast;
        }

        // The creature a reaction spell without a target is cast at: the triggering creature for a spell with a defense, as the attacker that saves against a spell
        // that catches its blow. Null for a spell without a defense, cast on its user. A spell with a target is cast at the creature its user chose.
        public PlayerCharacter GetReactionTarget(ReactionTrigger Trigger)
        {
            if (CastSpell.TargetType == Spell.TargetTypes.None && CastSpell.Defense != Spell.Defenses.None)
            {
                return Trigger.TriggeringCreature;
            }

            return null;
        }

        // Starts the context of a reaction cast at its rank, with what triggered it.
        private void StartReactionContext(ReactionTrigger Trigger, PlayerCharacter CastTarget)
        {
            int CastRank = GetCastRank();
            StartContext(CastRank, 0, CastTarget, new ActiveSpell(this, CastRank, GetDurationRounds()));
            LifeSimCharacterParams.GlobalParams.SpellCastContext.Trigger = Trigger;
        }

        // Within a reaction context: a spell with a target has a creature to be cast at, and one without reaches a creature that isn't immune to it.
        private bool HasReactionTargetInContext(Skirmish Fight, ReactionTrigger Trigger)
        {
            if (CastSpell.TargetType != Spell.TargetTypes.None)
            {
                return GetReactionTargetsInContext(Fight).Count > 0;
            }

            PlayerCharacter ReachedCreature = GetReactionTarget(Trigger);
            bool ReachesNoOther = ReachedCreature == null || ReachedCreature == SpellUser;
            // An area around its user needs no creature.
            if (ReachesNoOther && CastSpell.Area != Spell.Areas.None)
            {
                return true;
            }

            if (ReachedCreature == null)
            {
                return CanAffect(Fight, SpellUser);
            }

            return CanAffect(Fight, ReachedCreature);
        }

        private List<PlayerCharacter> GetReactionTargetsInContext(Skirmish Fight)
        {
            List<PlayerCharacter> ListReactionTarget = new List<PlayerCharacter>();
            int RangeFeet = GetSpellRangeFeet();
            bool TargetsSelf = CanTargetSelf(LifeSimCharacterParams.GlobalParams.SpellCastContext);
            foreach (PlayerCharacter Creature in Fight.Bodies)
            {
                if ((Creature == SpellUser && !TargetsSelf) || Creature.Combat.Dead || (Creature != SpellUser && RangeFeet > 0 && !OverworldEncounter.IsWithinRange(SpellUser, Creature, RangeFeet))
                    || !EncounterAwareness.CanTarget(Fight, SpellUser, Creature) || (LimitsToNonHostile() && Fight.Relations.IsHostile(SpellUser, Creature)) || !CanAffect(Fight, Creature))
                {
                    continue;
                }

                int Index = 0;
                while (Index < ListReactionTarget.Count && CombatFrame.Distance(SpellUser, ListReactionTarget[Index]) <= CombatFrame.Distance(SpellUser, Creature))
                {
                    Index++;
                }

                ListReactionTarget.Insert(Index, Creature);
            }

            ReactionTrigger Trigger = LifeSimCharacterParams.GlobalParams.SpellCastContext.Trigger;
            for (int T = ListReactionTarget.Count - 1; T >= 0; T--)
            {
                if (!CanActOnReactionTarget(Fight, ListReactionTarget[T], Trigger))
                {
                    ListReactionTarget.RemoveAt(T);
                }
            }

            return ListReactionTarget;
        }

        // What the spell adds to one Strike that delivers it, with the extra dice of the damage type chosen for that Strike.
        public static StrikeAugmentation CreateStrikeAugmentation(LifeSimSpellCastContext SpellCastContext, string DamageType)
        {
            DamagePacket ExtraDamage = new DamagePacket();
            ExtraDamage.Count = SpellCastContext.StrikeDiceCount;
            ExtraDamage.Faces = SpellCastContext.StrikeDiceFaces;
            ExtraDamage.Type = DamageType;
            ExtraDamage.IsMagical = true;
            return new StrikeAugmentation(SpellCastContext.StrikeStatusBonus, ExtraDamage);
        }

        // Notes on the lasting spell of the cast the moments its skills act at while it lasts, which are part of what lasts.
        private void NoteMoments(LifeSimSpellCastContext SpellCastContext)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            LastingSpell.RepeatsOnSustain = HasSkillsForMoment(LifeSimRequirement.SpellSustainRequirementName);
            LastingSpell.ShapesUserSpells = HasSkillsForMoment(LifeSimRequirement.ShapesSpellRequirementName);
            LastingSpell.RangeFeet = SpellCastContext.RangeFeet;
            LastingSpell.ActsOnUserTurnEnd = HasSkillsForMoment(LifeSimRequirement.SpellUserTurnEndRequirementName);
            LastingSpell.ActsOnUserTurnStart = HasSkillsForMoment(LifeSimRequirement.SpellUserTurnStartRequirementName);
            LastingSpell.ActsOnTurns = HasLastingSkillsForMoment(LifeSimRequirement.SpellTargetTurnStartRequirementName)
                || HasLastingSkillsForMoment(LifeSimRequirement.SpellTargetTurnEndRequirementName);
            LastingSpell.EndsAtTurnEnd = CastSpell.Duration == Spell.Durations.UntilEndOfNextTurn;
            LastingSpell.ActsOnEnd = HasLastingSkillsForMoment(LifeSimRequirement.SpellEndRequirementName);
            LastingSpell.ActsOnDismiss = HasSkillsForMoment(LifeSimRequirement.SpellDismissRequirementName);
            LastingSpell.ActsOnDamageDealtByTarget = HasSkillsForMoment(LifeSimRequirement.SpellTargetDealtDamageRequirementName);
            LastingSpell.ActsOnDamageDealtByUser = HasSkillsForMoment(LifeSimRequirement.SpellUserDealtDamageRequirementName);
            LastingSpell.ActsOnUserCast = HasLastingSkillsForMoment(LifeSimRequirement.SpellUserCastsSpellRequirementName);
            LastingSpell.ActsOnUserPassing = HasSkillsForMoment(LifeSimRequirement.SpellUserPassesCreatureRequirementName);
            LastingSpell.ActsOnTargetStrikes = HasSkillsForMoment(LifeSimRequirement.BeforeStrikeRollRequirementName)
                || HasSkillsForMoment(LifeSimRequirement.BeforeStrikeDamageRequirementName) || HasSkillsForMoment(LifeSimRequirement.AfterStrikeHitRequirementName)
                || HasSkillsForMoment(LifeSimRequirement.AfterStrikeMissedRequirementName);
            LastingSpell.ActsOnTargetStrikeDamage = HasSkillsForMoment(LifeSimRequirement.SpellTargetStrikeDamageRequirementName);
            LastingSpell.ActsOnStrikeReceived = HasSkillsForMoment(LifeSimRequirement.AfterStrikeReceivedRequirementName);
            LastingSpell.CanBeDismissedOnHit = HasSkillsForMoment(LifeSimRequirement.SpellDismissedOnHitRequirementName);
            LastingSpell.ChangesPassiveBonuses = HasLastingSkillsForMoment(LifeSimRequirement.RefreshPassiveBonusesRequirementName);
            LastingSpell.ChangesUserPassiveBonuses = GetPassiveSkills(true).Count > 0;
            LastingSpell.GivesReactions = CharacterReaction.IsGivenBy(CastSpell);
            LastingSpell.GivesEffectOnResult = SpellCastContext.Outcome.LastingEffectWhen.Length > 0;
            LastingSpell.ActsOnBarrierUserTurnStart = HasSkillsForMoment(LifeSimRequirement.BarrierUserTurnStartRequirementName);
            if (SpellCastContext.Shield.IsRequested)
            {
                LastingSpell.Shield = SpellCastContext.Shield.Copy();
            }

            if (SpellCastContext.Outcome.ImmunityAtSpellEnd)
            {
                LastingSpell.EndImmunityKey = SpellCastContext.Outcome.ImmunityKey;
                LastingSpell.EndImmunityRounds = SpellCastContext.Outcome.ImmunityRounds;
                LastingSpell.EndImmunityHours = SpellCastContext.Outcome.ImmunityHours;
            }
        }

        // Keeps what the Spell Cast moment gave the spell for its duration, such as a flight or a bonus, on the creatures it affects:
        // those it can affect in a zone that affects the creatures inside, its target, the creatures in its area, or its user for a spell with none of them.
        // A spell whose skills act when it is Sustained lasts for them.
        private void StartLastingSpell(Skirmish Fight, List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            LastingSpell.Look = SpellLook.GetLook(SpellCastContext);
            NoteMoments(SpellCastContext);
            LastingSpell.RollDuration();
            if (LastingSpell.RoundsLeft <= 0 || !LastingSpell.HasLastingEffects())
            {
                return;
            }

            bool AffectsCreaturesInZone = false;
            foreach (SpellZone CreatedZone in LastingSpell.ListZone)
            {
                if (!CreatedZone.ActsWhenPlaced)
                {
                    CreatedZone.AddCreaturesInside(Fight);
                }

                if (CreatedZone.AffectsCreaturesInside)
                {
                    AffectsCreaturesInZone = true;
                    if (!LastingSpell.GivesEffectOnResult)
                    {
                        AddAffectedCreaturesInside(Fight, CreatedZone);
                    }
                }
            }

            // A spell on a weapon lasts on the creature that holds it, whoever it is cast at.
            if (ChosenWeapon != null)
            {
                LastingSpell.ListAffected.Add(ChosenWeapon.Holder);
            }
            // A spell can last on its user, as one that strengthens the Strikes that follow.
            else if (LastingSpell.LastsOnSpellUser)
            {
                LastingSpell.ListAffected.Add(SpellUser);
            }
            else if (!AffectsCreaturesInZone && !LastingSpell.GivesEffectOnResult)
            {
                LastingSpell.ListAffected.AddRange(GetReachedCreatures(Fight, ListTarget, SpellCastContext));
            }

            LastingSpell.ActionsSpent = SpellCastContext.ActionsSpent;
            StartOnAffectedCreatures(Fight, SpellCastContext);
        }

        // Gives the creature what the spell leaves for its duration without casting it, as what another action left on it.
        public void LastOn(Skirmish Fight, PlayerCharacter Creature)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Creature);
            Params.SpellCasts.BeginNestedCast();
            StartLastingSpell(Fight, ListTarget, Prepare(GetCastRank(), CastSpell.MinActions, Creature));
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
        }

        // The spell starts on the creatures it affects, those it was found to have no effect on left out.
        private void StartOnAffectedCreatures(Skirmish Fight, LifeSimSpellCastContext SpellCastContext)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            LastingSpell.SustainedThisTurn = true;
            foreach (string ReplacedSpellPath in LastingSpell.ListReplacedSpellPath)
            {
                SpellUser.ActiveSpells.EndOwnSpells(ReplacedSpellPath);
            }

            if (LastingSpell.IsPolymorph())
            {
                CounteractPolymorphs(Fight, LastingSpell);
            }

            if (LastingSpell.GivesSize && !LastingSpell.CrossesSpaces)
            {
                MakeRoomToGrow(LastingSpell);
            }

            if (LastingSpell.ListUnchangedCreature.Count > 0 && LastingSpell.ListAffected.Count == 0)
            {
                return;
            }

            if (LastingSpell.InvisibleUntilMoveAction)
            {
                foreach (PlayerCharacter AffectedCreature in LastingSpell.ListAffected)
                {
                    if (!ConditionRules.IsInvisible(AffectedCreature))
                    {
                        Fight.Awareness.NoteBecomingInvisible(Fight, AffectedCreature);
                    }
                }
            }

            if (LastingSpell.LinksOnePair)
            {
                CharacterActiveSpells.EndLinksWith(LastingSpell);
            }

            SpellUser.ActiveSpells.Add(LastingSpell);
            TrueSight.CheckIllusions(Fight);
            Naming.Report(Fight, SpellUser);
            if (LastingSpell.ConjuredWeapon != null)
            {
                foreach (PlayerCharacter AffectedCreature in LastingSpell.ListAffected)
                {
                    LastingSpell.ConjuredWeapon.Give(Fight, AffectedCreature);
                }
            }

            // Casting a spell whose shield is raised as it is cast, as a shield of force, counts as Raising a Shield for each creature it affects.
            if (LastingSpell.Shield != null && LastingSpell.Shield.RaisedOnCast)
            {
                foreach (PlayerCharacter AffectedCreature in LastingSpell.ListAffected)
                {
                    ShieldBlock.RaiseSpellShield(AffectedCreature, LastingSpell);
                }
            }

            if (LastingSpell.FlightRule != null)
            {
                if (LastingSpell.FlightRule.Flyer == EncounterFlightRule.Flyers.SpellUser)
                {
                    SpellUser.Combat.AddFlight(new EncounterFlight(LastingSpell.FlightRule, SpellCastContext.CastRank, LastingSpell));
                }
                else
                {
                    foreach (PlayerCharacter LiftedCreature in LastingSpell.ListAffected)
                    {
                        LiftedCreature.Combat.AddFlight(new EncounterFlight(LastingSpell.FlightRule, SpellCastContext.CastRank, LastingSpell));
                    }
                }
            }
        }

        // The creatures the spell makes bigger move to where their space fits. It has no effect on one without room for it.
        private static void MakeRoomToGrow(ActiveSpell LastingSpell)
        {
            for (int A = LastingSpell.ListAffected.Count - 1; A >= 0; A--)
            {
                PlayerCharacter GrowingCreature = LastingSpell.ListAffected[A];
                if (LastingSpell.Size > GrowingCreature.CreatureSize.GetSize() && !SpellGrowth.MakeRoom(GrowingCreature, LastingSpell.Size, LastingSpell.CastSpell.Name))
                {
                    LastingSpell.ListAffected.RemoveAt(A);
                    LastingSpell.ListUnchangedCreature.Add(GrowingCreature);
                }
            }
        }

        // A creature is under one polymorph effect at a time: the new one attempts to counteract the one a creature already has. It ends that one on a success,
        // and has no effect on that creature otherwise. The same spell cast again by the same user replaces it.
        private void CounteractPolymorphs(Skirmish Fight, ActiveSpell LastingSpell)
        {
            for (int A = LastingSpell.ListAffected.Count - 1; A >= 0; A--)
            {
                PlayerCharacter AffectedCreature = LastingSpell.ListAffected[A];
                ActiveSpell PreviousFormSpell = AffectedCreature.ActiveSpells.GetPolymorphSpell();
                if (PreviousFormSpell == null || (PreviousFormSpell.SpellUser == SpellUser && PreviousFormSpell.CastSpell.RelativePath == CastSpell.RelativePath))
                {
                    continue;
                }

                int Difficulty = PreviousFormSpell.DifficultyClass;
                if (Difficulty <= 0)
                {
                    Difficulty = CounteractRules.GetLevelDifficulty(PreviousFormSpell.SpellUser.Level);
                }

                StrikeDegree Degree = PracticeMath.Degree(RandomHelper.Next(20) + 1, Fight.Spells.GetCounteractModifier(SpellUser, GetSourceName()), 0, Difficulty);
                if (CounteractRules.Counteracts(Degree, LastingSpell.CastRank, PreviousFormSpell.CastRank))
                {
                    PreviousFormSpell.SpellUser.ActiveSpells.EndForCreature(PreviousFormSpell, AffectedCreature);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" counteracts ").AddAction(PreviousFormSpell.CastSpell.Name).AddText(" on ").AddCombatant(AffectedCreature)
                        .AddText(": ").AddDegree(Degree).AddText("."));
                }
                else
                {
                    LastingSpell.ListAffected.RemoveAt(A);
                    LastingSpell.ListUnchangedCreature.Add(AffectedCreature);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" fails to counteract ").AddAction(PreviousFormSpell.CastSpell.Name).AddText(" on ")
                        .AddCombatant(AffectedCreature).AddText(": ").AddDegree(Degree).AddText("."));
                }
            }
        }

        // Its user changes an option of a lasting spell, as one power of a mantle for another. The spell starts again with the new options for the time it had left, and what
        // only the former ones gave ends with the former cast (CharacterActiveSpells.Add).
        // The spell with its new options comes back.
        public ActiveSpell ChangeOptions(Skirmish Fight, ActiveSpell LastingSpell, string ChangedChoice)
        {
            Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" changes ").AddAction(CastSpell.Name).AddText(" to " + ChangedChoice + "."));
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            CastableSpell ChangedSpell = CreateWithChoice(ChangedChoice);
            LifeSimSpellCastContext ChangedContext = ChangedSpell.Prepare(LastingSpell.CastRank, LastingSpell.ActionsSpent, null);
            // An option that lasts less than the time left, as a shape kept for a shorter time, keeps its own.
            ChangedContext.LastingSpell.RoundsLeft = Math.Min(ChangedContext.LastingSpell.RoundsLeft, LastingSpell.RoundsLeft);
            if (LastingSpell.SustainRules.OffersEachOptionOnce)
            {
                ChangedContext.LastingSpell.ListTakenOption.AddRange(LastingSpell.ListTakenOption);
                ChangedContext.LastingSpell.ListTakenOption.Add(LastingSpell.Choice);
            }

            ChangedSpell.StartLastingSpell(Fight, new List<PlayerCharacter>(LastingSpell.ListAffected), ChangedContext);
            foreach (PlayerCharacter AffectedCreature in ChangedContext.LastingSpell.ListAffected)
            {
                ChangedSpell.GiveConditions(ChangedContext, AffectedCreature);
            }

            ActiveSpell ChangedLastingSpell = ChangedContext.LastingSpell;
            SpellCasts.EndNestedCast();
            return ChangedLastingSpell;
        }

        // A spell of a save starts again on the creatures it was on. Nothing is cast: only what lasts comes back, for the time the spell has left.
        public void StartAgain(ActiveSpell LastingSpell, List<PlayerCharacter> ListAffectedCreature)
        {
            int RoundsLeft = LastingSpell.RoundsLeft;
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = StartContext(LastingSpell.CastRank, LastingSpell.ActionsSpent, LastingSpell.CastTarget, LastingSpell);
            ApplyCastEffects();
            NoteMoments(SpellCastContext);
            LastingSpell.RoundsLeft = RoundsLeft;
            LastingSpell.ListAffected.AddRange(ListAffectedCreature);
            Skirmish Fight = new Skirmish();
            Fight.Add(SpellUser);
            foreach (PlayerCharacter AffectedCreature in ListAffectedCreature)
            {
                Fight.Add(AffectedCreature);
            }

            StartOnAffectedCreatures(Fight, SpellCastContext);
            foreach (PlayerCharacter AffectedCreature in LastingSpell.ListAffected)
            {
                foreach (RollCondition GivenCondition in SpellCastContext.ListCondition)
                {
                    // The others were given for a time of their own, which the cast started.
                    if (GivenCondition.When == "Always" && GivenCondition.Clock == "Spell")
                    {
                        AffectedCreature.Combat.TakeCondition(GivenCondition, SpellUser);
                    }
                }
            }

            SpellCasts.EndNestedCast();
        }

        // The moves that are part of the cast, those that come before what the spell does or those that come after. None for a spell that was counteracted.
        // EarlierMoves: those that came before what the spell does, for those that come after. Null for the former.
        public EncounterGrantedMoves CreateCastMoves(List<PlayerCharacter> ListTarget, List<PlayerCharacter> ListReachedCreature, LifeSimSpellCastContext SpellCastContext,
            bool ComesBeforeEffects, EncounterGrantedMoves EarlierMoves)
        {
            List<GrantedMoveRules> ListMoveRules = new List<GrantedMoveRules>();
            foreach (GrantedMoveRules GivenMoveRules in SpellCastContext.ListGrantedMove)
            {
                if (GivenMoveRules.ComesBeforeEffects == ComesBeforeEffects && !SpellCastContext.Outcome.CastingSpell.Counteracted)
                {
                    ListMoveRules.Add(GivenMoveRules);
                }
            }

            if (ListMoveRules.Count == 0)
            {
                return new EncounterGrantedMoves(SpellUser.Combat.CombatEncounter, new List<GrantedMove>());
            }

            PlayerCharacter Target = GetAreaAnchor(ListTarget);
            SpellDamageArea CastArea = null;
            if (HasArea(SpellCastContext.Area))
            {
                CastArea = CreateDamageArea(Target, SpellCastContext);
            }

            return PlanMoves(ListMoveRules, new SpellMovePlanner(SpellCastContext.LastingSpell, Target, CastArea, ListReachedCreature, EarlierMoves, SpellCastContext.Trigger));
        }

        private static EncounterGrantedMoves PlanMoves(List<GrantedMoveRules> ListMoveRules, SpellMovePlanner MovePlanner)
        {
            foreach (GrantedMoveRules PlannedMoveRules in ListMoveRules)
            {
                MovePlanner.Add(PlannedMoveRules);
            }

            return MovePlanner.CreateSequence();
        }

        // What the cast has the creatures it reached do once it took effect. Nothing for a spell that was counteracted.
        public EncounterOrderedSequences CreateCastFollowUps(Skirmish Fight, List<PlayerCharacter> ListReachedCreature, LifeSimSpellCastContext SpellCastContext)
        {
            if (SpellCastContext.Outcome.CastingSpell.Counteracted)
            {
                return new EncounterOrderedSequences(new List<EncounterSequence>());
            }

            return CreateFollowUps(Fight, ListReachedCreature, SpellCastContext);
        }

        // What a Sustain has the creatures the spell affects do once it acted again. Nothing once the spell is over.
        public EncounterOrderedSequences CreateSustainFollowUps(Skirmish Fight, ActiveSpell SustainedSpell, SustainOrder Order)
        {
            if (!SpellUser.ActiveSpells.IsLasting(SustainedSpell))
            {
                return new EncounterOrderedSequences(new List<EncounterSequence>());
            }

            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            EncounterOrderedSequences FollowUps = CreateFollowUps(Fight, SustainedSpell.ListAffected, PrepareSustain(SustainedSpell, Order.Target, Order.Choice));
            SpellCasts.EndNestedCast();
            return FollowUps;
        }

        private static EncounterOrderedSequences CreateFollowUps(Skirmish Fight, List<PlayerCharacter> ListReachedCreature, LifeSimSpellCastContext SpellCastContext)
        {
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            foreach (SpellFollowUp GivenFollowUp in SpellCastContext.ListFollowUp)
            {
                ListSequence.Add(GivenFollowUp.Create(Fight, SpellCastContext, ListReachedCreature));
            }

            return new EncounterOrderedSequences(ListSequence);
        }

        // The moves that are part of a Sustain, made once the spell acted again. None once the spell is over.
        public EncounterGrantedMoves CreateSustainMoves(ActiveSpell SustainedSpell, SustainOrder Order)
        {
            List<GrantedMoveRules> ListMoveRules = new List<GrantedMoveRules>();
            if (SpellUser.ActiveSpells.IsLasting(SustainedSpell))
            {
                LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
                SpellCasts.BeginNestedCast();
                ListMoveRules.AddRange(PrepareSustain(SustainedSpell, Order.Target, Order.Choice).ListGrantedMove);
                SpellCasts.EndNestedCast();
            }

            return PlanMoves(ListMoveRules, new SpellMovePlanner(SustainedSpell, Order.Target, null, SustainedSpell.ListAffected, null, null));
        }

        // The moves the lasting spell gives at a moment of its own, as the end of the turn of its user.
        public EncounterGrantedMoves CreateMomentMoves(ActiveSpell LastingSpell, string MomentRequirementName)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            List<GrantedMoveRules> ListMoveRules = new List<GrantedMoveRules>(PrepareMoment(LastingSpell, null, MomentRequirementName).ListGrantedMove);
            SpellCasts.EndNestedCast();
            return PlanMoves(ListMoveRules, new SpellMovePlanner(LastingSpell, null, null, LastingSpell.ListAffected, null, null));
        }

        // The skills of the spell act again as its user Sustains it. Sustaining is not Casting a Spell: nothing is spent and nothing disrupts it. A Sustain at a
        // creature acts on it, or on the area around it. Otherwise it raises the barrier it places, and a spell with an area and a zone acts on all the creatures of
        // the zone with one roll, and any other on each creature on its own. The sequences it starts, as the saves against it, join the list.
        public void RepeatOnSustain(Skirmish Fight, ActiveSpell SustainedSpell, SustainOrder Order, List<EncounterSequence> ListStartedSequence)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SustainContext = PrepareSustain(SustainedSpell, Order.Target, Order.Choice);
            bool ActsOnArea = HasArea(SustainContext.Area) && GivesSomething(SustainContext);
            if (Order.Target != null && (!ActsOnArea || SustainContext.Defense == Spell.Defenses.None))
            {
                RepeatOnSustainAt(Fight, SustainedSpell, Order.Target, ListStartedSequence);
            }
            else if (Order.Target != null)
            {
                SpellDamageArea TargetArea = CreateDamageArea(Order.Target, SustainContext);
                ApplyAreaMoment(Fight, SustainContext, TargetArea, GetCreaturesIn(Fight, TargetArea), ListStartedSequence);
            }
            else
            {
                if (SustainContext.Barrier.IsPlacedByUser())
                {
                    RaiseBarrier(SustainContext, Order.Placement);
                    Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" raises a barrier with ").AddAction(CastSpell.Name).AddText("."));
                }

                List<PlayerCharacter> ListSustained = GetSustainedCreatures(Fight, SustainedSpell);
                if (ActsOnArea && SustainedSpell.ListZone.Count > 0)
                {
                    List<PlayerCharacter> ListAreaCreature = new List<PlayerCharacter>();
                    foreach (PlayerCharacter SustainedCreature in ListSustained)
                    {
                        if (SustainedCreature.CurrentHP > 0 && SustainedSpell.ListZone[0].Contains(Fight, SustainedCreature) && CanAffect(Fight, SustainedCreature))
                        {
                            ListAreaCreature.Add(SustainedCreature);
                        }
                    }

                    ApplyAreaMoment(Fight, SustainContext, SustainedSpell.ListZone[0].GetArea(CombatFrame.FrameOf(SpellUser)), ListAreaCreature, ListStartedSequence);
                }
                else
                {
                    foreach (PlayerCharacter SustainTarget in ListSustained)
                    {
                        RepeatOnSustainAt(Fight, SustainedSpell, SustainTarget, ListStartedSequence);
                    }
                }
            }

            SpellCasts.EndNestedCast();
        }

        // The creatures a Sustain acts on: those the spell affects and those standing in its zones, as hands of earth that tighten on the creatures they caught.
        // A spell that gives its effect on a result acts on the creatures of its zones that don't have it yet, as a bane that grows.
        private static List<PlayerCharacter> GetSustainedCreatures(Skirmish Fight, ActiveSpell SustainedSpell)
        {
            List<PlayerCharacter> ListSustained = new List<PlayerCharacter>();
            if (!SustainedSpell.GivesEffectOnResult || SustainedSpell.ListZone.Count == 0)
            {
                ListSustained.AddRange(SustainedSpell.ListAffected);
            }

            foreach (SpellZone ActiveZone in SustainedSpell.ListZone)
            {
                foreach (PlayerCharacter Combatant in Fight.Bodies)
                {
                    if (!ListSustained.Contains(Combatant) && !SustainedSpell.ListEffectBearer.Contains(Combatant) && ActiveZone.Contains(Fight, Combatant))
                    {
                        ListSustained.Add(Combatant);
                    }
                }
            }

            return ListSustained;
        }

        // Runs the Spell Sustain moment of the spell's skills for one creature: the one its Sustain chose, as for an attack made again each turn, or each of those it acts on,
        // as hands of earth that tighten on those they caught. The sequence it starts joins the list.
        private void RepeatOnSustainAt(Skirmish Fight, ActiveSpell SustainedSpell, PlayerCharacter SustainTarget, List<EncounterSequence> ListStartedSequence)
        {
            if (!SustainTarget.Combat.Dead && SustainTarget.CurrentHP > 0)
            {
                LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
                SpellCasts.BeginNestedCast();
                AddStartedSequence(ListStartedSequence, ApplyMoment(Fight, SustainedSpell, SustainTarget, LifeSimRequirement.SpellSustainRequirementName, true, null));
                SpellCasts.EndNestedCast();
            }
        }

        // The living creatures standing in the area that the spell can affect.
        public List<PlayerCharacter> GetCreaturesIn(Skirmish Fight, SpellDamageArea ActedArea)
        {
            List<PlayerCharacter> ListCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && !Combatant.Combat.Dead && ActedArea.Contains(Combatant) && CanAffect(Fight, Combatant))
                {
                    ListCreature.Add(Combatant);
                }
            }

            return ListCreature;
        }

        // Runs a moment of the spell's skills once for all the creatures in the area, as those its zone passed over. The sequences it starts join the list.
        public void ApplyMomentIn(Skirmish Fight, ActiveSpell LastingSpell, SpellDamageArea ActedArea, string MomentRequirementName, List<EncounterSequence> ListStartedSequence)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext MomentContext = PrepareMoment(LastingSpell, null, MomentRequirementName);
            if (GivesSomething(MomentContext))
            {
                ApplyAreaMoment(Fight, MomentContext, ActedArea, GetCreaturesIn(Fight, ActedArea), ListStartedSequence);
            }

            SpellCasts.EndNestedCast();
        }

        // What the context prepared acts on the creatures of the area: one roll of its damage that each saves against, or one roll of its healing for them all.
        private void ApplyAreaMoment(Skirmish Fight, LifeSimSpellCastContext AreaContext, SpellDamageArea ActedArea, List<PlayerCharacter> ListAreaCreature,
            List<EncounterSequence> ListStartedSequence)
        {
            if (AreaContext.Defense != Spell.Defenses.None)
            {
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastSaveArea(SpellUser, CreateCastLine(), CastSpell.Name, GetEffectTraits(AreaContext),
                    AreaContext.Defense.ToString(), AreaContext.DifficultyClass, ActedArea, ListAreaCreature, AreaContext.ListDamage, AreaContext.ListCondition, AreaContext.Outcome,
                    new Dictionary<PlayerCharacter, LifeSimSpellCastContext>(), RandomHelper.Next(20) + 1));
                return;
            }

            AreaContext.Outcome.DealsAreaDamage = true;
            SpellHealingRoll Healing = RollHealing(AreaContext.ListHealing);
            foreach (PlayerCharacter AreaCreature in ListAreaCreature)
            {
                CastWithoutDefense(Fight, AreaContext, AreaCreature, new CombatLogLine().AddAction(CastSpell.Name).AddText(" from ").AddCombatant(SpellUser).AddText(" affects ")
                    .AddCombatant(AreaCreature).AddText("."), Healing, ListStartedSequence);
                if (IsIgnoredBy(AreaCreature, AreaContext))
                {
                    continue;
                }

                AreaContext.Outcome.GiveLastingEffect(AreaCreature, StrikeDegree.Success, Fight);
                AreaContext.Outcome.GiveTimedOutcome(AreaCreature, StrikeDegree.Success, Fight);
                AreaContext.Outcome.GiveRest(AreaCreature, Fight);
                AreaContext.Outcome.CareFor(SpellUser, AreaCreature);
                AreaContext.Outcome.HelpRecover(AreaCreature, StrikeDegree.Success, Fight);
                AreaContext.Outcome.IncreaseConditions(SpellUser, AreaCreature, StrikeDegree.Success, Fight);
            }
        }

        // True when casting the spell, with the actions the context was prepared for, is a manipulate action.
        public bool IsManipulateCast(LifeSimSpellCastContext SpellCastContext)
        {
            if ((Part != null && Part.LeavesOutGestures) || SaveEffect.HasTraitName(SpellCastContext.ListLostTraitPath, "Manipulate"))
            {
                return false;
            }

            return SaveEffect.HasTraitName(CastSpell.ListTraitsRelativePath, "Manipulate") || SaveEffect.HasTraitName(SpellCastContext.ListActionTraitPath, "Manipulate");
        }

        // True when the cast is a spell attack from a distance.
        public bool MakesRangedAttack(LifeSimSpellCastContext SpellCastContext)
        {
            return SpellCastContext.IsSpellAttack() && CastSpell.Range == Spell.Ranges.Feet && !SpellCastContext.Outcome.AttacksInMelee;
        }

        // The traits of what the context prepared: those of the spell, and those its option adds.
        public List<string> GetEffectTraits(LifeSimSpellCastContext SpellCastContext)
        {
            List<string> ListEffectTrait = new List<string>(CastSpell.ListTraitsRelativePath);
            ListEffectTrait.AddRange(SpellCastContext.ListEffectTraitPath);
            string Tradition = GetTradition();
            if (Tradition.Length > 0)
            {
                ListEffectTrait.Add(Tradition);
            }

            if (!CastSpell.IsAction())
            {
                SpellUser.ActiveSpells.AddCastTraits(ListEffectTrait);
            }

            return ListEffectTrait;
        }

        // True when the moment the context prepared does something to the creatures it acts on.
        private static bool GivesSomething(LifeSimSpellCastContext SpellCastContext)
        {
            return SpellCastContext.ListDamage.Count > 0 || SpellCastContext.ListCondition.Count > 0 || SpellCastContext.ListHealing.Count > 0 || SpellCastContext.HasUserActions()
                || SpellCastContext.Outcome.ActsOnResult();
        }

        // The creatures standing in the zone that the spell can affect come to be affected by it, while they stand in it.
        private void AddAffectedCreaturesInside(Skirmish Fight, SpellZone CreatedZone)
        {
            foreach (PlayerCharacter InsideCreature in CreatedZone.ListInside)
            {
                if (!CreatedZone.SourceSpell.ListAffected.Contains(InsideCreature) && CanAffect(Fight, InsideCreature))
                {
                    CreatedZone.SourceSpell.ListAffected.Add(InsideCreature);
                }
            }
        }

        // The skills of a lasting spell act on a Strike of a creature it affects, as those of the creature's own feats do, with the rank and the option of the spell.
        // What it gives for a time on a hit goes to the creature struck, or to its user.
        public void PlayStrikeMoment(Skirmish Fight, ActiveSpell LastingSpell, PlayerCharacter Target, StrikeRoll Roll, string MomentRequirementName)
        {
            StartCreatureContext(LastingSpell, Roll.Who);
            FightRoll.ActivateStrikeMomentSkills(CastSpell.ListActiveSkill, Fight, Target, Roll, MomentRequirementName);
            SpellOutcomeRules MomentOutcome = LifeSimCharacterParams.GlobalParams.SpellCastContext.Outcome.Copy();
            LifeSimCharacterParams.GlobalParams.SpellCasts.EndNestedCast();
            // The spell can end with the hit, as one that strengthens only the next successful attack.
            if (Roll.Critical)
            {
                MomentOutcome.GiveTimedOutcome(Target, StrikeDegree.CriticalSuccess, Fight);
                MomentOutcome.EndSpell(StrikeDegree.CriticalSuccess);
            }
            else if (Roll.Hit)
            {
                MomentOutcome.GiveTimedOutcome(Target, StrikeDegree.Success, Fight);
                MomentOutcome.EndSpell(StrikeDegree.Success);
            }
            else if (MomentRequirementName == LifeSimRequirement.AfterStrikeMissedRequirementName)
            {
                StrikeDegree MissedDegree = StrikeDegree.Failure;
                if (Roll.FailedCritically)
                {
                    MissedDegree = StrikeDegree.CriticalFailure;
                }

                MomentOutcome.GiveTimedOutcome(Target, MissedDegree, Fight);
                MomentOutcome.EndSpell(MissedDegree);
            }
        }

        // The skills of a lasting spell give a creature it affects their passive bonuses, as those of its own feats do.
        public void ApplyPassiveBonuses(ActiveSpell LastingSpell, PlayerCharacter AffectedCreature)
        {
            StartCreatureContext(LastingSpell, AffectedCreature);
            AffectedCreature.ApplyPassiveSkills(GetPassiveSkills(false));
            LifeSimCharacterParams.GlobalParams.SpellCasts.EndNestedCast();
        }

        // And those that act for its user give the user theirs, as an extra reaction to follow its target.
        public void ApplyUserPassiveBonuses(ActiveSpell LastingSpell)
        {
            StartCreatureContext(LastingSpell, SpellUser);
            SpellUser.ApplyPassiveSkills(GetPassiveSkills(true));
            LifeSimCharacterParams.GlobalParams.SpellCasts.EndNestedCast();
        }

        // The skills that give passive bonuses to the user of the spell (Spell User Reacts), or to the creatures it affects.
        private List<BaseAutomaticSkill> GetPassiveSkills(bool ForSpellUser)
        {
            List<BaseAutomaticSkill> ListPassiveSkill = new List<BaseAutomaticSkill>();
            foreach (BaseAutomaticSkill SpellSkill in CastSpell.ListActiveSkill)
            {
                if (LifeSimRequirement.HasRequirement(SpellSkill, LifeSimRequirement.RefreshPassiveBonusesRequirementName)
                    && LifeSimRequirement.HasRequirement(SpellSkill, LifeSimRequirement.SpellUserReactsRequirementName) == ForSpellUser)
                {
                    ListPassiveSkill.Add(SpellSkill);
                }
            }

            return ListPassiveSkill;
        }

        // True when the skill of the lasting spell acts at the moment for the creature that would react, with the trigger the battle context describes.
        public bool CanReactWith(ActiveSpell LastingSpell, BaseAutomaticSkill ReactionSkill, PlayerCharacter Reactor, string MomentRequirementName, ReactionTrigger Trigger)
        {
            if (!LifeSimRequirement.HasRequirement(ReactionSkill, MomentRequirementName))
            {
                return false;
            }

            StartReactorContext(LastingSpell, Reactor, Trigger);
            bool CanReact = ReactionSkill.CanAddSkillEffectsToTarget(MomentRequirementName);
            LifeSimCharacterParams.GlobalParams.SpellCasts.EndNestedCast();
            return CanReact;
        }

        // True when all the reaction of the lasting spell does is to move the creature that reacts.
        public bool OnlyMovesReactor(ActiveSpell LastingSpell, BaseAutomaticSkill ReactionSkill, PlayerCharacter Reactor, string MomentRequirementName, ReactionTrigger Trigger)
        {
            StartReactorContext(LastingSpell, Reactor, Trigger);
            LifeSimSpellCastContext SpellCastContext = LifeSimCharacterParams.GlobalParams.SpellCastContext;
            ReactionSkill.AddSkillEffectsToTarget(MomentRequirementName);
            bool OnlyMoves = SpellCastContext.ListGrantedMove.Count > 0 && SpellCastContext.ListStrike.Count == 0 && SpellCastContext.ListFollowUp.Count == 0 && SpellCastContext.ListDamage.Count == 0;
            LifeSimCharacterParams.GlobalParams.SpellCasts.EndNestedCast();
            return OnlyMoves;
        }

        // The skill of the lasting spell acts as the reaction of the creature. What it gives goes to the creature that triggered it, or when an effect says so to the one
        // that reacts (LifeSimSpellCastContext.ActsOnReactor) or that deals the triggering hurt (ActsOnHurtSource). What it does against the triggering damage goes to
        // the creatures it affects. Returns the save, the attack or the moves it starts, or null when it starts none.
        public EncounterSequence ReactWith(Skirmish Fight, ActiveSpell LastingSpell, BaseAutomaticSkill ReactionSkill, PlayerCharacter Reactor, string MomentRequirementName,
            ReactionTrigger Trigger)
        {
            StartReactorContext(LastingSpell, Reactor, Trigger);
            LifeSimSpellCastContext SpellCastContext = LifeSimCharacterParams.GlobalParams.SpellCastContext;
            SpellCastContext.Outcome.ActsByItself = LifeSimRequirement.HasRequirement(ReactionSkill, LifeSimRequirement.ActsWithoutReactionRequirementName);
            ReactionSkill.AddSkillEffectsToTarget(MomentRequirementName);
            if (SpellCastContext.ListDamage.Count > 0)
            {
                ReportAnsweredAction(Fight, MomentRequirementName);
            }

            SpellUser.Combat.SpellSpecialties.RaiseDamage(CastSpell, SpellCastContext.ListDamage);
            MarkNonlethalDamage(SpellCastContext);
            PlayerCharacter AffectedCreature = Trigger.TriggeringCreature;
            if (SpellCastContext.ActsOnReactor)
            {
                AffectedCreature = Reactor;
            }
            else if (SpellCastContext.ActsOnHurtSource)
            {
                AffectedCreature = Trigger.Hurt.Source;
            }

            SpellCastContext.ActsOnReactor = AffectedCreature == Reactor;
            foreach (PlayerCharacter ThreatenedCreature in Trigger.ListThreatenedCreature)
            {
                if (LastingSpell.ListAffected.Contains(ThreatenedCreature))
                {
                    SpellCastContext.Outcome.ProtectFromTriggeringDamage(SpellUser, ThreatenedCreature, LastingSpell);
                }
            }

            // The spell lasts already on the creature it lets react, even one that is immune to a new cast of it. An answer goes to the creature that brought it, whoever the
            // spell can be cast on, as shields around allies that hurt those who attack them.
            EncounterSequence StartedSequence = null;
            if (AffectedCreature != null && (SpellCastContext.ActsOnReactor || !IsImmune(AffectedCreature)))
            {
                StartedSequence = ApplyPreparedMoment(Fight, LastingSpell, SpellCastContext, AffectedCreature, false, null);
            }

            if (SpellCastContext.ListGrantedMove.Count > 0)
            {
                StartedSequence = StartReactionMoves(Fight, LastingSpell, SpellCastContext.ListGrantedMove, Reactor, Trigger, StartedSequence);
            }

            if (SpellCastContext.ListFollowUp.Count > 0)
            {
                List<EncounterSequence> ListReactionStep = new List<EncounterSequence>();
                if (StartedSequence != null)
                {
                    ListReactionStep.Add(StartedSequence);
                }

                ListReactionStep.Add(CreateFollowUps(Fight, LastingSpell.ListAffected, SpellCastContext));
                StartedSequence = new EncounterOrderedSequences(ListReactionStep);
                Fight.StartSequence(StartedSequence, Reactor);
            }

            LifeSimCharacterParams.GlobalParams.SpellCasts.EndNestedCast();
            return StartedSequence;
        }

        // The log says which action or move brought the damage that follows.
        private void ReportAnsweredAction(Skirmish Fight, string MomentRequirementName)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            if (MomentRequirementName == LifeSimRequirement.UsesAnActionRequirementName || MomentRequirementName == LifeSimRequirement.TargetedByHostileActionRequirementName)
            {
                CreatureAction AnsweredAction = BattleContext.TriggeringAction;
                Fight.Report(new CombatLogLine().AddCombatant(AnsweredAction.ActingCreature).AddText(" uses ").AddAction(AnsweredAction.Name).AddText(": ").AddAction(CastSpell.Name).AddText(" answers."));
            }
            else if (MomentRequirementName == LifeSimRequirement.FinishedMoveRequirementName)
            {
                Fight.Report(new CombatLogLine().AddCombatant(BattleContext.FinishedMove.Mover).AddText(" moved: ").AddAction(CastSpell.Name).AddText(" answers."));
            }
        }

        // The moves a reaction the lasting spell gives is made of, once what else it does is over. EarlierSequence: the save or the attack it started, null for none.
        private static EncounterSequence StartReactionMoves(Skirmish Fight, ActiveSpell LastingSpell, List<GrantedMoveRules> ListMoveRules, PlayerCharacter Reactor,
            ReactionTrigger Trigger, EncounterSequence EarlierSequence)
        {
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            if (EarlierSequence != null)
            {
                ListSequence.Add(EarlierSequence);
            }

            ListSequence.Add(PlanMoves(ListMoveRules, new SpellMovePlanner(LastingSpell, Trigger)));
            EncounterOrderedSequences ReactionSteps = new EncounterOrderedSequences(ListSequence);
            Fight.StartSequence(ReactionSteps, Reactor);
            return ReactionSteps;
        }

        // Starts a spell context of its own for a reaction the lasting spell gives the creature, which keeps the creatures and the roll of its moment.
        // EndNestedCast ends it.
        private void StartReactorContext(ActiveSpell LastingSpell, PlayerCharacter Reactor, ReactionTrigger Trigger)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            StartCreatureContext(LastingSpell, Reactor);
            Params.SpellCastContext.Trigger = Trigger;
            BattleContext.Self = Reactor;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
        }

        // Starts a spell context of its own for what a lasting spell does as part of what a creature it affects does. EndNestedCast ends it.
        private void StartCreatureContext(ActiveSpell LastingSpell, PlayerCharacter AffectedCreature)
        {
            LifeSimCharacterParams.GlobalParams.SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = StartContext(LastingSpell.CastRank, 1, AffectedCreature, LastingSpell);
            SpellCastContext.Choice = LastingSpell.Choice;
            SpellCastContext.Amped = LastingSpell.Amped;
        }

        // Runs a moment of the spell's skills for one creature at the rank and with the option the spell was cast, such as the start of its turn in a zone of the spell.
        public LifeSimSpellCastContext PrepareMoment(ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string MomentRequirementName)
        {
            return PrepareMoment(LastingSpell, AffectedCreature, MomentRequirementName, null);
        }

        // CastingSpellContext: the context of the spell its user is casting, at the Spell User Casts Spell moment. Null at the other moments.
        public LifeSimSpellCastContext PrepareMoment(ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string MomentRequirementName, LifeSimSpellCastContext CastingSpellContext)
        {
            return PrepareMoment(LastingSpell, AffectedCreature, MomentRequirementName, CastingSpellContext, LastingSpell.LastChoice, null);
        }

        // Starts the context of a moment of a Strike, whose requirements read the Strike, as the reach of its weapon.
        public LifeSimSpellCastContext PrepareStrikeMoment(ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string MomentRequirementName, StrikeRoll MomentStrike)
        {
            return PrepareMoment(LastingSpell, AffectedCreature, MomentRequirementName, null, LastingSpell.LastChoice, MomentStrike);
        }

        // The Spell Sustain moment as its user would Sustain the spell with the option, for the creature, or for none before one is chosen.
        public LifeSimSpellCastContext PrepareSustain(ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string SustainChoice)
        {
            return PrepareMoment(LastingSpell, AffectedCreature, LifeSimRequirement.SpellSustainRequirementName, null, SustainChoice, null);
        }

        private LifeSimSpellCastContext PrepareMoment(ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string MomentRequirementName, LifeSimSpellCastContext CastingSpellContext,
            string SustainChoice, StrikeRoll MomentStrike)
        {
            LifeSimSpellCastContext SpellCastContext = StartContext(LastingSpell.CastRank, 1, AffectedCreature, LastingSpell);
            SpellCastContext.SustainChoice = SustainChoice;
            SpellCastContext.CastingSpellContext = CastingSpellContext;
            SpellCastContext.Choice = LastingSpell.Choice;
            SpellCastContext.Amped = LastingSpell.Amped;
            // Its user Sustains the spell with an action, and casts it for the creatures it reaches.
            SpellCastContext.Outcome.ActsByItself = MomentRequirementName != LifeSimRequirement.SpellSustainRequirementName
                && MomentRequirementName != LifeSimRequirement.SpellCreatureReachedRequirementName;
            // The creature is the opponent of the moment's requirements, such as one asking that it has the spell's condition.
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            PlayerCharacter ContextOpponent = Params.BattleContext.Opponent;
            PlayerCharacter ContextSelf = Params.BattleContext.Self;
            Params.BattleContext.Self = SpellUser;
            Params.BattleContext.Opponent = AffectedCreature;
            Params.BattleContext.Roll = MomentStrike;
            foreach (BaseAutomaticSkill SpellSkill in CastSpell.ListActiveSkill)
            {
                SpellSkill.AddSkillEffectsToTarget(MomentRequirementName);
            }

            if (MomentStrike == null)
            {
                ApplyUserTraits(MomentRequirementName);
            }

            // What its user adds to a spell it Sustains, as a familiar that acts with each hex.
            if (MomentRequirementName == LifeSimRequirement.SpellSustainRequirementName)
            {
                ApplyUserSpellTraits(LifeSimRequirement.SustainsSpellRequirementName);
            }

            Params.BattleContext.Opponent = ContextOpponent;
            Params.BattleContext.Self = ContextSelf;
            SpellUser.Combat.SpellSpecialties.RaiseDamage(CastSpell, SpellCastContext.ListDamage);
            MarkNonlethalDamage(SpellCastContext);
            return SpellCastContext;
        }

        // Applies what a moment of the spell's skills gives one creature: the creature defends on its own. Nothing happens when the skills give nothing at that moment,
        // or when the spell cannot affect the creature, such as a spell that affects only living creatures.
        // A Sustained spell targets the creature again; a zone affects the creatures standing in it without targeting them.
        public void ApplyMoment(Skirmish Fight, ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string MomentRequirementName, bool TargetsCreature)
        {
            ApplyMoment(Fight, LastingSpell, AffectedCreature, MomentRequirementName, TargetsCreature, null);
        }

        // Out of a fight, a spell that ends only acts on its creature to heal it, as a long bath in a hot spring.
        public void HealAtWorldEnd(ActiveSpell LastingSpell, PlayerCharacter AffectedCreature)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext MomentContext = PrepareMoment(LastingSpell, AffectedCreature, LifeSimRequirement.SpellEndRequirementName);
            bool OnlyHeals = MomentContext.ListHealing.Count > 0 && MomentContext.ListDamage.Count == 0 && MomentContext.Defense == Spell.Defenses.None;
            SpellCasts.EndNestedCast();
            if (!OnlyHeals)
            {
                return;
            }

            Skirmish Field = new Skirmish();
            Field.Add(SpellUser);
            if (AffectedCreature != SpellUser)
            {
                Field.Add(AffectedCreature);
            }

            ApplyMoment(Field, LastingSpell, AffectedCreature, LifeSimRequirement.SpellEndRequirementName, true);
        }

        // Applies a moment of the spell's zone to a creature, without targeting it. What moves the creature there is measured from the zone, as a pull toward its center.
        public EncounterSequence ApplyZoneMoment(Skirmish Fight, SpellZone ActingZone, PlayerCharacter AffectedCreature, string MomentRequirementName)
        {
            return ApplyMoment(Fight, ActingZone.SourceSpell, AffectedCreature, MomentRequirementName, false, ActingZone.GetFollowedBarrier(),
                ActingZone.GetArea(CombatFrame.FrameOf(AffectedCreature)), null);
        }

        // Applies a moment of a Strike to a creature, as what a mantle does to one that touches its user, without targeting it.
        public void ApplyStrikeMoment(Skirmish Fight, ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string MomentRequirementName, StrikeRoll MomentStrike)
        {
            ApplyMoment(Fight, LastingSpell, AffectedCreature, MomentRequirementName, false, null, null, MomentStrike);
        }

        // ActingBarrier: the barrier of the spell that acts, as the limbs of a bulwark: an attack it makes ignores the cover it gives. Null for none.
        // Returns the save or the attack it starts, which what follows can wait for, or null when it starts none.
        public EncounterSequence ApplyMoment(Skirmish Fight, ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string MomentRequirementName, bool TargetsCreature, SpellBarrier ActingBarrier)
        {
            return ApplyMoment(Fight, LastingSpell, AffectedCreature, MomentRequirementName, TargetsCreature, ActingBarrier, null, null);
        }

        // The moment has a spell context of its own: it can come while another spell is cast, as the end of a rage its user spends on a blow.
        private EncounterSequence ApplyMoment(Skirmish Fight, ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string MomentRequirementName, bool TargetsCreature,
            SpellBarrier ActingBarrier, SpellDamageArea ZoneArea, StrikeRoll MomentStrike)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = PrepareStrikeMoment(LastingSpell, AffectedCreature, MomentRequirementName, MomentStrike);
            SpellCastContext.Outcome.MovementArea = ZoneArea;
            EncounterSequence StartedSequence = null;
            bool IsSparedByZone = ZoneArea != null && SparesFriendsInAction(SpellCastContext) && IsFriend(Fight, AffectedCreature);
            bool IsAlreadyAffected = TargetsCreature && LastingSpell.ListAffected.Contains(AffectedCreature) && SuitsCreature(Fight, AffectedCreature);
            if ((IsAlreadyAffected || CanAffect(Fight, AffectedCreature)) && !IsSparedByZone)
            {
                StartedSequence = ApplyPreparedMoment(Fight, LastingSpell, SpellCastContext, AffectedCreature, TargetsCreature, ActingBarrier);
                bool IsOwnTurn = MomentRequirementName == LifeSimRequirement.SpellTargetTurnStartRequirementName || MomentRequirementName == LifeSimRequirement.SpellTargetTurnEndRequirementName;
                if (IsOwnTurn && SpellCastContext.ListGrantedMove.Count > 0 && AffectedCreature.Combat.CombatEncounter != null)
                {
                    StartTurnMoves(Fight, LastingSpell, SpellCastContext.ListGrantedMove, AffectedCreature);
                }
            }

            SpellCasts.EndNestedCast();
            return StartedSequence;
        }

        // The moves the spell has the creature make as its turn starts or ends, as one that walks toward a voice.
        private static void StartTurnMoves(Skirmish Fight, ActiveSpell LastingSpell, List<GrantedMoveRules> ListMoveRules, PlayerCharacter AffectedCreature)
        {
            List<PlayerCharacter> ListMover = new List<PlayerCharacter>();
            ListMover.Add(AffectedCreature);
            Fight.StartSequence(PlanMoves(new List<GrantedMoveRules>(ListMoveRules), new SpellMovePlanner(LastingSpell, AffectedCreature, null, ListMover, null, null)), AffectedCreature);
        }

        // Applies to the creature what the skills of the spell prepared in the context.
        private EncounterSequence ApplyPreparedMoment(Skirmish Fight, ActiveSpell LastingSpell, LifeSimSpellCastContext SpellCastContext, PlayerCharacter AffectedCreature,
            bool TargetsCreature, SpellBarrier ActingBarrier)
        {
            if (LastingSpell.IsShakenOffBy(AffectedCreature))
            {
                return null;
            }

            if (SpellCastContext.Outcome.ReleasesWaitingCast)
            {
                ReleaseWaitingCast(Fight, LastingSpell, AffectedCreature);
                return null;
            }

            GiveTemporaryHitPoints(Fight, SpellCastContext, AffectedCreature);
            if (!GivesSomething(SpellCastContext) && SpellCastContext.Outcome.ZoneGrowthWhen.Length == 0)
            {
                return null;
            }

            if (SpellCastContext.HasUserActions())
            {
                List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
                ListTarget.Add(AffectedCreature);
                EncounterSpellStrikes MomentStrikes = new EncounterSpellStrikes(Fight, this, SpellCastContext, ListTarget, RandomHelper.Next(20) + 1, false);
                Fight.StartSequence(MomentStrikes, SpellUser);
                return MomentStrikes;
            }

            CombatLogLine OpeningLine = new CombatLogLine().AddAction(CastSpell.Name).AddText(" from ").AddCombatant(SpellUser).AddText(" affects ").AddCombatant(AffectedCreature).AddText(".");
            if (SpellCastContext.Defense == Spell.Defenses.None && HasArea(SpellCastContext.Area))
            {
                // The moment acts on the creatures in an area around the creature, as a bolt lodged in it that bursts on it and the creatures beside it.
                SpellDamageArea MomentArea = CreateDamageArea(AffectedCreature, SpellCastContext);
                SpellHealingRoll Healing = RollHealing(SpellCastContext.ListHealing);
                foreach (PlayerCharacter AreaCreature in new List<PlayerCharacter>(Fight.Bodies))
                {
                    if (AreaCreature.CurrentHP > 0 && MomentArea.Contains(AreaCreature) && CanAffect(Fight, AreaCreature))
                    {
                        CastWithoutDefense(Fight, SpellCastContext, AreaCreature, new CombatLogLine().AddAction(CastSpell.Name).AddText(" from ").AddCombatant(SpellUser).AddText(" affects ")
                            .AddCombatant(AreaCreature).AddText("."), Healing, new List<EncounterSequence>());
                    }
                }

                SpellCastContext.Outcome.EndSpell(StrikeDegree.Success);
            }
            else if (SpellCastContext.Defense == Spell.Defenses.None)
            {
                SpellOutcomeRules MomentOutcome = SpellCastContext.Outcome.Copy();
                CastWithoutDefense(Fight, SpellCastContext, AffectedCreature, OpeningLine, RollHealing(SpellCastContext.ListHealing), new List<EncounterSequence>());
                if (IsIgnoredBy(AffectedCreature, SpellCastContext))
                {
                    return null;
                }

                MomentOutcome.GrantImmunity(SpellUser, AffectedCreature, StrikeDegree.Success);
                MomentOutcome.GiveLastingEffect(AffectedCreature, StrikeDegree.Success, Fight);
                MomentOutcome.TieCreature(AffectedCreature, StrikeDegree.Success);
                MomentOutcome.GiveTimedOutcome(AffectedCreature, StrikeDegree.Success, Fight);
                MomentOutcome.GiveRest(AffectedCreature, Fight);
                MomentOutcome.CareFor(SpellUser, AffectedCreature);
                MomentOutcome.TakeToll(AffectedCreature, Fight);
                MomentOutcome.GiveHitPoints(SpellUser, AffectedCreature, Fight);
                MomentOutcome.HelpRecover(AffectedCreature, StrikeDegree.Success, Fight);
                MomentOutcome.IncreaseConditions(SpellUser, AffectedCreature, StrikeDegree.Success, Fight);
                MomentOutcome.Discharge(AffectedCreature, Fight);
                MomentOutcome.WasteAction(StrikeDegree.Success);
                MomentOutcome.DropHandledWeapon(AffectedCreature, StrikeDegree.Success, Fight);
                MomentOutcome.MoveFallenWeapons(Fight);
                MomentOutcome.EndForCreature(AffectedCreature, StrikeDegree.Success);
                MomentOutcome.ChangeZonesForCreature(AffectedCreature, StrikeDegree.Success, false, Fight);
                MomentOutcome.GrowZones(StrikeDegree.Success);
                StrikeRoll MovementRoll = new StrikeRoll();
                MovementRoll.Packets.AddRange(SpellCastContext.ListDamage);
                MovementRoll.Conditions.AddRange(SpellCastContext.ListCondition);
                MomentOutcome.MoveCreature(SpellUser, AffectedCreature, MovementRoll, StrikeDegree.Success);
                MoveAsChosen(Fight, SpellCastContext, AffectedCreature, StrikeDegree.Success, new List<EncounterSequence>());
                MomentOutcome.MakeCreatureFall(AffectedCreature, StrikeDegree.Success);
                MomentOutcome.GroundCreature(AffectedCreature, StrikeDegree.Success);
                MomentOutcome.KillCreature(AffectedCreature, StrikeDegree.Success, Fight);
                MomentOutcome.GrappleTarget(SpellUser, AffectedCreature, Fight);
                MomentOutcome.EndSpell(StrikeDegree.Success);
            }
            else if (SpellCastContext.Defense == Spell.Defenses.AC)
            {
                int StrikesAlreadyMade = SpellUser.Combat.StrikesThisTurn;
                if (LastingSpell.OwnAttacks != null)
                {
                    StrikesAlreadyMade = LastingSpell.OwnAttacks.GetCount(Fight);
                }

                return Fight.Spells.CastSpellAttack(SpellUser, AffectedCreature, SpellCastContext.AttackBonus, SpellCastContext.RangeFeet, SpellCastContext.ListDamage, SpellCastContext.ListCondition,
                    SpellCastContext.Outcome, RandomHelper.Next(20) + 1, StrikesAlreadyMade, false, CastSpell.Name, GetEffectTraits(SpellCastContext), ActingBarrier);
            }
            else if (SpellCastContext.AroundCreatureFeet > 0)
            {
                SpellDamageArea BurstArea = new SpellDamageArea(CombatFrame.FrameOf(SpellUser), CombatFrame.PositionSeenBy(SpellUser, AffectedCreature),
                    OverworldEncounter.GetEmanationUnits(AffectedCreature, SpellCastContext.AroundCreatureFeet));
                return Fight.Spells.CastSaveArea(SpellUser, OpeningLine, CastSpell.Name, GetEffectTraits(SpellCastContext), SpellCastContext.Defense.ToString(),
                    SpellCastContext.DifficultyClass, BurstArea, GetCreaturesIn(Fight, BurstArea), SpellCastContext.ListDamage, SpellCastContext.ListCondition, SpellCastContext.Outcome,
                    new Dictionary<PlayerCharacter, LifeSimSpellCastContext>(), RandomHelper.Next(20) + 1);
            }
            else
            {
                return Fight.Spells.CastSaveSpell(SpellUser, AffectedCreature, OpeningLine, CastSpell.Name, GetEffectTraits(SpellCastContext), SpellCastContext.Defense.ToString(),
                    SpellCastContext.DifficultyClass, SpellCastContext.ListDamage, SpellCastContext.ListCondition, SpellCastContext.Outcome, RandomHelper.Next(20) + 1, TargetsCreature);
            }

            return null;
        }

        // The spell its user has waiting takes effect on the creature for a reaction, and what kept its place ends.
        private void ReleaseWaitingCast(Skirmish Fight, ActiveSpell WaitingSpell, PlayerCharacter EnteringCreature)
        {
            WaitingCast Released = SpellUser.Combat.WaitingCast;
            if (Released == null || !Fight.HasReaction(SpellUser, WaitingSpell.CastSpell.Name) || !Fight.SpendReaction(SpellUser, WaitingSpell.CastSpell.Name))
            {
                return;
            }

            SpellUser.Combat.WaitingCast = null;
            SpellUser.ActiveSpells.EndSpell(WaitingSpell);
            Released.Release(Fight, EnteringCreature);
        }

        // Temporary Hit Points do not add up: a moment gives the creature its amount when it has less.
        private static void GiveTemporaryHitPoints(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, PlayerCharacter AffectedCreature)
        {
            if (SpellCastContext.TemporaryHitPoints > AffectedCreature.Combat.TempHP)
            {
                AffectedCreature.Combat.SetTemporaryHitPoints(SpellCastContext.TemporaryHitPoints, false);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(AffectedCreature).AddText(" gains ").AddNumber(SpellCastContext.TemporaryHitPoints).AddText(" temporary Hit Points."));
            }
        }

        // An overcharged item that breaks or is destroyed says so in the combat log.
        private void ReportItemUse(Skirmish Fight, CharacterInventory.ItemUseOutcomes Outcome)
        {
            if (Outcome == CharacterInventory.ItemUseOutcomes.Broken)
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" overcharges " + SourceItem.Name + ", which breaks."));
                TraitMoment.Play(Fight, SpellUser, SpellUser, LifeSimRequirement.OwnItemBreaksRequirementName);
            }
            else if (Outcome == CharacterInventory.ItemUseOutcomes.Destroyed)
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" overcharges " + SourceItem.Name + ", which is destroyed."));
            }
        }

        public void SpendCastResource(int CastRank)
        {
            if (SpellUser.Combat.CombatEncounter != null)
            {
                SpellUser.Combat.SpendOncePerRound(CastSpell.RelativePath, SpellUser.Combat.CombatEncounter.Fight.Round);
                SpellUser.Combat.CastsThisTurn.Note(SpellUser.Combat.CombatEncounter.Fight, CastSpell);
                SpellUser.Combat.Breath.NoteCast(SpellUser.Combat.CombatEncounter.Fight, CastSpell);
            }

            if (Part != null)
            {
                if (Part.SpentSpellPath.Length > 0)
                {
                    new CastableSpell(SpellUser, new Spell(Part.SpentSpellPath)).SpendCastResource(Part.GetSpentRank());
                }

                return;
            }

            if (GrantingSpell != null)
            {
                if (GrantingSpell.GrantedSpellSpendsSlot)
                {
                    SpellUser.Combat.SpendSlotOfRank(CastRank);
                }

                return;
            }

            if (Amped)
            {
                SpellUser.Combat.Focus.SpendAmpPoint();
            }

            if (Opening.SpentSlotRank > 0)
            {
                SpellUser.Combat.SpendSlotOfRank(Opening.SpentSlotRank);
            }
            else if (SourceItem != null && SourceItem.IsStaff())
            {
                SpendStaffCast(CastRank);
            }
            else if (SourceItem != null)
            {
                SpellUser.Inventory.UseItem(SourceItem, RandomHelper.Next(20) + 1);
            }
            else if (IsInnate())
            {
                GetOwnSpell().SpendInnateUse(SpellUser);
            }
            else if (CastSpell.SpellType == Spell.SpellTypes.Focus)
            {
                SpellUser.Combat.Focus.SpendPoint();
            }
            else if (CastSpell.SpellType == Spell.SpellTypes.Spell && IsCastFromPreparedSlots())
            {
                SpellUser.Combat.PreparedSlots.Spend(CastSpell.RelativePath, CastRank);
            }
            else if (CastSpell.SpellType == Spell.SpellTypes.Spell)
            {
                SpellUser.Combat.SpendSpellSlot(CastSpell.RelativePath, CastRank);
            }
        }

        // Nothing the spell does names it in the log, as a cloak of wind or a zone that waits for its first creature: the cast itself has to.
        // A reaction, a barrier, a search, a light and a zone that moves as it is cast have a line of their own.
        private bool IsCastUnreported(LifeSimSpellCastContext SpellCastContext)
        {
            if (SpellCastContext.Trigger != null || SpellCastContext.Barrier.IsPlacedByUser() || SpellCastContext.Detection.IsRequested() || SpellCastContext.ItemLight.IsRequested()
                || SpellCastContext.LastingSpell.SustainRules.MovesOnCast)
            {
                return false;
            }

            return SpellCastContext.ListHealing.Count == 0 && SpellCastContext.ListDamage.Count == 0 && !GivesConditionAlways(SpellCastContext) && !SpellCastContext.Counteract.IsRequested();
        }

        // What the log says as the spell user casts a spell the log would otherwise not mention: the creature it is cast on, when it is one other than its user.
        private CombatLogLine CreateSilentCastLine(List<PlayerCharacter> ListTarget)
        {
            if (ListTarget.Count == 1 && ListTarget[0] != null && ListTarget[0] != SpellUser)
            {
                return CreateCastLine(ListTarget[0]);
            }

            return CreateCastLine();
        }

        private CombatLogLine CreateCastLine()
        {
            return new CombatLogLine().AddCombatant(GetPerformer()).AddText(GetUseWord(" cast ", " used ")).AddAction(CastSpell.Name).AddText(".");
        }

        // What the log says as the spell user casts the spell on the creature.
        private CombatLogLine CreateCastLine(PlayerCharacter Target)
        {
            return new CombatLogLine().AddCombatant(GetPerformer()).AddText(GetUseWord(" cast ", " used ")).AddAction(CastSpell.Name).AddText(" on ").AddCombatant(Target).AddText(".");
        }

        // The word of the log for what the user does: it casts a spell and uses an action.
        public string GetUseWord(string SpellWord, string ActionWord)
        {
            if (CastSpell.IsAction())
            {
                return ActionWord;
            }

            return SpellWord;
        }

        // The creatures immune to the effects of the cast ignore it, which the log tells under the line of the cast.
        private void ReportIgnoredCast(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                string IgnoredTraitName = GetIgnoredTraitName(ReachedCreature, SpellCastContext);
                if (IgnoredTraitName.Length > 0)
                {
                    EffectImmunity.ReportIgnoredEffect(Fight, ReachedCreature, IgnoredTraitName);
                }
            }
        }

        // A creature the spell's healing harms instead takes the amount as damage, with a basic save. One immune to the effects of the spell takes nothing from it.
        private void CastWithoutDefense(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, PlayerCharacter CastTarget, CombatLogLine OpeningLine, SpellHealingRoll Healing,
            List<EncounterSequence> ListStartedSequence)
        {
            string IgnoredTraitName = GetIgnoredTraitName(CastTarget, SpellCastContext);
            if (IgnoredTraitName.Length > 0)
            {
                Fight.Report(OpeningLine);
                EffectImmunity.ReportIgnoredEffect(Fight, CastTarget, IgnoredTraitName);
                return;
            }
            if (SpellCastContext.ListHealing.Count > 0 && SpellCastContext.HealingHarm.Harms(CastTarget, CastSpell.RelativePath))
            {
                DamagePacket HarmPacket = new DamagePacket();
                HarmPacket.Flat = Healing.DiceTotal;
                if (SpellCastContext.HealingHarm.CountsFlatHealing)
                {
                    HarmPacket.Flat += Healing.Flat;
                }

                HarmPacket.Type = SpellCastContext.HealingHarm.GetDamageType(CastTarget);
                HarmPacket.Basic = true;
                HarmPacket.IsMagical = true;
                List<DamagePacket> ListHarm = new List<DamagePacket>();
                ListHarm.Add(HarmPacket);
                ListHarm.AddRange(SpellCastContext.HealingHarm.ListAddedDamage);
                // The conditions that depend on the save go with it. The others are given below.
                List<RollCondition> ListSavedCondition = new List<RollCondition>();
                foreach (RollCondition GivenCondition in SpellCastContext.ListCondition)
                {
                    if (GivenCondition.When != "Always")
                    {
                        ListSavedCondition.Add(GivenCondition);
                    }
                }

                bool IsAimed = Part == null || !Part.HasGivenDegree;
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastSaveSpell(SpellUser, CastTarget, OpeningLine, CastSpell.Name, GetEffectTraits(SpellCastContext),
                    SpellCastContext.HealingHarm.Save, SpellCastContext.DifficultyClass, ListHarm, ListSavedCondition, SpellCastContext.Outcome, RandomHelper.Next(20) + 1, IsAimed));
            }
            else if (SpellCastContext.ListHealing.Count > 0)
            {
                HealingSource Source = new HealingSource(SpellCastContext.LastingSpell, GetEffectTraits(SpellCastContext), SpellCastContext.DifficultyClass);
                Fight.Spells.CastHeal(CastTarget, OpeningLine, Healing.DiceTotal + Healing.Flat, Source);
            }

            // A check of the user's against a foe decides the damage (DealCheckedDamage).
            bool ChecksTarget = ChecksFoes(SpellCastContext.Outcome);
            bool DealsDamageAtOnce = !ChecksTarget && FightRoll.DealsDamageAtOnce(SpellCastContext.ListDamage);
            if (DealsDamageAtOnce)
            {
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastAutomaticDamage(SpellUser, CastTarget, CastSpell.Name, GetEffectTraits(SpellCastContext), OpeningLine,
                    SpellCastContext.ListDamage, SpellCastContext.Outcome.DealsAreaDamage || HasArea(SpellCastContext.Area)));
            }

            // A spell that only gives conditions, such as one that turns its target invisible, says it was cast before they apply.
            if (SpellCastContext.ListHealing.Count == 0 && !DealsDamageAtOnce)
            {
                Fight.Report(OpeningLine);
            }

            if (CastTarget.CurrentHP > 0 && !ChecksTarget)
            {
                Fight.Spells.InflictAutomaticPersistentDamage(SpellUser, CastTarget, SpellCastContext.ListDamage);
            }

            GiveConditions(SpellCastContext, CastTarget);
        }

        // Without a roll, only the conditions given always apply, such as a lasso kept tight each time it is Sustained.
        private void GiveConditions(LifeSimSpellCastContext SpellCastContext, PlayerCharacter CastTarget)
        {
            foreach (RollCondition GivenCondition in SpellCastContext.ListCondition)
            {
                bool IsReached = CastTarget.CurrentHP > 0 || (SpellCastContext.Outcome.Stabilizes && !CastTarget.Combat.Dead);
                if (GivenCondition.When == "Always" && GivenCondition.Clock != "Persistent" && IsReached)
                {
                    CastTarget.Combat.TakeCondition(GivenCondition, SpellUser);
                }
            }
        }

        // A later save of a creature the spell already reached takes the place of its result: it loses the conditions of the spell and gets those of the new result. The spell ends
        // for it when nothing lasts on it at that result.
        public void ReplaceSaveResult(Skirmish Fight, ActiveSpell LastingSpell, PlayerCharacter Creature, StrikeDegree NewDegree)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = Prepare(LastingSpell.CastRank, CastSpell.MaxActions, Creature);
            string LastingWhen = SpellCastContext.Outcome.LastingEffectWhen;
            bool StillLasts = FightRoll.ConditionMatches(LastingWhen, NewDegree);
            if (LastingWhen.Length == 0)
            {
                StillLasts = NewDegree < StrikeDegree.Success;
            }

            LastingSpell.RememberSaveDegree(Creature, NewDegree);
            Creature.Combat.EndConditionsFrom(LastingSpell);
            if (!StillLasts && LastingSpell.ListAffected.Contains(Creature))
            {
                SpellUser.ActiveSpells.EndForCreature(LastingSpell, Creature);
            }

            SpellCastContext.Outcome.SourceSpell = LastingSpell;
            GiveCheckedConditions(SpellCastContext, GetEffectTraits(SpellCastContext), Creature, NewDegree);
            SpellCasts.EndNestedCast();
        }

        // The conditions the degree of the user's check gives the creature.
        private void GiveCheckedConditions(LifeSimSpellCastContext SpellCastContext, List<string> ListEffectTrait, PlayerCharacter CheckedCreature, StrikeDegree Degree)
        {
            StrikeRoll OutcomeRoll = new StrikeRoll();
            OutcomeRoll.Who = SpellUser;
            OutcomeRoll.Conditions.AddRange(SpellCastContext.ListCondition);
            OutcomeRoll.ListSpellTraitPath.AddRange(ListEffectTrait);
            OutcomeRoll.TakeSpellOutcome(SpellCastContext.Outcome);
            FightRoll.ApplyConditions(CheckedCreature, OutcomeRoll, Degree, SpellUser);
        }

        // The creatures the cast reaches: those in its area, its targets, or its user for a spell with neither, such as a haste on oneself.
        public List<PlayerCharacter> GetReachedCreatures(Skirmish Fight, List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            List<PlayerCharacter> ListReached = new List<PlayerCharacter>();
            if (HasArea(SpellCastContext.Area) || ((NeedsTarget(SpellCastContext) || CrossesCreatureFirst(SpellCastContext)) && GetAreaAnchor(ListTarget) != null))
            {
                ListReached.AddRange(GetAffectedCreatures(Fight, ListTarget, SpellCastContext));
            }
            else
            {
                ListReached.Add(SpellUser);
            }

            foreach (PlayerCharacter UnchangedCreature in SpellCastContext.LastingSpell.ListUnchangedCreature)
            {
                ListReached.Remove(UnchangedCreature);
            }

            return ListReached;
        }

        // True for a spell that acts on the creature its user passes through first, which takes the place of its target once that move is made.
        private static bool CrossesCreatureFirst(LifeSimSpellCastContext SpellCastContext)
        {
            foreach (GrantedMoveRules CrossingMoveRules in SpellCastContext.ListGrantedMove)
            {
                if (CrossingMoveRules.ComesBeforeEffects && CrossingMoveRules.Crossing == GrantedMoveRules.Crossings.OneEnemy)
                {
                    return true;
                }
            }

            return false;
        }

        // True when the cast gives a condition without a roll, which a spell without a defense applies to the creatures it reaches.
        private static bool GivesConditionAlways(LifeSimSpellCastContext SpellCastContext)
        {
            foreach (RollCondition GivenCondition in SpellCastContext.ListCondition)
            {
                if (GivenCondition.When == "Always")
                {
                    return true;
                }
            }

            return false;
        }

        private void CastWithSave(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListTarget, int Natural, List<EncounterSequence> ListStartedSequence)
        {
            string Save = SpellCastContext.Defense.ToString();
            List<PlayerCharacter> ListCaughtCreature = SpellCastContext.Spread.GetCaughtCreatures(Fight, SpellUser, ListTarget);
            Dictionary<PlayerCharacter, LifeSimSpellCastContext> DicContextByCreature = new Dictionary<PlayerCharacter, LifeSimSpellCastContext>();
            if (HasArea(SpellCastContext.Area))
            {
                SpellDamageArea CastArea = CreateDamageArea(GetAreaAnchor(ListTarget), SpellCastContext);
                SpellCastContext.LastingSpell.CastArea = CastArea;
                List<PlayerCharacter> ListSavingCreature = PrepareReachedCreatures(Fight, SpellCastContext, GetAffectedCreatures(Fight, ListTarget, SpellCastContext), DicContextByCreature,
                    ListStartedSequence);
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastSaveArea(SpellUser, CreateCastLine(), CastSpell.Name, GetEffectTraits(SpellCastContext), Save,
                    SpellCastContext.DifficultyClass, CastArea, ListSavingCreature, SpellCastContext.ListDamage, SpellCastContext.ListCondition,
                    SpellCastContext.Outcome, DicContextByCreature, Natural));
            }
            else if (ListCaughtCreature.Count > 1 || HasSkillsForMoment(LifeSimRequirement.SpellCreatureReachedRequirementName))
            {
                List<PlayerCharacter> ListSavingCreature = PrepareReachedCreatures(Fight, SpellCastContext, ListCaughtCreature, DicContextByCreature, ListStartedSequence);
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastSaveTargets(SpellUser, CreateCastLine(), CastSpell.Name, GetEffectTraits(SpellCastContext), Save,
                    SpellCastContext.DifficultyClass, ListSavingCreature, SpellCastContext.ListDamage, SpellCastContext.ListCondition, SpellCastContext.Outcome, DicContextByCreature, Natural));
            }
            else
            {
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastSaveSpell(SpellUser, SpellCastContext.Target, CreateCastLine(SpellCastContext.Target), CastSpell.Name,
                    GetEffectTraits(SpellCastContext), Save, SpellCastContext.DifficultyClass, SpellCastContext.ListDamage, SpellCastContext.ListCondition, SpellCastContext.Outcome, Natural,
                    true));
            }
        }

        // Runs the Spell Creature Reached moment for each creature the cast reaches, as a march that quickens the undead and frightens the living: what it gives a
        // creature without a defense applies at once, and what it adds to the save of another is kept with it. Returns the creatures that save.
        private List<PlayerCharacter> PrepareReachedCreatures(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReached,
            Dictionary<PlayerCharacter, LifeSimSpellCastContext> DicContextByCreature, List<EncounterSequence> ListStartedSequence)
        {
            if (!HasSkillsForMoment(LifeSimRequirement.SpellCreatureReachedRequirementName))
            {
                return ListReached;
            }

            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            List<PlayerCharacter> ListSavingCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter ReachedCreature in ListReached)
            {
                SpellCasts.BeginNestedCast();
                LifeSimSpellCastContext CreatureContext = PrepareMoment(SpellCastContext.LastingSpell, ReachedCreature, LifeSimRequirement.SpellCreatureReachedRequirementName);
                if (CreatureContext.Defense == Spell.Defenses.None)
                {
                    CastWithoutDefense(Fight, CreatureContext, ReachedCreature, CreateCastLine(ReachedCreature), RollHealing(CreatureContext.ListHealing), ListStartedSequence);
                    GiveTemporaryHitPoints(Fight, CreatureContext, ReachedCreature);
                    CreatureContext.Outcome.GiveLastingEffect(ReachedCreature, StrikeDegree.Success, Fight);
                    CreatureContext.Outcome.GiveTimedOutcome(ReachedCreature, StrikeDegree.Success, Fight);
                    CreatureContext.Outcome.GiveTimedResistance(ReachedCreature, Fight);
                    CreatureContext.Outcome.GroundCreature(ReachedCreature, StrikeDegree.Success);
                    CreatureContext.Outcome.GiveRest(ReachedCreature, Fight);
                    CreatureContext.Outcome.CareFor(SpellUser, ReachedCreature);
                    CreatureContext.Outcome.HelpRecover(ReachedCreature, StrikeDegree.Success, Fight);
                    CreatureContext.Outcome.IncreaseConditions(SpellUser, ReachedCreature, StrikeDegree.Success, Fight);
                }
                else
                {
                    ListSavingCreature.Add(ReachedCreature);
                    DicContextByCreature.Add(ReachedCreature, CreatureContext);
                }

                SpellCasts.EndNestedCast();
            }

            return ListSavingCreature;
        }

        private static SpellHealingRoll RollHealing(List<DamageExpression> ListHealing)
        {
            SpellHealingRoll Healing = new SpellHealingRoll();
            foreach (DamageExpression ActiveHealing in ListHealing)
            {
                Healing.Flat += ActiveHealing.Bonus;
                for (int D = 0; D < ActiveHealing.Count; D++)
                {
                    Healing.DiceTotal += RandomHelper.Next(ActiveHealing.Faces) + 1;
                }
            }

            return Healing;
        }

        // The average damage the spell deals to one creature that does not defend against it.
        public static int GetAverageDamage(LifeSimSpellCastContext SpellCastContext)
        {
            int AverageDamage = 0;
            foreach (DamagePacket ActivePacket in SpellCastContext.ListDamage)
            {
                AverageDamage += ActivePacket.Count * (ActivePacket.Faces + 1) / 2 + ActivePacket.Flat;
            }

            return AverageDamage;
        }

        public static int GetAverageHealing(LifeSimSpellCastContext SpellCastContext)
        {
            int AverageHealing = 0;
            foreach (DamageExpression ActiveHealing in SpellCastContext.ListHealing)
            {
                AverageHealing += ActiveHealing.Count * (ActiveHealing.Faces + 1) / 2 + ActiveHealing.Bonus;
            }

            return AverageHealing;
        }

        public bool HasSkillsForMoment(string MomentRequirementName)
        {
            foreach (BaseAutomaticSkill SpellSkill in CastSpell.ListActiveSkill)
            {
                if (LifeSimRequirement.HasRequirement(SpellSkill, MomentRequirementName))
                {
                    return true;
                }
            }

            return false;
        }

        // True when the spell, or for an action the traits and feats of its user, act at a moment of what lasts, as the start of a turn.
        private bool HasLastingSkillsForMoment(string MomentRequirementName)
        {
            if (HasSkillsForMoment(MomentRequirementName))
            {
                return true;
            }

            if (!CastSpell.IsAction())
            {
                return false;
            }

            foreach (BaseAutomaticSkill TraitSkill in SpellUser.GetTraitSkills())
            {
                if (LifeSimRequirement.HasRequirement(TraitSkill, MomentRequirementName))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
