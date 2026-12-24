using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The models of a scene's preview. The editor loads its preview again after many of its changes: the models of the last one are kept for the next,
    /// which leaves out those it does not show.
    /// </summary>
    public class ScenePreviewModels
    {
        /// <summary>
        /// The models of the preview closed last, for the next one of any scene.
        /// </summary>
        private static readonly List<ScenePreviewModel> ListKeptModel = new List<ScenePreviewModel>();

        private readonly List<ScenePreviewModel> ListShownModel;

        public ScenePreviewModels()
        {
            ListShownModel = new List<ScenePreviewModel>();
        }

        /// <summary>
        /// A model of its own for that file.
        /// </summary>
        public Animated3DModel Load(GraphicsDevice Device, ContentManager Content, string ModelPath)
        {
            ScenePreviewModel ShownModel = TakeKeptModel(Device, ModelPath);
            if (ShownModel == null)
            {
                ShownModel = new ScenePreviewModel(Device, Content, ModelPath);
            }

            ListShownModel.Add(ShownModel);
            return ShownModel.Model;
        }

        /// <summary>
        /// The preview's model the scene draws as that one, null for a model it loaded itself.
        /// </summary>
        public ScenePreviewModel Find(Animated3DModel Model)
        {
            foreach (ScenePreviewModel ShownModel in ListShownModel)
            {
                if (ShownModel.Model == Model)
                {
                    return ShownModel;
                }
            }

            return null;
        }

        /// <summary>
        /// The preview's model made from that file for the world model at Index among those of the same file, null when there is none.
        /// </summary>
        public ScenePreviewModel Find(string PreviewModelPath, int Index)
        {
            int PassedCount = 0;
            foreach (ScenePreviewModel ShownModel in ListShownModel)
            {
                if (ShownModel.IsFrom(PreviewModelPath))
                {
                    if (PassedCount == Index)
                    {
                        return ShownModel;
                    }

                    ++PassedCount;
                }
            }

            return null;
        }

        /// <summary>
        /// Keeps the models shown for the next preview, in place of those kept before.
        /// </summary>
        public void Keep()
        {
            foreach (ScenePreviewModel UnusedModel in ListKeptModel)
            {
                UnusedModel.Dispose();
            }

            ListKeptModel.Clear();
            foreach (ScenePreviewModel ShownModel in ListShownModel)
            {
                ShownModel.Reset();
                ListKeptModel.Add(ShownModel);
            }

            ListShownModel.Clear();
        }

        private static ScenePreviewModel TakeKeptModel(GraphicsDevice Device, string ModelPath)
        {
            for (int K = 0; K < ListKeptModel.Count; ++K)
            {
                ScenePreviewModel KeptModel = ListKeptModel[K];
                if (KeptModel.IsFor(Device, ModelPath))
                {
                    ListKeptModel.RemoveAt(K);
                    return KeptModel;
                }
            }

            return null;
        }
    }
}
