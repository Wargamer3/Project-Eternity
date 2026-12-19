using System;
using System.IO;
using System.ComponentModel;
using System.Drawing.Design;
using System.Collections.Generic;
using System.Windows.Forms.Design;
using ProjectEternity.Core.Editor;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A proficiency raised to a rank. With ReplacedWhenAlreadyTrained, a training another source already gives becomes a skill of the character's choice.
    public class UnlockableProficiency : UnlcokableItemType
    {
        public class CreatureSelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
            {
                IWindowsFormsEditorService svc = (IWindowsFormsEditorService) provider.GetService(typeof(IWindowsFormsEditorService));
                if (svc != null)
                {
                    List<string> ListItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimProficiencies, "Select a proficiency", false);
                    if (ListItems != null)
                    {
                        value = ListItems[0].Substring(0, ListItems[0].Length - 4).Substring(31);
                    }
                }
                return value;
            }
        }

        public const string UnlockableTypeName = "Proficiency";

        private ProficiencyLink Proficiency;
        private bool _ReplacedWhenAlreadyTrained = false;
        private bool _UsesFeatSubject = false;
        // The rank given to the subject of the feat that has this unlockable, loaded for that subject.
        private ProficiencyLink SubjectProficiency;

        public UnlockableProficiency()
            : base(UnlockableTypeName)
        {
            Proficiency = new ProficiencyLink(string.Empty);
        }

        protected UnlockableProficiency(BinaryReader BR)
            : this()
        {
            // Same layout as ProficiencyLink. The path is empty when the rank goes to the feat's subject: there is no file to load.
            Proficiency = new ProficiencyLink(BR.ReadString());
            Proficiency.ProficiencyRank = (Proficiency.ProficiencyRanks)BR.ReadByte();
            _ReplacedWhenAlreadyTrained = BR.ReadBoolean();
            _UsesFeatSubject = BR.ReadBoolean();
            if (!_UsesFeatSubject)
            {
                Proficiency.LinkedProficiency = new Proficiency(Proficiency.LinkedProficiencyRelativePath);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            Proficiency.Write(BW);
            BW.Write(_ReplacedWhenAlreadyTrained);
            BW.Write(_UsesFeatSubject);
        }

        public override void Unlock()
        {
            ProficiencyLink GrantedProficiency = Proficiency;
            if (_UsesFeatSubject)
            {
                string FeatSubject = Params.UnlockingFeatSubject;
                if (SubjectProficiency == null || SubjectProficiency.LinkedProficiencyRelativePath != FeatSubject)
                {
                    SubjectProficiency = new ProficiencyLink(FeatSubject);
                    SubjectProficiency.LinkedProficiency = new Proficiency(FeatSubject);
                }

                SubjectProficiency.ProficiencyRank = Proficiency.ProficiencyRank;
                GrantedProficiency = SubjectProficiency;
            }

            string ProficiencyPath = GrantedProficiency.LinkedProficiencyRelativePath;
            Params.Owner.RecordProficiencyGrant(ProficiencyPath, GrantedProficiency.ProficiencyRank, _ReplacedWhenAlreadyTrained);
            if (!DicSourceProficiency.TryGetValue(ProficiencyPath, out ProficiencyLink CurrentProficiency) || CurrentProficiency.ProficiencyRank < GrantedProficiency.ProficiencyRank)
            {
                GrantedProficiency.ComputeStatBonuses(Params.Owner);
                DicSourceProficiency[ProficiencyPath] = GrantedProficiency;
            }
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableProficiency NewUnlockable = new UnlockableProficiency();
            NewUnlockable.Proficiency = new ProficiencyLink(Proficiency.LinkedProficiencyRelativePath);
            NewUnlockable.Proficiency.LinkedProficiency = Proficiency.LinkedProficiency;
            NewUnlockable.Proficiency.ProficiencyRank = Proficiency.ProficiencyRank;
            NewUnlockable._ReplacedWhenAlreadyTrained = _ReplacedWhenAlreadyTrained;
            NewUnlockable._UsesFeatSubject = _UsesFeatSubject;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableProficiency(BR);
        }

        #region Properties


        
        [CategoryAttribute("Effect Attributes"),
        DescriptionAttribute("Rank the proficiency is raised to.")]
        public Proficiency.ProficiencyRanks ProficiencyRank
        {
            get
            {
                return Proficiency.ProficiencyRank;
            }
        
            set
            {
                Proficiency.ProficiencyRank = value;
            }
        }

        [Editor(typeof(CreatureSelector), typeof(UITypeEditor)),
        CategoryAttribute("Effect Attributes"),
        DescriptionAttribute("Proficiency path relative to Life Sim/Proficiencies, without the file extension.")]
        public string NumberType
        {
            get
            {
                return Proficiency.LinkedProficiencyRelativePath;
            }
        
            set
            {
                Proficiency.LinkedProficiencyRelativePath = value;
            }
        }

        [CategoryAttribute("Effect Attributes"),
        DescriptionAttribute("PF2e rule for automatic trainings, such as an ancestry lore feat: when another source already trains the character in this proficiency, it is trained in a skill of its choice instead. Only a Trained rank is replaced.")]
        [DefaultValue(false)]
        public bool ReplacedWhenAlreadyTrained
        {
            get
            {
                return _ReplacedWhenAlreadyTrained;
            }

            set
            {
                _ReplacedWhenAlreadyTrained = value;
            }
        }

        [CategoryAttribute("Effect Attributes"),
        DescriptionAttribute("Gives the rank to the subject of the feat that has this unlockable instead of the proficiency above, such as the Lore of Additional Lore.")]
        [DefaultValue(false)]
        public bool UsesFeatSubject
        {
            get
            {
                return _UsesFeatSubject;
            }

            set
            {
                _UsesFeatSubject = value;
            }
        }

        #endregion

            }
}
