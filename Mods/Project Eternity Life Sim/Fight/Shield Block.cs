using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a raised shield does once its user used Shield Block with it (ShieldCover): the shield prevents up to its Hardness of the damage. A spell shield with Hit Points
    /// takes the damage left and is destroyed at 0, ending its spell unless the spell makes it anew; one that ends its spell when it blocks does, and its user can't cast
    /// the spell again for a while. A shield that hurts the attacker does so then, as a shield of fire against an adjacent attacker or shards of glass against one
    /// within 5 feet.
    /// </summary>
    public static class ShieldBlock
    {
        public static int Block(Skirmish Fight, ShieldCover Cover, PlayerCharacter Attacker, int Damage, BlockedHit Hit)
        {
            if (Damage <= 0)
            {
                return Damage;
            }

            PlayerCharacter Blocker = Cover.Blocker;
            ActiveSpell ShieldSpell = Cover.ShieldSpell;
            int Hardness = Blocker.Combat.BlockHardness;
            if (ShieldSpell != null)
            {
                Hardness = GetHardness(ShieldSpell.Shield, Hit);
            }

            Hardness += Cover.AddedHardness;
            bool IsFirstHit = Cover.SpentHardness == 0;
            int Prevented = Math.Min(Damage, Math.Max(0, Hardness - Cover.SpentHardness));
            int Left = Damage - Prevented;
            Cover.SpentHardness += Prevented;
            if (Prevented > 0)
            {
                Blocker.Animation.BlockWithShield();
                Fight.Report(new CombatLogLine().AddCombatant(Blocker).AddText("'s shield prevents ").AddNumber(Prevented).AddText(" damage to ").AddCombatant(Cover.CoveredCreature)
                    .AddText("."));
            }

            // The shield can be gone already, once a first hit destroyed it or ended its spell.
            if (ShieldSpell != null && Blocker.Combat.RaisedShieldSpell == ShieldSpell)
            {
                if (IsFirstHit)
                {
                    Retaliate(Fight, Blocker, Attacker, ShieldSpell, Hit);
                }

                DamageSpellShield(Fight, Blocker, ShieldSpell, Left, Hit);
            }

            return Left;
        }

        // The Hardness of the spell shield against the hit: more against the types it is harder against, half against the trait it is weak to.
        public static int GetHardness(SpellShield RaisedShield, BlockedHit Hit)
        {
            int Hardness = RaisedShield.Hardness;
            if (RaisedShield.HardierAgainstTypes.Length > 0 && BattleCondition.Listed(RaisedShield.HardierAgainstTypes.Replace('|', ','), Hit.DamageType))
            {
                Hardness += RaisedShield.HardierAgainstBonus;
            }

            if (RaisedShield.HalvedAgainstTrait.Length > 0 && Hit.HasTrait(RaisedShield.HalvedAgainstTrait))
            {
                Hardness /= 2;
            }

            return Hardness;
        }

        // The spell shield takes what got through, unless it is immune to the hit's type; at 0 Hit Points it is destroyed. The spell ends with a shield destroyed
        // for good, and with one that ends its spell when it blocks, whose user then waits to cast the spell again.
        private static void DamageSpellShield(Skirmish Fight, PlayerCharacter Defender, ActiveSpell ShieldSpell, int Left, BlockedHit Hit)
        {
            SpellShield RaisedShield = ShieldSpell.Shield;
            if (RaisedShield.HasHitPoints && !BattleCondition.Listed(RaisedShield.ImmuneDamageTypes.Replace('|', ','), Hit.DamageType))
            {
                int ShieldDamage = Left;
                if (Left > 0)
                {
                    ShieldDamage += Hit.ObjectDamage;
                }

                RaisedShield.HitPoints = Math.Max(0, RaisedShield.HitPoints - ShieldDamage);
                if (RaisedShield.HitPoints == 0)
                {
                    RaisedShield.IsDestroyed = true;
                    Lower(Defender);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Defender).AddText("'s ").AddAction(ShieldSpell.CastSpell.Name).AddText(" is destroyed."));
                    if (!RaisedShield.RecreatedOnSustain)
                    {
                        ShieldSpell.SpellUser.ActiveSpells.EndSpell(ShieldSpell);
                    }

                    return;
                }
            }

            if (RaisedShield.EndsSpellOnBlock)
            {
                Lower(Defender);
                if (RaisedShield.RecastDelayRounds > 0)
                {
                    SpellOutcomeRules.GrantTemporaryImmunity(ShieldSpell.SpellUser, GetRecastKey(ShieldSpell.CastSpell), RaisedShield.RecastDelayRounds, 0d);
                }

                if (RaisedShield.StandsByItself)
                {
                    ShieldSpell.SpellUser.ActiveSpells.EndForCreature(ShieldSpell, Defender);
                }
                else
                {
                    ShieldSpell.SpellUser.ActiveSpells.EndSpell(ShieldSpell);
                }
            }
        }

        // What blocking does to the attacker, when the shield hurts it and the attacker is where the shield reaches it.
        private static void Retaliate(Skirmish Fight, PlayerCharacter Defender, PlayerCharacter Attacker, ActiveSpell ShieldSpell, BlockedHit Hit)
        {
            SpellShield RaisedShield = ShieldSpell.Shield;
            if (RaisedShield.ListRetaliation.Count == 0 || Attacker == null || Attacker == Defender || Attacker.CurrentHP <= 0)
            {
                return;
            }

            // Within 5 feet as a reach counts it: a diagonal neighbor is adjacent.
            bool IsAdjacent = CombatFrame.Distance(Defender, Attacker) <= OverworldEncounter.GetReachUnits(Defender, Attacker, 5f);
            if (RaisedShield.RetaliatesOnlyAdjacentOrUnarmed && !(Hit.IsMelee && (Hit.IsUnarmed || IsAdjacent)))
            {
                return;
            }

            if (RaisedShield.RetaliationWithinFeet > 0 && CombatFrame.Distance(Defender, Attacker) > OverworldEncounter.GetReachUnits(Defender, Attacker, RaisedShield.RetaliationWithinFeet))
            {
                return;
            }

            if (RaisedShield.RetaliationSave.Length > 0)
            {
                int Rolled = 0;
                foreach (DamagePacket RetaliationPacket in RaisedShield.ListRetaliation)
                {
                    Rolled += FightRoll.PacketAmount(RetaliationPacket, 0, false);
                }

                List<PlayerCharacter> ListAttacker = new List<PlayerCharacter>();
                ListAttacker.Add(Attacker);
                SaveEffect RetaliationEffect = new SaveEffect(Defender, ShieldSpell.CastSpell.Name, ShieldSpell.CastSpell.ListTraitsRelativePath, new List<string>(), true, false, ListAttacker,
                    0, null, null, true, null);
                RetaliationEffect.HasBasicSave = true;
                foreach (DamagePacket RetaliationPacket in RaisedShield.ListRetaliation)
                {
                    RetaliationEffect.ListDamageType.Add(RetaliationPacket.Type);
                }

                DefensiveSave RetaliationSave = Fight.RollDefensiveSave(RetaliationEffect, Attacker, RaisedShield.RetaliationSave, RandomHelper.Next(20) + 1,
                    Attacker.Combat.GetSaveModifier(RaisedShield.RetaliationSave, 0), 0, ShieldSpell.DifficultyClass, 0);
                Fight.StartSequence(new EncounterShieldShardDamage(RetaliationSave, Rolled), Defender);
                return;
            }

            int Dealt = 0;
            foreach (DamagePacket RetaliationPacket in RaisedShield.ListRetaliation)
            {
                int RetaliationDamage = FightRoll.PacketAmount(RetaliationPacket, 0, false);
                Dealt += FightRoll.Hurt(Attacker, FightRoll.ApplyResistance(Attacker, RetaliationPacket.Type, RetaliationDamage, Spellcast.CreateAutomaticDamageRoll()), false, Defender);
            }

            Fight.ReportOutcome(new CombatLogLine().AddAction(ShieldSpell.CastSpell.Name).AddText(" deals ").AddNumber(Dealt).AddText(" damage to ").AddCombatant(Attacker).AddText("."));
        }

        // The creature can Raise a Shield: one it holds, or one of a spell that affects it, as a shield of fire.
        public static bool HasShieldToRaise(PlayerCharacter Creature)
        {
            return Creature.Combat.HasShield || Creature.ActiveSpells.GetSpellShieldSpell() != null;
        }

        // The circumstance bonus of the shield the creature has raised. 0 without one.
        public static int GetRaisedBonus(PlayerCharacter Creature)
        {
            if (Creature.Combat.HasFlag(ConditionRules.ExposedDefenseFlag))
            {
                return 0;
            }

            if (Creature.Combat.RaisedShieldSpell != null)
            {
                return Creature.Combat.RaisedShieldSpell.Shield.RaisedBonus;
            }

            if (Creature.Combat.RaisedShield)
            {
                return Creature.Combat.ShieldBonus;
            }

            return 0;
        }

        // The part of that bonus that counts for the save, for a creature that hides from more than attacks behind its shield. 0 for any other.
        public static int GetRaisedSaveBonus(PlayerCharacter Creature, string SavingThrow)
        {
            if (BattleCondition.Listed(Creature.Combat.RaisedShieldSavingThrows, SavingThrow))
            {
                return GetRaisedBonus(Creature);
            }

            return 0;
        }

        // The shield the creature holds is that much harder while it stays raised. The most counts.
        public static void Bolster(PlayerCharacter Creature, int Amount)
        {
            CharacterCombat Combat = Creature.Combat;
            if (Combat.RaisedShield && Combat.HasShield)
            {
                Combat.BlockHardness = Math.Max(Combat.BlockHardness, Combat.ShieldHardness + Combat.ShieldHardnessBonus + Combat.ReinforcedShieldHardness + Amount);
            }
        }

        // Raises the shield of a spell that affects the creature, or else the shield it holds, without an action.
        public static void Raise(PlayerCharacter Creature)
        {
            ActiveSpell ShieldSpell = Creature.ActiveSpells.GetSpellShieldSpell();
            if (ShieldSpell != null)
            {
                RaiseSpellShield(Creature, ShieldSpell);
                return;
            }

            Creature.Combat.RaisedShield = true;
            Creature.Combat.BlockHardness = Creature.Combat.ShieldHardness + Creature.Combat.ShieldHardnessBonus + Creature.Combat.ReinforcedShieldHardness;
        }

        // Raises the shield of the spell for the creature, without an action, as a shield of force that counts as Raising a Shield when it is cast.
        public static void RaiseSpellShield(PlayerCharacter Creature, ActiveSpell ShieldSpell)
        {
            Creature.Combat.RaisedShield = true;
            Creature.Combat.RaisedShieldSpell = ShieldSpell;
        }

        // The creature's shield is down, as at the start of its turn or once its shield is gone.
        public static void Lower(PlayerCharacter Creature)
        {
            Creature.Combat.RaisedShield = false;
            Creature.Combat.RaisedShieldSpell = null;
            Creature.ActiveSpells.EndSpellsWithRaisedShield();
        }

        // The key of the temporary immunity that keeps a spell user from casting the spell again after its shield blocked, as a shield of force.
        public static string GetRecastKey(Spell ShieldSpell)
        {
            return "Recast " + ShieldSpell.RelativePath;
        }
    }
}
