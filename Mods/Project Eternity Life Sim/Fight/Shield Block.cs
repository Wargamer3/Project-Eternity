using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The Shield Block reaction of a creature with a raised shield: the shield prevents up to its Hardness of the damage of a hit, physical damage from an attack,
    /// or the damage of any spell or magical effect for a spell shield that blocks it. A spell shield with Hit Points takes the damage left and is destroyed at 0,
    /// ending its spell unless the spell makes it anew; one that ends its spell when it blocks does, and its user can't cast the spell again for a while. A shield
    /// that hurts the attacker does so then, as a shield of fire against an adjacent attacker or shards of glass against one within 5 feet.
    /// </summary>
    public static class ShieldBlock
    {
        public static int Block(Skirmish Fight, PlayerCharacter Defender, PlayerCharacter Attacker, int Damage, BlockedHit Hit)
        {
            if (Defender == null || Damage <= 0)
            {
                return Damage;
            }

            ActiveSpell ShieldSpell = Defender.Combat.RaisedShieldSpell;
            int Hardness;
            if (ShieldSpell != null)
            {
                SpellShield RaisedShield = ShieldSpell.Shield;
                if (!Defender.Combat.RaisedShield || RaisedShield.IsDestroyed || (!Hit.IsPhysicalAttack() && !(RaisedShield.BlocksMagicalDamage && Hit.IsMagical)))
                {
                    return Damage;
                }

                Hardness = GetHardness(RaisedShield, Hit);
            }
            else
            {
                if (Defender.Combat.BlockHardness <= 0 || !Defender.Combat.RaisedShield || !Hit.IsPhysicalAttack())
                {
                    return Damage;
                }

                Hardness = Defender.Combat.BlockHardness;
            }

            if (!Fight.SpendReaction(Defender, "Shield Block"))
            {
                return Damage;
            }

            Defender.Animation.BlockWithShield();
            int Left = Math.Max(0, Damage - Hardness);
            Fight.Report(new CombatLogLine().AddCombatant(Defender).AddText(" used ").AddAction("Shield Block").AddText(": ").AddNumber(Left).AddText(" damage gets through."));
            if (ShieldSpell != null)
            {
                Retaliate(Fight, Defender, Attacker, ShieldSpell, Hit);
                DamageSpellShield(Fight, Defender, ShieldSpell, Left, Hit);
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

                ShieldSpell.SpellUser.ActiveSpells.EndSpell(ShieldSpell);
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
                Dealt += FightRoll.Hurt(Attacker, FightRoll.ApplyResistance(Attacker, RetaliationPacket.Type, FightRoll.PacketAmount(RetaliationPacket, 0, false), null, 0, 0), false, Defender);
            }

            Fight.ReportOutcome(new CombatLogLine().AddAction(ShieldSpell.CastSpell.Name).AddText(" deals ").AddNumber(Dealt).AddText(" damage to ").AddCombatant(Attacker).AddText("."));
        }

        // The creature can Raise a Shield: one it holds, or one of a spell that affects it, as a shield of fire.
        public static bool HasShieldToRaise(PlayerCharacter Creature)
        {
            return Creature.Combat.HasShield || Creature.ActiveSpells.GetSpellShieldSpell() != null;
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
            Creature.Combat.BlockHardness = Creature.Combat.ShieldHardness;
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
        }

        // The key of the temporary immunity that keeps a spell user from casting the spell again after its shield blocked, as a shield of force.
        public static string GetRecastKey(Spell ShieldSpell)
        {
            return "Recast " + ShieldSpell.RelativePath;
        }
    }
}
