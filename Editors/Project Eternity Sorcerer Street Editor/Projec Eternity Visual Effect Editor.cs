using System;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Editors.SorcererStreetEffectEditor
{
    public partial class ProjecEternityVisualEffectEditor : BaseEditor
    {
        private VisualEffectAnimation ActiveAnimation;
        private bool UpdatingSlider;

        public ProjecEternityVisualEffectEditor()
        {
            InitializeComponent();
        }

        public ProjecEternityVisualEffectEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                ActiveAnimation = new VisualEffectAnimation();
                ActiveAnimation.Save(FilePath);
            }
            else
            {
                ActiveAnimation = VisualEffectAnimation.FromFile(FilePath);
            }

            Text = Path.GetFileNameWithoutExtension(FilePath) + " - Project Eternity Effect Editor";
            RefreshTreeView();
        }

        public override EditorInfo[] LoadEditors()
        {
            Directory.CreateDirectory("Content/Sorcerer Street/Effects");
            return new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathSorcererStreetEffects }, "Sorcerer Street/Effects/", new string[] { ".pefx" }, typeof(ProjecEternityVisualEffectEditor)),
            };
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            ActiveAnimation.Save(ItemPath);
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileName(FilePath));
        }

        private void AddEmitter_Click(object Sender, EventArgs Args)
        {
            ActiveAnimation.AddEmitter();
            RefreshTreeView();
        }

        private void Add_Click(object Sender, EventArgs Args)
        {
            try
            {
                ActiveAnimation.AddQuad();
                RefreshTreeView();
            }
            catch (Exception Error)
            {
                MessageBox.Show(this, Error.Message, "Add quad");
            }
        }

        private void Move_Click(object Sender, EventArgs Args)
        {
            try
            {
                EffectNode SelectedNode = null;
                if (tvEffect.SelectedNode != null)
                {
                    SelectedNode = tvEffect.SelectedNode.Tag as EffectNode;
                }

                int NodeIndex = -1;
                if (SelectedNode != null)
                {
                    NodeIndex = ActiveAnimation.Model.Nodes.IndexOf(SelectedNode);
                }

                ActiveAnimation.AddMovement(NodeIndex);
                RefreshTreeView();
            }
            catch (Exception Error)
            {
                MessageBox.Show(this, Error.Message, "Add movement");
            }
        }

        private void Image_Click(object Sender, EventArgs Args)
        {
            VisualEffectAnimation.EffectMaterial SelectedMaterial = null;
            if (tvEffect.SelectedNode != null)
            {
                SelectedMaterial = tvEffect.SelectedNode.Tag as VisualEffectAnimation.EffectMaterial;
            }

            if (SelectedMaterial == null)
            {
                MessageBox.Show(this, "Select a material first.", "Set image");
                return;
            }

            using (OpenFileDialog Dialog = new OpenFileDialog
            {
                Title = "Select an effect image",
                Filter = "Images (*.png;*.jpg)|*.png;*.jpg"
            }

            )
            {
                if (Dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    byte[] ImageBytes = File.ReadAllBytes(Dialog.FileName);
                    using (MemoryStream Source = new MemoryStream(ImageBytes))
                    {
                        using (System.Drawing.Image Check = System.Drawing.Image.FromStream(Source))
                        {
                            ActiveAnimation.SetMaterialImage(SelectedMaterial.Index, ImageBytes, Path.GetFileName(Dialog.FileName));
                            RefreshTreeView();
                        }
                    }
                }
                catch (Exception Error)
                {
                    MessageBox.Show(this, Error.Message, "Set image");
                }
            }
        }

        private void Fade_Click(object Sender, EventArgs Args)
        {
            try
            {
                VisualEffectAnimation.EffectMaterial Material = null;
                if (tvEffect.SelectedNode != null)
                {
                    Material = tvEffect.SelectedNode.Tag as VisualEffectAnimation.EffectMaterial;
                }

                int MaterialIndex = -1;
                if (Material != null)
                {
                    MaterialIndex = Material.Index;
                }
                ActiveAnimation.AddFade(MaterialIndex);
                RefreshTreeView();
            }
            catch (Exception Error)
            {
                MessageBox.Show(this, Error.Message, "Add fade");
            }
        }

        private void Play_Click(object Sender, EventArgs Args)
        {
            Preview.TogglePlayback();
        }

        private void pgEffect_PropertyValueChanged(object Sender, PropertyValueChangedEventArgs Args)
        {
            RefreshPreview();
        }

        private void RefreshTreeView()
        {
            tvEffect.BeginUpdate();
            tvEffect.Nodes.Clear();
            TreeNode Animations = tvEffect.Nodes.Add("Animations");
            foreach (VisualEffectAnimation.EffectAnimation ActiveAnimation in ActiveAnimation.Animations)
            {
                string Name = ActiveAnimation.Name;
                if (Name == null)
                {
                    Name = "Animation " + ActiveAnimation.Index;
                }
                TreeNode AnimationNode = Animations.Nodes.Add(Name);
                AnimationNode.Tag = ActiveAnimation;
            }

            TreeNode Materials = tvEffect.Nodes.Add("Materials");
            foreach (VisualEffectAnimation.EffectMaterial ActiveMaterial in ActiveAnimation.Materials)
            {
                string Name = ActiveMaterial.Name;
                if (Name == null)
                {
                    Name = "Material " + ActiveMaterial.Index;
                }
                TreeNode MaterialNode = Materials.Nodes.Add(Name);
                MaterialNode.Tag = ActiveMaterial;
                foreach (VisualEffectAnimation.EffectCurve4 Curve in ActiveMaterial.Color)
                {
                    for (int I = 0; I < Curve.Times.Length; I++)
                    {
                        MaterialNode.Nodes.Add(new TreeNode("Color at " + Curve.Times[I]) { Tag = new ColorKey(Curve, I) });
                    }
                }
            }

            TreeNode Images = tvEffect.Nodes.Add("Images");
            foreach (VisualEffectAnimation.EffectImage Image in ActiveAnimation.Images)
            {
                string Name = Image.Name;
                if (Name == null)
                {
                    Name = "Image " + Image.Index;
                }
                TreeNode ImageNode = Images.Nodes.Add(Name);
                ImageNode.Tag = Image;
            }

            TreeNode Billboards = tvEffect.Nodes.Add("Billboards");
            foreach (VisualEffectAnimation.EffectBillboard Billboard in ActiveAnimation.Billboards)
            {
                TreeNode BillboardNode = Billboards.Nodes.Add(Billboard.Node + " (" + Billboard.Mode + ")");
                BillboardNode.Tag = Billboard;
            }

            if (ActiveAnimation.Model != null)
            {
                if (ActiveAnimation.Model.ListEmitter.Count > 0)
                {
                    TreeNode Emitters = tvEffect.Nodes.Add("Particle emitters");
                    foreach (EffectEmitter ActiveEmitter in ActiveAnimation.Model.ListEmitter)
                    {
                        Emitters.Nodes.Add(new TreeNode(ActiveEmitter.Name) { Tag = ActiveEmitter });
                    }
                }

                TreeNode Nodes = tvEffect.Nodes.Add("Nodes");
                foreach (EffectNode ActiveNode in ActiveAnimation.Model.Nodes)
                {
                    TreeNode EffectNode = Nodes.Nodes.Add(ActiveNode.Name);
                    EffectNode.Tag = ActiveNode;
                }

                TreeNode Meshes = tvEffect.Nodes.Add("Meshes");
                foreach (EffectMesh ActiveMesh in ActiveAnimation.Model.Meshes)
                {
                    TreeNode MeshNode = Meshes.Nodes.Add(ActiveMesh.Name);
                    MeshNode.Tag = ActiveMesh;
                }

                TreeNode Tracks = tvEffect.Nodes.Add("Node tracks");
                foreach (EffectNodeTrack Track in ActiveAnimation.Model.Tracks)
                {
                    TreeNode TrackNode = Tracks.Nodes.Add(Track.Node + " " + Track.Property);
                    TrackNode.Tag = Track;
                    for (int I = 0; I < Track.Times.Length; I++)
                    {
                        TrackNode.Nodes.Add(new TreeNode("Key at " + Track.Times[I]) { Tag = new NodeKey(Track, I) });
                    }
                }
            }

            tvEffect.ExpandAll();
            tvEffect.EndUpdate();
            pgEffect.SelectedObject = null;

            double Duration = 0;
            if (ActiveAnimation.DefaultAnimationIndex >= 0 && ActiveAnimation.DefaultAnimationIndex < ActiveAnimation.Animations.Count)
            {
                Duration = ActiveAnimation.Animations[ActiveAnimation.DefaultAnimationIndex].Duration;
            }

            UpdatingSlider = true;
            int Maximum = Duration <= 0 ? 0 : (int)Math.Min(Duration * 1000d, int.MaxValue);
            if (trkAnimationTime.Value > Maximum)
            {
                trkAnimationTime.Value = 0;
            }
            trkAnimationTime.Maximum = Maximum;
            trkAnimationTime.Value = 0;
            UpdatingSlider = false;
            Preview.SetSeconds(0);

            string Source = string.IsNullOrEmpty(ActiveAnimation.FileName) ? "Empty effect" : ActiveAnimation.FileName;
            lblStatus.Text = Source + "    " + ActiveAnimation.Animations.Count + " animations, " + ActiveAnimation.Materials.Count + " materials, " + ActiveAnimation.Images.Count + " images, " +
                ActiveAnimation.Billboards.Count + " billboards";
            RefreshPreview();
        }

        private void RefreshPreview()
        {
            try
            {
                Preview.ShowDocument(ActiveAnimation);
            }
            catch (Exception Error)
            {
                Preview.ClearModel();
                lblStatus.Text = "Preview unavailable: " + Error.Message;
            }
            if (ActiveAnimation.Model == null && ActiveAnimation.IsEffect)
            {
                lblStatus.Text = "Legacy metadata-only effect: import its source to enable playback.";
            }
        }

        private void tvEffect_AfterSelect(object sender, TreeViewEventArgs e)
        {
            pgEffect.SelectedObject = e.Node.Tag;
        }

        private void trkAnimationTime_Scroll(object sender, EventArgs e)
        {
            if (UpdatingSlider)
            {
                return;
            }

            Preview.SetSeconds(trkAnimationTime.Value / 1000d);
        }

        private sealed class NodeKey
        {
            private readonly EffectNodeTrack Track;
            private readonly int Index;

            public float Time
            {
                get
                {
                    return Track.Times[Index];
                }

                set
                {
                    Track.Times[Index] = value;
                }
            }

            public float X
            {
                get
                {
                    return Get(0);
                }

                set
                {
                    Set(0, value);
                }
            }

            public float Y
            {
                get
                {
                    return Get(1);
                }

                set
                {
                    Set(1, value);
                }
            }

            public float Z
            {
                get
                {
                    return Get(2);
                }

                set
                {
                    Set(2, value);
                }
            }

            public float W
            {
                get
                {
                    return Get(3);
                }

                set
                {
                    Set(3, value);
                }
            }

            public NodeKey(EffectNodeTrack Track, int Index)
            {
                this.Track = Track;
                this.Index = Index;
            }

            private float Get(int I)
            {
                if (I < Track.Values[Index].Length)
                {
                    return Track.Values[Index][I];
                }
                else
                {
                    return 0;
                }
            }

            private void Set(int I, float Value)
            {
                Track.Values[Index][I] = Value;
            }
        }

        private sealed class ColorKey
        {
            private readonly VisualEffectAnimation.EffectCurve4 Curve;
            private readonly int Index;

            public float Time
            {
                get
                {
                    return Curve.Times[Index];
                }

                set
                {
                    Curve.Times[Index] = value;
                }
            }
            public float Red
            {
                get
                {
                    return Curve.Values[Index].X;
                }

                set
                {
                    Microsoft.Xna.Framework.Vector4 V = Curve.Values[Index];
                    V.X = value;
                    Curve.Values[Index] = V;
                }
            }
            public float Green
            {
                get
                {
                    return Curve.Values[Index].Y;
                }

                set
                {
                    Microsoft.Xna.Framework.Vector4 V = Curve.Values[Index];
                    V.Y = value;
                    Curve.Values[Index] = V;
                }
            }
            public float Blue
            {
                get
                {
                    return Curve.Values[Index].Z;
                }

                set
                {
                    Microsoft.Xna.Framework.Vector4 V = Curve.Values[Index];
                    V.Z = value;
                    Curve.Values[Index] = V;
                }
            }
            public float Alpha
            {
                get
                {
                    return Curve.Values[Index].W;
                }

                set
                {
                    Microsoft.Xna.Framework.Vector4 V = Curve.Values[Index];
                    V.W = value;
                    Curve.Values[Index] = V;
                }
            }

            public ColorKey(VisualEffectAnimation.EffectCurve4 Curve, int Index)
            {
                this.Curve = Curve;
                this.Index = Index;
            }
        }
    }
}
