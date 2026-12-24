using System.Collections.Generic;
using BepuPhysics.Collidables;

namespace Physics
{
    /// <summary>
    /// The bodies that pass through others or through solids for now, as a creature moving through another's space: nothing pushes them apart.
    /// It only changes between two steps of the simulation, whose workers read it.
    /// </summary>
    public sealed class IgnoredContacts
    {
        private readonly Dictionary<uint, List<uint>> DicPassedByPassing;

        public IgnoredContacts()
        {
            DicPassedByPassing = new Dictionary<uint, List<uint>>();
        }

        public void Add(CollidableReference Passing, CollidableReference Passed)
        {
            if (!DicPassedByPassing.ContainsKey(Passing.Packed))
            {
                DicPassedByPassing.Add(Passing.Packed, new List<uint>());
            }

            DicPassedByPassing[Passing.Packed].Add(Passed.Packed);
        }

        /// <summary>The body meets everything again.</summary>
        public void Clear(CollidableReference Passing)
        {
            DicPassedByPassing.Remove(Passing.Packed);
        }

        public bool Contains(CollidableReference First, CollidableReference Second)
        {
            return DicPassedByPassing.Count > 0 && (IsPassing(First.Packed, Second.Packed) || IsPassing(Second.Packed, First.Packed));
        }

        private bool IsPassing(uint Passing, uint Passed)
        {
            List<uint> ListPassed;
            return DicPassedByPassing.TryGetValue(Passing, out ListPassed) && ListPassed.Contains(Passed);
        }
    }
}
