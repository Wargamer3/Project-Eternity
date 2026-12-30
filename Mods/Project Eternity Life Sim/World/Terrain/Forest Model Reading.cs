using System.Collections.Generic;
using System.Threading.Tasks;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Reads the tree models in the background, a few ahead of the one being created, so opening a world does not wait for each in turn.
    internal sealed class ForestModelReading
    {
        // Each model waiting to be created holds its decoded images.
        private const int ReadsAhead = 6;

        private readonly string[] ArrayModelPath;
        // The images already on the graphics card, which are not decoded again. Null at a title screen, where no model was created yet.
        private readonly GltfImageCache SharedImages;
        private readonly Task<GltfPreparedModel>[] ArrayReading;
        private int StartedCount;

        internal ForestModelReading(string[] ArrayModelPath, GltfImageCache SharedImages)
        {
            this.ArrayModelPath = ArrayModelPath;
            this.SharedImages = SharedImages;
            ArrayReading = new Task<GltfPreparedModel>[ArrayModelPath.Length];
        }

        // For a title screen, which has the time: every model is read before the first one is taken.
        internal void StartAll()
        {
            while (StartedCount < ArrayReading.Length)
            {
                Start(StartedCount);
                StartedCount++;
            }
        }

        // The models are taken in the order of their paths.
        internal GltfPreparedModel Take(int Model)
        {
            while (StartedCount < ArrayReading.Length && StartedCount <= Model + ReadsAhead)
            {
                Start(StartedCount);
                StartedCount++;
            }

            GltfPreparedModel PreparedModel = ArrayReading[Model].GetAwaiter().GetResult();
            ArrayReading[Model] = null;
            return PreparedModel;
        }

        private void Start(int Model)
        {
            string ModelPath = ArrayModelPath[Model];
            GltfModelImportOptions Options = LifeSimForestModel.CreateOptions(SharedImages, null);
            HashSet<string> SetResidentImages = new HashSet<string>();
            if (SharedImages != null)
            {
                SetResidentImages = SharedImages.GetResidentKeys();
            }

            ArrayReading[Model] = Task.Run(() => new GltfPreparedModel(ModelPath, Options, SetResidentImages));
        }
    }
}
