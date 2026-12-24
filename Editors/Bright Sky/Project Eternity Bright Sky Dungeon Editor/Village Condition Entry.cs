using System.ComponentModel;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// A condition of a village as the editor shows it, with the fields of its rule.
    /// </summary>
    public class VillageConditionEntry : IKindObject
    {
        private readonly VillageCondition Condition;

        public VillageConditionEntry(VillageCondition Condition)
        {
            this.Condition = Condition;
        }

        public string KindName
        {
            get
            {
                return Kind.ToString();
            }
        }

        #region Properties

        [Category("Condition"),
        Description("What the menu says of the condition. A number in it is only text: the one that counts is under the rule.")]
        public string Name
        {
            get
            {
                return Condition.Name;
            }
            set
            {
                Condition.Name = value;
            }
        }

        [Category("Condition"),
        Description("The geostone that tells of it: the dungeon times 100, plus the floor. 0 when it is always known.")]
        public int Geostone
        {
            get
            {
                return Condition.Geostone;
            }
            set
            {
                Condition.Geostone = value;
            }
        }

        [Category("Condition"),
        Description("What makes the condition true. Choosing another shows its own values.")]
        public VillageRule.Kinds Kind
        {
            get
            {
                return Condition.Rule.Kind;
            }
            set
            {
                Condition.Rule.Kind = value;
            }
        }

        [Category("Condition"),
        Description("What the rule asks for. Distances and heights are in the game's units: a block is 42 high, a cell of the river 160 wide.")]
        public int[] ArrayValue
        {
            get
            {
                return Condition.Rule.ArrayValue;
            }
        }

        #endregion
    }
}
