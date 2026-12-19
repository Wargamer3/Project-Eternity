using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The tree brush's Generate tool: builds a tree from the parts of the scanned trees by its node graph, shows it under the pointer,
    // and saves it with its graph in Generated Trees, where the forest finds it at the next start. The graph's canvas lies over the
    // bottom of the view: select a node to change its settings, and link a Leaves node's input to the Leaves output of the trunk or
    // of a Limbs node that has none. It also rebuilds the scanned trees as they stand into the forest's Trees 4, so they get the
    // card levels of the generated trees.
    sealed class TreeGenerator
    {
        public enum Actions { Species, PreviousSeed, NextSeed, NewSeed, Save, BakeScans, AddLimbs, AddLeaves, DeleteNode }

        public const string PartsFolder = "Trees 4 Source";
        public const string ScansFolder = "Trees 4";
        public const string OutputFolder = "Generated Trees";

        // Set by the reading thread once every scanned tree is split.
        TreePartLibrary Library;
        Thread ReadingThread;
        Thread BakingThread;
        public TreeGraph Graph;
        public int SelectedNode;
        // The Leaves node whose input was clicked, waiting for the output it links to; -1 when none.
        public int LinkingLeaves;
        // The glb drawn under the pointer, rewritten when the graph changes; null until the first one is built.
        public string PreviewModel;
        bool PreviewOutdated;
        public string Status;

        public TreeGenerator()
        {
            LinkingLeaves = -1;
            Status = "";
        }

        // Starts splitting the scanned trees the first time the tool opens; it takes a few seconds.
        public void Open()
        {
            if (ReadingThread != null)
            {
                return;
            }

            Status = "Splitting the trees of " + PartsFolder + "...";
            ReadingThread = new Thread(ReadLibrary);
            ReadingThread.IsBackground = true;
            ReadingThread.Start();
        }

        void ReadLibrary()
        {
            Library = new TreePartLibrary(Path.Combine(WorldSlot.ModelsRoot(), PartsFolder));
        }

        public bool IsReady()
        {
            return Library != null && Library.ListSpecies.Count > 0 && Graph != null;
        }

        public TreeSpecies GetSpecies()
        {
            return Library.GetSpecies(Graph.Species);
        }

        public void Activate(Actions Action)
        {
            if (!IsReady())
            {
                return;
            }

            switch (Action)
            {
                case Actions.Species:
                    int SpeciesIndex = (Library.ListSpecies.IndexOf(GetSpecies()) + 1) % Library.ListSpecies.Count;
                    Graph = TreeGraph.CreateForSpecies(Library.ListSpecies[SpeciesIndex], Graph.Seed);
                    SelectNode(0);
                    break;

                case Actions.PreviousSeed:
                    Graph.Seed = Math.Max(1, Graph.Seed - 1);
                    break;

                case Actions.NextSeed:
                    Graph.Seed++;
                    break;

                case Actions.NewSeed:
                    Graph.Seed = new Random().Next(1, 100000);
                    break;

                case Actions.Save:
                    Save();
                    return;

                case Actions.BakeScans:
                    StartBakingScans();
                    return;

                case Actions.AddLimbs:
                    SelectNode(Graph.AddLimbs());
                    break;

                case Actions.AddLeaves:
                    if (!CanAddLeaves())
                    {
                        return;
                    }
                    SelectNode(Graph.AddLeaves(Graph.GetLeafParent(SelectedNode)));
                    break;

                case Actions.DeleteNode:
                    if (!CanDeleteNode())
                    {
                        return;
                    }
                    Graph.DeleteNode(SelectedNode);
                    SelectNode(0);
                    break;
            }

            PreviewOutdated = true;
        }

        // Leaves go on the selected trunk or Limbs node when it has none.
        public bool CanAddLeaves()
        {
            return Graph.GetNodeKind(SelectedNode) != TreeGraph.NodeKinds.Leaves && !Graph.HasLeaves(Graph.GetLeafParent(SelectedNode));
        }

        public bool CanDeleteNode()
        {
            return Graph.GetNodeKind(SelectedNode) != TreeGraph.NodeKinds.Trunk;
        }

        public void SelectNode(int Node)
        {
            SelectedNode = Node;
            LinkingLeaves = -1;
        }

        // One step of a setting of the selected node up or down.
        public void ChangeSetting(int Setting, int Direction)
        {
            if (!IsReady())
            {
                return;
            }

            Graph.ChangeSetting(SelectedNode, Setting, Direction, GetSpecies());
            PreviewOutdated = true;
        }

        // A click on a Leaves node's input starts a link, or cancels the one it started.
        public void PickLeavesInput(int LeavesIndex)
        {
            if (LinkingLeaves == LeavesIndex)
            {
                LinkingLeaves = -1;
                return;
            }

            SelectedNode = Graph.GetLeavesNode(LeavesIndex);
            LinkingLeaves = LeavesIndex;
            Status = "Click the Leaves output of the trunk or of a Limbs node without leaves.";
        }

        // A click on the Leaves output of the trunk or of a Limbs node ends the link started at a Leaves node's input.
        public void PickLeavesOutput(int Node)
        {
            if (LinkingLeaves < 0)
            {
                return;
            }

            int Parent = Graph.GetLeafParent(Node);
            if (Graph.ListLeaves[LinkingLeaves].Parent != Parent && Graph.HasLeaves(Parent))
            {
                Status = Graph.GetTitle(Node, GetSpecies()) + " has leaves already.";
                return;
            }

            Graph.LinkLeaves(LinkingLeaves, Parent);
            LinkingLeaves = -1;
            Status = "";
            PreviewOutdated = true;
        }

        // A tree row clicked while the tool is open: a generated tree brings back its graph, a scanned tree becomes the trunk.
        public void OpenModel(string Model)
        {
            if (!IsReady())
            {
                return;
            }

            TreeGraph SavedGraph = TreeGraph.Read(Model);
            if (SavedGraph != null)
            {
                Graph = SavedGraph;
                SelectNode(0);
                Status = "Opened the graph of " + Path.GetFileNameWithoutExtension(Model) + ".";
                PreviewOutdated = true;
                return;
            }

            foreach (TreeSpecies Species in Library.ListSpecies)
            {
                foreach (TreePartSource Source in Species.ListSources)
                {
                    if (string.Equals(Source.FilePath, Model, StringComparison.OrdinalIgnoreCase))
                    {
                        if (Graph.Species != Species.Name)
                        {
                            Graph = TreeGraph.CreateForSpecies(Species, Graph.Seed);
                        }
                        Graph.Trunk.Source = Source.Name;
                        SelectNode(0);
                        PreviewOutdated = true;
                        return;
                    }
                }
            }
            Status = Path.GetFileNameWithoutExtension(Model) + " has no graph and is not in " + PartsFolder + ".";
        }

        // Rebuilds the tree under the pointer when the graph changed since the last one.
        public void UpdatePreview(GraphicsDevice Device)
        {
            if (Library == null || Library.ListSpecies.Count == 0)
            {
                return;
            }

            if (Graph == null)
            {
                Graph = TreeGraph.CreateForSpecies(Library.ListSpecies[0], 1);
                PreviewOutdated = true;
            }
            if (!PreviewOutdated && PreviewModel != null)
            {
                return;
            }

            string PreviewPath = Path.Combine(Path.GetTempPath(), "Project Eternity Tree Preview.glb");
            ForestScatter.ReleaseTreeModel(Device, PreviewPath);
            WriteTree(PreviewPath);
            PreviewModel = PreviewPath;
            PreviewOutdated = false;
            if (Status.StartsWith("Splitting"))
            {
                Status = "";
            }
        }

        void WriteTree(string FilePath)
        {
            TreeSpecies Species = GetSpecies();
            TreePartSource TrunkSource = Species.GetSource(Graph.Trunk.Source);
            // The tree keeps the real size of its trunk's source, stretched by the trunk's height.
            float TreeHeight = TrunkSource.Height * Graph.Trunk.Height;
            TreeAssembly Assembly = TreeKitbash.Build(Species, Graph, TreeHeight);
            new TreeGlbWriter().Save(FilePath, Assembly, Graph, TrunkSource.FilePath, TreeHeight);
        }

        void Save()
        {
            string Folder = Path.Combine(WorldSlot.ModelsRoot(), OutputFolder);
            Directory.CreateDirectory(Folder);
            int Number = 1;
            string FilePath = Path.Combine(Folder, Graph.Species + " Kitbash " + Number + ".glb");
            while (File.Exists(FilePath))
            {
                Number++;
                FilePath = Path.Combine(Folder, Graph.Species + " Kitbash " + Number + ".glb");
            }

            WriteTree(FilePath);
            Status = "Saved " + OutputFolder + " / " + Path.GetFileNameWithoutExtension(FilePath) + ". The forest plants it from the next start.";
        }

        // Rebuilds every scanned tree into the forest's folder in the background, under the scan's own name.
        void StartBakingScans()
        {
            if (BakingThread != null && BakingThread.IsAlive)
            {
                return;
            }

            BakingThread = new Thread(BakeScans);
            BakingThread.IsBackground = true;
            BakingThread.Start();
        }

        void BakeScans()
        {
            string Folder = Path.Combine(WorldSlot.ModelsRoot(), ScansFolder);
            Directory.CreateDirectory(Folder);
            int Baked = 0;
            foreach (TreeSpecies Species in Library.ListSpecies)
            {
                foreach (TreePartSource Source in Species.ListSources)
                {
                    Status = "Baking " + Source.Name + "...";
                    TreeAssembly Assembly = TreeKitbash.BuildScan(Source);
                    new TreeGlbWriter().Save(Path.Combine(Folder, Path.GetFileName(Source.FilePath)), Assembly, null, Source.FilePath, Source.Height);
                    Baked++;
                }
            }
            Status = "Baked " + Baked + " scanned trees into " + ScansFolder + ". The forest draws them from the next start.";
        }

        public void AddStatusLines(List<string> ListLines)
        {
            if (!IsReady())
            {
                ListLines.Add(Status);
                return;
            }

            ListLines.Add("Click the ground for a new seed.");
            if (Status.Length > 0)
            {
                ListLines.Add(Status);
            }
        }

        public string GetSpeciesLabel()
        {
            if (!IsReady())
            {
                return "Species";
            }
            return Graph.Species;
        }
    }
}
