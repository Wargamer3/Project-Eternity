namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The shape of a piece's model as the catalog gave it, with the model it belongs to. It never changes, so any thread can read it.
    internal sealed class KeptCollider
    {
        internal readonly string Model;
        // Null for a model without one.
        internal readonly FurnitureCollider Collider;

        internal KeptCollider(string Model, FurnitureCollider Collider)
        {
            this.Model = Model;
            this.Collider = Collider;
        }
    }
}
