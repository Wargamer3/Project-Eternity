using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One spell the character can learn: selecting the line begins the hours of study.
    /// </summary>
    public sealed class ActionPanelSpellStudy : ActionPanelLifeSimPlayer
    {
        private readonly PlayerCharacter Student;
        private readonly SpellStudy OfferedStudy;

        public ActionPanelSpellStudy(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, PlayerCharacter Student, SpellStudy OfferedStudy)
            : base("SpellStudy", Owner, MapManager, Panels, true)
        {
            this.Student = Student;
            this.OfferedStudy = OfferedStudy;
        }

        public override void OnSelect()
        {
            if (Student.StudiedSpells.CanBeginStudy(Student))
            {
                Student.StudiedSpells.BeginStudy(Student, OfferedStudy);
            }

            RemoveAllSubActionPanels();
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellStudy(Owner, MapManager, ListActionMenuChoice, Student, OfferedStudy);
        }

        public override string ToString()
        {
            string Hours = OfferedStudy.Hours + " hours";
            if (OfferedStudy.Hours == 1)
            {
                Hours = "1 hour";
            }

            return OfferedStudy.StudiedSpell.Name + " from " + OfferedStudy.SourceWriting.GetDisplayName() + " for " + OfferedStudy.SourceName + " (" + OfferedStudy.Price + " coins, DC "
                + OfferedStudy.Difficulty + ", " + Hours + ")";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
