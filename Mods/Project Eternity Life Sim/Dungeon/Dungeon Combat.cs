using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DungeonCombat
    {
        public const double SpellSecondsPerAction = 0.5d;
        public const double SpellRecoverySeconds = 0.35d;

        public static bool BeginStrike(PlayerCharacter Actor, PlayerCharacter Target, double Seconds)
        {
            if ((Actor != null && Actor.DungeonMind != null))
            {
                return Actor.DungeonMind.BeginStrike(Target, Seconds);
            }

            string Result;
            return LifeSimCombatOperations.TryBeginRealTimeStrike(Actor, Target, Seconds, out Result);
        }

        public static bool BeginSpell(PlayerCharacter Caster, PlayerCharacter Target, SpellCard Card)
        {
            if ((Caster == null || Caster.DungeonMind == null))
            {
                if (Caster != null)
                {
                    Caster.Logs.AddLog("Cannot cast a dungeon spell without an attached dungeon mind.");
                }
                return false;
            }

            return Caster.DungeonMind.BeginSpell(Target, Card);
        }

        public static void Tick(PlayerCharacter Who, double Seconds)
        {
            if (Who == null || Seconds <= 0)
            {
                return;
            }

            if (!Who.Combat.Dead && Who.Combat.Persistent.Count > 0)
            {
                if (Who.Combat.PersistentDamageRemaining <= 0)
                {
                    Who.Combat.PersistentDamageRemaining = 6;
                }

                Who.Combat.PersistentDamageRemaining -= Seconds;
                while (Who.Combat.PersistentDamageRemaining <= 0 && Who.Combat.Persistent.Count > 0 && !Who.Combat.Dead)
                {
                    Skirmish Field = new Skirmish();
                    Field.Add(Who);
                    Field.TickPersistent(Who, 0, 0);
                    if (Who.Combat.Persistent.Count > 0)
                    {
                        Who.Combat.PersistentDamageRemaining += 6;
                    }
                }
            }

            if (Who.CurrentHP <= 0 && !Who.Combat.Dead && Who.Combat.DyingValue > 0)
            {
                if (Who.Combat.DyingRecoveryRemaining <= 0)
                {
                    Who.Combat.DyingRecoveryRemaining = 6;
                }

                Who.Combat.DyingRecoveryRemaining -= Seconds;
                while (Who.Combat.DyingRecoveryRemaining <= 0 && Who.Combat.DyingValue > 0 && !Who.Combat.Dead)
                {
                    FightRoll.ResolveRecoveryCheck(Who, RandomHelper.Next(20) + 1);
                    if (Who.Combat.DyingValue > 0 && !Who.Combat.Dead)
                    {
                        Who.Combat.DyingRecoveryRemaining += 6;
                    }
                }
            }

            Who.SwingRemaining -= Seconds;
            if (Who.SwingRemaining < 0)
            {
                Who.SwingRemaining = 0;
            }
        }
    }

    public static class Social
    {
        public const float FriendlyAt = 40f;
        public const float BestFriendAt = 70f;

        public static void Talk(CharacterRelationship Bond, float Amount)
        {
            if (Bond == null)
            {
                return;
            }

            Bond.AddProgress(Amount);
            Promote(Bond);
        }

        public static void Promote(CharacterRelationship Bond)
        {
            if (Bond == null || Bond.Status == RelationshipStatus.Lover || Bond.Status == RelationshipStatus.Married)
            {
                return;
            }

            if (Bond.Progress >= BestFriendAt)
            {
                Bond.Status = RelationshipStatus.BestFriend;
            }
            else if (Bond.Progress >= FriendlyAt)
            {
                Bond.Status = RelationshipStatus.Friendly;
            }
        }

        public static bool CanVisit(RelationshipStatus Status)
        {
            return Status == RelationshipStatus.Friendly || Status == RelationshipStatus.BestFriend || Status == RelationshipStatus.Lover || Status == RelationshipStatus.Married;
        }

        public static bool CanInvite(RelationshipStatus Status, int Beds, int Residents)
        {
            if (Beds <= Residents)
            {
                return false;
            }

            return Status == RelationshipStatus.BestFriend || Status == RelationshipStatus.Lover || Status == RelationshipStatus.Married;
        }
    }

    public static class Rescue
    {
        public static bool Free(DungeonParty Party, DungeonSpawn Captive, PlayerCharacter Saver, out bool SentHome)
        {
            SentHome = false;
            if (Party == null || Captive == null || Captive.Kind != DungeonPersonKind.Captive || Captive.Freed)
            {
                return false;
            }

            Captive.Freed = true;
            if (Saver != null && Captive.Body != null)
            {
                Social.Talk(Saver.RelationshipWith(Captive.Body), 45f);
            }

            bool Joined = Party.Recruit(Captive.Name, Captive.Name, Captive.Trade, out SentHome);
            PartyMember Member = Party.Find(Captive.Name);
            if (Member != null)
            {
                Member.Body = Captive.Body;
                Trades.Give(Captive.Body, Captive.Trade);
                if (Captive.Body != null)
                {
                    Member.Tool = Captive.Body.Life.Tool;
                }
            }

            return Joined;
        }
    }
}
