using System.Windows.Forms;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    // Edits what one character alone gains by level, as the traits that make a hero unique.
    internal sealed partial class CharacterLevelGainsEditor : Form
    {
        public CharacterLevelGainsEditor()
        {
            InitializeComponent();
        }

        public CharacterLevelGainsEditor(PlayerCharacter EditedCharacter)
            : this()
        {
            tblLevelGains.ShowGains(EditedCharacter.ListLevelGain);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            tblLevelGains.FinishEditing();
            base.OnFormClosing(e);
        }
    }
}
