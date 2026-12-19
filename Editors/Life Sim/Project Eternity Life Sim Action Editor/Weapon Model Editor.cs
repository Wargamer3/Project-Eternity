using System.Windows.Forms;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    internal sealed partial class WeaponModelEditor : Form
    {
        public WeaponModelEditor()
        {
            InitializeComponent();
        }

        public WeaponModelEditor(WeaponVisual Visual)
            : this()
        {
            pgModel.SelectedObject = Visual;
        }
    }
}
