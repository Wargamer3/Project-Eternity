using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The menu that gives the selected entry the names it can use: objects, animations, bones, materials and textures of the scene.
    /// </summary>
    public sealed class SceneNameMenu
    {
        private readonly ContextMenuStrip Menu;
        // The settings of the entry the names are for.
        private readonly PropertyGrid Inspector;
        private readonly CinematicPreview Preview;
        // The model chosen to hold an object, and its bone: the object is given to them without moving, which takes more than writing their names.
        public string HolderName { get; private set; }
        public int HolderNodeIndex { get; private set; }

        // Asks for the preview to show the scene as it is now, before its models are read.
        public event EventHandler PreviewRequested;
        public event EventHandler NameChosen;
        public event EventHandler HolderChosen;

        public SceneNameMenu(PropertyGrid Inspector, CinematicPreview Preview)
        {
            this.Inspector = Inspector;
            this.Preview = Preview;
            Menu = new ContextMenuStrip();
            HolderName = string.Empty;
        }

        /// <summary>
        /// Shows the names the selected entry can take, under a button.
        /// </summary>
        public void Show(CinematicScene Scene, Button ChooseNameButton)
        {
            while (Menu.Items.Count > 0)
            {
                Menu.Items[0].Dispose();
            }

            SortedSet<string> SetObjectName = SceneNames.GetStageObjectNames(Scene);
            SetObjectName.UnionWith(SceneNames.GetAnimationNames(Scene));
            object NamedEntry = Inspector.SelectedObject;
            if (NamedEntry is SceneCameraFollow)
            {
                AddNameChoices("Followed object", nameof(SceneCameraFollow.ObjectName), SetObjectName);
            }
            else if (NamedEntry is SceneCameraFocus)
            {
                AddNameChoices("Object in focus", nameof(SceneCameraFocus.ObjectName), SetObjectName);
            }
            else if (NamedEntry is SceneLight)
            {
                AddLightedChoices(Scene, nameof(SceneLight.LightingGroup), ((SceneLight)NamedEntry).LightingGroup);
            }
            else if (NamedEntry is ScenePointLight)
            {
                AddLightedChoices(Scene, nameof(ScenePointLight.LightingGroup), ((ScenePointLight)NamedEntry).LightingGroup);
                AddNameChoices("Object holding the light", nameof(ScenePointLight.PositionNode), SetObjectName);
            }
            else if (NamedEntry is SceneModel)
            {
                AddNameChoices("Parent model", nameof(SceneModel.ParentModelName), SceneNames.GetStageModelNames(Scene));
                AddNameChoices("Idle animation", nameof(SceneModel.IdleClip), GetClipNames(nameof(SceneModel.Name)));
            }
            else if (NamedEntry is SceneWorldModel)
            {
                AddGameCharacterChoices();
                AddNameChoices("Idle animation", nameof(SceneWorldModel.IdleClip), GetClipNames(nameof(SceneWorldModel.Name)));
            }
            else if (NamedEntry is SceneTexture)
            {
                string ModelName = ((SceneTexture)NamedEntry).ModelName;
                AddNameChoices("Material", nameof(SceneTexture.Material), GetMaterialNames(ModelName));
                AddNameChoices("Texture", nameof(SceneTexture.TexturePath), SceneNames.GetFaceTexturePaths(Scene, ModelName));
            }
            else if (NamedEntry is SceneMouthTexture)
            {
                string ModelName = ((SceneMouthTexture)NamedEntry).ModelName;
                SortedSet<string> SetTexturePath = SceneNames.GetFaceTexturePaths(Scene, ModelName);
                AddNameChoices("Speaker", nameof(SceneMouthTexture.Speaker), SceneNames.GetSpeakerNames(Scene));
                AddNameChoices("Material", nameof(SceneMouthTexture.Material), GetMaterialNames(ModelName));
                AddNameChoices("Closed mouth", nameof(SceneMouthTexture.ClosedTexture), SetTexturePath);
                AddNameChoices("Open mouth", nameof(SceneMouthTexture.OpenTexture), SetTexturePath);
            }
            else if (NamedEntry is SceneGesture)
            {
                AddNameChoices("Animation", nameof(SceneGesture.Clip), GetClipNames(nameof(SceneGesture.ModelName)));
                AddBoneChoices((SceneGesture)NamedEntry);
            }
            else if (NamedEntry is SceneAttachment)
            {
                AddHolderChoices((SceneAttachment)NamedEntry, SceneNames.GetStageModelNames(Scene));
            }
            else if (NamedEntry is SceneFace)
            {
                AddLookChoices(Scene, (SceneFace)NamedEntry);
            }
            else
            {
                AddNameChoices("Animation", nameof(SceneModelClip.Clip), GetClipNames(nameof(SceneModelClip.ModelName)));
            }

            Menu.Show(ChooseNameButton, new System.Drawing.Point(0, ChooseNameButton.Height));
        }

        /// <summary>
        /// The animations of the model the shown entry names in that property.
        /// </summary>
        private List<string> GetClipNames(string ModelNameProperty)
        {
            PreviewRequested(this, EventArgs.Empty);
            object NamedEntry = Inspector.SelectedObject;
            return Preview.GetModelClipNames(Convert.ToString(TypeDescriptor.GetProperties(NamedEntry)[ModelNameProperty].GetValue(NamedEntry)));
        }

        private List<string> GetMaterialNames(string ModelName)
        {
            PreviewRequested(this, EventArgs.Empty);
            return Preview.GetModelMaterialNames(ModelName);
        }

        private void AddNameChoices(string Caption, string PropertyName, IEnumerable<string> ListName)
        {
            ToolStripMenuItem PropertyMenu = new ToolStripMenuItem(Caption);
            PropertyMenu.Name = PropertyName;
            PropertyMenu.DropDownItemClicked += ChooseName;
            PropertyMenu.DropDownItems.Add("(none)").Name = string.Empty;
            foreach (string ChoiceName in ListName)
            {
                PropertyMenu.DropDownItems.Add(ChoiceName.Replace("&", "&&")).Name = ChoiceName;
            }

            Menu.Items.Add(PropertyMenu);
        }

        /// <summary>
        /// Adds those a light can be for, with a mark on the ones it is for.
        /// </summary>
        private void AddLightedChoices(CinematicScene Scene, string PropertyName, string LightingGroup)
        {
            ToolStripMenuItem PropertyMenu = new ToolStripMenuItem("Who it lights");
            PropertyMenu.Name = PropertyName;
            PropertyMenu.DropDownItemClicked += ChooseName;
            foreach (string GroupName in SceneLightEdit.GetGroupNames(Scene))
            {
                ToolStripMenuItem GroupItem = new ToolStripMenuItem(GroupName.Replace("&", "&&"));
                GroupItem.Name = GroupName;
                GroupItem.Checked = GroupName == LightingGroup;
                PropertyMenu.DropDownItems.Add(GroupItem);
            }

            Menu.Items.Add(PropertyMenu);
        }

        /// <summary>
        /// Adds the characters the open game can lend where it shows the scene.
        /// </summary>
        private void AddGameCharacterChoices()
        {
            SceneViewCast GameCast = Preview.GameCast;
            if (GameCast == null)
            {
                return;
            }

            ToolStripMenuItem PropertyMenu = new ToolStripMenuItem("Character of the game");
            PropertyMenu.Name = nameof(SceneWorldModel.WorldName);
            PropertyMenu.DropDownItemClicked += ChooseName;
            PropertyMenu.DropDownItems.Add("(none)").Name = string.Empty;
            for (int N = 0; N < GameCast.ListWorldName.Count; N++)
            {
                PropertyMenu.DropDownItems.Add(GameCast.ListWorldNameLabel[N].Replace("&", "&&")).Name = GameCast.ListWorldName[N];
            }

            Menu.Items.Add(PropertyMenu);
        }

        /// <summary>
        /// Adds the bones a gesture can move. The menu stays open to choose several, and the preview shows the one the mouse is on.
        /// </summary>
        private void AddBoneChoices(SceneGesture Gesture)
        {
            ToolStripMenuItem BoneMenu = new ToolStripMenuItem("Parts of the body");
            BoneMenu.Name = nameof(SceneGesture.Bones);
            BoneMenu.DropDownItemClicked += ChooseBone;
            BoneMenu.DropDown.Closing += KeepBoneMenuOpen;
            List<string> ListChosenBone = Gesture.GetBoneNames();
            foreach (string BoneName in Preview.GetModelBoneNames(Gesture.ModelName))
            {
                ToolStripMenuItem BoneItem = new ToolStripMenuItem(BoneName.Replace("&", "&&"));
                BoneItem.Name = BoneName;
                BoneItem.Checked = ListChosenBone.Contains(BoneName);
                BoneItem.MouseEnter += PointAtBone;
                BoneItem.MouseLeave += LeaveBone;
                BoneMenu.DropDownItems.Add(BoneItem);
            }

            Menu.Items.Add(BoneMenu);
        }

        /// <summary>
        /// Adds the models that can hold the object, the bones of the one that does, and what puts the object right on the bone.
        /// </summary>
        private void AddHolderChoices(SceneAttachment Attachment, HashSet<string> SetModelName)
        {
            SortedSet<string> SetHolderName = new SortedSet<string>(SetModelName, StringComparer.Ordinal);
            SetHolderName.Remove(Attachment.ObjectName);
            AddNameChoices("Held by", nameof(SceneAttachment.HolderName), SetHolderName);
            if (Attachment.HolderName.Length == 0)
            {
                return;
            }

            PreviewRequested(this, EventArgs.Empty);
            ToolStripMenuItem BoneMenu = CreateBoneMenu("(none)", Attachment.HolderName, SceneAttachmentEdit.GetHoldingBoneName(Preview, Attachment));
            BoneMenu.DropDownItemClicked += ChooseHoldingBone;
            foreach (ToolStripItem BoneItem in BoneMenu.DropDownItems)
            {
                if (BoneItem.Name.Length > 0)
                {
                    BoneItem.MouseEnter += PointAtBone;
                    BoneItem.MouseLeave += LeaveBone;
                }
            }

            Menu.Items.Add(BoneMenu);
            Menu.Items.Add("Put right on the bone", null, PutOnBone);
        }

        /// <summary>
        /// Adds the models and the cameras a face can look at, and the bones of the model it does.
        /// </summary>
        private void AddLookChoices(CinematicScene Scene, SceneFace Face)
        {
            SortedSet<string> SetModelName = new SortedSet<string>(SceneNames.GetStageModelNames(Scene), StringComparer.Ordinal);
            SortedSet<string> SetLookName = new SortedSet<string>(SetModelName, StringComparer.Ordinal);
            SetLookName.UnionWith(SceneNames.GetCameraNames(Scene));
            SetLookName.Remove(Face.ModelName);
            AddNameChoices("Look at", nameof(SceneFace.LookAtName), SetLookName);
            if (!SetModelName.Contains(Face.LookAtName))
            {
                return;
            }

            PreviewRequested(this, EventArgs.Empty);
            string LookedBoneName = SceneAttachmentEdit.GetBoneName(Preview, Face.LookAtName, Face.LookAtNodeIndex);
            ToolStripMenuItem BoneMenu = CreateBoneMenu("(head)", Face.LookAtName, LookedBoneName);
            BoneMenu.DropDownItemClicked += ChooseLookedBone;
            Menu.Items.Add(BoneMenu);
        }

        /// <summary>
        /// The bones of a model under what stands for none of them, with a mark on the chosen one.
        /// </summary>
        private ToolStripMenuItem CreateBoneMenu(string NoBoneCaption, string ModelName, string ChosenBoneName)
        {
            ToolStripMenuItem BoneMenu = new ToolStripMenuItem("Bone");
            BoneMenu.DropDownItems.Add(NoBoneCaption).Name = string.Empty;
            foreach (string BoneName in Preview.GetModelBoneNames(ModelName))
            {
                ToolStripMenuItem BoneItem = new ToolStripMenuItem(BoneName.Replace("&", "&&"));
                BoneItem.Name = BoneName;
                BoneItem.Checked = BoneName == ChosenBoneName;
                BoneMenu.DropDownItems.Add(BoneItem);
            }

            return BoneMenu;
        }

        private void PointAtBone(object sender, EventArgs e)
        {
            Preview.PointAtBone(((ToolStripItem)sender).Name);
        }

        private void LeaveBone(object sender, EventArgs e)
        {
            Preview.PointAtBone(string.Empty);
        }

        private void KeepBoneMenuOpen(object sender, ToolStripDropDownClosingEventArgs e)
        {
            e.Cancel = e.CloseReason == ToolStripDropDownCloseReason.ItemClicked;
        }

        /// <summary>
        /// Adds the clicked bone to the gesture, or takes it out.
        /// </summary>
        private void ChooseBone(object sender, ToolStripItemClickedEventArgs e)
        {
            SceneGesture Gesture = (SceneGesture)Inspector.SelectedObject;
            List<string> ListChosenBone = Gesture.GetBoneNames();
            ToolStripMenuItem BoneItem = (ToolStripMenuItem)e.ClickedItem;
            BoneItem.Checked = !BoneItem.Checked;
            if (BoneItem.Checked)
            {
                ListChosenBone.Add(BoneItem.Name);
            }
            else
            {
                ListChosenBone.Remove(BoneItem.Name);
            }

            Gesture.Bones = string.Join(", ", ListChosenBone);
            NameChosen(this, EventArgs.Empty);
        }

        private void ChooseName(object sender, ToolStripItemClickedEventArgs e)
        {
            object NamedEntry = Inspector.SelectedObject;
            if (NamedEntry is SceneAttachment)
            {
                // The bones of another model are not the same.
                HolderName = e.ClickedItem.Name;
                HolderNodeIndex = -1;
                HolderChosen(this, EventArgs.Empty);
                return;
            }

            SceneFace NamedFace = NamedEntry as SceneFace;
            if (NamedFace != null)
            {
                // The bones of another model are not the same.
                NamedFace.LookAtNodeIndex = -1;
            }

            TypeDescriptor.GetProperties(NamedEntry)[e.ClickedItem.OwnerItem.Name].SetValue(NamedEntry, e.ClickedItem.Name);
            NameChosen(this, EventArgs.Empty);
        }

        private void ChooseLookedBone(object sender, ToolStripItemClickedEventArgs e)
        {
            SceneFace Face = (SceneFace)Inspector.SelectedObject;
            Face.LookAtNodeIndex = -1;
            if (e.ClickedItem.Name.Length > 0)
            {
                Face.LookAtNodeIndex = Preview.GetModelNodeIndex(Face.LookAtName, e.ClickedItem.Name);
            }

            NameChosen(this, EventArgs.Empty);
        }

        private void ChooseHoldingBone(object sender, ToolStripItemClickedEventArgs e)
        {
            SceneAttachment Attachment = (SceneAttachment)Inspector.SelectedObject;
            HolderName = Attachment.HolderName;
            HolderNodeIndex = -1;
            if (e.ClickedItem.Name.Length > 0)
            {
                HolderNodeIndex = Preview.GetModelNodeIndex(Attachment.HolderName, e.ClickedItem.Name);
            }

            HolderChosen(this, EventArgs.Empty);
        }

        private void PutOnBone(object sender, EventArgs e)
        {
            SceneAttachment Attachment = (SceneAttachment)Inspector.SelectedObject;
            Attachment.SetPlace(Vector3.Zero, Quaternion.Identity, CinematicScene.ReadVector(Attachment.Scale, Vector3.One));
            NameChosen(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            Menu.Dispose();
        }
    }
}
