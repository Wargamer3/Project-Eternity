using System.Collections.Generic;
using System.Windows.Forms;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public partial class BoardImportDialog : Form
    {
        public BoardImportDialog(List<string> ListBoardName)
        {
            InitializeComponent();

            foreach (string BoardName in ListBoardName)
            {
                lsBoards.Items.Add(BoardName);
            }

            if (lsBoards.Items.Count > 0)
            {
                lsBoards.SelectedIndex = 0;
            }
        }

        public int GetSelectedBoardIndex()
        {
            return lsBoards.SelectedIndex;
        }
    }
}
