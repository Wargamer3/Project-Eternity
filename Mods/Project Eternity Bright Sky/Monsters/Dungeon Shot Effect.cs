using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The shots of one effect on the floor, as the game's CSHOT_EFFECT runs them. Every monster firing this effect shares its slots:
    /// two, or six when the first monster to use it cannot be locked on. A shot fired while every slot flies is lost.
    /// The player's character has its own effects, of six slots, whose hits are left for the monsters to take.
    /// </summary>
    public class DungeonShotEffect
    {
        public enum CollisionResults { None, Player, Monster, Map }

        public const int SlotCount = 2;
        public const int NoLockOnSlotCount = 6;
        public const int PlayerSlotCount = 6;

        private const int PlayerTarget = 1;
        private const int MonsterTarget = 2;
        private const int BlowKind = 3;
        private const float PlayerReach = 6f;

        public readonly MonsterShot Definition;
        public readonly CharacterModel Model;
        public readonly DungeonShot[] ArrayShot;

        /// <summary>
        /// True for the player character's effect (CharaMainEffect): its hits are recorded for the monsters instead of tested on the player.
        /// </summary>
        public readonly bool IsFiredByPlayer;

        public DungeonShotEffect(MonsterShot Definition, CharacterModel Model, int ShotCount, bool IsFiredByPlayer)
        {
            this.Definition = Definition;
            this.Model = Model;
            this.IsFiredByPlayer = IsFiredByPlayer;
            ArrayShot = new DungeonShot[ShotCount];

            for (int S = 0; S < ShotCount; ++S)
            {
                ArrayShot[S] = new DungeonShot();
            }
        }

        /// <summary>
        /// CSHOT_EFFECT::Set: a free slot starts the shot at Start, flying toward Target at the speed of its first phase.
        /// A shot without a starting motion starts flying. A damage of -1 keeps the effect's damage. The shot hits every tick it can.
        /// Returns the shot, or null when every slot flies.
        /// </summary>
        public DungeonShot Fire(Vector3 Start, Vector3 Target, int DamageOverride)
        {
            return Fire(Start, Target, DamageOverride, false);
        }

        /// <summary>
        /// Fire, the shot starting in flight when IsInFlight is set, as Ruby's magic starts (Set with initial phase 1).
        /// </summary>
        public DungeonShot Fire(Vector3 Start, Vector3 Target, int DamageOverride, bool IsInFlight)
        {
            DungeonShot FreeShot = null;
            foreach (DungeonShot ActiveShot in ArrayShot)
            {
                if (!ActiveShot.IsActive)
                {
                    FreeShot = ActiveShot;
                    break;
                }
            }

            if (FreeShot == null)
            {
                return null;
            }

            FreeShot.Phase = MonsterShot.StartPhase;
            if (IsInFlight || Definition.ArrayMotion[MonsterShot.StartPhase] == MonsterShot.NoMotion)
            {
                FreeShot.Phase = MonsterShot.FlightPhase;
            }

            FreeShot.Rotation = Matrix.Identity;
            if (!Definition.IsStationary)
            {
                FreeShot.Velocity = Target - Start;
                if (FreeShot.Velocity.LengthSquared() > 0.000001f)
                {
                    FreeShot.Velocity.Normalize();
                }

                if (Definition.FacesFlight)
                {
                    FreeShot.Rotation = DungeonShot.GetFacingRotation(FreeShot.Velocity);
                }

                FreeShot.Velocity *= Definition.ArraySpeed[FreeShot.Phase];
            }

            if (FreeShot.Phase == MonsterShot.StartPhase)
            {
                SetPhaseMotion(FreeShot, true);
            }
            else
            {
                SetPhaseMotion(FreeShot, false);
            }

            FreeShot.Position = Start;
            FreeShot.Damage = Definition.Damage;
            if (DamageOverride != -1)
            {
                FreeShot.Damage = DamageOverride;
            }

            FreeShot.FlightTicksLeft = Definition.FlightTicks;
            FreeShot.HitWait = 0;
            FreeShot.HitWaitTicksLeft = 0;
            FreeShot.Character = 0;
            FreeShot.HitId = 0;
            FreeShot.Shooter = null;
            FreeShot.LoopPhase = DungeonShot.NoLoop;
            FreeShot.ParentFrame = string.Empty;
            FreeShot.Jitter = DungeonShot.NoJitter;
            FreeShot.IsSilent = false;
            FreeShot.IsActive = true;
            return FreeShot;
        }

        /// <summary>
        /// CSHOT_EFFECT::Set with a parent frame and SetLoop: a free slot holds the effect on the frame from its first phase, playing its
        /// motions up to LoopPhase, then looping that one, neither moving nor hitting until it is put out. Returns the shot, or null when every
        /// slot is taken.
        /// </summary>
        public DungeonShot Hold(string ParentFrame, int LoopPhase)
        {
            DungeonShot HeldShot = Fire(Vector3.Zero, Vector3.Zero, -1, false);
            if (HeldShot != null)
            {
                HeldShot.Velocity = Vector3.Zero;
                HeldShot.ParentFrame = ParentFrame;
                HeldShot.LoopPhase = LoopPhase;
            }

            return HeldShot;
        }

        /// <summary>
        /// CSHOT_EFFECT::EndEffect: every shot still starting or flying moves to its impact phase where it is.
        /// </summary>
        public void EndShots(List<DungeonBlast> ListBlast, DungeonSounds Sounds)
        {
            foreach (DungeonShot ActiveShot in ArrayShot)
            {
                if (ActiveShot.IsActive && ActiveShot.Phase < MonsterShot.ImpactPhase)
                {
                    MoveToPhase(ActiveShot, MonsterShot.ImpactPhase, ActiveShot.Position, ListBlast, Sounds, false);
                }
            }
        }

        /// <summary>
        /// Ends every shot, when a new floor starts.
        /// </summary>
        public void Clear()
        {
            foreach (DungeonShot ActiveShot in ArrayShot)
            {
                ActiveShot.IsActive = false;
            }
        }

        /// <summary>
        /// CSHOT_EFFECT::Step for each shot, then the step of its model when it is drawn.
        /// The starting motion hands over to the flight once it finishes, keeping the starting speed. A flying shot that meets the player,
        /// a monster or the floor moves to its impact phase; one whose flight runs out moves to its last phase. When its phase has a radius,
        /// the shot hits, then waits its hit wait before it hits again: a monster's hit reaches the player at once, the player's goes to
        /// ListShotHit for the monsters. The shot ends when its impact or last motion finishes, or when the next phase has no motion, exploding
        /// then if it explodes.
        /// </summary>
        public void Update(DungeonPlayer Player, DungeonCollision Collision, List<DungeonMonster> ListMonster, List<DungeonBlast> ListBlast,
            List<DungeonShotHit> ListShotHit)
        {
            List<DungeonPlayer> ListPlayer = new List<DungeonPlayer>();
            ListPlayer.Add(Player);
            Update(ListPlayer, Collision, ListMonster, ListBlast, ListShotHit);
        }

        public void Update(List<DungeonPlayer> ListPlayer, DungeonCollision Collision, List<DungeonMonster> ListMonster, List<DungeonBlast> ListBlast,
            List<DungeonShotHit> ListShotHit)
        {
            foreach (DungeonShot ActiveShot in ArrayShot)
            {
                if (ActiveShot.IsActive)
                {
                    UpdateShot(ActiveShot, ListPlayer, Collision, ListMonster, ListBlast, ListShotHit);
                }

                if (ActiveShot.IsActive)
                {
                    MonsterMotion DrawnMotion = Definition.GetPhaseMotion(ActiveShot.Phase);
                    if (DrawnMotion != null)
                    {
                        ActiveShot.AdvanceMotion(DrawnMotion);
                    }
                }
            }
        }

        private void UpdateShot(DungeonShot ActiveShot, List<DungeonPlayer> ListPlayer, DungeonCollision Collision, List<DungeonMonster> ListMonster,
            List<DungeonBlast> ListBlast, List<DungeonShotHit> ListShotHit)
        {
            MonsterMotion PhaseMotion = Definition.GetPhaseMotion(ActiveShot.Phase);
            if (PhaseMotion == null)
            {
                ActiveShot.IsActive = false;
                return;
            }

            float End = PhaseMotion.End;

            if (ActiveShot.LoopPhase != DungeonShot.NoLoop)
            {
                if (ActiveShot.Phase < ActiveShot.LoopPhase && IsAtMotionEnd(ActiveShot.MotionFrame, End, true))
                {
                    ++ActiveShot.Phase;
                    SetPhaseMotion(ActiveShot, false);
                }

                return;
            }

            if (ActiveShot.Phase == MonsterShot.StartPhase && IsAtMotionEnd(ActiveShot.MotionFrame, End, true))
            {
                ActiveShot.Phase = MonsterShot.FlightPhase;
                if (Definition.GetPhaseMotion(ActiveShot.Phase) == null)
                {
                    ActiveShot.IsActive = false;
                    return;
                }

                SetPhaseMotion(ActiveShot, false);
            }

            Vector3 HitPosition = ActiveShot.Position;
            CollisionResults Result = CollisionResults.None;
            float Radius = Definition.ArrayRadius[ActiveShot.Phase];

            if (ActiveShot.Phase < MonsterShot.ImpactPhase)
            {
                Result = CheckCollision(out HitPosition, ActiveShot.Position, ActiveShot.Velocity, Radius, ListPlayer, Collision, ListMonster);
            }

            if (Radius > 0f)
            {
                if (ActiveShot.HitWaitTicksLeft <= 0)
                {
                    if (IsFiredByPlayer)
                    {
                        ListShotHit.Add(new DungeonShotHit(HitPosition, Radius, ActiveShot.Damage, ActiveShot.Character, ActiveShot.HitId, ActiveShot.Flinches));
                    }
                    else
                    {
                        foreach (DungeonPlayer FloorPlayer in ListPlayer)
                        {
                            HitPlayer(ActiveShot, FloorPlayer, HitPosition, Radius);
                        }

                        if ((Definition.Target & MonsterTarget) != 0 && ActiveShot.Shooter != null)
                        {
                            ListShotHit.Add(new DungeonShotHit(HitPosition, Radius, ActiveShot.Damage, ActiveShot.Shooter, Definition.HitFlags));
                        }
                    }

                    ActiveShot.HitWaitTicksLeft = ActiveShot.HitWait;
                }
                else
                {
                    --ActiveShot.HitWaitTicksLeft;
                }
            }

            if (Result == CollisionResults.None)
            {
                ActiveShot.Position += ActiveShot.Velocity;

                if (ActiveShot.Phase == MonsterShot.FlightPhase && ActiveShot.FlightTicksLeft != -1)
                {
                    --ActiveShot.FlightTicksLeft;
                    if (ActiveShot.FlightTicksLeft == -1 && !MoveToPhase(ActiveShot, MonsterShot.ExpiredPhase, HitPosition, ListBlast, ListPlayer[0].Sounds, true))
                    {
                        return;
                    }
                }
            }
            else if (ActiveShot.Phase == MonsterShot.FlightPhase && !MoveToPhase(ActiveShot, MonsterShot.ImpactPhase, HitPosition, ListBlast, ListPlayer[0].Sounds, true))
            {
                return;
            }

            // The game compares the key frame shown now with the end of the motion the tick started with.
            if ((ActiveShot.Phase == MonsterShot.ImpactPhase || ActiveShot.Phase == MonsterShot.ExpiredPhase) && IsAtMotionEnd(ActiveShot.MotionFrame, End, false))
            {
                EndShot(ActiveShot, HitPosition, ListBlast, ListPlayer[0].Sounds);
            }
        }

        /// <summary>
        /// The move to the impact or the last phase: the shot ends if that phase has no motion, otherwise it plays the motion once at the phase's speed,
        /// with the phase's sound when IsSounded unless the shot is silent. Returns false when the shot ended.
        /// </summary>
        private bool MoveToPhase(DungeonShot ActiveShot, int Phase, Vector3 HitPosition, List<DungeonBlast> ListBlast, DungeonSounds Sounds, bool IsSounded)
        {
            ActiveShot.Phase = Phase;
            if (Definition.GetPhaseMotion(Phase) == null)
            {
                EndShot(ActiveShot, HitPosition, ListBlast, Sounds);
                return false;
            }

            SetPhaseMotion(ActiveShot, true);
            ActiveShot.SetSpeed(Definition.ArraySpeed[Phase]);
            int PhaseSound = Definition.ArraySound[Phase];
            if (PhaseSound != MonsterShot.NoSound && !ActiveShot.IsSilent && IsSounded)
            {
                Sounds.Play(PhaseSound);
            }

            return true;
        }

        private void SetPhaseMotion(DungeonShot ActiveShot, bool IsHeld)
        {
            MonsterMotion PhaseMotion = Definition.GetPhaseMotion(ActiveShot.Phase);
            if (PhaseMotion != null)
            {
                ActiveShot.SetMotion(Definition.ArrayMotion[ActiveShot.Phase], PhaseMotion.Start, IsHeld);
            }
        }

        private void EndShot(DungeonShot ActiveShot, Vector3 HitPosition, List<DungeonBlast> ListBlast, DungeonSounds Sounds)
        {
            ActiveShot.IsActive = false;

            if (!Definition.ExplodesAtEnd)
            {
                return;
            }

            DungeonBlast.AddBlast(ListBlast, HitPosition, Definition.BlastScale, Definition.BlastDamage, Definition.Target, Sounds);
        }

        /// <summary>
        /// The game's test for the last key frame of a motion: within one frame of its end, the end itself included or not.
        /// </summary>
        private static bool IsAtMotionEnd(float MotionFrame, float End, bool IsEndIncluded)
        {
            if (IsEndIncluded)
            {
                return MotionFrame >= End - 1f && MotionFrame <= End;
            }

            return MotionFrame >= End - 1f && MotionFrame < End;
        }

        /// <summary>
        /// The hit the shot records this tick (CCollisionData::Set), tested against the player at once. A blow throws the player along the
        /// shot's flight, or toward them from the shot when the phase does not move. Toan is then hurt as by a monster's damage sphere, with the
        /// shot's flags, but no monster owns the hit (the game sets shots with owner -1), so it never steals money.
        /// </summary>
        private void HitPlayer(DungeonShot ActiveShot, DungeonPlayer Player, Vector3 HitPosition, float Radius)
        {
            if (!Definition.CanHitPlayer || !Player.CanBeHit || !DungeonMonster.IsTouchingPlayer(Player, HitPosition, Radius))
            {
                return;
            }

            if (Definition.HitKind != BlowKind)
            {
                Player.ReceiveHit(ActiveShot.Damage, (DungeonPlayer.HitEffects)Definition.HitFlags, false, HitPosition, HitPosition, null);
                return;
            }

            Vector3 Throw = ActiveShot.Velocity;
            if (Definition.ArraySpeed[ActiveShot.Phase] <= 0f)
            {
                Throw = Player.Position - ActiveShot.Position;
            }

            Throw.Y = 0f;
            Player.ReceiveHit(ActiveShot.Damage, (DungeonPlayer.HitEffects)Definition.HitFlags, true, Player.Position - Throw, HitPosition, null);
        }

        /// <summary>
        /// The game's checkCollision for a shot: the player when the end of its move comes within 6 plus its radius of the top of their head,
        /// then a monster's body sphere it overlaps where it is, then the floor its move crosses. A floor piece it meets is struck.
        /// </summary>
        private CollisionResults CheckCollision(out Vector3 HitPosition, Vector3 Position, Vector3 Movement, float Radius, List<DungeonPlayer> ListPlayer,
            DungeonCollision Collision, List<DungeonMonster> ListMonster)
        {
            Vector3 Destination = Position + Movement;

            if (Definition.Target != MonsterTarget)
            {
                foreach (DungeonPlayer FloorPlayer in ListPlayer)
                {
                    Vector3 PlayerTop = FloorPlayer.Position + new Vector3(0f, FloorPlayer.Character.Height, 0f);
                    if (Vector3.Distance(PlayerTop, Destination) <= Radius + PlayerReach)
                    {
                        HitPosition = PlayerTop;
                        return CollisionResults.Player;
                    }
                }
            }

            if (Definition.Target != PlayerTarget)
            {
                foreach (DungeonMonster ActiveMonster in ListMonster)
                {
                    if (ActiveMonster.GetTouchedBodySphereCenter(Position, Radius, out HitPosition))
                    {
                        return CollisionResults.Monster;
                    }
                }
            }

            int PieceNumber;
            Vector3 HitNormal;
            if (Collision.GetSurfaceHit(Position, Movement, DungeonCollision.ShotMode, out HitPosition, out PieceNumber, out HitNormal))
            {
                Collision.StrikePiece(PieceNumber);
                return CollisionResults.Map;
            }

            HitPosition = Position;
            return CollisionResults.None;
        }
    }
}
