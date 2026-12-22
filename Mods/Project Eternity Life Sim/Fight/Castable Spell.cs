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
        // The point of the ground the area of the spell is aimed at instead of a creature. Null for a spell aimed at a creature.
        public readonly SpellAimPoint AimPoint;
        // The spell of the spell user that grants this one while it lasts, as eating fire grants a breath of smoke: it gives the rank and the source, and nothing is spent.
        // Null for a spell cast otherwise.
        public readonly ActiveSpell GrantingSpell;

        public CastableSpell(PlayerCharacter SpellUser, Spell CastSpell)
            : this(SpellUser, CastSpell, string.Empty, null, 0, false)
        {
        }

        public CastableSpell(PlayerCharacter SpellUser, Spell CastSpell, string Choice, Item SourceItem, int ItemSpellRank, bool SpendsSpellSlotWithItem)
            : this(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, false, Vector3.Zero, false, false, Vector3.Zero, null, null, null, null)
        {
        }

        // A spell another spell of its user grants while it lasts.
        public CastableSpell(PlayerCharacter SpellUser, Spell CastSpell, ActiveSpell GrantingSpell)
            : this(SpellUser, CastSpell, string.Empty, null, 0, false, false, Vector3.Zero, false, false, Vector3.Zero, GrantingSpell, null, null, null)
        {
        }

        private CastableSpell(PlayerCharacter SpellUser, Spell CastSpell, string Choice, Item SourceItem, int ItemSpellRank, bool SpendsSpellSlotWithItem, bool HasDestination, Vector3 Destination,
            bool Amped, bool AtGuessedSpace, Vector3 GuessedSpace, ActiveSpell GrantingSpell, BarrierPlacement Placement, BarrierSectionTarget SectionTarget,
            SpellAimPoint AimPoint)
        {
            this.AimPoint = AimPoint;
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

        public CastableSpell CreateWithChoice(string CastChoice)
        {
            return new CastableSpell(SpellUser, CastSpell, CastChoice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, AimPoint);
        }

        public CastableSpell CreateWithDestination(Vector3 ChosenDestination)
        {
            return new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, true, ChosenDestination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, AimPoint);
        }

        // The same cast with its barrier placed.
        public CastableSpell CreateWithPlacement(BarrierPlacement ChosenPlacement)
        {
            return new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, ChosenPlacement, SectionTarget, AimPoint);
        }

        // The same cast at a section of a spell's barrier instead of a creature.
        public CastableSpell CreateAtSection(BarrierSectionTarget ChosenSection)
        {
            return new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, ChosenSection, AimPoint);
        }

        // The same cast with the spell's amp, which spends 1 Focus Point.
        public CastableSpell CreateAmped()
        {
            return new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, true, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, AimPoint);
        }

        // The same spell attack cast at a space the spell user guesses, in the frame of its chunk.
        public CastableSpell CreateAtGuessedSpace(Vector3 Point)
        {
            return new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, true, Point, GrantingSpell, Placement, SectionTarget, AimPoint);
        }

        // The same spell with its area aimed at a point of the ground, in the frame of its user's chunk, instead of a creature.
        public CastableSpell CreateAimedAt(Vector3 Point)
        {
            return new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, ItemSpellRank, SpendsSpellSlotWithItem, HasDestination, Destination, Amped, AtGuessedSpace, GuessedSpace,
                GrantingSpell, Placement, SectionTarget, new SpellAimPoint(CombatFrame.FrameOf(SpellUser), Point));
        }

        // A spell whose area isn't placed on a creature it targets can be aimed at a point of the ground.
        public bool CanAimAtPoint(int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            return CastSpell.TargetType == Spell.TargetTypes.None && !SpellCastContext.TargetsCorpse && (IsPlacedArea(SpellCastContext.Area) || IsAimedArea(SpellCastContext.Area));
        }

        // Why the area can't be aimed at the point the spell was given: too far, or out of sight. A cone or a line only points toward it. Empty when it can.
        public string GetAimError(int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            if (IsAimedArea(SpellCastContext.Area))
            {
                return string.Empty;
            }

            Vector3 Point = GetAimedPosition(null);
            float RangeUnits = PracticeMath.ToUnits(SpellCastContext.RangeFeet + .5f) + SpellUser.CreatureSize.GetSpaceRadiusUnits();
            if (Vector3.Distance(Point, SpellUser.Position) > RangeUnits)
            {
                return "Choose a point within " + SpellCastContext.RangeFeet + " feet.";
            }

            if (!RangedCover.HasClearSight(SpellUser, Point))
            {
                return "Choose a point you can see.";
            }

            return string.Empty;
        }

        // The area of the spell aimed at its point, to show it before the cast.
        public SpellDamageArea GetAimedArea(int ActionsSpent)
        {
            return CreateDamageArea(null, Prepare(GetCastRank(), ActionsSpent, null));
        }

        // Where the area is aimed, in the frame of the spell user's chunk: the point it was given, or the creature.
        private Vector3 GetAimedPosition(PlayerCharacter Target)
        {
            if (AimPoint != null)
            {
                return CombatFrame.PointForCreature(SpellUser, AimPoint.Position, AimPoint.Frame);
            }

            return CombatFrame.PositionSeenBy(SpellUser, Target);
        }

        // A spell attack at one creature, without an area, can be cast at a guessed space.
        public bool CanCastAtGuessedSpace(int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            return SpellCastContext.Defense == Spell.Defenses.AC && !HasArea(SpellCastContext.Area) && !LimitsToNonHostile() && GetMaxTargets(ActionsSpent) == 1;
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

        // True when the spell does something outside an encounter other than travel: it detects what is around its user, such as magic,
        // or it lights an item its user carries, which needs one to choose.
        public bool CanCastOutsideEncounter()
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), 0, null);
            return SpellCastContext.Detection.IsRequested() || (SpellCastContext.ItemLight.IsRequested() && SpellCastContext.ListCastChoice.Count > 0);
        }

        // Casts the spell outside an encounter: spends its slot or Focus Point, detects what is around its user among the people of its map, and lights the chosen item.
        // Its user's log tells what it found and what it lit.
        public void CastOutsideEncounter()
        {
            int CastRank = GetCastRank();
            LifeSimSpellCastContext SpellCastContext = Prepare(CastRank, 0, null);
            SpendCastResource(CastRank);
            if (SpellCastContext.Detection.IsRequested())
            {
                SpellUser.Logs.AddLog(CastSpell.Name + " " + SpellCastContext.Detection.Detect(SpellUser, SpellUser.SharedMapContex.CurrentMapInfo.People, SpellCastContext.AreaFeet));
            }

            if (SpellCastContext.ItemLight.IsRequested() && Choice.Length > 0)
            {
                SpellUser.Logs.AddLog(CastSpell.Name + " lights " + SpellCastContext.ItemLight.LightItem(SpellUser, Choice, CastRank).Name + ".");
            }
        }

        // Casts the spell outside an encounter to travel to the town: spends its slot or Focus Point, then moves its user and its companions there.
        public void CastTravel(NavMapGameManager Manager, TownRecord DestinationTown)
        {
            SpendCastResource(GetCastRank());
            WorldTravel.TravelTo(Manager, SpellUser, DestinationTown);
        }

        // True when the spell user can cast from the staff with one charge and one of its spell slots: it casts its slot spells spontaneously.
        public bool CanSpendSpellSlotWithItem()
        {
            return SourceItem != null && SourceItem.IsStaff() && CastSpell.SpellType == Spell.SpellTypes.Spell && SpellUser.Combat.HasSlotSpellcastingSource()
                && !SpellUser.Combat.PreparedSlots.PreparesSlotSpells();
        }

        // The options the Spell Cast moment offers for the cast. Empty for a spell without options.
        public List<string> GetCastChoices()
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), 0, null);
            return new List<string>(SpellCastContext.ListCastChoice);
        }

        // How many of its user's turns the spell lasts in an encounter. A spell that lasts longer than the encounter ends with it.
        public int GetDurationRounds()
        {
            switch (CastSpell.Duration)
            {
                case Spell.Durations.Rounds:
                    return CastSpell.DurationValue;

                case Spell.Durations.Minutes:
                    return CastSpell.DurationValue * 10;

                // It lasts through the spell user's next turn and ends with it.
                case Spell.Durations.UntilEndOfNextTurn:
                    return 2;

                case Spell.Durations.UntilStartOfNextTurn:
                    return 1;

                case Spell.Durations.Hours:
                case Spell.Durations.Days:
                case Spell.Durations.UntilDailyPreparations:
                case Spell.Durations.Unlimited:
                case Spell.Durations.Varies:
                    return int.MaxValue;
            }

            return 0;
        }

        // The source the spell user knows the spell from. A spell known from the source of the slot spells, or not known, is cast from the source of the spell slots.
        public string GetSourceName()
        {
            if (SourceItem != null)
            {
                return GetItemSourceName();
            }

            if (GrantingSpell != null)
            {
                return GrantingSpell.SourceCastableSpell.GetSourceName();
            }

            if (SpellUser.Spells.Knows(CastSpell.RelativePath))
            {
                KnownSpell OwnedSpell = SpellUser.Spells.GetKnownSpell(CastSpell.RelativePath);
                if (OwnedSpell.SourceName.Length > 0)
                {
                    return OwnedSpell.SourceName;
                }
            }

            return SpellUser.Combat.SlotSpellcastingSourceName;
        }

        public int GetCastRank()
        {
            return GetCastRank(true);
        }

        // A spell from an item is cast from a source of the spell user whose tradition has the spell: the source of its slot spells first.
        // Empty when the spell is on none of its lists.
        private string GetItemSourceName()
        {
            CharacterCombat Combat = SpellUser.Combat;
            if (Combat.HasSlotSpellcastingSource() && Combat.HasSpellcastingSource(Combat.SlotSpellcastingSourceName)
                && CastSpell.IsInTradition(Combat.GetSpellcastingSource(Combat.SlotSpellcastingSourceName).Tradition))
            {
                return Combat.SlotSpellcastingSourceName;
            }

            foreach (string SourceName in Combat.GetSpellcastingSourceNames())
            {
                if (CastSpell.IsInTradition(Combat.GetSpellcastingSource(SourceName).Tradition))
                {
                    return SourceName;
                }
            }

            return string.Empty;
        }

        // A spell from an item is cast at the rank of the item while the spell user carries it and it can be activated today.
        // An innate spell is cast at its innate rank while it has uses left today. A prepared spell is cast at the highest rank of a slot left where it is prepared.
        // A cantrip and a focus spell are heightened to half the level of the spell user rounded up, and a focus spell needs a Focus Point unless the cast spends none,
        // as a stance entered through another capability. A spell of a repertoire is cast at the highest rank it is known at that has a slot left, and a signature spell
        // or a spell outside a repertoire is heightened to the highest slot left from its rank. 0 means the spell cannot be cast now.
        public int GetCastRank(bool SpendsResource)
        {
            // A granted spell is cast at the rank of the spell that grants it, or the rank that spell gives it, while that spell lasts. One that spends a slot needs
            // a slot of its rank.
            if (GrantingSpell != null)
            {
                if (SpellUser.ActiveSpells.GetGrantingSpell(CastSpell.RelativePath) != GrantingSpell)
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

            if (SpellUser.Spells.Knows(CastSpell.RelativePath))
            {
                KnownSpell OwnedSpell = SpellUser.Spells.GetKnownSpell(CastSpell.RelativePath);
                if (OwnedSpell.ListKnownRank.Count > 0 && !OwnedSpell.IsSignature)
                {
                    return GetHighestKnownRankWithSlot(OwnedSpell);
                }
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
            return SpellUser.Spells.Knows(CastSpell.RelativePath) && SpellUser.Spells.GetKnownSpell(CastSpell.RelativePath).IsInnate;
        }

        // An innate spell is cast at its innate rank until it was cast as many times as it can be today.
        private int GetInnateCastRank(int AutomaticRank)
        {
            KnownSpell InnateSpell = SpellUser.Spells.GetKnownSpell(CastSpell.RelativePath);
            if (InnateSpell.InnateUsesPerDay > 0 && SpellUser.Combat.InnateUses.GetUseCount(CastSpell.RelativePath) >= InnateSpell.InnateUsesPerDay)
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
            string SourceName = GetSourceName();
            if (SourceName.Length == 0 || !SpellUser.Combat.HasSpellcastingSource(SourceName) || SpellUser.BattleForm.PreventsSpellcasting())
            {
                return false;
            }

            int CastRank = GetCastRank(SpendsResource);
            if (Amped && SpendsResource && SpellUser.Combat.Focus.Points <= 0)
            {
                return false;
            }

            // A spell whose shield blocked, as a shield of force, can't be cast again for a while.
            return CastRank > 0 && MeetsCastRequirements(CastRank) && !IsSpellUserImmune(CastRank) && !IsSpentThisRound(CastRank)
                && !SpellUser.Combat.HasTemporaryImmunity(ShieldBlock.GetRecastKey(CastSpell));
        }

        // A spell whose temporary immunity includes its user, as a transposition after which both creatures are immune, can't be cast again by a user immune to it.
        private bool IsSpellUserImmune(int CastRank)
        {
            return Prepare(CastRank, 0, null).Outcome.ImmunityIncludesSpellUser && SpellUser.Combat.HasTemporaryImmunity(SpellOutcomeRules.GetImmunityKey(CastSpell));
        }

        // A spell cast at most once each round, as the action another spell gives its user, was already cast this round.
        private bool IsSpentThisRound(int CastRank)
        {
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            return Encounter != null && SpellUser.Combat.HasSpentOncePerRound(CastSpell.RelativePath, Encounter.Fight.Round) && Prepare(CastRank, 0, null).CastsOncePerRound;
        }

        // A spell with skills for the Spell Cast Check moment, such as one that requires a stance, is cast only once one of them allows it.
        private bool MeetsCastRequirements(int CastRank)
        {
            LifeSimSpellCastContext SpellCastContext = StartContext(CastRank, 0, null, new ActiveSpell(this, CastRank, GetDurationRounds()));
            bool HasCastCheck = false;
            foreach (BaseAutomaticSkill SpellSkill in CastSpell.ListActiveSkill)
            {
                if (HasSkillForMoment(SpellSkill, LifeSimRequirement.SpellCastCheckRequirementName))
                {
                    HasCastCheck = true;
                    SpellSkill.AddSkillEffectsToTarget(LifeSimRequirement.SpellCastCheckRequirementName);
                }
            }

            return !HasCastCheck || SpellCastContext.CastAllowed;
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

        // Starts the cast and runs the Spell Cast moment of the spell's skills, which add its damage, conditions and healing to the context.
        public LifeSimSpellCastContext Prepare(int CastRank, int ActionsSpent, PlayerCharacter Target)
        {
            return Prepare(CastRank, ActionsSpent, Target, null);
        }

        // Trigger: what triggered a reaction spell, which the Spell Cast moment reads, as the weapon of the attack a penalty is limited to. Null for a cast with actions,
        // and for the checks made before the trigger is known.
        public LifeSimSpellCastContext Prepare(int CastRank, int ActionsSpent, PlayerCharacter Target, ReactionTrigger Trigger)
        {
            LifeSimSpellCastContext SpellCastContext = StartContext(CastRank, ActionsSpent, Target, new ActiveSpell(this, CastRank, GetDurationRounds()));
            SpellCastContext.Trigger = Trigger;
            foreach (BaseAutomaticSkill SpellSkill in CastSpell.ListActiveSkill)
            {
                SpellSkill.AddSkillEffectsToTarget(LifeSimRequirement.SpellCastRequirementName);
            }

            MarkNonlethalDamage(SpellCastContext);
            return SpellCastContext;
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

        // Starts the context of the spell's skills. Their effects add what lasts to the active spell.
        private LifeSimSpellCastContext StartContext(int CastRank, int ActionsSpent, PlayerCharacter Target, ActiveSpell LastingSpell)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            Params.BattleContext.Self = SpellUser;
            Params.BattleContext.Opponent = Target;
            Params.BattleContext.Roll = null;

            string SourceName = GetSourceName();
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.CastSpell = CastSpell;
            SpellCastContext.CastRank = CastRank;
            SpellCastContext.HeightenSteps = CastSpell.GetHeightenSteps(CastRank);
            SpellCastContext.ActionsSpent = ActionsSpent;
            SpellCastContext.SourceName = SourceName;
            SpellCastContext.DifficultyClass = 0;
            SpellCastContext.AttackBonus = 0;
            SpellCastContext.Defense = CastSpell.Defense;
            if (SpellUser.Combat.HasSpellcastingSource(SourceName))
            {
                SpellCastContext.DifficultyClass = SpellUser.Combat.SpellDifficultyClass(SourceName);
                SpellCastContext.AttackBonus = SpellUser.Combat.SpellAttackModifier(SourceName);
            }

            SpellCastContext.Target = Target;
            SpellCastContext.Trigger = null;
            SpellCastContext.GrantingSpell = GrantingSpell;
            SpellCastContext.CastingSpellContext = null;
            SpellCastContext.RangeFeet = GetSpellRangeFeet();
            SpellCastContext.Area = CastSpell.Area;
            SpellCastContext.AreaFeet = CastSpell.AreaFeet;
            SpellCastContext.MaxTargets = 1;
            SpellCastContext.AreaCubes = 1;
            SpellCastContext.CastAllowed = false;
            SpellCastContext.TargetAllowed = false;
            SpellCastContext.ListDamage.Clear();
            SpellCastContext.ListCondition.Clear();
            SpellCastContext.ListHealing.Clear();
            SpellCastContext.TemporaryHitPoints = 0;
            SpellCastContext.StrikeStatusBonus = 0;
            SpellCastContext.StrikeDiceCount = 0;
            SpellCastContext.StrikeDiceFaces = 0;
            SpellCastContext.ListStrikeDamageType.Clear();
            SpellCastContext.ListActionTraitPath.Clear();
            SpellCastContext.ListEffectTraitPath.Clear();
            SpellCastContext.CastsOncePerRound = false;
            SpellCastContext.Choice = Choice;
            SpellCastContext.SustainChoice = LastingSpell.LastChoice;
            SpellCastContext.ListCastChoice.Clear();
            SpellCastContext.TargetsCorpse = false;
            SpellCastContext.Amped = Amped;
            SpellCastContext.PsiCantrip = IsPsiCantrip();
            SpellCastContext.HasAmp = false;
            SpellCastContext.LastingSpell = LastingSpell;
            SpellCastContext.Counteract.Clear();
            SpellCastContext.Teleport.Clear();
            SpellCastContext.Barrier.Clear();
            SpellCastContext.CanTargetBarrierSection = false;
            SpellCastContext.SectionLook = string.Empty;
            SpellCastContext.SectionHardnessReduction = 0;
            SpellCastContext.Shield.Clear();
            SpellCastContext.Travel.Clear();
            SpellCastContext.Summon.Clear();
            SpellCastContext.Detection.Clear();
            SpellCastContext.HealingHarm.Clear();
            SpellCastContext.HostileTargetAllowed = false;
            SpellCastContext.DealsNonlethalDamage = false;
            SpellCastContext.ItemLight.Clear();
            SpellCastContext.Outcome.Clear();
            SpellCastContext.Outcome.CastRank = CastRank;
            SpellCastContext.Outcome.SourceSpell = LastingSpell;
            LastingSpell.DifficultyClass = SpellCastContext.DifficultyClass;
            return SpellCastContext;
        }

        private int GetSpellRangeFeet()
        {
            if (CastSpell.Range == Spell.Ranges.Touch)
            {
                return 5;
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
            return !AtGuessedSpace && SectionTarget == null && AimPoint == null && NeedsTarget(Prepare(GetCastRank(), ActionsSpent, null));
        }

        // An emanation takes every creature around the spell user, as the three-action version of a spell that otherwise targets one creature. An area placed with
        // the barrier the spell raises around a point, as the burst of a stalagmite, takes no target either.
        private bool NeedsTarget(LifeSimSpellCastContext SpellCastContext)
        {
            if (SpellCastContext.Area == Spell.Areas.Emanation || (SpellCastContext.Barrier.IsPlacedByUser() && SpellBarrierForm.IsAroundPoint(SpellCastContext.Barrier.Shape)))
            {
                return false;
            }

            // An option that gives up the spell's area for one creature, as the assault of a poltergeist, is cast at that creature.
            if (HasArea(CastSpell.Area) && !HasArea(SpellCastContext.Area) && SpellCastContext.Defense != Spell.Defenses.None)
            {
                return true;
            }

            return CastSpell.TargetType != Spell.TargetTypes.None || IsPlacedArea(SpellCastContext.Area) || IsAimedArea(SpellCastContext.Area);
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

        private static bool HasArea(Spell.Areas CastArea)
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

        // How many creatures the spell targets when cast with the actions: 1, or more for a spell without an area whose Spell Cast moment says so.
        public int GetMaxTargets(int ActionsSpent)
        {
            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, null);
            if (HasArea(SpellCastContext.Area) || !NeedsTarget(SpellCastContext))
            {
                return 1;
            }

            return System.Math.Max(1, SpellCastContext.MaxTargets);
        }

        // A spell for 1 creature can target any creature, its user and its allies included, as invisibility or haste; one for willing creatures or allies can too.
        public bool CanTargetNonHostile()
        {
            return CastSpell.TargetType == Spell.TargetTypes.Creature || LimitsToNonHostile();
        }

        // Any creature includes the spell user, and so do willing creatures. An ally is another creature.
        public bool CanTargetSelf()
        {
            return CastSpell.TargetType == Spell.TargetTypes.Creature || CastSpell.TargetType == Spell.TargetTypes.Willing;
        }

        // A spell for willing creatures or allies, which reaches a hostile one only when its target check says so.
        private bool LimitsToNonHostile()
        {
            return CastSpell.TargetType == Spell.TargetTypes.Willing || CastSpell.TargetType == Spell.TargetTypes.Ally;
        }

        public bool CanTarget(Skirmish Fight, PlayerCharacter Target, int ActionsSpent)
        {
            if (CastSpell.TargetType == Spell.TargetTypes.Ally && Target == SpellUser || !EncounterAwareness.CanTarget(Fight, SpellUser, Target))
            {
                return false;
            }

            LifeSimSpellCastContext SpellCastContext = Prepare(GetCastRank(), ActionsSpent, Target);
            if (SpellCastContext.TargetsCorpse && (!Target.Combat.Dead || Target.CreatureSize.GetSize() > SpellCastContext.LargestCorpseSize))
            {
                return false;
            }

            int RangeFeet = SpellCastContext.RangeFeet;
            if (IsAimedArea(SpellCastContext.Area))
            {
                RangeFeet = SpellCastContext.AreaFeet;
            }

            if (!OverworldEncounter.IsWithinRange(SpellUser, Target, RangeFeet))
            {
                return false;
            }

            // A spell needs a line of effect to its target, or to the point its area is centered on: nothing solid and no barrier that stops effects in between.
            if (Target != SpellUser && !Fight.HasLineOfEffect(SpellUser, Target))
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

            return HasArea(SpellCastContext.Area) || CanChoose(Fight, Target);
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

        // A spell with skills for the Spell Target Check moment affects a creature only once one of them allows it, such as one for living creatures or enemies only.
        // Runs after Prepare: the creature is the opponent while it is checked, then the target is again.
        public bool CanAffect(Skirmish Fight, PlayerCharacter Creature)
        {
            // A creature temporarily immune to the spell, whoever cast it, is not affected.
            if (Creature.Combat.HasTemporaryImmunity(SpellOutcomeRules.GetImmunityKey(CastSpell)))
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
                if (HasSkillForMoment(SpellSkill, LifeSimRequirement.SpellTargetCheckRequirementName))
                {
                    HasTargetCheck = true;
                    SpellSkill.AddSkillEffectsToTarget(LifeSimRequirement.SpellTargetCheckRequirementName);
                }
            }

            Params.BattleContext.Opponent = CastTarget;
            Params.BattleContext.Self = ContextSelf;
            return !HasTargetCheck || Params.SpellCastContext.TargetAllowed;
        }

        // The space the spell affects when it is aimed at the target. The target is null for an emanation.
        // The area of the cast the context prepared, placed on the target or pointed toward it, in the frame of the spell user's chunk.
        public SpellDamageArea CreateDamageArea(PlayerCharacter Target, LifeSimSpellCastContext SpellCastContext)
        {
            float AreaSize = PracticeMath.ToUnits(SpellCastContext.AreaFeet);
            MapInfo Frame = CombatFrame.FrameOf(SpellUser);
            // An area placed with the barrier the spell raises around a point, as the burst of a stalagmite, is centered on that point.
            if (Target == null && Placement != null && SpellBarrierForm.IsAroundPoint(Placement.Shape) && IsPlacedArea(SpellCastContext.Area))
            {
                return new SpellDamageArea(Placement.Frame, Placement.ListPoint[0], AreaSize);
            }

            switch (SpellCastContext.Area)
            {
                case Spell.Areas.Cone:
                    return new SpellDamageArea(Frame, SpellDamageArea.Shapes.Cone, SpellUser.Position, GetAimedPosition(Target) - SpellUser.Position, AreaSize, 0f);

                case Spell.Areas.Line:
                    SpellDamageArea LineArea = new SpellDamageArea(Frame, SpellDamageArea.Shapes.Line, SpellUser.Position, GetAimedPosition(Target) - SpellUser.Position, AreaSize,
                        PracticeMath.ToUnits(5));
                    if (CastSpell.AreaIncludesSpellUser)
                    {
                        return LineArea.CreateFromBeneath(SpellUser.CreatureSize.GetSpaceRadiusUnits());
                    }

                    return LineArea;

                case Spell.Areas.Cube:
                case Spell.Areas.Square:
                    if (SpellCastContext.AreaCubes > 1)
                    {
                        return CreateCubeRow(Frame, GetAimedPosition(Target), AreaSize, SpellCastContext.AreaCubes);
                    }

                    return new SpellDamageArea(Frame, SpellDamageArea.Shapes.Cube, GetAimedPosition(Target), Vector3.UnitX, AreaSize / 2f, 0f);

                case Spell.Areas.Burst:
                case Spell.Areas.Cylinder:
                    return new SpellDamageArea(Frame, GetAimedPosition(Target), AreaSize);
            }

            return new SpellDamageArea(Frame, SpellUser.Position, OverworldEncounter.GetEmanationUnits(SpellUser, SpellCastContext.AreaFeet));
        }

        // Cubes side by side in a row that starts with the one around the position and goes on away from the spell user.
        private SpellDamageArea CreateCubeRow(MapInfo Frame, Vector3 Position, float SideUnits, int CubeCount)
        {
            Vector3 Away = Position - SpellUser.Position;
            Away.Z = 0f;
            if (Away.LengthSquared() < .0001f)
            {
                Away = Vector3.UnitX;
            }

            Away = Vector3.Normalize(Away);
            return new SpellDamageArea(Frame, SpellDamageArea.Shapes.Line, Position - Away * (SideUnits * .5f), Away, SideUnits * CubeCount, SideUnits * .5f);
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
        // at the spell user needs a line of effect from it, and leaves it out unless the spell affects it.
        public List<PlayerCharacter> GetAffectedCreatures(Skirmish Fight, List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            List<PlayerCharacter> ListAffected = new List<PlayerCharacter>();
            if (!HasArea(SpellCastContext.Area))
            {
                ListAffected.AddRange(ListTarget);
                return ListAffected;
            }

            SpellDamageArea DamageArea = CreateDamageArea(GetAreaAnchor(ListTarget), SpellCastContext);
            bool StartsAtSpellUser = !IsPlacedArea(SpellCastContext.Area);
            foreach (PlayerCharacter AreaCombatant in Fight.Bodies)
            {
                if (AreaCombatant.CurrentHP <= 0 || !DamageArea.Contains(AreaCombatant))
                {
                    continue;
                }

                if (StartsAtSpellUser && AreaCombatant == SpellUser)
                {
                    if (!CastSpell.AreaIncludesSpellUser)
                    {
                        continue;
                    }
                }
                else if (StartsAtSpellUser && Fight.GetRangedCover(SpellUser, AreaCombatant).Blocked)
                {
                    continue;
                }

                if (CanAffect(Fight, AreaCombatant))
                {
                    ListAffected.Add(AreaCombatant);
                }
            }

            return ListAffected;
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

        // The checks of the cast and its cost come first; the cast then goes on as a sequence (EncounterSpellCast): the creatures of the fight react to it, then it
        // takes effect (ApplyCast). Null when the spell isn't cast, as after a failed flat check or a disrupted cast. The cast has a spell context of its own.
        public EncounterSpellCast Cast(Skirmish Fight, List<PlayerCharacter> ListTarget, int ActionsSpent, int Natural, ReactionTrigger Trigger)
        {
            // A spell cast at a guessed space with no creature in it has no target.
            PlayerCharacter Target = null;
            if (ListTarget.Count > 0)
            {
                Target = ListTarget[0];
            }

            int CastRank = GetCastRank();
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            Params.SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = Prepare(CastRank, ActionsSpent, Target, Trigger);
            // The traits only this version has ask their flat checks, as the spell's own traits did before its actions were spent.
            if (FightRoll.FailsTraitFlatCheck(Fight, SpellUser, SpellCastContext.ListActionTraitPath))
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" casts ").AddAction(CastSpell.Name).AddText(": ").AddCondition("flat check failed").AddText("."));
                Fight.LastDegree = null;
                Fight.LastDamage = 0;
                Params.SpellCasts.EndNestedCast();
                return null;
            }

            if (SourceItem != null && !SourceItem.IsStaff())
            {
                ReportItemUse(Fight, SpellUser.Inventory.UseItem(SourceItem, RandomHelper.Next(20) + 1));
            }
            else
            {
                SpendCastResource(CastRank);
            }

            if (Amped)
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" amps ").AddAction(CastSpell.Name).AddText("."));
            }

            if (FightRoll.FailsCastCheck(Fight, SpellUser))
            {
                Fight.LastDegree = null;
                Fight.LastDamage = 0;
                Fight.LastResult = "The spell is disrupted.";
                Params.SpellCasts.EndNestedCast();
                return null;
            }

            bool CastHasArea = HasArea(SpellCastContext.Area);
            List<PlayerCharacter> ListSpellTarget = new List<PlayerCharacter>();
            if (!CastHasArea && NeedsTarget(SpellCastContext))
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
            EncounterSpellCast SpellCast = new EncounterSpellCast(Fight, this, ListTarget, ActionsSpent, Natural, Trigger, SpellCastContext);
            Params.SpellCasts.EndNestedCast();
            Fight.StartSequence(SpellCast, SpellUser);
            return SpellCast;
        }

        // The tradition of the source the spell is cast from, as Arcane. Empty for a source without one.
        private string GetTradition()
        {
            string SourceName = GetSourceName();
            if (!SpellUser.Combat.HasSpellcastingSource(SourceName))
            {
                return "";
            }

            return SpellUser.Combat.GetSpellcastingSource(SourceName).Tradition;
        }

        // The cast once the reactions to it are over, in its own context: a counteracted spell does nothing; a spell whose rank a reaction lowered, or that a reaction
        // turned back on its user, is prepared again for it. Its user's lasting spells then act on it, and it takes effect. The sequences it starts, as the saves against it,
        // join the list.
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

            if (CastingSpell.TurnedBackFrom != null)
            {
                ListTarget[ListTarget.IndexOf(CastingSpell.TurnedBackFrom)] = SpellUser;
            }

            PlayerCharacter Target = null;
            if (ListTarget.Count > 0)
            {
                Target = ListTarget[0];
            }

            if (CastingSpell.CastRank != SpellCastContext.CastRank || CastingSpell.TurnedBackFrom != null)
            {
                SpellCastContext = Prepare(CastingSpell.CastRank, ActionsSpent, Target, Trigger);
                SpellCastContext.Outcome.CastingSpell = CastingSpell;
            }

            int CastRank = CastingSpell.CastRank;
            // The spells its user cast before act on this one, as a wheel of thermal energy that adds cold damage to a fire spell.
            SpellUser.ActiveSpells.PlayUserCastMoments(Fight, SpellCastContext);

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

            StartLastingSpell(Fight, ListTarget, SpellCastContext);
            if (SpellCastContext.LastingSpell.EndsEarlierCast)
            {
                SpellUser.ActiveSpells.EndEarlierCast(SpellCastContext.LastingSpell);
            }

            // Ground evened out by the spell ends the difficult terrain of the spells it counteracts there.
            TerrainLeveling.CounteractTerrain(Fight, SpellCastContext.LastingSpell, CastRank, SpellCastContext.AttackBonus, Natural);
            if (SpellCastContext.Defense == Spell.Defenses.None)
            {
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

                if (SpellCastContext.Counteract.IsRequested())
                {
                    // A spell on oneself, as one that empties its user of emotions, counteracts what affects its user.
                    PlayerCharacter CounteractedCreature = SpellCastContext.Target;
                    if (CounteractedCreature == null)
                    {
                        CounteractedCreature = SpellUser;
                    }

                    Fight.Spells.CastCounteract(SpellUser, CounteractedCreature, CreateCastLine(CounteractedCreature), CastRank + SpellCastContext.Counteract.RankOffset, SpellCastContext.AttackBonus,
                        SpellCastContext.Counteract, Natural);
                }

                // Without a roll, the creatures the spell reaches get its temporary immunity as it is cast, as a reroll its user can't use again for 10 minutes,
                // what it does to their move, as a wind that carries an ally farther or a familiar that flies to ride on it, and what it does against the damage
                // that triggered it, as a resistance against a fireball, or for a turn. It moves them, as a teleport toward its user, and Disarms them.
                SpellOutcomeRules Outcome = SpellCastContext.Outcome;
                ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
                foreach (PlayerCharacter ReachedCreature in GetReachedCreatures(Fight, ListTarget, SpellCastContext))
                {
                    Outcome.GrantImmunity(SpellUser, ReachedCreature, StrikeDegree.Success);
                    Outcome.PropelMovement(SpellUser, ReachedCreature);
                    Outcome.ShelterWithCompanion(SpellUser, ReachedCreature, LastingSpell);
                    Outcome.ProtectFromTriggeringDamage(SpellUser, ReachedCreature, LastingSpell);
                    Outcome.GiveTimedResistance(ReachedCreature, Fight);
                    Outcome.MoveCreature(SpellUser, ReachedCreature, new StrikeRoll(), StrikeDegree.Success);
                    Outcome.Stabilize(ReachedCreature, Fight);
                    Outcome.GiveLastingEffect(ReachedCreature, StrikeDegree.Success, Fight);
                    if (Outcome.DisarmsIntoSpell && SpellCastContext.Trigger != null && SpellCastContext.Trigger.StrikeWeapon != null
                        && ReachedCreature.Combat.IsHoldingWeapon(SpellCastContext.Trigger.StrikeWeapon))
                    {
                        Fight.Spells.DisarmIntoSpell(SpellUser, ReachedCreature, SpellCastContext.Trigger.StrikeWeapon, SpellCastContext.AttackBonus, LastingSpell);
                    }
                }

                Outcome.DrawStoredWeapon(SpellUser, GrantingSpell, Fight);

                ReactToTrigger(Fight, SpellCastContext);
            }
            else if (SpellCastContext.ListDamage.Count == 0 && SpellCastContext.ListCondition.Count == 0 && !SpellCastContext.Outcome.ActsOnResult()
                && !HasSkillsForMoment(LifeSimRequirement.SpellCreatureReachedRequirementName))
            {
                // A spell whose zone does everything, such as a storm that hurts the creatures starting their turn in it, has nothing to roll as it is cast.
                Fight.LastDegree = null;
                Fight.LastDamage = 0;
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" cast ").AddAction(CastSpell.Name).AddText("."));
            }
            else if (SpellCastContext.Defense == Spell.Defenses.AC)
            {
                int StrikesBefore = SpellUser.Combat.StrikesThisTurn;
                int AttackNatural = Natural;
                foreach (PlayerCharacter AttackTarget in ListTarget)
                {
                    AddStartedSequence(ListStartedSequence, Fight.Spells.CastSpellAttack(SpellUser, AttackTarget, SpellCastContext.AttackBonus, SpellCastContext.RangeFeet,
                        SpellCastContext.ListDamage, SpellCastContext.ListCondition, SpellCastContext.Outcome, AttackNatural, StrikesBefore, AtGuessedSpace, CastSpell.Name,
                        CastSpell.ListTraitsRelativePath, null));
                    AttackNatural = RandomHelper.Next(20) + 1;
                }
            }
            else
            {
                CastWithSave(Fight, SpellCastContext, ListTarget, Natural, ListStartedSequence);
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
                Fight.Spells.CastTeleport(SpellUser, SpellCastContext.Target, SpellCastContext.Teleport, HasDestination, Destination, GetTeleportRangeFeet(SpellCastContext.Teleport));
            }

            if (SpellCastContext.ItemLight.IsRequested() && Choice.Length > 0)
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" lights ").AddAction(SpellCastContext.ItemLight.LightItem(SpellUser, Choice, CastRank).Name).AddText("."));
            }

            if (SpellCastContext.Detection.IsRequested())
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" casts ").AddAction(CastSpell.Name).AddText(" and " + SpellCastContext.Detection.Detect(SpellUser, Fight.Bodies, SpellCastContext.AreaFeet)));
            }

            // The chosen creature appears and uses its 2 actions at once.
            if (SpellCastContext.Summon.IsRequested() && Choice.Length > 0 && SpellUser.Combat.CombatEncounter != null)
            {
                SpellUser.Combat.CombatEncounter.SummonCreature(SpellUser, new BestiaryEntry(Choice), SpellCastContext.LastingSpell, GetSpellRangeFeet());
            }

            // A granted spell that ends the spell granting it once used ends it now, as a breath of smoke ends eating fire.
            if (GrantingSpell != null && GrantingSpell.EndsWhenGrantedSpellCast)
            {
                SpellUser.ActiveSpells.EndSpell(GrantingSpell);
            }
        }

        // The barrier the context prepared rises where it is placed, for its rounds when it has some (SpellBarrierForm.DurationRounds).
        private static void RaiseBarrier(LifeSimSpellCastContext SpellCastContext, BarrierPlacement RaisedPlacement)
        {
            SpellBarrier RaisedBarrier = new SpellBarrier(SpellCastContext.LastingSpell, SpellCastContext.Barrier.Copy(), RaisedPlacement, SpellCastContext.HeightenSteps);
            RaisedBarrier.RoundsLeft = SpellCastContext.Barrier.DurationRounds;
            SpellCastContext.LastingSpell.ListBarrier.Add(RaisedBarrier);
        }

        // A sequence a cast started joins the ones it waits for. A cast that started none, as after a failed flat check, adds nothing.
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

            if (LastingSpell.GrantedSpellPath.Length > 0)
            {
                SpellUser.ActiveSpells.EndEarlierCast(LastingSpell);
                if (SpellCastContext.Outcome.UsesGrantedSpellAtOnce)
                {
                    CastableSpell GrantedSpell = new CastableSpell(SpellUser, new Spell(LastingSpell.GrantedSpellPath), LastingSpell);
                    LifeSimCharacterParams.GlobalParams.DamageContext.Reactions.ListFollowUpSequence.Add(new EncounterGrantedSpellAtOnce(Fight, GrantedSpell));
                }
            }
        }

        // Casts a spell that has nothing to roll, such as a stance: spends its actions and, when the cast spends it, its slot or Focus Point. False when the spell is disrupted.
        public bool CastWithoutRoll(Skirmish Fight, int ActionCost, bool SpendsResource)
        {
            int CastRank = GetCastRank(SpendsResource);
            Prepare(CastRank, ActionCost, null);
            SpellUser.Combat.SpendSpellActions(ActionCost, CastSpell.ListTraitsRelativePath, true);
            if (SpendsResource)
            {
                SpendCastResource(CastRank);
            }

            return !FightRoll.FailsCastCheck(Fight, SpellUser);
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
        public EncounterSpellCast CastAsReaction(Skirmish Fight, string MomentRequirementName, ReactionTrigger Trigger, PlayerCharacter CastTarget)
        {
            List<PlayerCharacter> ListCastTarget = new List<PlayerCharacter>();
            ListCastTarget.Add(CastTarget);
            return CastAsReaction(Fight, MomentRequirementName, Trigger, ListCastTarget);
        }

        // A reaction spell cast at several creatures, the first one first, as a barrier around the creatures an area would harm.
        public EncounterSpellCast CastAsReaction(Skirmish Fight, string MomentRequirementName, ReactionTrigger Trigger, List<PlayerCharacter> ListCastTarget)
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
            Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" casts ").AddAction(CastSpell.Name).AddText(" as a reaction."));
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
            bool TargetsSelf = CanTargetSelf();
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

        // Keeps what the Spell Cast moment gave the spell for its duration, such as a flight or a bonus, on the creatures it affects:
        // those it can affect in a zone that affects the creatures inside, its target, the creatures in its area, or its user for a spell with none of them.
        // A spell whose skills act when it is Sustained lasts for them.
        private void StartLastingSpell(Skirmish Fight, List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            LastingSpell.RepeatsOnSustain = HasSkillsForMoment(LifeSimRequirement.SpellSustainRequirementName);
            LastingSpell.RangeFeet = SpellCastContext.RangeFeet;
            LastingSpell.ActsOnUserTurnEnd = HasSkillsForMoment(LifeSimRequirement.SpellUserTurnEndRequirementName);
            LastingSpell.ActsOnTurns = HasSkillsForMoment(LifeSimRequirement.SpellTargetTurnStartRequirementName) || HasSkillsForMoment(LifeSimRequirement.SpellTargetTurnEndRequirementName);
            LastingSpell.EndsAtTurnEnd = CastSpell.Duration == Spell.Durations.UntilEndOfNextTurn;
            LastingSpell.ActsOnEnd = HasSkillsForMoment(LifeSimRequirement.SpellEndRequirementName);
            LastingSpell.ActsOnDamageDealtByTarget = HasSkillsForMoment(LifeSimRequirement.SpellTargetDealtDamageRequirementName);
            LastingSpell.ActsOnDamageDealtByUser = HasSkillsForMoment(LifeSimRequirement.SpellUserDealtDamageRequirementName);
            LastingSpell.ActsOnUserCast = HasSkillsForMoment(LifeSimRequirement.SpellUserCastsSpellRequirementName);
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
            if (LastingSpell.RoundsLeft <= 0 || !LastingSpell.HasLastingEffects())
            {
                return;
            }

            bool AffectsCreaturesInZone = false;
            foreach (SpellZone CreatedZone in LastingSpell.ListZone)
            {
                CreatedZone.AddCreaturesInside(Fight);
                if (CreatedZone.AffectsCreaturesInside)
                {
                    AffectsCreaturesInZone = true;
                    if (!LastingSpell.GivesEffectOnResult)
                    {
                        AddAffectedCreaturesInside(Fight, CreatedZone);
                    }
                }
            }

            if (!AffectsCreaturesInZone && !LastingSpell.GivesEffectOnResult)
            {
                LastingSpell.ListAffected.AddRange(GetReachedCreatures(Fight, ListTarget, SpellCastContext));
            }

            LastingSpell.SustainedThisTurn = true;
            if (LastingSpell.Form != null)
            {
                CounteractBattleForms(Fight, LastingSpell);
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

            SpellUser.ActiveSpells.Add(LastingSpell);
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

        // A creature is under one polymorph effect at a time: the new battle form attempts to counteract the one a creature already has. It ends that one on a success,
        // and has no effect on that creature otherwise. The same spell cast again by the same user replaces it.
        private void CounteractBattleForms(Skirmish Fight, ActiveSpell LastingSpell)
        {
            for (int A = LastingSpell.ListAffected.Count - 1; A >= 0; A--)
            {
                PlayerCharacter AffectedCreature = LastingSpell.ListAffected[A];
                ActiveSpell PreviousFormSpell = AffectedCreature.BattleForm.GetFormSpell();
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
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" fails to counteract ").AddAction(PreviousFormSpell.CastSpell.Name).AddText(" on ")
                        .AddCombatant(AffectedCreature).AddText(": ").AddDegree(Degree).AddText("."));
                }
            }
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
                RepeatOnSustainAt(Fight, SustainedSpell, Order.Target);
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
                    RepeatOnSustainedCreatures(Fight, SustainedSpell, ListSustained);
                }
            }

            SpellCasts.EndNestedCast();
        }

        // Runs the Spell Sustain moment of the spell's skills for each creature on its own, as hands of earth that tighten on those they caught.
        private void RepeatOnSustainedCreatures(Skirmish Fight, ActiveSpell SustainedSpell, List<PlayerCharacter> ListSustained)
        {
            foreach (PlayerCharacter SustainTarget in ListSustained)
            {
                if (!SustainTarget.Combat.Dead && SustainTarget.CurrentHP > 0)
                {
                    ApplyMoment(Fight, SustainedSpell, SustainTarget, LifeSimRequirement.SpellSustainRequirementName, true);
                }
            }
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

        // A spell whose Sustain chooses its target acts again on that creature, as an attack made again each turn.
        private void RepeatOnSustainAt(Skirmish Fight, ActiveSpell SustainedSpell, PlayerCharacter SustainTarget)
        {
            if (!SustainTarget.Combat.Dead && SustainTarget.CurrentHP > 0)
            {
                ApplyMoment(Fight, SustainedSpell, SustainTarget, LifeSimRequirement.SpellSustainRequirementName, true);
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
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastSaveArea(SpellUser, CastSpell.Name, GetEffectTraits(AreaContext), AreaContext.Defense.ToString(),
                    AreaContext.DifficultyClass, ActedArea, ListAreaCreature, AreaContext.ListDamage, AreaContext.ListCondition, AreaContext.Outcome,
                    new Dictionary<PlayerCharacter, LifeSimSpellCastContext>(), RandomHelper.Next(20) + 1));
                return;
            }

            SpellHealingRoll Healing = RollHealing(AreaContext.ListHealing);
            foreach (PlayerCharacter AreaCreature in ListAreaCreature)
            {
                CastWithoutDefense(Fight, AreaContext, AreaCreature, new CombatLogLine().AddAction(CastSpell.Name).AddText(" from ").AddCombatant(SpellUser).AddText(" affects ")
                    .AddCombatant(AreaCreature).AddText("."), Healing, ListStartedSequence);
                AreaContext.Outcome.GiveLastingEffect(AreaCreature, StrikeDegree.Success, Fight);
            }
        }

        // The traits of what the context prepared: those of the spell, and those its option adds.
        private List<string> GetEffectTraits(LifeSimSpellCastContext SpellCastContext)
        {
            List<string> ListEffectTrait = new List<string>(CastSpell.ListTraitsRelativePath);
            ListEffectTrait.AddRange(SpellCastContext.ListEffectTraitPath);
            return ListEffectTrait;
        }

        // True when the moment the context prepared does something to the creatures it acts on.
        private static bool GivesSomething(LifeSimSpellCastContext SpellCastContext)
        {
            return SpellCastContext.ListDamage.Count > 0 || SpellCastContext.ListCondition.Count > 0 || SpellCastContext.ListHealing.Count > 0 || SpellCastContext.Outcome.ActsOnResult();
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

        // Runs a moment of the spell's skills for one creature at the rank and with the option the spell was cast, such as the start of its turn in a zone of the spell.
        public LifeSimSpellCastContext PrepareMoment(ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string MomentRequirementName)
        {
            return PrepareMoment(LastingSpell, AffectedCreature, MomentRequirementName, null);
        }

        // CastingSpellContext: the context of the spell its user is casting, at the Spell User Casts Spell moment. Null at the other moments.
        public LifeSimSpellCastContext PrepareMoment(ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string MomentRequirementName, LifeSimSpellCastContext CastingSpellContext)
        {
            return PrepareMoment(LastingSpell, AffectedCreature, MomentRequirementName, CastingSpellContext, LastingSpell.LastChoice);
        }

        // The Spell Sustain moment as its user would Sustain the spell with the option, for the creature, or for none before one is chosen.
        public LifeSimSpellCastContext PrepareSustain(ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string SustainChoice)
        {
            return PrepareMoment(LastingSpell, AffectedCreature, LifeSimRequirement.SpellSustainRequirementName, null, SustainChoice);
        }

        private LifeSimSpellCastContext PrepareMoment(ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string MomentRequirementName, LifeSimSpellCastContext CastingSpellContext,
            string SustainChoice)
        {
            LifeSimSpellCastContext SpellCastContext = StartContext(LastingSpell.CastRank, 1, AffectedCreature, LastingSpell);
            SpellCastContext.SustainChoice = SustainChoice;
            SpellCastContext.CastingSpellContext = CastingSpellContext;
            SpellCastContext.Choice = LastingSpell.Choice;
            SpellCastContext.Amped = LastingSpell.Amped;
            // The creature is the opponent of the moment's requirements, such as one asking that it has the spell's condition.
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            PlayerCharacter ContextOpponent = Params.BattleContext.Opponent;
            PlayerCharacter ContextSelf = Params.BattleContext.Self;
            Params.BattleContext.Self = SpellUser;
            Params.BattleContext.Opponent = AffectedCreature;
            foreach (BaseAutomaticSkill SpellSkill in CastSpell.ListActiveSkill)
            {
                SpellSkill.AddSkillEffectsToTarget(MomentRequirementName);
            }

            Params.BattleContext.Opponent = ContextOpponent;
            Params.BattleContext.Self = ContextSelf;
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

        // ActingBarrier: the barrier of the spell that acts, as the limbs of a bulwark: an attack it makes ignores the cover it gives. Null for none.
        // Returns the save or the attack it starts, which what follows can wait for, or null when it starts none.
        public EncounterSequence ApplyMoment(Skirmish Fight, ActiveSpell LastingSpell, PlayerCharacter AffectedCreature, string MomentRequirementName, bool TargetsCreature, SpellBarrier ActingBarrier)
        {
            LifeSimSpellCastContext SpellCastContext = PrepareMoment(LastingSpell, AffectedCreature, MomentRequirementName);
            if (!CanAffect(Fight, AffectedCreature))
            {
                return null;
            }

            // Temporary Hit Points do not add up: the moment gives the creature its amount when it has less.
            if (SpellCastContext.TemporaryHitPoints > AffectedCreature.Combat.TempHP)
            {
                AffectedCreature.Combat.SetTemporaryHitPoints(SpellCastContext.TemporaryHitPoints, false);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(AffectedCreature).AddText(" gains ").AddNumber(SpellCastContext.TemporaryHitPoints).AddText(" temporary Hit Points."));
            }

            if (!GivesSomething(SpellCastContext))
            {
                return null;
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
            }
            else if (SpellCastContext.Defense == Spell.Defenses.None)
            {
                SpellOutcomeRules MomentOutcome = SpellCastContext.Outcome.Copy();
                CastWithoutDefense(Fight, SpellCastContext, AffectedCreature, OpeningLine, RollHealing(SpellCastContext.ListHealing), new List<EncounterSequence>());
                MomentOutcome.GiveLastingEffect(AffectedCreature, StrikeDegree.Success, Fight);
                MomentOutcome.EndForCreature(AffectedCreature, StrikeDegree.Success);
                MomentOutcome.ChangeZonesForCreature(AffectedCreature, StrikeDegree.Success, false, Fight);
            }
            else if (SpellCastContext.Defense == Spell.Defenses.AC)
            {
                return Fight.Spells.CastSpellAttack(SpellUser, AffectedCreature, SpellCastContext.AttackBonus, SpellCastContext.RangeFeet, SpellCastContext.ListDamage, SpellCastContext.ListCondition,
                    SpellCastContext.Outcome, RandomHelper.Next(20) + 1, SpellUser.Combat.StrikesThisTurn, false, CastSpell.Name, GetEffectTraits(SpellCastContext), ActingBarrier);
            }
            else
            {
                return Fight.Spells.CastSaveSpell(SpellUser, AffectedCreature, OpeningLine, CastSpell.Name, GetEffectTraits(SpellCastContext), SpellCastContext.Defense.ToString(),
                    SpellCastContext.DifficultyClass, SpellCastContext.ListDamage, SpellCastContext.ListCondition, SpellCastContext.Outcome, RandomHelper.Next(20) + 1, TargetsCreature);
            }

            return null;
        }

        // An overcharged item that breaks or is destroyed says so in the combat log.
        private void ReportItemUse(Skirmish Fight, CharacterInventory.ItemUseOutcomes Outcome)
        {
            if (Outcome == CharacterInventory.ItemUseOutcomes.Broken)
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" overcharges " + SourceItem.Name + ", which breaks."));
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

            if (SourceItem != null && SourceItem.IsStaff())
            {
                SpendStaffCast(CastRank);
            }
            else if (SourceItem != null)
            {
                SpellUser.Inventory.UseItem(SourceItem, RandomHelper.Next(20) + 1);
            }
            else if (IsInnate())
            {
                if (SpellUser.Spells.GetKnownSpell(CastSpell.RelativePath).InnateUsesPerDay > 0)
                {
                    SpellUser.Combat.InnateUses.Use(CastSpell.RelativePath);
                }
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

        // What the log says as the spell user casts the spell on the creature.
        private CombatLogLine CreateCastLine(PlayerCharacter Target)
        {
            return new CombatLogLine().AddCombatant(SpellUser).AddText(" cast ").AddAction(CastSpell.Name).AddText(" on ").AddCombatant(Target).AddText(".");
        }

        // A creature the spell's healing harms instead takes the amount as damage, with a basic save.
        private void CastWithoutDefense(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, PlayerCharacter CastTarget, CombatLogLine OpeningLine, SpellHealingRoll Healing,
            List<EncounterSequence> ListStartedSequence)
        {
            if (SpellCastContext.ListHealing.Count > 0 && SpellCastContext.HealingHarm.Harms(CastTarget))
            {
                DamagePacket HarmPacket = new DamagePacket();
                HarmPacket.Flat = Healing.DiceTotal;
                if (SpellCastContext.HealingHarm.CountsFlatHealing)
                {
                    HarmPacket.Flat += Healing.Flat;
                }

                HarmPacket.Type = SpellCastContext.HealingHarm.DamageType;
                HarmPacket.Basic = true;
                HarmPacket.IsMagical = true;
                List<DamagePacket> ListHarm = new List<DamagePacket>();
                ListHarm.Add(HarmPacket);
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastSaveSpell(SpellUser, CastTarget, OpeningLine, CastSpell.Name, GetEffectTraits(SpellCastContext),
                    SpellCastContext.HealingHarm.Save, SpellCastContext.DifficultyClass, ListHarm, new List<RollCondition>(), SpellCastContext.Outcome, RandomHelper.Next(20) + 1, true));
            }
            else if (SpellCastContext.ListHealing.Count > 0)
            {
                Fight.Spells.CastHeal(CastTarget, OpeningLine, Healing.DiceTotal + Healing.Flat);
            }

            if (SpellCastContext.ListDamage.Count > 0)
            {
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastAutomaticDamage(SpellUser, CastTarget, CastSpell.Name, OpeningLine, SpellCastContext.ListDamage));
            }

            // A spell that only gives conditions, such as one that turns its target invisible, says it was cast before they apply.
            if (SpellCastContext.ListHealing.Count == 0 && SpellCastContext.ListDamage.Count == 0)
            {
                Fight.Report(OpeningLine);
            }

            // Without a roll, only the conditions given always apply, such as a lasso kept tight each time it is Sustained.
            foreach (RollCondition GivenCondition in SpellCastContext.ListCondition)
            {
                if (GivenCondition.When == "Always" && GivenCondition.Clock != "Persistent" && CastTarget.CurrentHP > 0)
                {
                    CastTarget.Combat.TakeCondition(GivenCondition, SpellUser);
                }
            }
        }

        // The creatures the cast reaches: those in its area, its targets, or its user for a spell with neither, such as a haste on oneself.
        private List<PlayerCharacter> GetReachedCreatures(Skirmish Fight, List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext)
        {
            if (HasArea(SpellCastContext.Area) || (NeedsTarget(SpellCastContext) && ListTarget[0] != null))
            {
                return GetAffectedCreatures(Fight, ListTarget, SpellCastContext);
            }

            List<PlayerCharacter> ListReached = new List<PlayerCharacter>();
            ListReached.Add(SpellUser);
            return ListReached;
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
            Dictionary<PlayerCharacter, LifeSimSpellCastContext> DicContextByCreature = new Dictionary<PlayerCharacter, LifeSimSpellCastContext>();
            if (HasArea(SpellCastContext.Area))
            {
                List<PlayerCharacter> ListSavingCreature = PrepareReachedCreatures(Fight, SpellCastContext, GetAffectedCreatures(Fight, ListTarget, SpellCastContext), DicContextByCreature,
                    ListStartedSequence);
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastSaveArea(SpellUser, CastSpell.Name, GetEffectTraits(SpellCastContext), Save, SpellCastContext.DifficultyClass,
                    CreateDamageArea(GetAreaAnchor(ListTarget), SpellCastContext), ListSavingCreature, SpellCastContext.ListDamage, SpellCastContext.ListCondition,
                    SpellCastContext.Outcome, DicContextByCreature, Natural));
            }
            else if (ListTarget.Count > 1 || HasSkillsForMoment(LifeSimRequirement.SpellCreatureReachedRequirementName))
            {
                List<PlayerCharacter> ListSavingCreature = PrepareReachedCreatures(Fight, SpellCastContext, ListTarget, DicContextByCreature, ListStartedSequence);
                AddStartedSequence(ListStartedSequence, Fight.Spells.CastSaveTargets(SpellUser, CastSpell.Name, GetEffectTraits(SpellCastContext), Save, SpellCastContext.DifficultyClass,
                    ListSavingCreature, SpellCastContext.ListDamage, SpellCastContext.ListCondition, SpellCastContext.Outcome, DicContextByCreature, Natural));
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
                    CreatureContext.Outcome.GiveLastingEffect(ReachedCreature, StrikeDegree.Success, Fight);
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
                if (HasSkillForMoment(SpellSkill, MomentRequirementName))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasSkillForMoment(BaseAutomaticSkill SpellSkill, string MomentRequirementName)
        {
            foreach (BaseSkillActivation ActiveActivation in SpellSkill.CurrentSkillLevel.ListActivation)
            {
                foreach (BaseSkillRequirement ActiveRequirement in ActiveActivation.ListRequirement)
                {
                    if (ActiveRequirement.SkillRequirementName == MomentRequirementName)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
