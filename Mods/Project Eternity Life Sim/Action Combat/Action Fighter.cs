using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What one combatant is doing in an action fight, and since when: ready, announcing an attack, striking, coming back from it, dodging, thrown off its balance, getting up, or
    // performing a spell, a feat or a shot. A guard is held while the body is ready. The commands of a player and the AI drive it the same way.
    public sealed class ActionFighter
    {
        public enum Stages { Ready, Announce, Strike, Recover, Dodge, Stagger, Rise, Perform }

        public const double DodgeSeconds = .45d;
        // How long a dodge can't be hit, from its start.
        private const double EvadingSeconds = .32d;
        private const float DodgeMeters = 3.2f;
        // A guard raised this short a time before the blow turns it aside.
        private const double ParrySeconds = .22d;
        // The next attack of a chain comes this soon after the last one, or the chain starts again.
        private const double ChainSeconds = .7d;
        // How long the fists stay up after a blow of theirs.
        private const double RaisedFistsSeconds = 3d;
        // The next attack of a chain waits for this part of the recovery only.
        public const double ChainedRecoveryShare = .4d;
        // How long the body keeps its footing after a blow shook it.
        private const double SteadySeconds = 1.2d;
        // How long the body holds after a heavy blow threw it off its balance: the next ones don't, so that it gets to answer.
        private const double FootingSeconds = 2.5d;
        // It fights back against the one that struck it this short a time ago.
        private const double PressedSeconds = 4d;
        // An attack this close to its contact goes on to it, in seconds of its clip.
        private const double CommittedSeconds = .12d;
        // What is performed has this long to start: past it, it did nothing.
        private const double PerformStartSeconds = .12d;
        private const double NoticeSeconds = 1.6d;
        // Where the clip of an announced attack holds, between its start and its contact.
        private const float AnnouncedShare = .55f;
        // Where a blow starts at the latest, as a part of its way.
        public const float LatestStartShare = .55f;
        // How far the body steps into its blow.
        private const float LungeMeters = .8f;
        // How long a large body takes to reach its pace, and the part of it it sets off with.
        private const float SettingOffSeconds = .45f;
        private const float SettingOffShare = .3f;
        // A shock fades that fast, each second.
        private const float ShockFadeRate = 7f;
        private const float AnnouncingTurnRate = 5f;
        private const float StrikingTurnRate = 14f;

        public readonly PlayerCharacter Combatant;
        // What it can't use again yet.
        public readonly ActionCooldowns Cooldowns;
        // The run toward a foe that is part of what it performs.
        public readonly ActionCharge Charge;
        private readonly ActionCombat Combat;
        private Stages _Stage;
        private double StageSeconds;
        // How long the stage lasts: the announcement of an attack, its recovery or a stagger.
        private double StageLength;
        private double SecondsSinceAttack;
        private double ClipSeconds;
        private int NextChainIndex;
        private bool IsAttackQueued;
        // The body stands still for this long yet, as its blow meets another body.
        private double ImpactRemaining;
        private double SecondsSinceShake;
        private double SecondsSinceHeavyBlow;
        // The one whose blow it took last. Null before the first one.
        private PlayerCharacter LastStriker;
        private double SecondsSinceStruck;
        private double GuardSeconds;
        private float SecondsOnTheMove;
        // What is left of the last blow it dealt or took, from 0 to 1.
        private float Shock;
        private bool _IsGuarding;
        private Vector3 DodgeDirection;
        private float DodgeYaw;
        // Asked for as a blow was about to land.
        private bool IsDodgeQueued;
        // The attack under way and what it is made with. Null before the first one.
        private ChainedBlow CurrentBlow;
        // What the body does for it.
        private GestureMotion BlowMotion;
        private float BlowStartSeconds;
        private Weapon AttackWeapon;
        private StrikeChoice AttackChoice;
        // Who it performs something on. Null for nobody else.
        private PlayerCharacter PerformTarget;
        // The capability it performs, empty for a shot, and the actions it had before.
        private string PerformedKey;
        private int ActionsBeforePerform;
        // The spell or the shot that is on its way out of its hands: its name, and when it leaves.
        private string _ReleaseName;
        private double ReleaseLength;
        private double ReleaseRemaining;
        private bool _IsReleaseLost;
        // It holds a gesture that is nothing of the rules, until its release.
        private bool IsConcentrating;
        // Why what its player asked for didn't happen.
        private string _Notice;
        private double NoticeRemaining;
        // The foe its last blow touched, or what it performed last was aimed at. Null before.
        public PlayerCharacter LastFoe;
        // Which way the body faces while it attacks or dodges.
        public float FacingYaw;

        public Stages Stage { get { return _Stage; } }
        public bool IsGuarding { get { return _IsGuarding; } }
        // True once a blow threw it off its balance before what it casts or shoots left its hands: it is lost.
        public bool IsReleaseLost { get { return _IsReleaseLost; } }

        public ActionFighter(ActionCombat Combat, PlayerCharacter Combatant)
        {
            this.Combat = Combat;
            this.Combatant = Combatant;
            SecondsSinceAttack = ChainSeconds;
            SecondsSinceShake = SteadySeconds;
            SecondsSinceHeavyBlow = FootingSeconds;
            Cooldowns = new ActionCooldowns();
            Charge = new ActionCharge(Combatant);
            PerformedKey = string.Empty;
            _ReleaseName = string.Empty;
            _Notice = string.Empty;
        }

        // The same body, in the fight it comes from: what it can't use yet, and who it fought.
        public void TakeOver(ActionFighter FormerFighter)
        {
            Cooldowns.TakeOver(FormerFighter.Cooldowns);
            LastFoe = FormerFighter.LastFoe;
            LastStriker = FormerFighter.LastStriker;
            SecondsSinceStruck = FormerFighter.SecondsSinceStruck;
        }

        // False for a combatant that fell, or that a condition keeps from acting.
        public bool CanAct()
        {
            return Combatant.CurrentHP > 0 && !Combatant.Combat.Incapacitated && !Combatant.Combat.PreventsActions();
        }

        public bool IsReady()
        {
            return _Stage == Stages.Ready && CanAct();
        }

        // True from the moment the attack is announced until its blow lands.
        public bool IsAttacking()
        {
            return _Stage == Stages.Announce || _Stage == Stages.Strike;
        }

        // True for a body that struck with its bare hands a moment ago.
        public bool KeepsFistsRaised()
        {
            return AttackWeapon != null && SecondsSinceAttack < RaisedFistsSeconds && CanAct() && AttackWeapon.GetTechnique().Chain.KeepsFistsRaised;
        }

        public bool IsEvading()
        {
            return _Stage == Stages.Dodge && StageSeconds < EvadingSeconds;
        }

        // True just after the guard went up: a blow that lands now is turned aside.
        public bool IsParrying()
        {
            return _IsGuarding && GuardSeconds < ParrySeconds;
        }

        // How far the announcement of the attack is, from 0 to 1. 0 when none is announced.
        public float GetAnnouncedShare()
        {
            if (_Stage != Stages.Announce)
            {
                return 0f;
            }

            return Convert.ToSingle(Math.Min(1d, StageSeconds / StageLength));
        }

        // How long it has been announcing its attack. Past the announcement, its blow is on its way.
        public double GetAnnouncedSeconds()
        {
            if (_Stage != Stages.Announce)
            {
                return double.MaxValue;
            }

            return StageSeconds;
        }

        // True when it can cast, use a feat or shoot now: what follows a blow is cut short.
        public bool CanPerform()
        {
            return CanAct() && !Combatant.Combat.Prone && (_Stage == Stages.Ready || _Stage == Stages.Recover);
        }

        public double GetSecondsSinceAttack()
        {
            return SecondsSinceAttack;
        }

        // Target: null for nobody else.
        public void Perform(CharacterCapability PerformedCapability, PlayerCharacter Target)
        {
            StartPerforming(Target);
            PerformedKey = ActionShortcuts.GetKey(PerformedCapability);
        }

        // What the AI planned, as a spell or a grapple. Target: null for nobody else.
        public void PerformPlan(PlayerCharacter Target)
        {
            StartPerforming(Target);
            PerformedKey = string.Empty;
        }

        // The shot of a weapon, or its loading.
        public void PerformShot(PlayerCharacter Target)
        {
            StartPerforming(Target);
            PerformedKey = string.Empty;
        }

        // It stands in the open for that long, turned to its target, for something the rules of the encounter know nothing about. A heavy blow breaks it, as a spell.
        public void Concentrate(string Name, double Seconds, PlayerCharacter Target)
        {
            StartPerforming(Target);
            PerformedKey = string.Empty;
            ShowRelease(Name, Seconds);
            IsConcentrating = true;
        }

        private void StartPerforming(PlayerCharacter Target)
        {
            IsConcentrating = false;
            LowerGuard();
            IsAttackQueued = false;
            IsDodgeQueued = false;
            PerformTarget = Target;
            if (Target != null && Combat.IsStandingFoe(Combatant, Target))
            {
                LastFoe = Target;
            }

            Charge.Reset();
            ActionsBeforePerform = Combatant.Combat.ActionsLeft;
            Combatant.Animation.LetActionClipPlay();
            Enter(Stages.Perform, 0d);
        }

        // What the combatant casts or shoots leaves its hands in that many seconds.
        public void ShowRelease(string ReleaseName, double Seconds)
        {
            _ReleaseName = ReleaseName;
            ReleaseLength = Seconds;
            ReleaseRemaining = Seconds;
            _IsReleaseLost = false;
        }

        public bool IsReleasing()
        {
            return ReleaseRemaining > 0d;
        }

        public string GetReleaseName()
        {
            return _ReleaseName;
        }

        // From 0 as it starts to 1 as it leaves the hands.
        public float GetReleaseShare()
        {
            return Convert.ToSingle(1d - ReleaseRemaining / ReleaseLength);
        }

        public void Notify(string Notice)
        {
            _Notice = Notice;
            NoticeRemaining = NoticeSeconds;
        }

        // Empty when there is nothing to say anymore.
        public string GetNotice()
        {
            if (NoticeRemaining <= 0d)
            {
                return string.Empty;
            }

            return _Notice;
        }

        // How much of its speed the legs keep.
        public float GetMoveShare()
        {
            switch (_Stage)
            {
                case Stages.Ready:
                    if (_IsGuarding)
                    {
                        return .45f;
                    }

                    return 1f;

                case Stages.Recover:
                    return .3f;

                default:
                    return 0f;
            }
        }

        // The next attack of the chain. One asked for while another strikes follows it.
        public void Attack(Weapon ChosenWeapon, float Yaw)
        {
            if (_Stage == Stages.Strike || _Stage == Stages.Recover)
            {
                IsAttackQueued = true;
                FacingYaw = Yaw;
            }
            else if (IsReady())
            {
                StartAttack(ChosenWeapon, new StrikeChoice(), Yaw, 0d);
            }
        }

        // AnnounceSeconds: how long the body shows the attack before it strikes. 0 for none.
        public void StartAttack(Weapon ChosenWeapon, StrikeChoice Choice, float Yaw, double AnnounceSeconds)
        {
            List<ChainedBlow> ListChain = ActionMoveset.GetChain(ChosenWeapon, Combatant.Combat.HasShield);
            if (SecondsSinceAttack >= ChainSeconds || ChosenWeapon != AttackWeapon)
            {
                NextChainIndex = 0;
            }

            AttackWeapon = ChosenWeapon;
            AttackChoice = Choice;
            CurrentBlow = ListChain[NextChainIndex];
            BlowMotion = Combatant.Animation.GetKnownMotion(ChosenWeapon, CurrentBlow.GetMotion(ChosenWeapon));
            // The usual blow of a body that has no clip for this one can land before this one starts.
            BlowStartSeconds = Math.Min(CurrentBlow.StartSeconds, BlowMotion.ContactSeconds * LatestStartShare);
            NextChainIndex = (NextChainIndex + 1) % ListChain.Count;
            FacingYaw = Yaw;
            IsAttackQueued = false;
            LowerGuard();
            ClipSeconds = BlowStartSeconds;
            Combatant.Animation.PlayActionAttack(ChosenWeapon, BlowMotion);
            Combatant.Animation.SetActionClipSeconds(ClipSeconds);
            if (AnnounceSeconds > 0d)
            {
                Enter(Stages.Announce, AnnounceSeconds);
            }
            else
            {
                Strike();
            }
        }

        // Direction: where the body goes, in its chunk. A dodge cuts an attack short, unless its blow is about to land: it follows it then.
        public void Dodge(Vector3 Direction, float Yaw)
        {
            if (!CanAct() || (_Stage != Stages.Ready && _Stage != Stages.Recover && _Stage != Stages.Strike))
            {
                return;
            }

            LowerGuard();
            IsAttackQueued = false;
            DodgeDirection = Direction;
            DodgeYaw = Yaw;
            if (_Stage == Stages.Strike && BlowMotion.ContactSeconds - ClipSeconds <= CommittedSeconds)
            {
                IsDodgeQueued = true;
                return;
            }

            StartDodge();
        }

        private void StartDodge()
        {
            IsDodgeQueued = false;
            FacingYaw = DodgeYaw;
            Combatant.Animation.PlayActionMotion(ActionDodge.GetClipName(DodgeDirection, DodgeYaw, Combatant.Animation.GetHandsName()));
            BlowEffects.ShowDodge(Combatant);
            Enter(Stages.Dodge, DodgeSeconds);
        }

        public void HoldGuard(bool IsHeld)
        {
            // It also cuts short what follows a blow.
            if (IsHeld && _Stage == Stages.Recover && StageSeconds >= StageLength * ChainedRecoveryShare)
            {
                IsAttackQueued = false;
                Combatant.Animation.EndActionMotion();
                Enter(Stages.Ready, 0d);
            }

            if (!IsHeld || !IsReady())
            {
                LowerGuard();
                return;
            }

            if (!_IsGuarding)
            {
                _IsGuarding = true;
                GuardSeconds = 0d;
            }

            // The shield also goes down at the start of a turn.
            if (!Combatant.Combat.RaisedShield && ShieldBlock.HasShieldToRaise(Combatant))
            {
                ShieldBlock.Raise(Combatant);
            }
        }

        private void LowerGuard()
        {
            if (!_IsGuarding)
            {
                return;
            }

            _IsGuarding = false;
            if (Combatant.Combat.RaisedShield)
            {
                ShieldBlock.Lower(Combatant);
            }
        }

        // The body is thrown off its balance: what it was doing is lost.
        public void Stagger(double Seconds)
        {
            LowerGuard();
            IsAttackQueued = false;
            Charge.Stop();
            Charge.Reset();
            if (IsReleasing())
            {
                ReleaseRemaining = 0d;
                _IsReleaseLost = true;
            }

            Combatant.Animation.EndActionMotion();
            Combatant.Animation.Stagger();
            Enter(Stages.Stagger, Seconds);
        }

        // The same for a heavy blow, unless another one did it a moment ago.
        public void TakeHeavyBlow(double Seconds)
        {
            if (SecondsSinceHeavyBlow >= FootingSeconds)
            {
                SecondsSinceHeavyBlow = 0d;
                Stagger(Seconds);
            }
        }

        public void NoteStriker(PlayerCharacter Striker)
        {
            LastStriker = Striker;
            SecondsSinceStruck = 0d;
        }

        // True for the one whose blow it took last, for a while.
        public bool IsPressedBy(PlayerCharacter Hostile)
        {
            return LastStriker == Hostile && SecondsSinceStruck < PressedSeconds;
        }

        // A blow stops the steps of the body for a moment, not an attack it already started. The blows that follow don't hold it there.
        public void Shake(double Seconds)
        {
            if (_Stage == Stages.Ready && !_IsGuarding && SecondsSinceShake >= SteadySeconds)
            {
                SecondsSinceShake = 0d;
                Enter(Stages.Stagger, Seconds);
            }
        }

        public void TakeShock(float Strength)
        {
            Shock = Math.Max(Shock, Strength);
        }

        public float GetShock()
        {
            return Shock;
        }

        // The part of its pace it goes at: a large body doesn't reach it at once.
        public float GetSettingOffShare()
        {
            if (ActionStep.GetQuicknessShare(Combatant) >= 1f)
            {
                return 1f;
            }

            return MathHelper.SmoothStep(SettingOffShare, 1f, Math.Min(1f, SecondsOnTheMove / SettingOffSeconds));
        }

        public void AdvanceSteps(bool IsMoving, double Seconds)
        {
            Shock *= MathF.Exp(-ShockFadeRate * Convert.ToSingle(Seconds));
            if (IsMoving)
            {
                SecondsOnTheMove += Convert.ToSingle(Seconds);
            }
            else
            {
                SecondsOnTheMove = 0f;
            }
        }

        // The blow meets a body: its swing hangs there for a moment.
        public void MeetBody(double Seconds)
        {
            ImpactRemaining = Seconds;
        }

        public void Update(double Seconds)
        {
            Cooldowns.Advance(Seconds);
            NoticeRemaining -= Seconds;
            ReleaseRemaining = Math.Max(0d, ReleaseRemaining - Seconds);
            if (!CanAct())
            {
                Stop();
                return;
            }

            if (ImpactRemaining > 0d)
            {
                ImpactRemaining -= Seconds;
                return;
            }

            StageSeconds += Seconds;
            SecondsSinceAttack += Seconds;
            SecondsSinceShake += Seconds;
            SecondsSinceHeavyBlow += Seconds;
            SecondsSinceStruck += Seconds;
            GuardSeconds += Seconds;
            switch (_Stage)
            {
                case Stages.Ready:
                    if (Combatant.Combat.Prone && !Combatant.Combat.Grabbed && !Combatant.Combat.HasFlag(ConditionRules.CannotStandFlag))
                    {
                        Enter(Stages.Rise, Combatant.Animation.StandUp());
                    }
                    break;

                case Stages.Announce:
                    ActionStep.Turn(Combatant, FacingYaw, AnnouncingTurnRate, Seconds);
                    AdvanceAnnouncement();
                    break;

                case Stages.Strike:
                    ActionStep.Turn(Combatant, FacingYaw, StrikingTurnRate, Seconds);
                    AdvanceStrike(Seconds);
                    break;

                case Stages.Recover:
                    AdvanceRecovery(Seconds);
                    break;

                case Stages.Dodge:
                    ActionStep.Turn(Combatant, FacingYaw, StrikingTurnRate, Seconds);
                    AdvanceDodge(Seconds);
                    break;

                case Stages.Stagger:
                    if (StageSeconds >= StageLength)
                    {
                        Enter(Stages.Ready, 0d);
                    }
                    break;

                case Stages.Perform:
                    AdvancePerformance(Seconds);
                    break;

                case Stages.Rise:
                    if (StageSeconds >= StageLength)
                    {
                        Combatant.Combat.Prone = false;
                        Enter(Stages.Ready, 0d);
                    }
                    break;
            }
        }

        // The body winds up, then holds its attack.
        private void AdvanceAnnouncement()
        {
            double Share = Math.Min(1d, StageSeconds / (StageLength * .6d));
            double AnnouncedSeconds = MathHelper.Lerp(BlowStartSeconds, BlowMotion.ContactSeconds, AnnouncedShare);
            ClipSeconds = BlowStartSeconds + (AnnouncedSeconds - BlowStartSeconds) * Share * (2d - Share);
            Combatant.Animation.SetActionClipSeconds(ClipSeconds);
            if (StageSeconds >= StageLength)
            {
                Strike();
            }
        }

        private void AdvanceStrike(double Seconds)
        {
            float Speed = ActionMoveset.GetSpeed(AttackWeapon);
            ClipSeconds += Seconds * Speed;
            Combatant.Animation.SetActionClipSeconds(ClipSeconds);
            StepIntoBlow(Seconds, Speed);
            if (ClipSeconds >= BlowMotion.ContactSeconds)
            {
                Enter(Stages.Recover, CurrentBlow.RecoverySeconds);
                Combat.LandAttack(this, AttackWeapon, AttackChoice, CurrentBlow);
                if (IsDodgeQueued && _Stage == Stages.Recover)
                {
                    StartDodge();
                }

                IsDodgeQueued = false;
            }
        }

        private void StepIntoBlow(double Seconds, float Speed)
        {
            if (!Combatant.Combat.CombatEncounter.CanStride(Combatant) || Combat.IsFoeAgainst(Combatant))
            {
                return;
            }

            float StrikeSeconds = (BlowMotion.ContactSeconds - BlowStartSeconds) / Speed;
            float Yaw = ThirdPersonRig.YawOf(Combatant.RotationMatrix);
            ActionStep.Dash(Combatant, new Vector3(MathF.Sin(Yaw), MathF.Cos(Yaw), 0f), LungeMeters / StrikeSeconds, Seconds);
        }

        private void AdvanceRecovery(double Seconds)
        {
            ClipSeconds += Seconds * ActionMoveset.GetSpeed(AttackWeapon);
            Combatant.Animation.SetActionClipSeconds(ClipSeconds);
            SecondsSinceAttack = 0d;
            if (IsAttackQueued && StageSeconds >= StageLength * ChainedRecoveryShare)
            {
                StartAttack(AttackWeapon, AttackChoice, FacingYaw, 0d);
            }
            else if (StageSeconds >= StageLength)
            {
                Combatant.Animation.LetActionClipPlay();
                Enter(Stages.Ready, 0d);
            }
        }

        // The rules of the encounter play what is performed. The body is free again as soon as it took effect.
        private void AdvancePerformance(double Seconds)
        {
            Charge.Update(Seconds);
            // On its way, as in a charge, it looks where it goes: a body walks slowly when it is turned elsewhere.
            if (PerformTarget != null && PerformTarget != Combatant && !Combatant.Combat.CombatEncounter.IsMoving(Combatant))
            {
                ActionStep.Turn(Combatant, ActionArc.GetYawTo(Combatant, PerformTarget), StrikingTurnRate, Seconds);
            }

            if (StageSeconds < PerformStartSeconds || Combatant.Combat.CombatEncounter.IsPerforming(Combatant) || (IsConcentrating && IsReleasing()))
            {
                return;
            }

            // Nothing was spent: it couldn't be done after all, and can be tried again.
            if (PerformedKey.Length > 0 && !IsReleasing() && Combatant.Combat.ActionsLeft >= ActionsBeforePerform && StageSeconds < PerformStartSeconds * 2d)
            {
                Cooldowns.Cancel(PerformedKey);
                Notify("It can't reach from here. " + Combatant.Combat.CombatEncounter.Fight.LastResult);
            }

            Enter(Stages.Ready, 0d);
        }

        // Quick at first, then the feet catch the ground.
        private void AdvanceDodge(double Seconds)
        {
            Combatant.Animation.SetActionClipSeconds(StageSeconds / DodgeSeconds * ActionDodge.ClipSeconds);
            if (StageSeconds >= DodgeSeconds)
            {
                Combatant.Animation.EndActionMotion();
                Enter(Stages.Ready, 0d);
                return;
            }

            float SpeedShare = Convert.ToSingle(2d * (1d - StageSeconds / DodgeSeconds));
            if (Combatant.Combat.CombatEncounter.CanStride(Combatant))
            {
                ActionStep.Dash(Combatant, DodgeDirection, DodgeMeters / Convert.ToSingle(DodgeSeconds) * SpeedShare, Seconds);
            }
        }

        // The fight is over, or the body can't go on with it.
        public void Stop()
        {
            LowerGuard();
            IsAttackQueued = false;
            IsDodgeQueued = false;
            if (_Stage != Stages.Ready)
            {
                Combatant.Animation.EndActionMotion();
                Enter(Stages.Ready, 0d);
            }
        }

        // The legs take the body back once it moves, before the clip of its last attack ends.
        public void MoveOn()
        {
            if (_Stage == Stages.Ready)
            {
                Combatant.Animation.EndActionMotion();
            }
        }

        // The attack leaves for its target.
        private void Strike()
        {
            Enter(Stages.Strike, 0d);
            BlowEffects.ShowSwing(Combatant, AttackWeapon, Convert.ToSingle(BlowMotion.ContactSeconds - ClipSeconds) / ActionMoveset.GetSpeed(AttackWeapon));
        }

        private void Enter(Stages NewStage, double Length)
        {
            _Stage = NewStage;
            StageSeconds = 0d;
            StageLength = Length;
        }
    }
}
