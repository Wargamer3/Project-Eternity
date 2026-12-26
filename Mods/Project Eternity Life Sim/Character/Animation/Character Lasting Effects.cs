using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What goes on on a body, as it is seen: the flames that burn it, the ward around it, the spells and the conditions it is under, and the streaks behind one that is hastened.
    public sealed class CharacterLastingEffects
    {
        private const float CheckSeconds = .25f;
        // More would hide the body.
        private const int MostEffects = 4;
        private const int MostRoundsOutsideFights = 10;
        private const float StreakSeconds = .07f;
        // A body slower than this leaves no streak, in units each second.
        private const float StreakSpeed = 60f;
        private const string StreakName = "Spells/Swift Step";

        // The conditions that show, by the start of their name.
        private static readonly string[] ArrayShownCondition = new string[] { "Stunned", "Paralyzed", "Confused", "Frightened", "Fleeing", "Sickened", "Slowed" };

        private readonly PlayerCharacter Body;
        private readonly Dictionary<string, LastingBurst> DicBurstByName;
        // What the body is under, found every now and then, with the look each one lights as.
        private readonly Dictionary<string, SpellLook> DicLookByName;
        private float NextCheckSeconds;
        private float NextStreakSeconds;
        private Vector3 LastPlace;

        public CharacterLastingEffects(PlayerCharacter Body)
        {
            this.Body = Body;
            DicBurstByName = new Dictionary<string, LastingBurst>();
            DicLookByName = new Dictionary<string, SpellLook>();
        }

        public void Advance(float Seconds)
        {
            if (Body.SharedMapContex == null || Body.SharedMapContex.CurrentMapInfo == null)
            {
                return;
            }

            NextCheckSeconds -= Seconds;
            if (NextCheckSeconds <= 0f)
            {
                NextCheckSeconds = CheckSeconds;
                FindEffects();
                FollowEffects();
            }

            foreach (LastingBurst ActiveBurst in DicBurstByName.Values)
            {
                ActiveBurst.Advance();
            }

            LeaveStreaks(Seconds);
        }

        private void FindEffects()
        {
            DicLookByName.Clear();
            if (Body.CurrentHP <= 0 || Body.Combat.HiddenFromBattle)
            {
                return;
            }

            foreach (DamagePacket ActivePacket in Body.Combat.Persistent)
            {
                SpellLook DamageLook = SpellLook.GetPersistentLook(ActivePacket.Type);
                if (DamageLook != null)
                {
                    Add(DamageLook.GetAnimationName(SpellLook.Moments.Body), DamageLook);
                }
            }

            foreach (ActiveCondition BodyCondition in Body.Combat.Conditions)
            {
                foreach (string ShownCondition in ArrayShownCondition)
                {
                    if (BodyCondition.Name.StartsWith(ShownCondition, StringComparison.Ordinal))
                    {
                        Add("Spells/" + ShownCondition + " Body", null);
                    }
                }
            }

            foreach (ActiveSpell AffectingSpell in Body.ActiveSpells.GetAffectingSpells())
            {
                // Out of a fight, what lasts for hours isn't seen all day.
                bool IsShown = Body.Combat.CombatEncounter != null || AffectingSpell.RoundsLeft <= MostRoundsOutsideFights;
                if (AffectingSpell.Look == null || !IsShown)
                {
                    continue;
                }

                if (AffectingSpell.Shield != null || AffectingSpell.Armor != null || AffectingSpell.ListResistance.Count > 0)
                {
                    Add(AffectingSpell.Look.GetAnimationName(SpellLook.Moments.Ward), AffectingSpell.Look);
                }
                else
                {
                    Add(AffectingSpell.Look.GetAnimationName(SpellLook.Moments.Mark), AffectingSpell.Look);
                }
            }
        }

        private void Add(string AnimationName, SpellLook Look)
        {
            if (DicLookByName.Count < MostEffects)
            {
                DicLookByName[AnimationName] = Look;
            }
        }

        // Starts those that are new. Those that are over fade by themselves.
        private void FollowEffects()
        {
            foreach (string ActiveName in new List<string>(DicBurstByName.Keys))
            {
                if (!DicLookByName.ContainsKey(ActiveName))
                {
                    DicBurstByName.Remove(ActiveName);
                }
            }

            foreach (KeyValuePair<string, SpellLook> WantedEffect in DicLookByName)
            {
                if (!DicBurstByName.ContainsKey(WantedEffect.Key))
                {
                    DicBurstByName.Add(WantedEffect.Key, new LastingBurst(WantedEffect.Key, WantedEffect.Value, Body));
                }
            }
        }

        // A body faster than usual leaves its trace in the air.
        private void LeaveStreaks(float Seconds)
        {
            NextStreakSeconds -= Seconds;
            if (NextStreakSeconds > 0f)
            {
                return;
            }

            Vector3 Place = Body.Animation.GetAbsoluteBonePosition(BodyBurst.ChestBoneName);
            Vector3 Way = Place - LastPlace;
            float Speed = Way.Length() / (StreakSeconds - NextStreakSeconds);
            NextStreakSeconds = StreakSeconds;
            LastPlace = Place;
            // A body that is moved somewhere at once doesn't run there.
            bool IsRunning = Speed > StreakSpeed && Speed < StreakSpeed * 20f;
            if (IsRunning && Body.CurrentHP > 0 && (Body.ActiveSpells.GetStatusSpeedBonusFeet() > 0 || HasCondition("Quickened")))
            {
                WorldBursts.Add(StreakName, Place, Matrix.CreateRotationY(MathF.Atan2(Way.X, Way.Z)));
            }
        }

        private bool HasCondition(string ConditionName)
        {
            foreach (ActiveCondition BodyCondition in Body.Combat.Conditions)
            {
                if (BodyCondition.Name.StartsWith(ConditionName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
