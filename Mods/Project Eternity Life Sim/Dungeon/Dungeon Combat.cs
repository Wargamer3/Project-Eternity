using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DungeonCombat
    {
        public static bool BeginStrike(PlayerCharacter Attacker, PlayerCharacter Target, double Seconds)
        {
            if ((Attacker != null && Attacker.DungeonMind != null))
            {
                return Attacker.DungeonMind.BeginStrike(Target, Seconds);
            }

            string Result;
            return LifeSimCombatOperations.TryBeginRealTimeStrike(Attacker, Target, Seconds, out Result);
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
