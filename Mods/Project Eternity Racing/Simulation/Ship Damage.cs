using System;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The damage a ship accumulated, against its capacity, and the damage state it puts the ship in.
    /// The state moves one step per update: damaged as soon as there is damage, medium then high damaged as the remaining damage drops
    /// below each scaled threshold, sploding below the splode threshold, and sploded a moment later. A sploded ship takes no more damage.
    /// The last ship whose weapon damaged this one is its killer. Impacts and weapons do their damage times the force scaling,
    /// which starts at the vehicle's and which a bot replaces with its own.
    /// A damaged ship in a repair bay is repairing: its damage drops by the repair rate's share of its capacity each second, back to no damage,
    /// and it neither smokes nor explodes. Leaving the bay puts it back in the state its remaining damage calls for, high damage at most.
    /// </summary>
    public class ShipDamage
    {
        public enum DamageStates { NoDamage, LowDamage, MediumDamage, HighDamage, Sploding, Sploded, Repairing }

        private const float DamageScaleFactor = 0.2f;
        /// <summary>
        /// Mass at which the damage scale is 0.2 x Strength.
        /// </summary>
        private const float ReferenceMass = 52.3f;
        /// <summary>
        /// Seconds a ship stays sploding before it is sploded.
        /// </summary>
        private const float SplodingTime = 0.05f;
        /// <summary>
        /// Most damage a single impact does, before the force scaling.
        /// </summary>
        private const float MaxImpactDamage = 1f;
        /// <summary>
        /// Share of the capacity repaired each second. The original game repairs each hull part by this share of its own allowable damage per second
        /// while its mesh is still deformed, and of the whole capacity once it is not; the ships here have no parts, so the whole damage drops by this share of the capacity.
        /// </summary>
        private const float RepairRate = 0.2f;

        public readonly DamageConstants Constants;
        /// <summary>
        /// Set from the hull's strength and mass scales.
        /// </summary>
        public float DamageScale { get; private set; }
        public float Capacity { get; private set; }
        public DamageStates State;
        public float AccumulatedDamage;
        public float ForceScaling;
        /// <summary>
        /// The ship whose weapon damaged this one last, or null. It may be this ship.
        /// </summary>
        public Vehicule KillerShip;
        public float TimeSinceKillerHit;
        /// <summary>
        /// Set by the knockout race: from high damage, the ship explodes whatever damage it has left.
        /// </summary>
        public bool IsKnockedOut;
        /// <summary>
        /// Seconds spent sploding.
        /// </summary>
        private float SplodeTimer;
        private readonly float Mass;

        public ShipDamage(DamageConstants Constants, float Mass)
        {
            this.Constants = Constants;
            this.Mass = Mass;

            SetHullScales(1f, 1f);
            ForceScaling = Constants.ForceScaling;
            State = DamageStates.NoDamage;
            TimeSinceKillerHit = float.MaxValue;
        }

        /// <summary>
        /// The hull's strength and mass scales multiply the damage scale, and the capacity with it.
        /// </summary>
        public void SetHullScales(float StrengthScale, float MassScale)
        {
            DamageScale = DamageScaleFactor * Constants.Strength * StrengthScale * (Mass * MassScale / ReferenceMass);
            Capacity = Constants.AllowableDamage * DamageScale;
        }

        /// <summary>
        /// The ship goes to high damage, from which it explodes on the next update. A ship already exploding is left to it.
        /// </summary>
        public void KnockOut()
        {
            IsKnockedOut = true;
            if (!IsExploding())
            {
                State = DamageStates.HighDamage;
            }
        }

        /// <summary>
        /// The player who forfeits explodes at once: the ship is sploding with its time spent, so it is sploded on the next update.
        /// </summary>
        public void Forfeit()
        {
            State = DamageStates.Sploding;
            SplodeTimer = SplodingTime;
        }

        public float GetRemainingDamage()
        {
            return Capacity - AccumulatedDamage;
        }

        /// <summary>
        /// The accumulated damage over the capacity, from 0 to 1.
        /// </summary>
        public float GetDamageShare()
        {
            return Math.Clamp(AccumulatedDamage / Capacity, 0f, 1f);
        }

        /// <summary>
        /// An impact harder than the minimum does damage in proportion to its impulse, 1 at the maximum and no more.
        /// </summary>
        public void AddImpactDamage(float Impulse)
        {
            if (State == DamageStates.Sploded || Impulse <= Constants.CollisionForceMin)
            {
                return;
            }

            AccumulatedDamage += MathF.Min(Impulse * ForceScaling / Constants.CollisionForceMax, MaxImpactDamage);
        }

        /// <summary>
        /// A weapon does its share, from 0 to 1, of the ship's capacity, and its owner becomes the killer.
        /// </summary>
        public void AddWeaponDamage(float DamageShare, Vehicule AttackerShip)
        {
            if (State == DamageStates.Sploded)
            {
                return;
            }

            AccumulatedDamage += DamageShare * Capacity * ForceScaling;
            KillerShip = AttackerShip;
            TimeSinceKillerHit = 0f;
        }

        /// <summary>
        /// A damaged ship that is neither sploded nor already repairing starts repairing, even while sploding: the original's repair bay puts every
        /// ship it holds in Repairing whatever its state but no damage, sploded and repairing (0x82CB18C8), and nothing explodes while repairing.
        /// The bay never takes in a ship already knocked out.
        /// </summary>
        public void StartRepair()
        {
            if (State == DamageStates.NoDamage || State == DamageStates.Sploded || State == DamageStates.Repairing)
            {
                return;
            }

            State = DamageStates.Repairing;
        }

        /// <summary>
        /// A ship still repairing goes back to no damage, or to low, medium or high damage from its remaining damage.
        /// </summary>
        public void EndRepair()
        {
            if (State != DamageStates.Repairing)
            {
                return;
            }

            float RemainingDamage = GetRemainingDamage();
            if (AccumulatedDamage <= 0f)
            {
                State = DamageStates.NoDamage;
            }
            else if (RemainingDamage > Constants.RemainingDamageMedium * DamageScale)
            {
                State = DamageStates.LowDamage;
            }
            else if (RemainingDamage > Constants.RemainingDamageHigh * DamageScale)
            {
                State = DamageStates.MediumDamage;
            }
            else
            {
                State = DamageStates.HighDamage;
            }
        }

        public void Update(float DeltaTime)
        {
            TimeSinceKillerHit += DeltaTime;
            float RemainingDamage = GetRemainingDamage();

            switch (State)
            {
                case DamageStates.NoDamage:
                    if (AccumulatedDamage > 0f)
                    {
                        State = DamageStates.LowDamage;
                    }
                    break;

                case DamageStates.LowDamage:
                    if (RemainingDamage < Constants.RemainingDamageMedium * DamageScale)
                    {
                        State = DamageStates.MediumDamage;
                    }
                    break;

                case DamageStates.MediumDamage:
                    if (RemainingDamage < Constants.RemainingDamageHigh * DamageScale)
                    {
                        State = DamageStates.HighDamage;
                    }
                    break;

                case DamageStates.HighDamage:
                    if (RemainingDamage < Constants.RemainingDamageSplode || IsKnockedOut)
                    {
                        State = DamageStates.Sploding;
                    }
                    break;

                case DamageStates.Sploding:
                    SplodeTimer += DeltaTime;
                    if (SplodeTimer >= SplodingTime)
                    {
                        State = DamageStates.Sploded;
                    }
                    break;

                case DamageStates.Repairing:
                    AccumulatedDamage = MathF.Max(AccumulatedDamage - RepairRate * Capacity * DeltaTime, 0f);
                    if (AccumulatedDamage <= 0f)
                    {
                        State = DamageStates.NoDamage;
                    }
                    break;
            }
        }

        public bool IsExploding()
        {
            return State == DamageStates.Sploding || State == DamageStates.Sploded;
        }
    }
}
