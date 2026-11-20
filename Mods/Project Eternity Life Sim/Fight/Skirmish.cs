using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum SkirmishSide { Hero, Monster, }

    public class SpellCard
    {
        public string Name = "";
        public string TraitRelativePath = "";
        public Trait Spell;
        public int Actions = 2;
        public int BaseRank = 1;
        public float RangeFeet;
        public bool Cantrip;
        public bool StationaryCasting;
    }

    public class FormCard
    {
        public string Name = "";
        public int ArmorClass = 10;
        public int SpeedFeet = 25;
        public Weapon Strike;
        public PlayerCharacter Who;
    }

    public class SkirmishZone
    {
        public PlayerCharacter Owner;
        public Vector3 Position;
        public float Feet;
        public Trait Effect;
        public int Rank = 1;
        public int AutomaticCount = 1;
        public bool HalveHeal;
        public bool Renewed;
    }

    public class Skirmish
    {
        public readonly List<PlayerCharacter> Bodies;
        public readonly List<PlayerCharacter> Order;
        public readonly List<SkirmishZone> Zones;
        public readonly List<FormCard> Forms;
        public readonly List<PlayerCharacter> Summoned;
        public int Turn;
        public int Round = 1;
        public string LastResult = "";
        public StrikeDegree? LastDegree;
        public int LastDamage;
        public int LastPenalty;
        public int NextFlatCheck;
        public bool InReaction;
        int OpeningReturn = -1;
        int OpeningSlot = -1;

        public readonly Strike Strikes;
        public readonly Activities Actions;
        public readonly Spellcast Spells;
        public readonly CombatRelations Relations;
        public bool HasBegun { get; private set; }
        public bool IsComplete { get; private set; }

        public PlayerCharacter Active
        {
            get
            {
                if (Turn < 0 || Turn >= Order.Count)
                {
                    return null;
                }

                return Order[Turn];
            }
        }

        public Skirmish(CombatRelations Relations = null)
        {
            Bodies = new List<PlayerCharacter>();
            Order = new List<PlayerCharacter>();
            Zones = new List<SkirmishZone>();
            Forms = new List<FormCard>();
            Summoned = new List<PlayerCharacter>();
            if (Relations != null)
            {
                this.Relations = Relations;
            }
            else
            {
                this.Relations = new CombatRelations();
            }
            Strikes = new Strike(this);
            Actions = new Activities(this);
            Spells = new Spellcast(this);
        }

        public void Add(PlayerCharacter Body)
        {
            if (Body == null)
            {
                return;
            }

            if (HasBegun && Body.Owner == null && !Body.SkipTurn)
            {
                throw new InvalidOperationException("A new combatant must be explicitly excluded from the current initiative order.");
            }

            if (!Bodies.Contains(Body))
            {
                Bodies.Add(Body);
            }
        }









        public void Begin(int[] Rolls)
        {
            if (HasBegun)
            {
                throw new InvalidOperationException("Initiative has already begun.");
            }

            HasBegun = true;
            IsComplete = false;
            Round = 1;
            Order.Clear();
            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter Body = Bodies[B];
                if (Body.SkipTurn || Body.Owner != null || Body.Dead || Body.CurrentHP <= 0 && Body.DyingValue <= 0)
                {
                    continue;
                }

                int Roll = 0;
                if (Rolls != null && B < Rolls.Length)
                {
                    Roll = Rolls[B];
                }

                Body.Initiative = Roll + Body.Perception;
                Order.Add(Body);
            }

            Dictionary<PlayerCharacter, int> DicInitiativeOrder = new Dictionary<PlayerCharacter, int>();
            for (int B = 0; B < Bodies.Count; B++)
            {
                DicInitiativeOrder[Bodies[B]] = B;
            }

            Order.Sort(delegate (PlayerCharacter First, PlayerCharacter Second)
            {
                int InitiativeComparison = Second.Initiative.CompareTo(First.Initiative);
                if (InitiativeComparison != 0)
                {
                    return InitiativeComparison;
                }
                else
                {
                    return DicInitiativeOrder[First].CompareTo(DicInitiativeOrder[Second]);
                }
            });

            Turn = 0;
            if (Active == null || !HasLivingHostilePair())
            {
                Complete();
                return;
            }

            if (Active != null)
            {
                StartTurn(Active);
            }
        }

        public void OfferOpening(PlayerCharacter Who)
        {
            if (!HasBegun || IsComplete || Who == null || Active == Who)
            {
                return;
            }

            int Slot = Order.IndexOf(Who);
            if (Slot < 0)
            {
                return;
            }

            OpeningReturn = Turn;
            OpeningSlot = Slot;
            Turn = Slot;
            StartTurn(Who);
            LastResult = Who.Name + " starts. " + Who.ActionsLeft + " actions.";
        }


        public void EndTurn()
        {
            if (!HasBegun || IsComplete || Active == null)
            {
                return;
            }

            PlayerCharacter Who = Active;
            if (Who != null)
            {
                Who.TickEndConditions();
                TickPersistent(Who, 0, 0);
                Who.OffGuardMelee = false;
                Who.OffGuardMeleeFrom = null;
            }

            for (int Z = 0; Z < Zones.Count; Z++)
            {
                if (Zones[Z].Owner != Who)
                {
                    continue;
                }

                if (!Zones[Z].Renewed)
                {
                    Zones.RemoveAt(Z);
                    Z--;
                    continue;
                }

                Zones[Z].Renewed = false;
            }

            if (!HasLivingHostilePair())
            {
                Complete();
                return;
            }

            int PreviousTurn = Turn;
            if (OpeningReturn >= 0)
            {
                PreviousTurn = OpeningReturn - 1;
                OpeningReturn = -1;
            }

            for (int Offset = 1; Offset <= Order.Count; Offset++)
            {
                int NextTurn = (PreviousTurn + Offset) % Order.Count;
                if (NextTurn == OpeningSlot)
                {
                    OpeningSlot = -1;
                    continue;
                }

                if (!Order[NextTurn].Dead && (Order[NextTurn].CurrentHP > 0 || Order[NextTurn].DyingValue > 0))
                {
                    if (NextTurn <= PreviousTurn)
                    {
                        Round++;
                    }

                    Turn = NextTurn;
                    StartTurn(Active);
                    if (Active.CurrentHP > 0)
                    {
                        LastResult = Active.Name + " starts. " + Active.ActionsLeft + " actions.";
                    }

                    return;
                }
            }

            Complete();
        }

        private bool HasLivingHostilePair()
        {
            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter First = Bodies[B];
                if (First.CurrentHP <= 0)
                {
                    continue;
                }

                for (int J = B + 1; J < Bodies.Count; J++)
                {
                    PlayerCharacter Second = Bodies[J];
                    if (Second.CurrentHP > 0 && Relations.IsHostile(First, Second))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void Complete()
        {
            IsComplete = true;
            Turn = -1;
            LastResult = "Combat ended.";
        }


        public void StartTurn(PlayerCharacter Who)
        {
            if (Who == null || Who.Dead)
            {
                return;
            }

            if (Who.CurrentHP <= 0)
            {
                if (Who.DyingValue > 0)
                {
                    LastResult = FightRoll.ResolveRecoveryCheck(Who, RandomHelper.Next(20) + 1);
                }

                return;
            }

            int Lost = Who.ActionLoss();
            if (Lost >= 3)
            {
                Who.ActionsLeft = 0;
            }
            else
            {
                Who.ActionsLeft = 3 - Lost;
            }
            Who.StrikesThisTurn = 0;
            Who.Attacked = false;
            Who.FlourishUsed = false;
            Who.Swapped = false;
            Who.CircumstanceArmor = 0;
            Who.RaisedShield = false;
            Who.ReachBonusFeet = 0;
            if (Who.LosesReaction())
            {
                Who.ReactionLeft = 0;
            }
            else
            {
                Who.ReactionLeft = 1;
            }
            if (string.IsNullOrEmpty(Who.ExtraReaction))
            {
                Who.ExtraReactionLeft = 0;
            }
            else
            {
                Who.ExtraReactionLeft = 1;
            }
            for (int B = 0; B < Bodies.Count; B++)
            {
                Bodies[B].ReleaseFrom(Who);
            }

            if (Who.Companion != null)
            {
                if (Who.Companion.CompanionRank >= 1)
                {
                    Who.Companion.ActionsLeft = 1;
                }
                else
                {
                    Who.Companion.ActionsLeft = 0;
                }
            }

            Spells.TickZones(Who);
        }


        public void Stride(PlayerCharacter Who, Vector3 Dest)
        {
            if (Who == null || Who.ActionsLeft < 1 || Who.CurrentHP <= 0)
            {
                LastResult = "No actions left.";
                return;
            }

            Move(Who, Dest, Who.SpeedFeet - Who.SpeedPenaltyFeet);
            Who.ActionsLeft--;
            Scuttle(Who);
            LastResult = Who.Name + " strides.";
        }


        public void Move(PlayerCharacter Who, Vector3 Dest, float Feet)
        {
            if (Who == null)
            {
                return;
            }

            float Budget = PracticeMath.ToUnits(Feet);
            if (Budget < 0f)
            {
                Budget = 0f;
            }

            Vector3 Delta = Dest - Who.Position;
            Delta.Z = 0f;
            float Length = Delta.Length();
            if (Length > Budget && Length > 0.001f)
            {
                Dest = Who.Position + Delta * (Budget / Length);
            }

            Dest.Z = Who.Position.Z;
            Who.Position = Dest;
        }


        public void Step(PlayerCharacter Who, Vector3 Dest)
        {
            Move(Who, Dest, 5f);
        }




        public void MonsterAct(PlayerCharacter Monster, int Natural, int DieFace)
        {
            if (Monster != null && Monster.Charmed)
            {
                LastResult = "Charmed.";
                return;
            }

            PlayerCharacter Foe = NearestHostile(Monster);
            if (Monster == null || Foe == null)
            {
                LastResult = "No target.";
                return;
            }

            float Distance = Vector3.Distance(Monster.Position, Foe.Position);
            Weapon Melee = null;
            Weapon Bow = null;
            List<Weapon> ListHands = FightRoll.WeaponsOf(Monster);
            for (int H = 0; H < ListHands.Count; H++)
            {
                Weapon Attack = ListHands[H];
                if (Attack == null)
                {
                    continue;
                }

                if (Attack.WeaponType == Weapon.WeaponTypes.Range && Bow == null)
                {
                    Bow = Attack;
                }

                if (Attack.WeaponType != Weapon.WeaponTypes.Range && Melee == null)
                {
                    Melee = Attack;
                }
            }

            if (Melee != null && Distance <= PracticeMath.ToUnits(Melee.FarRange / PracticeMath.FeetToMeters))
            {
                Strikes.Make(Monster, Foe, Melee, Natural, DieFace);
                return;
            }

            if (Bow != null && Distance <= PracticeMath.ToUnits(Bow.FarRange / PracticeMath.FeetToMeters))
            {
                Strikes.Make(Monster, Foe, Bow, Natural, DieFace);
                return;
            }

            Stride(Monster, Foe.Position);
        }



















        public void RaiseShield(PlayerCharacter Who)
        {
            if (Who == null || Who.CurrentHP <= 0 || Who.ActionsLeft < 1)
            {
                return;
            }

            Who.ActionsLeft--;
            Who.RaisedShield = true;
            Who.BlockHardness = Who.ShieldHardness;
            LastResult = "Shield raised.";
        }


        public int ShieldBlock(PlayerCharacter Who, PlayerCharacter Attacker, int Damage)
        {
            if (Who == null || Who.BlockHardness <= 0 || !SpendReaction(Who, "Shield Block"))
            {
                return Damage;
            }

            int Left = Damage - Who.BlockHardness;
            if (Left < 0)
            {
                Left = 0;
            }

            Who.RaisedShield = false;
            Who.CircumstanceArmor = 0;
            if (Who.BreakPackets.Count > 0 && Attacker != null && Vector3.Distance(Who.Position, Attacker.Position) <= PracticeMath.ToUnits(5f))
            {
                int Shard = FightRoll.PacketAmount(Who.BreakPackets[0], 4, false);
                Shard = FightRoll.BasicAmount(Shard, PracticeMath.Degree(10, Attacker.Reflex, 0, 10 + Spells.SpellBonus(Who)));
                FightRoll.ApplyHurt(Attacker, Shard);
            }

            Who.BreakPackets.Clear();
            LastResult = "Shield block. " + Left + " gets through.";
            return Left;
        }















        internal int OfferDefense(PlayerCharacter Target, string Trigger)
        {
            if (Target == null)
            {
                return 0;
            }

            StrikeRoll Roll = DefenseRoll(Target, Trigger);

            if (Roll.SpendReaction && (Roll.GrantArmor > 0 || Roll.StepFeet > 0 || Roll.RaiseShield))
            {
                SpendReaction(Target, "Defense");
            }

            if (Roll.RaiseShield)
            {
                Target.RaisedShield = true;
            }

            if (Roll.StepFeet > 0)
            {
                Vector3 Stepped = Target.Position;
                Stepped.X += PracticeMath.ToUnits(Roll.StepFeet);
                Target.Position = Stepped;
            }

            if (Roll.FreeStrike && !InReaction)
            {
                InReaction = true;
                int Made = Target.StrikesThisTurn;
                Target.StrikesThisTurn = 0;
                PlayerCharacter Foe = NearestHostile(Target);
                if (Foe != null)
                {
                    Strikes.Make(Target, Foe, Target.CurrentWeapon(), 10, 4, false, "Nimble Strike", true);
                }

                Target.StrikesThisTurn = Made;
                InReaction = false;
            }

            return DefenseBonus(Target, Roll);
        }

        internal int EstimateDefenseBonus(PlayerCharacter Target, string Trigger)
        {
            if (Target == null)
            {
                return 0;
            }

            return DefenseBonus(Target, DefenseRoll(Target, Trigger));
        }

        private static StrikeRoll DefenseRoll(PlayerCharacter Target, string Trigger)
        {
            StrikeRoll Roll = new StrikeRoll();
            Roll.Trigger = Trigger;
            Roll.ReactionAvailable = Target.ReactionLeft > 0 || Target.ExtraReactionLeft > 0;
            FightRoll.RunTraits(Target.Feats, Roll);
            if (Trigger == "Ranged")
            {
                Roll.Trigger = "Targeted";
                FightRoll.RunTraits(Target.Feats, Roll);
            }

            return Roll;
        }

        private static int DefenseBonus(PlayerCharacter Target, StrikeRoll Roll)
        {
            int Bonus;
            if (Target.RaisedShield || Roll.RaiseShield)
            {
                Bonus = Target.ShieldBonus;
            }
            else
            {
                Bonus = 0;
            }
            if (Target.CircumstanceArmor > Bonus)
            {
                Bonus = Target.CircumstanceArmor;
            }

            if (Roll.GrantArmor > Bonus)
            {
                Bonus = Roll.GrantArmor;
            }

            return Bonus;
        }


        internal int OfferBlock(PlayerCharacter Target, int Damage, PlayerCharacter Attacker)
        {
            if (Target == null || Damage <= 0)
            {
                return Damage;
            }

            if (Target.BlockHardness > 0 && (Target.RaisedShield || Target.CircumstanceArmor > 0))
            {
                return ShieldBlock(Target, Attacker, Damage);
            }

            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter Ally = Bodies[B];
                if (Ally == Target || Ally.CurrentHP <= 0 || !Relations.IsAllied(Ally, Target))
                {
                    continue;
                }

                if (Vector3.Distance(Ally.Position, Target.Position) > PracticeMath.ToUnits(5f))
                {
                    continue;
                }

                if (!Actions.HasActivity(Ally, "Shield Warden") || Ally.BlockHardness <= 0)
                {
                    continue;
                }

                return ShieldBlock(Ally, Attacker, Damage);
            }

            return Damage;
        }


        internal void OfferStrikeBack(PlayerCharacter Defender, PlayerCharacter Attacker, int DieFace)
        {
            if (InReaction || Defender == null)
            {
                return;
            }

            StrikeRoll Roll = new StrikeRoll();
            Roll.Trigger = "CriticalFailure";
            FightRoll.RunTraits(Defender.Feats, Roll);
            if (!Roll.StrikeBack || !SpendReaction(Defender, "Strike Back"))
            {
                return;
            }

            InReaction = true;
            Strikes.Make(Defender, Attacker, Defender.CurrentWeapon(), 12, DieFace, false, "Quick Reversal", false);
            InReaction = false;
        }


        internal void Scuttle(PlayerCharacter Mover)
        {
            if (Mover == null)
            {
                return;
            }

            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter Ally = Bodies[B];
                if (Ally == Mover || Ally.CurrentHP <= 0 || Ally.ReactionLeft <= 0 || !Relations.IsAllied(Ally, Mover))
                {
                    continue;
                }

                if (Vector3.Distance(Ally.Position, Mover.Position) > PracticeMath.ToUnits(5f))
                {
                    continue;
                }

                StrikeRoll Roll = new StrikeRoll();
                Roll.Trigger = "AllyMoved";
                Roll.ReactionAvailable = true;
                FightRoll.RunTraits(Ally.Feats, Roll);
                float Feet = Roll.StepFeet;
                if (Feet <= 0f && FightRoll.Named(Ally, "Goblin Scuttle"))
                {
                    Feet = 5f;
                }

                if (Feet > 0f && SpendReaction(Ally, "Step"))
                {
                    Vector3 Stepped = Ally.Position;
                    Stepped.X += PracticeMath.ToUnits(Feet);
                    Ally.Position = Stepped;
                }
            }
        }


        internal void Note(PlayerCharacter Who, string Trigger)
        {
            StrikeRoll Roll = new StrikeRoll();
            Roll.Trigger = Trigger;
            FightRoll.RunTraits(Who.Feats, Roll);
            if (Roll.NextDamage > 0)
            {
                Who.NextDamage = Roll.NextDamage;
                Who.NextDamageGroup = Roll.NextDamageGroup;
            }
        }



        internal bool SpendReaction(PlayerCharacter Who, string Use)
        {
            if (Who == null || Who.CurrentHP <= 0)
            {
                return false;
            }

            if (Who.ExtraReactionLeft > 0 && (Who.ExtraReaction == Use || Who.ExtraReaction == "Shield Block" && Use == "Shield Block"))
            {
                Who.ExtraReactionLeft--;
                return true;
            }

            if (Who.ReactionLeft > 0)
            {
                Who.ReactionLeft--;
                return true;
            }

            return false;
        }


        internal int ArmorOf(PlayerCharacter Target, int Ignore, int DefenseBonus)
        {
            int Circumstance = DefenseBonus;
            if (Ignore > 0)
            {
                Circumstance -= Ignore;
                if (Circumstance < 0)
                {
                    Circumstance = 0;
                }
            }

            int Base;
            if (Target.PrintedArmor)
            {
                Base = Target.AC;
            }
            else
            {
                Base = PracticeMath.GearArmorClass(Target.DEX, Target.DexCap, Target.ItemArmor, Target.ArmorProficiency, 0);
            }
            if (Target.Form != null)
            {
                Base = Target.Form.ArmorClass;
            }

            int Penalty = Target.CircumstancePenalty("AC");
            if (Target.OffGuardMelee && Penalty < 2)
            {
                Penalty = 2;
            }

            return Base + Circumstance - Penalty - Target.StatusPenalty("AC");
        }


        internal bool TargetOffGuard(PlayerCharacter Actor, PlayerCharacter Target, bool Ranged)
        {
            if (Target.OffGuard || Target.Prone || Target.Grabbed)
            {
                return true;
            }

            if (Target.OffGuardMelee && !Ranged && Target.OffGuardMeleeFrom == Actor)
            {
                return true;
            }

            return IsFlanked(Target, Actor);
        }


        public bool IsFlanked(PlayerCharacter Target, PlayerCharacter Actor)
        {
            if (Target == null || Actor == null)
            {
                return false;
            }

            Vector3 ToActor = Actor.Position - Target.Position;
            ToActor.Z = 0f;
            if (ToActor.LengthSquared() < 0.01f || Vector3.Distance(Actor.Position, Target.Position) > PracticeMath.ToUnits(5f))
            {
                return false;
            }

            ToActor.Normalize();
            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter Other = Bodies[B];
                if (Other == Actor || Other.CurrentHP <= 0 || !Relations.IsAllied(Other, Actor))
                {
                    continue;
                }

                if (Vector3.Distance(Other.Position, Target.Position) > PracticeMath.ToUnits(5f))
                {
                    continue;
                }

                Vector3 ToOther = Other.Position - Target.Position;
                ToOther.Z = 0f;
                if (ToOther.LengthSquared() < 0.01f)
                {
                    continue;
                }

                ToOther.Normalize();
                if (Vector3.Dot(ToActor, ToOther) < -0.5f)
                {
                    return true;
                }
            }

            return false;
        }













        public int TickPersistent(PlayerCharacter Who, int Flat, int DieFace)
        {
            if (Who == null || Who.Persistent.Count == 0)
            {
                return 0;
            }

            int Check = Flat;
            if (Check < 1 || Check > 20)
            {
                Check = RandomHelper.Next(20) + 1;
            }

            int Damage = 0;
            for (int P = Who.Persistent.Count - 1; P >= 0; P--)
            {
                DamagePacket Packet = Who.Persistent[P];
                int Amount = FightRoll.ApplyResistance(Who, Packet.Type, FightRoll.PacketAmount(Packet, DieFace, false));
                FightRoll.ApplyHurt(Who, Amount, Packet.Nonlethal);
                Damage += Amount;
                if (Check >= 15)
                {
                    Who.Persistent.RemoveAt(P);
                }
            }

            if (Who.Persistent.Count == 0)
            {
                Who.PersistentDamageRemaining = 0;
            }

            if (Damage > 0)
            {
                LastDamage = Damage;
            }

            return Damage;
        }








        public PlayerCharacter NearestHostile(PlayerCharacter From)
        {
            PlayerCharacter Best = null;
            float Score = float.MaxValue;
            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter Body = Bodies[B];
                if (Body == null || Body.CurrentHP <= 0 || !Relations.IsHostile(From, Body))
                {
                    continue;
                }

                float Distance = Vector3.Distance(From.Position, Body.Position);
                if (Distance < Score)
                {
                    Score = Distance;
                    Best = Body;
                }
            }

            return Best;
        }





    }
}
