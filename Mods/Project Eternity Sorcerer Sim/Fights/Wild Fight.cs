using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// A fight in real time between the sorcerer, with their companion, and creatures of a habitat, where they stand. A weakened one can be captured.
    /// </summary>
    public sealed class WildFight
    {
        // One that got out of a fight this hurt runs away for good.
        private const float HurtShare = 0.6f;
        private const float CaptureReach = 7f * PracticeMath.UnitsPerMeter;
        // One this close to its end may run away as soon as it breaks out of a card.
        private const float DesperateShare = 0.25f;
        private const int DesperateRunPercent = 30;
        private const string CaptureEffect = "Spells/Arcane Burst";
        private const string BreakEffect = "Spells/Arcane Impact";
        private const string CaptureKeyNames = "G / A";
        private const float SignScale = 1.5f;
        // What a beaten creature leaves, for each of its levels.
        private const int MoneyPerLevel = 10;

        private readonly NavMapGameManager MapManager;
        private readonly Sorcerer FightingSorcerer;
        private readonly WildHabitat Habitat;
        // Those still in the fight.
        private readonly List<WildCreature> ListCreature;
        private readonly Dictionary<WildCreature, int> DicFailureCountByCreature;
        // Null until the fight starts.
        private OverworldEncounter Encounter;
        // Null while nobody is being captured.
        private CaptureAttempt Attempt;

        public WildFight(NavMapGameManager MapManager, Sorcerer FightingSorcerer, WildHabitat Habitat, List<WildCreature> ListCreature)
        {
            this.MapManager = MapManager;
            this.FightingSorcerer = FightingSorcerer;
            this.Habitat = Habitat;
            this.ListCreature = new List<WildCreature>(ListCreature);
            DicFailureCountByCreature = new Dictionary<WildCreature, int>();
        }

        public void Start()
        {
            List<PlayerCharacter> ListCombatant = new List<PlayerCharacter>();
            ListCombatant.Add(FightingSorcerer.Body);
            if (FightingSorcerer.CompanionBody != null)
            {
                ListCombatant.Add(FightingSorcerer.CompanionBody);
            }

            foreach (WildCreature FightingCreature in ListCreature)
            {
                DicFailureCountByCreature.Add(FightingCreature, 0);
                FightingCreature.StartFighting();
                ListCombatant.Add(FightingCreature.Body);
            }

            Encounter = new OverworldEncounter(ListCombatant, MapManager.Encounters.Relations, true);
            // They can lose sight of their foes and run away.
            Encounter.IsOpenToOthers = true;
            MapManager.Encounters.StartEncounter(Encounter);
        }

        public bool HasStarted()
        {
            return Encounter != null;
        }

        public bool IsOver()
        {
            return Encounter != null && Encounter.Ended;
        }

        // WantsToCapture: the player asked for it this frame.
        public void Update(bool WantsToCapture)
        {
            if (!Encounter.Ended && FightingSorcerer.Body.CurrentHP <= 0 && IsCompanionStanding())
            {
                LetRunawaysGo();
            }

            for (int C = ListCreature.Count - 1; C >= 0; C--)
            {
                WildCreature FightingCreature = ListCreature[C];
                if (Encounter.Ended || !Encounter.Fight.Bodies.Contains(FightingCreature.Body))
                {
                    ListCreature.RemoveAt(C);
                    LeaveFight(FightingCreature);
                }
            }

            if (Encounter.Ended)
            {
                return;
            }

            if (Attempt != null)
            {
                FollowAttempt();
            }
            else if (WantsToCapture)
            {
                StartCapture();
            }
        }

        // A fallen sorcerer can do nothing but watch: their companion does not chase the ones that run away.
        private void LetRunawaysGo()
        {
            foreach (WildCreature FightingCreature in ListCreature)
            {
                if (FightingCreature.Body.CurrentHP > 0 && Encounter.Action.Pursuit.IsRunningAway(FightingCreature.Body))
                {
                    Encounter.Leave(FightingCreature.Body);
                }
            }
        }

        // The weakest one close enough, or null.
        private WildCreature GetWeakCreature()
        {
            WildCreature WeakestCreature = null;
            foreach (WildCreature FightingCreature in ListCreature)
            {
                if (CaptureOdds.IsWeak(FightingCreature.Body) && FightingCreature.GetDistance(FightingSorcerer.Body) <= CaptureReach
                    && (WeakestCreature == null || GetOdds(FightingCreature) > GetOdds(WeakestCreature)))
                {
                    WeakestCreature = FightingCreature;
                }
            }

            return WeakestCreature;
        }

        private int GetOdds(WildCreature Creature)
        {
            return CaptureOdds.GetPercent(Creature.Body, FightingSorcerer.Body, DicFailureCountByCreature[Creature]);
        }

        private void StartCapture()
        {
            WildCreature WeakCreature = GetWeakCreature();
            ActionFighter CapturingFighter = Encounter.Action.GetFighter(FightingSorcerer.Body);
            if (WeakCreature == null)
            {
                CapturingFighter.Notify("Weaken a creature to half its life and come close to capture it.");
            }
            else if (FightingSorcerer.BlankCardCount == 0)
            {
                CapturingFighter.Notify("You have no blank card left.");
            }
            else if (CapturingFighter.CanPerform())
            {
                Attempt = new CaptureAttempt(CapturingFighter, WeakCreature);
            }
        }

        private void FollowAttempt()
        {
            WildCreature AimedCreature = Attempt.Creature;
            if (Attempt.IsBroken() || AimedCreature.Body.CurrentHP <= 0 || !ListCreature.Contains(AimedCreature))
            {
                // The card is still blank.
                Attempt = null;
            }
            else if (Attempt.IsOver())
            {
                Attempt = null;
                CloseCard(AimedCreature);
            }
        }

        private void CloseCard(WildCreature AimedCreature)
        {
            FightingSorcerer.BlankCardCount--;
            if (RandomHelper.Next(100) < GetOdds(AimedCreature))
            {
                WorldBursts.Add(CaptureEffect, CaptureAttempt.GetEffectPlace(AimedCreature.Body));
                ListCreature.Remove(AimedCreature);
                AimedCreature.GoIntoCard();
                Encounter.Leave(AimedCreature.Body);
                Habitat.LoseCreature();
                FightingSorcerer.GainExperience(Experience.GetCreatureEXP(AimedCreature.Body.Level, FightingSorcerer.Level));
                Habitat.Run.CaptureCreature();
                return;
            }

            DicFailureCountByCreature[AimedCreature]++;
            FightingSorcerer.Save();
            WorldBursts.Add(BreakEffect, CaptureAttempt.GetEffectPlace(AimedCreature.Body));
            Encounter.Action.ShowHit(AimedCreature.Body, "It broke free!", ActionHitText.Kinds.Defense);
            Encounter.Action.GetBrain(AimedCreature.Body).HastenDecision();
            if (AimedCreature.Body.CurrentHP <= AimedCreature.Body.MaxHP * DesperateShare && RandomHelper.Next(100) < DesperateRunPercent)
            {
                Encounter.Action.Pursuit.RunAway(AimedCreature.Body);
            }
        }

        private void LeaveFight(WildCreature LeavingCreature)
        {
            if (LeavingCreature.Body.CurrentHP <= 0)
            {
                LeavingCreature.Fall();
                Habitat.LoseCreature();
                int Gain = Math.Max(1, LeavingCreature.Body.Level) * MoneyPerLevel;
                FightingSorcerer.EarnMoney(Convert.ToUInt32(Gain));
                FightingSorcerer.GainExperience(Experience.GetCreatureEXP(LeavingCreature.Body.Level, FightingSorcerer.Level));
                FightingSorcerer.Body.Logs.AddLog("You found " + Gain + " cr on the " + LeavingCreature.Body.Name + ".");
                Habitat.Run.BeatCreature();
            }
            else if ((FightingSorcerer.Body.CurrentHP > 0 || IsCompanionStanding()) && LeavingCreature.Body.CurrentHP <= LeavingCreature.Body.MaxHP * HurtShare)
            {
                LeavingCreature.RunAwayForGood();
                Habitat.LoseCreature();
                FightingSorcerer.Save();
                Habitat.Run.LetCreatureEscape();
            }
            else
            {
                LeavingCreature.CalmDown();
            }
        }

        // Nothing heals wounds in this world, so the sorcerer gets all their strength back, unless nobody is left standing on their side.
        public void Finish(PlayerOverseer FightingPlayer)
        {
            if (FightingSorcerer.Body.CurrentHP <= 0 && !IsCompanionStanding())
            {
                MapManager.PushScreen(new DefeatScreen(new Defeat(MapManager, FightingPlayer, FightingSorcerer), FightingPlayer));
                Habitat.Run.LoseFight();
                return;
            }

            FightingSorcerer.Body.Combat.Dead = false;
            FightingSorcerer.Body.HealthRecovery.RecoverFully();
        }

        // One that still stands when the fight is over saved the sorcerer who fell.
        private bool IsCompanionStanding()
        {
            return FightingSorcerer.CompanionBody != null && FightingSorcerer.CompanionBody.CurrentHP > 0;
        }

        public void Draw(CustomSpriteBatch g, Camera3D Camera)
        {
            if (Encounter == null || Encounter.Ended)
            {
                return;
            }

            if (Attempt != null)
            {
                ActionHud.DrawSignAt(g, Camera, Attempt.Creature.Body, "Capturing...", Color.LightGreen, SignScale);
                return;
            }

            WildCreature WeakCreature = GetWeakCreature();
            if (WeakCreature == null)
            {
                return;
            }

            ActionHud.DrawSignAt(g, Camera, WeakCreature.Body, "Capture " + GetOdds(WeakCreature) + "%", Color.LightGreen, SignScale);
            string Hint = CaptureKeyNames + " captures the " + WeakCreature.Body.Name + "   Blank cards: " + FightingSorcerer.BlankCardCount;
            TextHelper.DrawTextMiddleAligned(g, Hint, new Vector2(g.GraphicsDevice.Viewport.Width / 2, 130), Color.LightGreen);
        }
    }
}
