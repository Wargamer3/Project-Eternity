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
        public readonly string Choice;
        // The spell was cast with its amp: its later moments, such as a Sustain, act as amped.
        public readonly bool Amped;
        public int RoundsLeft;
        // The spell ends at the end of its user's turn in its last round instead of at the start of the next, as one that lasts until the end of the next turn.
        public bool EndsAtTurnEnd;
        // The creatures that get what the spell gives: its target, the creatures in its area, or its user.
        public readonly List<PlayerCharacter> ListAffected;
        // How many times the spell user Sustained the spell. An emanation with a sustained size alternates between its two sizes.
        public int SustainCount;
        // True from the cast or the Sustain until the end of the turn of the spell user. The spell can be Sustained once per turn.
        public bool SustainedThisTurn;
        // True when the skills of the spell act at the Spell Sustain moment, such as damage dealt again to its target.
        public bool RepeatsOnSustain;
        // Its skills act at the start or the end of the turns of the creatures it affects, such as a save each turn against a spell's tentacle.
        public bool ActsOnTurns;
        // Its Sustain acts on a creature chosen then, as an attack made again each turn, and the spell ends after that many Sustains. 0 for no such limit.
        public bool SustainChoosesTarget;
        public int MaxSustains;
        // True when the spell gave a condition that ends with it, or that keeps a floor while it lasts.
        public bool HoldsConditions;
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
        // Its skills act on each creature it affects as it ends for it, as ground that crushes the creature it still holds.
        public bool ActsOnEnd;
        // The creatures that got the anchor condition, whose spell ends once they lose it.
        public readonly List<PlayerCharacter> ListAnchored;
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
            Amped = SourceCastableSpell.Amped;
            this.RoundsLeft = RoundsLeft;
            ListStrikeDamage = new List<DamagePacket>();
            ListZone = new List<SpellZone>();
            ListResistance = new List<ActiveSpellResistance>();
            ListSaveModifier = new List<ActiveSpellSaveModifier>();
            ListAffected = new List<PlayerCharacter>();
            ListModifier = new List<ActiveSpellModifier>();
            ListSummoned = new List<PlayerCharacter>();
            ListAnchored = new List<PlayerCharacter>();
            AttackSource = string.Empty;
        }

        // True when the effects of the spell gave it something that lasts. A spell without them ends once it is cast.
        public bool HasLastingEffects()
        {
            return FlightRule != null || Form != null || SummonsCreature || ListStrikeDamage.Count > 0 || ForcesLethalStrikes || ListZone.Count > 0 || ListResistance.Count > 0
                || ListSaveModifier.Count > 0 || GlowColor != Vector3.Zero || InvisibleUntilMoveAction || ConcealedWhileMoving || ConcealedOutsideBrightLight
                || Light != null || Vision != CreatureVision.Visions.Normal || SeesInvisible || ListModifier.Count > 0 || TemporaryHitPoints > 0 || RepeatsOnSustain || HoldsConditions
                || ActsOnTurns || PlacesZonesOnResult || ActsOnEnd || MeleeAttackFlatCheck > 0 || RangedAttackFlatCheck > 0;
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

        // Keeps a sustained spell until the end of the next turn of its user, and changes the size of each emanation that changes when it is Sustained.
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
            string Result = "sustains " + CastSpell.Name + ".";
            foreach (SpellZone ResizedZone in ListResizedZone)
            {
                Result = "changes " + CastSpell.Name + " to " + ResizedZone.GetRadiusFeet() + " feet.";
            }

            return Result;
        }
    }
}
