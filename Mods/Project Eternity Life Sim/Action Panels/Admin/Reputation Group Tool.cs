using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Groups view of the Logic page: the towns and the other groups that have an opinion of the household, their points and the members of the groups
    // made here. A town's members are its residents. Every change is one undoable edit.
    sealed class ReputationGroupTool
    {
        // The rings around the members stand clear of their bodies.
        const float RingRadius = PhysicsManager.CharacterRadius * 1.5f;

        readonly WorldEditHistory History;
        // The town or the group picked in the list, or empty.
        internal string SelectedName;
        // The member of the group picked in the list, or empty.
        internal string SelectedMemberId;

        internal ReputationGroupTool(WorldEditHistory History)
        {
            this.History = History;
            SelectedName = string.Empty;
            SelectedMemberId = string.Empty;
        }

        internal void Select(string Name)
        {
            SelectedName = Name;
            SelectedMemberId = string.Empty;
        }

        // What an undo removed is no longer picked.
        internal void Reconcile()
        {
            if (!GetReputations().HasScore(SelectedName))
            {
                Select(string.Empty);
            }
            else if (!HasGroupSelected() || !GetGroup().ListMemberId.Contains(SelectedMemberId))
            {
                SelectedMemberId = string.Empty;
            }
        }

        internal ReputationBook GetReputations()
        {
            return TownLife.Book.Reputations;
        }

        internal bool HasSelection()
        {
            return GetReputations().HasScore(SelectedName);
        }

        // Towns can't be renamed or removed here, and their members are their residents.
        internal bool HasGroupSelected()
        {
            return GetReputations().HasGroup(SelectedName);
        }

        internal ReputationGroup GetGroup()
        {
            return GetReputations().GetGroup(SelectedName);
        }

        internal ReputationScore GetScore()
        {
            return GetReputations().GetScore(SelectedName);
        }

        internal static string GetMemberName(string MemberId)
        {
            TownPerson Member = TownLife.Book.Find(MemberId);
            if (Member == null)
            {
                return "someone who left the world";
            }

            return Member.Name;
        }

        internal string AddGroup()
        {
            int Number = GetReputations().ListGroup.Count + 1;
            while (GetReputations().HasScore("Group " + Number))
            {
                Number++;
            }

            ReputationGroup NewGroup = new ReputationGroup("Group " + Number);
            ReputationEdit Edit = new ReputationEdit("add group");
            GetReputations().ListGroup.Add(NewGroup);
            Finish(Edit);
            Select(NewGroup.Name);
            return "Added " + NewGroup.Name + ". Rename it, then add its members by clicking them in the world.";
        }

        // The nodes that name the group follow the new name in the same undo step.
        internal string Rename(string NewName, WorldLogic Logic)
        {
            if (NewName.Length == 0 || NewName == SelectedName)
            {
                return string.Empty;
            }
            if (GetReputations().HasScore(NewName))
            {
                return "A town or a group is already named " + NewName + ".";
            }

            string OldName = SelectedName;
            byte[] ArrayLogicBefore = WorldLogicEdit.Save(Logic);
            ReputationEdit Edit = new ReputationEdit("rename group");
            GetGroup().Name = NewName;
            Edit.Finish();
            LogicGraph.RenameListedName(Logic, LogicListedName.Sources.ReputationGroup, OldName, NewName);
            List<WorldEdit> ListEdit = new List<WorldEdit>();
            ListEdit.Add(Edit);
            ListEdit.Add(new WorldLogicEdit("rename group", Logic, ArrayLogicBefore, WorldLogicEdit.Save(Logic)));
            History.Add(new WorldEditGroup("rename group", ListEdit));
            Select(NewName);
            return "Renamed " + OldName + " to " + NewName + ".";
        }

        internal string SetPoints(int Points)
        {
            ReputationEdit Edit = new ReputationEdit("reputation points");
            GetScore().SetPoints(Points);
            Finish(Edit);
            return SelectedName + ": " + GetScore().GetLabel() + ".";
        }

        internal string AddMember(PlayerCharacter Person)
        {
            if (TownLife.Book.Find(Person.TownPersonId) == null)
            {
                return Person.Name + " does not live in this world. Only its residents can belong to a group.";
            }
            if (GetGroup().ListMemberId.Contains(Person.TownPersonId))
            {
                return Person.Name + " already belongs to " + SelectedName + ".";
            }

            ReputationEdit Edit = new ReputationEdit("add member");
            GetGroup().ListMemberId.Add(Person.TownPersonId);
            Finish(Edit);
            return Person.Name + " now belongs to " + SelectedName + ". Click another member, or Esc to stop.";
        }

        internal string RemoveMember()
        {
            string MemberName = GetMemberName(SelectedMemberId);
            ReputationEdit Edit = new ReputationEdit("remove member");
            GetGroup().ListMemberId.Remove(SelectedMemberId);
            Finish(Edit);
            SelectedMemberId = string.Empty;
            return MemberName + " no longer belongs to " + SelectedName + ".";
        }

        internal string DeleteGroup()
        {
            string Name = SelectedName;
            ReputationEdit Edit = new ReputationEdit("delete group");
            GetReputations().ListGroup.Remove(GetGroup());
            Finish(Edit);
            Select(string.Empty);
            return "Deleted " + Name + ". Nodes that name it are refused.";
        }

        void Finish(ReputationEdit Edit)
        {
            Edit.Finish();
            History.Add(Edit);
        }

        // Rings on the loaded members of the picked group, a gold one on the picked member.
        internal void Draw(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens, WorldLogic Logic)
        {
            if (!HasGroupSelected())
            {
                return;
            }

            foreach (string MemberId in GetGroup().ListMemberId)
            {
                PlayerCharacter Member = Logic.FindLoadedPerson(new WorldPersonReference("town/" + MemberId, string.Empty));
                if (Member == null)
                {
                    continue;
                }

                Color RingColor = Color.Cyan;
                if (MemberId == SelectedMemberId)
                {
                    RingColor = Color.Gold;
                }
                Vector3 Feet = ChunkOrigin.ModelWorld(Member.Position, ChunkOrigin.Shift(Member.SharedMapContex.CurrentMapInfo));
                GroundOutline.DrawRing(Batch, Pane, View, Lens, Feet, RingRadius, RingColor);
            }
        }
    }
}
