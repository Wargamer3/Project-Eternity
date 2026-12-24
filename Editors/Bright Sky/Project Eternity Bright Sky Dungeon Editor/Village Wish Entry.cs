using System.ComponentModel;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// A wish of a townsperson as the editor shows it, with the fields of its kind.
    /// </summary>
    public class VillageWishEntry : IKindObject
    {
        private readonly VillageWish Wish;

        public VillageWishEntry(VillageWish Wish)
        {
            this.Wish = Wish;
        }

        public string KindName
        {
            get
            {
                return Kind.ToString();
            }
        }

        #region Properties

        [Category("Wish"),
        Description("What they want of a house. Choosing another shows its own values.")]
        public VillageWish.Kinds Kind
        {
            get
            {
                return Wish.Kind;
            }
            set
            {
                Wish.Kind = value;
            }
        }

        [Category("Wish"),
        Description("What the wish asks for. Distances and heights are in the game's units: a block is 42 high, a cell of the river 160 wide.")]
        public int[] ArrayValue
        {
            get
            {
                return Wish.ArrayValue;
            }
        }

        #endregion
    }
}
