using System;
using System.Collections.Generic;
using System.ComponentModel;
#if !WINDOWS_UAP
using System.Drawing.Design;
#endif
using System.IO;
#if !WINDOWS_UAP
using System.Windows.Forms.Design;
#endif
using ProjectEternity.Core;
#if !WINDOWS_UAP
using ProjectEternity.Core.Editor;
#endif
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetCreaturesInPlayRequirement : SorcererStreetRequirement
    {

        private string[] _ArrayCreaturePath;
        private Operators.LogicOperators _LogicOperator;
        private byte _RequiredCreatureCount;
#if !WINDOWS_UAP
        public class CreatureSelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext Context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext Context, IServiceProvider Provider, object Value)
            {
                if (Provider.GetService(typeof(IWindowsFormsEditorService)) == null)
                {
                    return Value;
                }

                List<string> ListSelectedCreaturePath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetCardsCreatures, "Select Creatures", true);
                if (ListSelectedCreaturePath == null)
                {
                    return Value;
                }

                string[] ArrayCreaturePath = new string[ListSelectedCreaturePath.Count];
                for (int C = 0; C < ListSelectedCreaturePath.Count; C++)
                {
                    string CreaturePath = Path.GetRelativePath("Content/Sorcerer Street/Creature Cards", ListSelectedCreaturePath[C]);
                    ArrayCreaturePath[C] = Path.ChangeExtension(CreaturePath, null).Replace('\\', '/');
                }
                return ArrayCreaturePath;
            }
        }
#endif

        public SorcererStreetCreaturesInPlayRequirement()
            : this(null)
        {
        }

        public SorcererStreetCreaturesInPlayRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Creatures In Play", Params)
        {
            _ArrayCreaturePath = Array.Empty<string>();
            _LogicOperator = Operators.LogicOperators.GreaterOrEqual;
            _RequiredCreatureCount = 1;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_ArrayCreaturePath.Length);
            foreach (string CreaturePath in _ArrayCreaturePath)
            {
                BW.Write(CreaturePath);
            }

            BW.Write((byte)_LogicOperator);
            BW.Write(_RequiredCreatureCount);
        }

        protected override void Load(BinaryReader BR)
        {
            _ArrayCreaturePath = new string[BR.ReadByte()];
            for (int Index = 0; Index < _ArrayCreaturePath.Length; Index++)
            {
                _ArrayCreaturePath[Index] = BR.ReadString();
            }

            _LogicOperator = (Operators.LogicOperators)BR.ReadByte();
            _RequiredCreatureCount = BR.ReadByte();
        }

        public override bool CanActivatePassive()
        {
            List<TerrainSorcererStreet> ListSummonedCreature = Params.GlobalContext.ListSummonedCreature;
            if (Params.Map != null)
            {
                ListSummonedCreature = Params.Map.ListSummonedCreature;
            }

            int MatchingCreatureCount = 0;
            foreach (TerrainSorcererStreet Territory in ListSummonedCreature)
            {
                string DefendingCreaturePath = Territory.DefendingCreature.Path;
                foreach (string RequiredCreaturePath in _ArrayCreaturePath)
                {
                    if (!string.IsNullOrEmpty(RequiredCreaturePath) && string.Equals(DefendingCreaturePath, RequiredCreaturePath, StringComparison.OrdinalIgnoreCase))
                    {
                        MatchingCreatureCount++;
                        break;
                    }
                }
            }

            return Operators.CompareValue(_LogicOperator, MatchingCreatureCount, _RequiredCreatureCount);
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetCreaturesInPlayRequirement NewRequirement = new SorcererStreetCreaturesInPlayRequirement(Params);
            NewRequirement.CopyMembers(this);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetCreaturesInPlayRequirement CopyRequirement = (SorcererStreetCreaturesInPlayRequirement)Copy;
            _ArrayCreaturePath = new string[CopyRequirement._ArrayCreaturePath.Length];
            CopyRequirement._ArrayCreaturePath.CopyTo(_ArrayCreaturePath, 0);
            _LogicOperator = CopyRequirement._LogicOperator;
            _RequiredCreatureCount = CopyRequirement._RequiredCreatureCount;
        }

        #region Properties

#if !WINDOWS_UAP
        [Editor(typeof(CreatureSelector), typeof(UITypeEditor))]
#endif
        [Category("Requirement"),
        Description("Creature card paths to count.")]
        public string[] ArrayCreaturePath
        {
            get
            {
                return _ArrayCreaturePath;
            }
            set
            {
                _ArrayCreaturePath = value;
            }
        }

        [Category("Requirement"),
        Description("How the number of matching creatures is compared."),
        DefaultValue(Operators.LogicOperators.GreaterOrEqual)]
        public Operators.LogicOperators LogicOperator
        {
            get
            {
                return _LogicOperator;
            }
            set
            {
                _LogicOperator = value;
            }
        }

        [Category("Requirement"),
        Description("The required number of matching creatures stationed on the map."),
        DefaultValue(typeof(byte), "1")]
        public byte RequiredCreatureCount
        {
            get
            {
                return _RequiredCreatureCount;
            }
            set
            {
                _RequiredCreatureCount = value;
            }
        }

        #endregion
    }
}
