using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Models made in the background, one after the other in the order they are asked for, so that a scene's models load during the one before without
    /// holding its picture. The device takes textures and buffers from any thread. The shaders must be loaded before: a model made earlier does it.
    /// The camera packs asked for are read between the models, and are kept.
    /// </summary>
    public class OpeningModelLoader
    {
        private readonly GraphicsDevice Device;
        private readonly ContentManager Content;
        private readonly object LoadLock;
        private readonly List<string> ListWaitingPath;
        private readonly Dictionary<string, CharacterModel> DicModelByPath;
        private readonly List<string> ListWaitingCameraPath;
        private readonly Dictionary<string, OpeningCameraPack> DicCameraPackByPath;
        private string LoadingPath;
        private bool IsLoadingCamera;
        private bool IsWorking;
        private bool IsReleased;

        public OpeningModelLoader(GraphicsDevice Device, ContentManager Content)
        {
            this.Device = Device;
            this.Content = Content;
            LoadLock = new object();
            ListWaitingPath = new List<string>();
            DicModelByPath = new Dictionary<string, CharacterModel>();
            ListWaitingCameraPath = new List<string>();
            DicCameraPackByPath = new Dictionary<string, OpeningCameraPack>();
            LoadingPath = string.Empty;
            IsLoadingCamera = false;
            IsWorking = false;
            IsReleased = false;
        }

        /// <summary>
        /// Asks for a model, once however many times it is asked for before it is taken.
        /// </summary>
        public void Request(string ModelPath)
        {
            lock (LoadLock)
            {
                if (IsReleased || LoadingPath == ModelPath || ListWaitingPath.Contains(ModelPath) || DicModelByPath.ContainsKey(ModelPath))
                {
                    return;
                }

                ListWaitingPath.Add(ModelPath);
                StartWork();
            }
        }

        /// <summary>
        /// Asks for a camera pack, read once no model waits.
        /// </summary>
        public void RequestCamera(string PackPath)
        {
            lock (LoadLock)
            {
                if (IsReleased || LoadingPath == PackPath || ListWaitingCameraPath.Contains(PackPath) || DicCameraPackByPath.ContainsKey(PackPath))
                {
                    return;
                }

                ListWaitingCameraPath.Add(PackPath);
                StartWork();
            }
        }

        /// <summary>
        /// A camera pack asked for, which others may use too; the one being read is waited for. Null when the caller has to read it itself.
        /// </summary>
        public OpeningCameraPack GetCamera(string PackPath)
        {
            lock (LoadLock)
            {
                while (LoadingPath == PackPath)
                {
                    Monitor.Wait(LoadLock);
                }

                OpeningCameraPack LoadedPack;
                DicCameraPackByPath.TryGetValue(PackPath, out LoadedPack);
                return LoadedPack;
            }
        }

        /// <summary>
        /// The model asked for, which is the caller's from then on; the one being made is waited for. Null when it was not asked for, is still to be
        /// made or could not be: the caller then makes it itself, and meets what is wrong with it.
        /// </summary>
        public CharacterModel Take(string ModelPath)
        {
            lock (LoadLock)
            {
                while (LoadingPath == ModelPath)
                {
                    Monitor.Wait(LoadLock);
                }

                ListWaitingPath.Remove(ModelPath);
                CharacterModel LoadedModel;
                if (DicModelByPath.TryGetValue(ModelPath, out LoadedModel))
                {
                    DicModelByPath.Remove(ModelPath);
                }

                return LoadedModel;
            }
        }

        /// <summary>
        /// Drops what is not kept, made or still to be made: a scene left early never takes its models.
        /// </summary>
        public void KeepOnly(HashSet<string> SetKeptPath)
        {
            lock (LoadLock)
            {
                for (int W = ListWaitingPath.Count - 1; W >= 0; --W)
                {
                    if (!SetKeptPath.Contains(ListWaitingPath[W]))
                    {
                        ListWaitingPath.RemoveAt(W);
                    }
                }

                List<string> ListMadePath = new List<string>(DicModelByPath.Keys);
                foreach (string ModelPath in ListMadePath)
                {
                    if (!SetKeptPath.Contains(ModelPath))
                    {
                        CharacterModel MadeModel = DicModelByPath[ModelPath];
                        DicModelByPath.Remove(ModelPath);
                        if (MadeModel != null)
                        {
                            MadeModel.Dispose();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Drops what was not taken. A model still being made is dropped once it is done.
        /// </summary>
        public void Release()
        {
            lock (LoadLock)
            {
                IsReleased = true;
                ListWaitingPath.Clear();
                foreach (CharacterModel ActiveModel in DicModelByPath.Values)
                {
                    if (ActiveModel != null)
                    {
                        ActiveModel.Dispose();
                    }
                }

                DicModelByPath.Clear();
                ListWaitingCameraPath.Clear();
                DicCameraPackByPath.Clear();
            }
        }

        /// <summary>
        /// Called with the lock held.
        /// </summary>
        private void StartWork()
        {
            if (!IsWorking)
            {
                IsWorking = true;
                ThreadPool.QueueUserWorkItem(LoadFiles);
            }
        }

        private void LoadFiles(object State)
        {
            string NextPath = GetNextPath();
            while (NextPath.Length > 0)
            {
                if (IsLoadingCamera)
                {
                    KeepCamera(NextPath, ReadCamera(NextPath));
                }
                else
                {
                    KeepModel(NextPath, MakeModel(NextPath));
                }

                NextPath = GetNextPath();
            }
        }

        private CharacterModel MakeModel(string ModelPath)
        {
            try
            {
                return new CharacterModel(Device, Content, ModelPath, OpeningContent.IsBlendAdded(ModelPath));
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static OpeningCameraPack ReadCamera(string PackPath)
        {
            try
            {
                return new OpeningCameraPack(PackPath);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// The next model to make, else the next camera pack to read, or an empty path once there is none, where the work ends.
        /// </summary>
        private string GetNextPath()
        {
            lock (LoadLock)
            {
                List<string> ListNextPath = ListWaitingPath;
                IsLoadingCamera = false;
                if (ListWaitingPath.Count == 0)
                {
                    ListNextPath = ListWaitingCameraPath;
                    IsLoadingCamera = true;
                }

                if (ListNextPath.Count == 0)
                {
                    IsWorking = false;
                    return string.Empty;
                }

                LoadingPath = ListNextPath[0];
                ListNextPath.RemoveAt(0);
                return LoadingPath;
            }
        }

        private void KeepCamera(string PackPath, OpeningCameraPack LoadedPack)
        {
            lock (LoadLock)
            {
                LoadingPath = string.Empty;
                if (!IsReleased)
                {
                    DicCameraPackByPath[PackPath] = LoadedPack;
                }

                Monitor.PulseAll(LoadLock);
            }
        }

        private void KeepModel(string ModelPath, CharacterModel LoadedModel)
        {
            lock (LoadLock)
            {
                LoadingPath = string.Empty;
                if (!IsReleased)
                {
                    DicModelByPath[ModelPath] = LoadedModel;
                }
                else if (LoadedModel != null)
                {
                    LoadedModel.Dispose();
                }

                Monitor.PulseAll(LoadLock);
            }
        }
    }
}
