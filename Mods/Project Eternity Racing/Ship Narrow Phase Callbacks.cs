using System.Numerics;
using System.Runtime.CompilerServices;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.CollisionDetection;
using BepuPhysics.Constraints;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Contacts between ships, wrecks and the track. A contact takes the product of its two collidables' frictions, as the original's physical materials combine theirs.
    /// Each pair that touches is logged with its first contact that is not speculative. The ignored body, a ghost, touches nothing.
    /// The contacts' springs are critically damped at half the solver's rate, one substep at 60 steps a second: Bepu's solver needs a frequency no higher
    /// than half its rate, beyond which contacts jitter and bounce. PhysX, which the original runs, has no contact springs.
    /// </summary>
    public struct ShipNarrowPhaseCallbacks : INarrowPhaseCallbacks
    {
        private const float ContactFrequency = 30f;
        private const float ContactDampingRatio = 1f;

        private readonly CollidableProperty<float> DicFrictionByCollidable;
        private readonly ShipContactLog ContactLog;
        private readonly ShipIgnoredBody IgnoredBody;

        public ShipNarrowPhaseCallbacks(CollidableProperty<float> DicFrictionByCollidable, ShipContactLog ContactLog, ShipIgnoredBody IgnoredBody)
        {
            this.DicFrictionByCollidable = DicFrictionByCollidable;
            this.ContactLog = ContactLog;
            this.IgnoredBody = IgnoredBody;
        }

        public void Initialize(Simulation Simulation)
        {
            DicFrictionByCollidable.Initialize(Simulation);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllowContactGeneration(int WorkerIndex, CollidableReference A, CollidableReference B, ref float SpeculativeMargin)
        {
            if (IgnoredBody.IsIgnored(A) || IgnoredBody.IsIgnored(B))
            {
                return false;
            }

            return A.Mobility == CollidableMobility.Dynamic || B.Mobility == CollidableMobility.Dynamic;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AllowContactGeneration(int WorkerIndex, CollidablePair Pair, int ChildIndexA, int ChildIndexB)
        {
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ConfigureContactManifold<TManifold>(int WorkerIndex, CollidablePair Pair, ref TManifold Manifold, out PairMaterialProperties Material) where TManifold : unmanaged, IContactManifold<TManifold>
        {
            Material = new PairMaterialProperties();
            Material.FrictionCoefficient = DicFrictionByCollidable[Pair.A] * DicFrictionByCollidable[Pair.B];
            Material.MaximumRecoveryVelocity = 30f;
            Material.SpringSettings = new SpringSettings(ContactFrequency, ContactDampingRatio);
            for (int C = 0; C < Manifold.Count; C++)
            {
                Vector3 Offset;
                Vector3 Normal;
                float Depth;
                int FeatureId;
                Manifold.GetContact(C, out Offset, out Normal, out Depth, out FeatureId);
                if (Depth >= 0f)
                {
                    ContactLog.Add(Pair.A, Pair.B, Offset, Normal);
                    break;
                }
            }

            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ConfigureContactManifold(int WorkerIndex, CollidablePair Pair, int ChildIndexA, int ChildIndexB, ref ConvexContactManifold Manifold)
        {
            return true;
        }

        public void Dispose()
        {
            DicFrictionByCollidable.Dispose();
        }
    }
}
