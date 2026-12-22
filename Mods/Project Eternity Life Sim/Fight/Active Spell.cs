using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell that lasts on the creatures it affects, such as a flight on its user or a bonus on an ally. The effects of the Spell Cast moment say what it gives each of them while it lasts.
    // Its user keeps it: its rounds pass on the turns of its user, and it ends for every creature at once.
    // A sustained spell also ends at the end of a turn of its user in which it was neither cast nor Sustained.
    public class ActiveSpell
    {
        // The spell as its user cast it, from its spellcasting source. Sustaining the spell runs its Spell Sustain moment through it.
        public readonly CastableSpell SourceCastableSpell;
        public readonly PlayerCharacter SpellUser;
        public readonly Spell CastSpell;
        public readonly int CastRank;
        // The DC of the spell user's spells when it cast the spell, which a counteract check is against. 0 for a spell user without a spellcasting source.
        public int DifficultyClass;
        // The option chosen when the spell was cast, such as a damage type. Empty for a spell without options.
        // Sustaining the spell with another one can replace it (SpellSustainRules.ListKeptChoice).
        public string Choice;
        // The option its user last cast or Sustained the spell with.
        public string LastChoice;
        // The range of the spell as it was cast.
        public int RangeFeet;
        // The spell was cast with its amp: its later moments, such as a Sustain, act as amped.
        public readonly bool Amped;
        public int RoundsLeft;
        // The spell ends at the end of its user's turn in its last round instead of at the start of the next, as one that lasts until the end of the next turn.
        public bool EndsAtTurnEnd;
        // The creatures that get what the spell gives: its target, the creatures in its area, or its user.
        public readonly List<PlayerCharacter> ListAffected;
        // The spell gives what lasts only to the creatures whose result says so (SpellOutcomeRules.LastingEffectWhen), and those creatures: with a zone, they are
        // affected while they stand in it.
        public bool GivesEffectOnResult;
        public readonly List<PlayerCharacter> ListEffectBearer;
        // How many times the spell user Sustained the spell. An emanation with a sustained size alternates between its two sizes.
        public int SustainCount;
        // True from the cast or the Sustain until the end of the turn of the spell user. The spell can be Sustained once per turn.
        public bool SustainedThisTurn;
        // True when the skills of the spell act at the Spell Sustain moment, such as damage dealt again to its target.
        public bool RepeatsOnSustain;
        // Its skills act at the start or the end of the turns of the creatures it affects, such as a save each turn against a spell's tentacle.
        public bool ActsOnTurns;
        // Its skills act when a creature it affects deals damage, as a curse that blinds it to the creature it damages, and when its user deals damage or casts
        // a spell, as a wheel that gains thermal energy and adds it to the user's spells.
        public bool ActsOnDamageDealtByTarget;
        public bool ActsOnDamageDealtByUser;
        public bool ActsOnUserCast;
        // Its Sustain acts on a creature chosen then, as an attack made again each turn, and the spell ends after that many Sustains. 0 for no such limit.
        public bool SustainChoosesTarget;
        public int MaxSustains;
        public readonly SpellSustainRules SustainRules;
        // Its skills act on the creatures in its zone at the end of its user's turn, as a sanctified rain.
        public bool ActsOnUserTurnEnd;
        // The creatures that got a condition that ends with the spell, those it doesn't affect otherwise included, as one caught at the end of its turn in a zone.
        public readonly List<PlayerCharacter> ListConditionBearer;
        // True when the spell gave a condition that ends with it, or that keeps a floor while it lasts.
        public bool HoldsConditions;
        // The skills the creatures it affects use as if trained while they aren't, adding their level, as a Feint with phantom arms.
        public readonly List<string> ListUntrainedSkill;
        // Conceals the creatures it affects, as a blur.
        public bool Conceals;
        // Null for a spell that does not make its user fly.
        public EncounterFlightRule FlightRule;
        // The battle form the spell gives the creatures it affects. Null for a spell that gives none.
        public BattleForm Form;
        // The condition the spell is anchored to, such as rooted for a curse that turns a creature into a tree: it affects a creature, and gives it its battle form,
        // only while the creature holds that condition from it. Empty for a spell that affects its creatures for its whole duration.
        public string AnchorCondition = "";
        // The immunity the creatures it affects get once it ends for them, as a curse a creature can't suffer again for 1 minute after it. Empty key for none.
        public string EndImmunityKey = "";
        public int EndImmunityRounds;
        public double EndImmunityHours;
        // A zone of the spell waits for the result against its target, such as acid that splashes only on a hit: the spell lasts to leave it.
        public bool PlacesZonesOnResult;
        // The spell raises a barrier on the result of the save against a target, as a cage around it (SpellBarrierRaise).
        public bool PlacesBarriersOnResult;
        // The skills of the spell act at the start of its user's turn on the hostile nearest to its barrier, as the limbs of a wall of bones.
        public bool ActsOnBarrierUserTurnStart;
        // Its skills act on each creature it affects as it ends for it, as ground that crushes the creature it still holds.
        public bool ActsOnEnd;
        // The creatures that got the anchor condition, whose spell ends once they lose it.
        public readonly List<PlayerCharacter> ListAnchored;
        // Casting the spell again ends it, as loose rubble that settles once more is strewn elsewhere.
        public bool EndsEarlierCast;
        // A creature saves against the spell only once: the result holds at each later moment of the spell, without another roll.
        public bool KeepsSaveResults;
        private readonly Dictionary<PlayerCharacter, StrikeDegree> DicSaveDegreeByCreature;
        // The spell user can Dismiss the spell, ending it.
        public bool CanBeDismissed;
        // The spell summons a creature, and the creatures it summoned. They are banished when it ends.
        public bool SummonsCreature;
        public readonly List<PlayerCharacter> ListSummoned;
        // Damage added to each Strike of the spell user.
        public readonly List<DamagePacket> ListStrikeDamage;
        public bool ForcesLethalStrikes;
        // The areas the spell leaves on the field while it lasts.
        public readonly List<SpellZone> ListZone;
        // The barriers the spell raised, as a wall of stone.
        public readonly List<SpellBarrier> ListBarrier;
        // The shield the spell gives the creatures it affects, as a shield of force. Null for none.
        public SpellShield Shield;
        // The armor the spell puts on the creatures it affects. Null for none.
        public SpellArmor Armor;
        public readonly List<ActiveSpellResistance> ListResistance;
        public readonly List<ActiveSpellSaveModifier> ListSaveModifier;
        public readonly List<ActiveSpellModifier> ListModifier;
        // Temporary Hit Points each affected creature gains, and loses when the spell ends.
        public int TemporaryHitPoints;
        public Vector3 GlowColor;
        // Invisible until the spell user takes a move action on its turn, and concealed while it moves.
        public bool InvisibleUntilMoveAction;
        // The spell ends once a creature it affects completes a hostile action, as invisibility. HostileActionUsed is set when one uses it.
        public bool EndsOnHostileAction;
        public bool HostileActionUsed;
        public bool ConcealedWhileMoving;
        // Concealed while not in bright light.
        public bool ConcealedOutsideBrightLight;
        // The concealment the spell gives still shows where the creatures are: they can't use it to Hide or Sneak.
        public bool LeavesLocationObvious;
        // The flat check DC the attacks of each range against the creatures ask, as 11 for ranged attacks against a creature a cloak of mist has treated as hidden.
        // 0 for none.
        public int MeleeAttackFlatCheck;
        public int RangedAttackFlatCheck;
        // What the one attack the spell's bonuses to attacks are for is made with (ReactionTrigger.GetAttackSource), as an ally's next Strike with the weapon a spell
        // reloaded: the spell ends once such an attack is rolled. Empty for a spell whose bonuses count for every attack.
        public string AttackSource;
        // The spell user's companion that rides on the creature the spell affects while it lasts, sheltering it, and where that creature stood when last seen,
        // which the companion follows. Null for a spell without one.
        public PlayerCharacter CarriedCompanion;
        public PlayerCharacter Carrier;
        public Vector3 CarrierPosition;
        // The damage a reaction's resistance prevented, kept as a charge for an attack later, as a bottled storm's. 0 for none.
        public int StoredDamage;
        // The spell its user can cast while this one lasts, without a slot, as a breath of smoke after eating fire (CastSpellEffect). Empty for none.
        // Casting it ends this spell when EndsWhenGrantedSpellCast.
        public string GrantedSpellPath;
        public bool EndsWhenGrantedSpellCast;
        // The capability that casts the granted spell, offered in the encounter while this spell lasts, and its copy for the spell user once offered.
        public string GrantedCapabilityPath;
        public CharacterCapability GrantedCapability;
        // The rank the granted spell is cast at, as the rank of a spell copied from its caster. 0 for this spell's own rank.
        public int GrantedSpellRank;
        // Casting the granted spell spends a spell slot of its rank, as a spell pieced together from another caster's.
        public bool GrantedSpellSpendsSlot;
        // The spell holds back the consequence of the attack that triggered it, which plays once the spell ends (DelayedConsequence, null until the attack is held).
        public bool DelaysTriggeringAttack;
        public EncounterSequence DelayedConsequence;
        // A weapon the spell took from its holder and keeps aside, which falls at the spell user's feet when the spell ends. Null for none.
        public Weapon StoredWeapon;
        // The creatures the spell affects seem to have fallen dead: their enemies don't look for them while it lasts.
        public bool FeignsDeath;
        // The spell ends at the end of the turn in progress, whoever's it is, as a creature dispersed into air until then (EncounterTurnEnd).
        public bool EndsWithTurnInProgress;
        // Its user re-forms in a space it chooses within this distance of where it is when the spell ends at the end of the turn. 0 for a spell without it.
        public int ReformDistanceFeet;
        // The round in which the spell last hid a damaged creature from the creature it affects, for one that does so once per round.
        public int HidingRound = -1;
        // The round and the turn in which the spell last gained a charge (StoredDamage), for one that gains it at most once a turn.
        public int ChargedRound = -1;
        public int ChargedTurn = -1;
        // The spell ends once its user falls unconscious, as fire it ate (CharacterActiveSpells.EndSpellsOnUnconscious).
        public bool EndsWhenUserUnconscious;
        // The light the spell sheds or takes away. Null for a spell that changes no light.
        public SpellLight Light;
        // The vision the spell gives the creatures it affects, and whether they see invisible creatures, as concealed.
        public CreatureVision.Visions Vision;
        public bool SeesInvisible;

        public ActiveSpell(CastableSpell SourceCastableSpell, int CastRank, int RoundsLeft)
        {
            this.SourceCastableSpell = SourceCastableSpell;
            SpellUser = SourceCastableSpell.SpellUser;
            CastSpell = SourceCastableSpell.CastSpell;
            this.CastRank = CastRank;
            Choice = SourceCastableSpell.Choice;
            LastChoice = Choice;
            SustainRules = new SpellSustainRules();
            Amped = SourceCastableSpell.Amped;
            this.RoundsLeft = RoundsLeft;
            ListStrikeDamage = new List<DamagePacket>();
            ListZone = new List<SpellZone>();
            ListBarrier = new List<SpellBarrier>();
            ListResistance = new List<ActiveSpellResistance>();
            ListSaveModifier = new List<ActiveSpellSaveModifier>();
            ListAffected = new List<PlayerCharacter>();
            ListEffectBearer = new List<PlayerCharacter>();
            ListConditionBearer = new List<PlayerCharacter>();
            ListUntrainedSkill = new List<string>();
            ListModifier = new List<ActiveSpellModifier>();
            ListSummoned = new List<PlayerCharacter>();
            ListAnchored = new List<PlayerCharacter>();
            DicSaveDegreeByCreature = new Dictionary<PlayerCharacter, StrikeDegree>();
            AttackSource = string.Empty;
            GrantedSpellPath = string.Empty;
            GrantedCapabilityPath = string.Empty;
        }

        // True when the creature already saved against a spell that keeps its result (GetSaveDegree).
        public bool HasSaveDegree(PlayerCharacter Creature)
        {
            return KeepsSaveResults && DicSaveDegreeByCreature.ContainsKey(Creature);
        }

        public StrikeDegree GetSaveDegree(PlayerCharacter Creature)
        {
            return DicSaveDegreeByCreature[Creature];
        }

        public void RememberSaveDegree(PlayerCharacter Creature, StrikeDegree Degree)
        {
            DicSaveDegreeByCreature[Creature] = Degree;
        }

        // The spell goes on with the option its user Sustained it with. One that is kept also replaces the type of the damage it adds to Strikes.
        public void TakeSustainChoice(string SustainChoice)
        {
            LastChoice = SustainChoice;
            if (!SustainRules.ListKeptChoice.Contains(SustainChoice))
            {
                return;
            }

            foreach (DamagePacket StrikeDamage in ListStrikeDamage)
            {
                if (StrikeDamage.Type == Choice)
                {
                    StrikeDamage.Type = SustainChoice;
                }
            }

            Choice = SustainChoice;
        }

        // The barriers raised for a few rounds fall as the turn of the spell user starts once those are over.
        public void AdvanceBarrierRounds()
        {
            for (int B = ListBarrier.Count - 1; B >= 0; B--)
            {
                if (ListBarrier[B].RoundsLeft == 0)
                {
                    continue;
                }

                ListBarrier[B].RoundsLeft--;
                if (ListBarrier[B].RoundsLeft == 0)
                {
                    ListBarrier.RemoveAt(B);
                }
            }
        }

        // Sustaining a spell whose shield is raised on Sustain, as a shield of bone, makes a destroyed shield anew and raises it for each creature the spell affects.
        public void RaiseShieldOnSustain()
        {
            if (Shield == null || !Shield.RaisedOnSustain)
            {
                return;
            }

            if (Shield.IsDestroyed && Shield.RecreatedOnSustain)
            {
                Shield.Recreate();
            }

            if (Shield.IsDestroyed)
            {
                return;
            }

            foreach (PlayerCharacter AffectedCreature in ListAffected)
            {
                ShieldBlock.RaiseSpellShield(AffectedCreature, this);
            }
        }

        // True when the effects of the spell gave it something that lasts. A spell without them ends once it is cast.
        public bool HasLastingEffects()
        {
            bool ChangesSight = InvisibleUntilMoveAction || ConcealedWhileMoving || ConcealedOutsideBrightLight || Conceals || Light != null || Vision != CreatureVision.Visions.Normal
                || SeesInvisible || GlowColor != Vector3.Zero;
            bool ChangesDefenses = Shield != null || Armor != null || ListResistance.Count > 0 || ListSaveModifier.Count > 0 || TemporaryHitPoints > 0 || MeleeAttackFlatCheck > 0
                || RangedAttackFlatCheck > 0;
            bool ChangesActions = FlightRule != null || Form != null || ListStrikeDamage.Count > 0 || ForcesLethalStrikes || ListModifier.Count > 0 || ListUntrainedSkill.Count > 0
                || GrantedSpellPath.Length > 0;
            bool LeavesSomething = SummonsCreature || ListZone.Count > 0 || ListBarrier.Count > 0 || PlacesZonesOnResult || PlacesBarriersOnResult || HoldsConditions;
            bool ActsLater = RepeatsOnSustain || ActsOnUserTurnEnd || ActsOnTurns || ActsOnEnd || ActsOnDamageDealtByTarget || ActsOnDamageDealtByUser || ActsOnUserCast;
            return ChangesSight || ChangesDefenses || ChangesActions || LeavesSomething || ActsLater || DelaysTriggeringAttack || FeignsDeath || EndsWithTurnInProgress;
        }

        // A spell can be Sustained once per turn, the turn it is cast included, when its duration is sustained, when its skills act when it is Sustained,
        // or when Sustaining it changes the size of its emanation, and not past the number of Sustains it has.
        public bool CanSustain()
        {
            if (SustainedThisTurn || (MaxSustains > 0 && SustainCount >= MaxSustains))
            {
                return false;
            }

            if (CastSpell.IsSustained || RepeatsOnSustain)
            {
                return true;
            }

            foreach (SpellZone ActiveZone in ListZone)
            {
                if (ActiveZone.ChangesOnSustain())
                {
                    return true;
                }
            }

            return false;
        }

        // Keeps a sustained spell until the end of the next turn of its user, and changes the size of each zone that changes when it is Sustained, with the option its
        // user chose (TakeSustainChoice).
        // Returns what the spell user does, for the combat log.
        public string Sustain()
        {
            List<SpellZone> ListResizedZone = new List<SpellZone>();
            foreach (SpellZone ActiveZone in ListZone)
            {
                if (ActiveZone.ChangesOnSustain())
                {
                    ListResizedZone.Add(ActiveZone);
                }
            }

            SustainedThisTurn = true;
            SustainCount++;
            foreach (SpellZone ResizedZone in ListResizedZone)
            {
                ResizedZone.Grow();
            }

            string Result = "sustains " + CastSpell.Name + ".";
            foreach (SpellZone ResizedZone in ListResizedZone)
            {
                Result = "changes " + CastSpell.Name + " to " + ResizedZone.GetRadiusFeet() + " feet.";
            }

            return Result;
        }
    }
}
