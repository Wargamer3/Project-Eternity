using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Activities
    {
        readonly Skirmish Field;

        public Activities(Skirmish Field)
        {
            this.Field = Field;
        }

        public void SuddenCharge(PlayerCharacter Actor, PlayerCharacter Target, int Natural, int DieFace)
        {
            if (!HasActivity(Actor, "Sudden Charge") || Actor.Combat.ActionsLeft < 2 || !TryFlourish(Actor))
            {
                return;
            }

            if (Target != null)
            {
                Field.Move(Actor, Target.Position, (Actor.Combat.SpeedFeet - Actor.Combat.SpeedPenaltyFeet) * 2f);
                Field.Scuttle(Actor);
            }

            Actor.Combat.ActionsLeft -= 2;
            Field.Strikes.Make(Actor, Target, Actor.Combat.CurrentWeapon(), Natural, DieFace, false, "Sudden Charge", false);
        }

        public void FlingingCharge(PlayerCharacter Actor, PlayerCharacter Target, int Natural, int DieFace)
        {
            if (!HasActivity(Actor, "Flinging Charge") || Actor.Combat.ActionsLeft < 2 || !TryFlourish(Actor))
            {
                return;
            }

            if (Target != null)
            {
                Field.Move(Actor, Target.Position, (Actor.Combat.SpeedFeet - Actor.Combat.SpeedPenaltyFeet) * 2f);
            }

            Actor.Combat.ActionsLeft -= 2;
            Weapon Thrown = FightRoll.CopyWeapon(Actor.Combat.CurrentWeapon());
            if (Thrown != null)
            {
                Thrown.WeaponType = Weapon.WeaponTypes.Range;
                Thrown.FarRange = 10f * PracticeMath.FeetToMeters;
            }

            int Damage = Field.Strikes.Make(Actor, Target, Thrown, Natural, DieFace, false, "Flinging Charge", false);
            if (Damage > 0 && Target != null)
            {
                Target.Combat.OffGuardMelee = true;
                Target.Combat.OffGuardMeleeFrom = Actor;
            }
        }

        public void StepAndStrike(PlayerCharacter Actor, PlayerCharacter Target, Vector3 StepTo, int Natural, int DieFace, string Activity)
        {
            if (!HasActivity(Actor, Activity) || Actor.Combat.ActionsLeft < 1 || !TryFlourish(Actor))
            {
                return;
            }

            Field.Step(Actor, StepTo);
            Field.Strikes.Make(Actor, Target, Actor.Combat.CurrentWeapon(), Natural, DieFace, true, Activity, false);
        }

        public void Swipe(PlayerCharacter Actor, PlayerCharacter First, PlayerCharacter Second, int FirstNatural, int SecondNatural, int DieFace)
        {
            if (!HasActivity(Actor, "Swipe") || Actor.Combat.ActionsLeft < 1 || !TryFlourish(Actor))
            {
                return;
            }

            Weapon Attack = Actor.Combat.CurrentWeapon();
            Field.Strikes.Make(Actor, First, Attack, FirstNatural, DieFace, true, "Swipe", true);
            Field.Strikes.Make(Actor, Second, Attack, SecondNatural, DieFace, false, "Swipe", true);
            Actor.Combat.StrikesThisTurn += 2;
        }

        public void SlamDown(PlayerCharacter Actor, PlayerCharacter Target, int StrikeNatural, int TripNatural, int DieFace)
        {
            if (!HasActivity(Actor, "Slam Down") || Actor.Combat.ActionsLeft < 1 || !TryFlourish(Actor))
            {
                return;
            }

            int Damage = Field.Strikes.Make(Actor, Target, Actor.Combat.CurrentWeapon(), StrikeNatural, DieFace, true, "Slam Down", true);
            Actor.Combat.StrikesThisTurn++;
            if (Damage <= 0 || Target == null)
            {
                return;
            }

            StrikeRoll Probe = new StrikeRoll();
            Probe.Activity = "Slam Down";
            Probe.Trigger = "Strike";
            FightRoll.RunTraits(Actor.Combat.Feats, Probe);
            bool Crit = Probe.TripIsCritical;
            if (!Crit)
            {
                int DC = 10 + Target.Combat.Reflex;
                StrikeDegree Trip = PracticeMath.Degree(TripNatural, Actor.Combat.Athletics, 0, DC);
                Crit = Trip == StrikeDegree.CriticalSuccess;
                if (Trip != StrikeDegree.Success && Trip != StrikeDegree.CriticalSuccess)
                {
                    Field.LastResult = "Trip fails.";
                    Actor.Combat.StrikesThisTurn++;
                    return;
                }
            }

            Target.Combat.Prone = true;
            Target.Combat.OffGuard = true;
            if (Crit)
            {
                string SelectedText;

                if (Actor.Combat.CurrentWeapon() == null)
                {
                    SelectedText = "1d6";
                }
                else
                {
                    SelectedText = Actor.Combat.CurrentWeapon().Damage;
                }

                DamageExpression Dice = PracticeMath.ParseDamage(SelectedText);
                int Extra;
                if (Dice.Faces < 1)
                {
                    Extra = 6;
                }
                else
                {
                    Extra = Dice.Faces;
                }
                FightRoll.ApplyHurt(Target, Extra);
                Field.LastDamage += Extra;
            }

            Actor.Combat.StrikesThisTurn++;
            Field.LastResult = "Trip. " + Target.Name + " is prone.";
        }

        public void ViciousSwing(PlayerCharacter Actor, PlayerCharacter Target, int Natural, int DieFace)
        {
            if (!HasActivity(Actor, "Vicious Swing") || Actor.Combat.ActionsLeft < 2)
            {
                Field.LastResult = "No actions left.";
                return;
            }

            Actor.Combat.ActionsLeft--;
            Field.Strikes.Make(Actor, Target, Actor.Combat.CurrentWeapon(), Natural, DieFace, true, "Vicious Swing", false);
        }

        public void CombatGrab(PlayerCharacter Actor, PlayerCharacter Target, int Natural, int DieFace)
        {
            if (!HasActivity(Actor, "Combat Grab"))
            {
                return;
            }

            int Damage = Field.Strikes.Make(Actor, Target, Actor.Combat.CurrentWeapon(), Natural, DieFace, true, "Combat Grab", false);
            if (Damage > 0 && Actor.Combat.HandsFree > 0 && Target != null)
            {
                Target.Combat.Grabbed = true;
                Target.Combat.OffGuard = true;
            }
        }

        public void Lunge(PlayerCharacter Actor)
        {
            if (!HasActivity(Actor, "Lunge") || Actor.Combat.ActionsLeft < 1)
            {
                return;
            }

            Actor.Combat.ActionsLeft--;
            Actor.Combat.ReachBonusFeet = 5;
            Field.LastResult = "Lunge.";
        }

        public void SnaggingStrike(PlayerCharacter Actor, PlayerCharacter Target, int Natural, int DieFace)
        {
            if (!HasActivity(Actor, "Snagging Strike"))
            {
                return;
            }

            int Damage = Field.Strikes.Make(Actor, Target, Actor.Combat.CurrentWeapon(), Natural, DieFace, true, "Snagging Strike", false);
            if (Damage > 0 && Target != null)
            {
                Target.Combat.OffGuard = true;
                Target.Combat.OffGuardFrom = Actor;
            }
        }

        public void LightningSwap(PlayerCharacter Actor)
        {
            if (!HasActivity(Actor, "Lightning Swap") || Actor.Combat.Swapped || Actor.Combat.OtherWeapon == null)
            {
                return;
            }

            Weapon Held = Actor.Combat.Weapon;
            Actor.Combat.Weapon = Actor.Combat.OtherWeapon;
            Actor.Combat.OtherWeapon = Held;
            Actor.Combat.Swapped = true;
            string LastResultAdjustment;

            if (Actor.Combat.Weapon == null)
            {
                LastResultAdjustment = "empty";
            }
            else
            {
                LastResultAdjustment = Actor.Combat.Weapon.Name;
            }

            Field.LastResult = "Swapped to " + (LastResultAdjustment) + ".";
        }

        public void Reload(PlayerCharacter Actor)
        {
            if (Actor == null || Actor.Combat.ActionsLeft < 1)
            {
                return;
            }

            Actor.Combat.ActionsLeft--;
            Actor.Combat.Loaded = true;
            Field.Note(Actor, "Reload");
            Field.LastResult = "Reloaded.";
        }

        public void RunningReload(PlayerCharacter Actor, Vector3 Dest)
        {
            if (!HasActivity(Actor, "Running Reload") || Actor.Combat.ActionsLeft < 1)
            {
                return;
            }

            Field.Move(Actor, Dest, Actor.Combat.SpeedFeet);
            Actor.Combat.ActionsLeft--;
            Actor.Combat.Loaded = true;
            Field.Note(Actor, "Reload");
            Field.LastResult = "Running reload.";
        }

        public void HuntPrey(PlayerCharacter Actor, PlayerCharacter Prey)
        {
            if (!HasActivity(Actor, "Hunt Prey") || Actor.Combat.ActionsLeft < 1)
            {
                return;
            }

            Actor.Combat.ActionsLeft--;
            Actor.Combat.Prey = Prey;
            Field.Note(Actor, "Hunt Prey");
            string LastResultAdjustment2;

            if (Prey == null)
            {
                LastResultAdjustment2 = "nothing";
            }
            else
            {
                LastResultAdjustment2 = Prey.Name;
            }

            Field.LastResult = "Hunting " + (LastResultAdjustment2) + ".";
        }

        public void HuntersAim(PlayerCharacter Actor, PlayerCharacter Target, int Natural, int DieFace)
        {
            if (!HasActivity(Actor, "Hunter's Aim") || Actor.Combat.ActionsLeft < 2 || Actor.Combat.Prey != Target)
            {
                Field.LastResult = "No prey.";
                return;
            }

            Actor.Combat.ActionsLeft--;
            Field.Strikes.Make(Actor, Target, Actor.Combat.CurrentWeapon(), Natural, DieFace, true, "Hunter's Aim", false);
        }

        public void DeadlyAim(PlayerCharacter Actor, PlayerCharacter Target, int Natural, int DieFace)
        {
            if (!HasActivity(Actor, "Deadly Aim") || Actor.Combat.ActionsLeft < 1 || Actor.Combat.Prey != Target || !Actor.Combat.Attacked)
            {
                Field.LastResult = "Press needs an attack first.";
                return;
            }

            Field.Strikes.Make(Actor, Target, Actor.Combat.CurrentWeapon(), Natural, DieFace, true, "Deadly Aim", false);
        }

        public void Command(PlayerCharacter Ranger)
        {
            if (Ranger == null || Ranger.Combat.Companion == null || Ranger.Combat.ActionsLeft < 1)
            {
                return;
            }

            Ranger.Combat.ActionsLeft--;
            Ranger.Combat.Companion.Combat.ActionsLeft = 2;
            Field.LastResult = "Command " + Ranger.Combat.Companion.Name + ".";
        }

        public void Hide(PlayerCharacter Who)
        {
            if (HasActivity(Who, "Camouflage"))
            {
                Who.Combat.Concealed = true;
                Field.LastResult = "Hidden.";
            }
        }

        public bool HasActivity(PlayerCharacter Who, string Name)
        {
            if (Who == null || string.IsNullOrEmpty(Name))
            {
                return false;
            }

            StrikeRoll Roll = new StrikeRoll();
            Roll.Trigger = "List";
            FightRoll.RunTraits(Who.Combat.Feats, Roll);
            for (int A = 0; A < Roll.Activities.Count; A++)
            {
                if (Roll.Activities[A] == Name)
                {
                    return true;
                }
            }

            return false;
        }

        bool TryFlourish(PlayerCharacter Who)
        {
            if (Who == null || Who.Combat.FlourishUsed)
            {
                Field.LastResult = "Flourish already used.";
                return false;
            }

            Who.Combat.FlourishUsed = true;
            return true;
        }

    }
}
