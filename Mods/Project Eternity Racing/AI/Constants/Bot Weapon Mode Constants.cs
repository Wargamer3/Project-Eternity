namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// How a bot uses one firing mode of a weapon, from the native AI weapon info.
    /// The sockets say whether the mode shoots from the front or the back, and each cone is the cosine a target's direction
    /// from the nose must reach: at least the front cone for the front, at most the back cone for the back.
    /// The mines, the smoke screen and the barrier are dropped behind the ship onto the ships that follow it.
    /// </summary>
    public class BotWeaponModeConstants
    {
        public enum FiringModes
        {
            None, CannonBall, SpearCable, MagnetCable, AirBlast, ForceShot, Magnet, MagnetMine, SmokeScreen, Cluster, ClusterMine, Ram, Rocket, RocketBoost,
            EMP, Barrier, TimeLapse, Vampire, VampireCable
        }

        /// <summary>
        /// A targeted mode shoots at its best target, a multi targeted one counts every target in range, an untargeted one needs no target.
        /// </summary>
        public enum TargetingTypes { None, Targeted, MultiTargeted, Untargeted }

        public readonly FiringModes FiringMode;
        public readonly TargetingTypes TargetingType;
        public readonly bool IsFrontSocketValid;
        public readonly bool IsBackSocketValid;
        public readonly float FrontConeCosine;
        public readonly float BackConeCosine;
        /// <summary>
        /// Distance from the predicted target at which the shot still counts as aimed, in simulation units.
        /// </summary>
        public readonly float AllowableError;
        /// <summary>
        /// Seconds added to the bot's firing delay before the mode is used again.
        /// </summary>
        public readonly float UseDelay;
        /// <summary>
        /// A mode that finds nothing worth shooting waits its retry delay before looking again.
        /// </summary>
        public readonly bool HasDelayBeforeRetry;
        /// <summary>
        /// Multiplies the mode's score against each target.
        /// </summary>
        public readonly float UsagePreference;

        public BotWeaponModeConstants(FiringModes FiringMode)
        {
            this.FiringMode = FiringMode;

            TargetingType = TargetingTypes.Targeted;
            IsFrontSocketValid = true;
            IsBackSocketValid = false;
            FrontConeCosine = 0.939693f;
            BackConeCosine = 0f;
            AllowableError = 0f;
            UseDelay = 0.8f;
            HasDelayBeforeRetry = false;
            UsagePreference = 1f;

            switch (FiringMode)
            {
                case FiringModes.None:
                    TargetingType = TargetingTypes.Untargeted;
                    IsFrontSocketValid = false;
                    FrontConeCosine = 0f;
                    UseDelay = 0f;
                    UsagePreference = 0f;
                    break;

                case FiringModes.CannonBall:
                    AllowableError = 500f;
                    UseDelay = 0.6f;
                    UsagePreference = 0.8f;
                    break;

                case FiringModes.SpearCable:
                    TargetingType = TargetingTypes.Untargeted;
                    FrontConeCosine = 0f;
                    break;

                case FiringModes.MagnetCable:
                    AllowableError = 900f;
                    break;

                case FiringModes.AirBlast:
                case FiringModes.RocketBoost:
                    TargetingType = TargetingTypes.Untargeted;
                    IsFrontSocketValid = false;
                    IsBackSocketValid = true;
                    FrontConeCosine = 0f;
                    UseDelay = 1f;
                    break;

                case FiringModes.ForceShot:
                    AllowableError = 600f;
                    break;

                case FiringModes.Magnet:
                    AllowableError = 1000f;
                    UseDelay = 0.5f;
                    break;

                case FiringModes.MagnetMine:
                    TargetingType = TargetingTypes.MultiTargeted;
                    IsFrontSocketValid = false;
                    IsBackSocketValid = true;
                    FrontConeCosine = 0f;
                    BackConeCosine = -0.707107f;
                    UseDelay = 0.7f;
                    HasDelayBeforeRetry = true;
                    break;

                case FiringModes.SmokeScreen:
                case FiringModes.Barrier:
                    TargetingType = TargetingTypes.MultiTargeted;
                    IsFrontSocketValid = false;
                    IsBackSocketValid = true;
                    FrontConeCosine = 0f;
                    BackConeCosine = -0.707107f;
                    UseDelay = 0.8f;
                    break;

                case FiringModes.Cluster:
                    AllowableError = 1500f;
                    break;

                case FiringModes.ClusterMine:
                    TargetingType = TargetingTypes.MultiTargeted;
                    IsFrontSocketValid = false;
                    IsBackSocketValid = true;
                    FrontConeCosine = 0f;
                    BackConeCosine = -0.707107f;
                    UseDelay = 1f;
                    HasDelayBeforeRetry = true;
                    break;

                case FiringModes.Ram:
                    FrontConeCosine = 0f;
                    AllowableError = 500f;
                    UseDelay = 0f;
                    break;

                case FiringModes.Rocket:
                    AllowableError = 1000f;
                    break;

                case FiringModes.EMP:
                    TargetingType = TargetingTypes.MultiTargeted;
                    FrontConeCosine = -1f;
                    break;

                case FiringModes.TimeLapse:
                    TargetingType = TargetingTypes.Untargeted;
                    FrontConeCosine = 0f;
                    UseDelay = 1f;
                    break;

                case FiringModes.Vampire:
                    FrontConeCosine = -1f;
                    AllowableError = 1000f;
                    UseDelay = 0.6f;
                    UsagePreference = 1.2f;
                    break;

                case FiringModes.VampireCable:
                    FrontConeCosine = -1f;
                    AllowableError = 900f;
                    UseDelay = 1.2f;
                    UsagePreference = 1.2f;
                    break;
            }
        }

        /// <summary>
        /// The mode the weapon's fire uses. The big weapons' modes were not read.
        /// </summary>
        public static FiringModes GetFireMode(RacingWeapon.WeaponTypes WeaponType)
        {
            switch (WeaponType)
            {
                case RacingWeapon.WeaponTypes.AirBlast:
                    return FiringModes.ForceShot;

                case RacingWeapon.WeaponTypes.Rockets:
                    return FiringModes.Rocket;

                case RacingWeapon.WeaponTypes.Magnet:
                    return FiringModes.Magnet;

                case RacingWeapon.WeaponTypes.CannonBall:
                    return FiringModes.CannonBall;

                case RacingWeapon.WeaponTypes.Barrier:
                    return FiringModes.Barrier;

                case RacingWeapon.WeaponTypes.Cluster:
                    return FiringModes.Cluster;

                case RacingWeapon.WeaponTypes.Cable:
                    return FiringModes.MagnetCable;

                case RacingWeapon.WeaponTypes.CableVampire:
                    return FiringModes.VampireCable;

                case RacingWeapon.WeaponTypes.EMP:
                    return FiringModes.EMP;

                case RacingWeapon.WeaponTypes.TimeLapse:
                    return FiringModes.TimeLapse;

                case RacingWeapon.WeaponTypes.Vampire:
                    return FiringModes.Vampire;
            }

            return FiringModes.None;
        }

        /// <summary>
        /// The mode the weapon's alternate fire uses.
        /// </summary>
        public static FiringModes GetAltFireMode(RacingWeapon.WeaponTypes WeaponType)
        {
            switch (WeaponType)
            {
                case RacingWeapon.WeaponTypes.AirBlast:
                    return FiringModes.AirBlast;

                case RacingWeapon.WeaponTypes.Rockets:
                    return FiringModes.RocketBoost;

                case RacingWeapon.WeaponTypes.Magnet:
                    return FiringModes.MagnetMine;

                case RacingWeapon.WeaponTypes.Barrier:
                    return FiringModes.Barrier;

                case RacingWeapon.WeaponTypes.Cluster:
                    return FiringModes.ClusterMine;

                case RacingWeapon.WeaponTypes.Cable:
                    return FiringModes.SpearCable;

                case RacingWeapon.WeaponTypes.CableVampire:
                    return FiringModes.VampireCable;

                case RacingWeapon.WeaponTypes.SmokeScreen:
                    return FiringModes.SmokeScreen;

                case RacingWeapon.WeaponTypes.EMP:
                    return FiringModes.EMP;
            }

            return FiringModes.None;
        }
    }
}
