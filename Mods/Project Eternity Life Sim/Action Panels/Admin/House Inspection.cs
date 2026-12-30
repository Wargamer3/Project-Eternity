using System.Threading.Tasks;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A building of the map being looked at from inside while the editor goes on.
    public class HouseInspection
    {
        public readonly Structure House;
        // What the building was made of when the inspection started. The result does not count once this changes.
        public readonly long Signature;
        public readonly BuildingInspection Inspection;
        private Task Inspecting;

        public HouseInspection(Structure House, long Signature, BuildingInspection Inspection)
        {
            this.House = House;
            this.Signature = Signature;
            this.Inspection = Inspection;
        }

        public void Start()
        {
            Inspecting = Task.Run(Inspection.Inspect);
        }

        public bool IsFinished()
        {
            return Inspecting.IsCompleted;
        }

        // Brings back here what went wrong while looking.
        public void Finish()
        {
            Inspecting.GetAwaiter().GetResult();
        }
    }
}
