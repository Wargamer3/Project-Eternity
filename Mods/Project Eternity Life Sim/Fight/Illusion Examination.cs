using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature examines an illusion that lasts (SpellDisbelief): as it Seeks where the illusion is, as it strikes it, or by a sight that shows things as they are. Once it sees
    /// through it, the spell ends for it when it lasted on it, and its zones, its walls and its images are nothing to it.
    /// </summary>
    public static class IllusionExamination
    {
        private const string SaveName = "Will";
        private const string PerceptionName = "Perception";

        public static bool IsDisbelieved(ActiveSpell Illusion, PlayerCharacter Observer)
        {
            return Illusion.Disbelief != null && Illusion.Disbelief.IsSeenThroughBy(Observer);
        }

        // False when the creature can't examine it, as its maker and its friends, who know what it is, or one that sees through it already.
        public static bool CanExamine(Skirmish Fight, PlayerCharacter Creature, ActiveSpell Illusion)
        {
            bool IsKnown = Creature == Illusion.SpellUser || Fight.Relations.IsAlly(Creature, Illusion.SpellUser);
            return Illusion.Disbelief != null && Creature.CurrentHP > 0 && !IsKnown && !Illusion.Disbelief.IsSeenThroughBy(Creature);
        }

        // Natural: the die of a Perception check. A save rolls its own.
        public static void Examine(Skirmish Fight, PlayerCharacter Creature, ActiveSpell Illusion, int Natural)
        {
            if (!CanExamine(Fight, Creature, Illusion))
            {
                return;
            }

            SpellDisbelief Disbelief = Illusion.Disbelief;
            StrikeDegree Degree = StrikeDegree.CriticalSuccess;
            if (!Disbelief.NeedsNoCheck(Creature))
            {
                Degree = RollCheck(Creature, Illusion, Natural);
            }

            if (Disbelief.IsEnough(Creature, Degree))
            {
                SeeThrough(Fight, Creature, Illusion);
                return;
            }

            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" believes ").AddAction(Illusion.CastSpell.Name).AddText(" is real."));
        }

        private static StrikeDegree RollCheck(PlayerCharacter Creature, ActiveSpell Illusion, int Natural)
        {
            int Penalty = Illusion.Disbelief.GetPenalty(Creature);
            if (Illusion.Disbelief.Check == SpellDisbelief.Checks.Will)
            {
                int SaveModifier = Creature.Combat.GetSaveModifier(SaveName, 0) - Penalty;
                return PracticeMath.Degree(FightRoll.RollCheckNatural(Creature, SaveName, RandomHelper.Next(20) + 1), SaveModifier, 0, Illusion.DifficultyClass);
            }

            return PracticeMath.Degree(FightRoll.RollCheckNatural(Creature, PerceptionName, Natural), StealthRules.GetPerceptionModifier(Creature) - Penalty, 0, Illusion.DifficultyClass);
        }

        public static void SeeThrough(Skirmish Fight, PlayerCharacter Creature, ActiveSpell Illusion)
        {
            Illusion.Disbelief.NoteDisbeliever(Creature);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" sees through ").AddAction(Illusion.CastSpell.Name).AddText("."));
            int Healing = Illusion.Disbelief.TakeHurt(Creature) / 2;
            if (Healing > 0)
            {
                Fight.Spells.HealCreature(Creature, Healing, false);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" regains ").AddNumber(Healing).AddText(" HP it never lost."));
            }

            if (Illusion.ListAffected.Contains(Creature) && !Illusion.Disbelief.KeepsActing)
            {
                Illusion.SpellUser.ActiveSpells.EndForCreature(Illusion, Creature);
            }
        }

        // True when the creature is an image the observer knows isn't there.
        public static bool IsNothingTo(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            return Creature.Combat.IsImage && Creature.ActiveSpells.SummoningSpell != null && IsDisbelieved(Creature.ActiveSpells.SummoningSpell, Observer);
        }

        // What an image hurt a creature for, half of which it gets back once it knows that nothing hit it.
        public static void NoteImageHurt(PlayerCharacter Image, PlayerCharacter HurtCreature, int Damage)
        {
            if (Image.Combat.IsImage && Image.ActiveSpells.SummoningSpell != null && Image.ActiveSpells.SummoningSpell.Disbelief != null)
            {
                Image.ActiveSpells.SummoningSpell.Disbelief.NoteHurt(HurtCreature, Damage);
            }
        }

        // What a creature that Seeks examines: the illusions in the area it scans, and those that last on itself.
        public static void ExamineArea(Skirmish Fight, PlayerCharacter Seeker, SpellDamageArea ScannedArea, CheckAgainstEachDC PerceptionCheck)
        {
            foreach (ActiveSpell Illusion in GetIllusions(Fight))
            {
                if (Illusion.ListAffected.Contains(Seeker) || IsIn(Illusion, ScannedArea))
                {
                    Examine(Fight, Seeker, Illusion, PerceptionCheck.RollNatural());
                }
            }
        }

        // The spells of the fight that creatures can see through.
        public static List<ActiveSpell> GetIllusions(Skirmish Fight)
        {
            List<ActiveSpell> ListIllusion = new List<ActiveSpell>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                foreach (ActiveSpell CastSpell in Combatant.ActiveSpells.GetCastSpells())
                {
                    if (CastSpell.Disbelief != null)
                    {
                        ListIllusion.Add(CastSpell);
                    }
                }
            }

            return ListIllusion;
        }

        // True when one of the zones, walls or images of the illusion is in the area.
        public static bool IsIn(ActiveSpell Illusion, SpellDamageArea Area)
        {
            foreach (SpellZone IllusoryZone in Illusion.ListZone)
            {
                if (IllusoryZone.Overlaps(Area))
                {
                    return true;
                }
            }

            foreach (PlayerCharacter Image in Illusion.ListSummoned)
            {
                if (Area.Contains(Image))
                {
                    return true;
                }
            }

            foreach (SpellBarrier IllusoryWall in Illusion.ListBarrier)
            {
                foreach (BarrierSection Section in IllusoryWall.ListSection)
                {
                    bool IsStanding = !Section.IsDestroyed;
                    if (IsStanding && (HasPoint(Area, IllusoryWall, Section.GetCenter()) || HasPoint(Area, IllusoryWall, Section.Start) || HasPoint(Area, IllusoryWall, Section.End)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool HasPoint(SpellDamageArea Area, SpellBarrier IllusoryWall, Vector3 WallPoint)
        {
            return Area.Contains(ChunkOrigin.Rebase(WallPoint, IllusoryWall.Frame, Area.Frame));
        }
    }
}
