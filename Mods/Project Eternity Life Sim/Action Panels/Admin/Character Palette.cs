using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class CharacterPalette
    {
        // Rows that place a pack of bestiary creatures start with this, followed by the entry path.
        internal const string BestiaryRowPrefix = "Bestiary/";
        // While the list shows gear, its first row goes back to the characters.
        internal const string GearBackRow = "< Back to characters";
        // While the list shows the spells an item can hold, its first row goes back to the gear, and each spell row starts with this.
        private const string SpellBackRow = "< Back to gear";
        private const string SpellRowPrefix = "Spell/";

        readonly List<BoxVolume> ListSolids;
        // Every weapon, armor, shield and item file as a gear catalog row, read the first time the list shows gear.
        readonly List<string> ListGearRows;
        // The list shows gear to give to the selected character instead of characters to place.
        internal bool BrowsingGear;
        // The item that holds a spell, such as a scroll, whose spell the list offers. Empty while the list shows the gear itself.
        private string SpellHoldingGearPath = string.Empty;
        // How many creatures a bestiary row places at once.
        internal int PackSize = 1;
        internal readonly List<string> ListTemplates;
        // The folders of each template, in template order: a character's tags, or the bestiary folder its entry is in.
        readonly List<string> ListTemplateTags;
        internal readonly TagFolders Folders;
        internal readonly ResidentInspector Inspector;
        internal PlayerCharacter Selected;
        internal PlayerCharacter DraggedAssignment;
        internal PlayerCharacter Hover;
        internal string Template;
        internal bool Valid;
        internal TownPerson Resident;

        internal CharacterPalette()
        {
            Inspector = new ResidentInspector(true);
            ListSolids = new List<BoxVolume>();
            ListGearRows = new List<string>();
            ListTemplates = new List<string>();
            ListTemplateTags = new List<string>();
            Folders = new TagFolders();
        }

        internal void AddRows(List<string> ListRows, string Search)
        {
            Folders.Start(Search.Length == 0);
            if (BrowsingGear)
            {
                AddGearRows(ListRows, Search);
                return;
            }

            for (int T = 0; T < ListTemplates.Count; T++)
            {
                if (ListTemplates[T].IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0 && Folders.Shows(ListTemplates[T], ListTemplateTags[T]))
                {
                    ListRows.Add(ListTemplates[T]);
                }
            }
        }

        void AddGearRows(List<string> ListRows, string Search)
        {
            if (SpellHoldingGearPath.Length > 0)
            {
                ListRows.Add(SpellBackRow);
                foreach (Spell HoldableSpell in InventoryEditing.GetHoldableSpells(new Item(SpellHoldingGearPath, null)))
                {
                    if (HoldableSpell.Name.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ListRows.Add(SpellRowPrefix + HoldableSpell.RelativePath);
                    }
                }

                return;
            }

            if (ListGearRows.Count == 0)
            {
                List<string> ListGearPath = new List<string>();
                foreach (GearCatalog.GearKinds Kind in Enum.GetValues<GearCatalog.GearKinds>())
                {
                    GearCatalog.CopyPaths(Kind, ListGearPath);
                    foreach (string GearPath in ListGearPath)
                    {
                        ListGearRows.Add(GearCatalog.GetRowPrefix(Kind) + GearPath);
                    }
                }
            }

            ListRows.Add(GearBackRow);
            foreach (string GearRow in ListGearRows)
            {
                // A gear row is its kind's folder and its file path, so its folders are the ones its file sits in.
                if (GearRow.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0 && Folders.Shows(GearRow, GearRow.Substring(0, GearRow.LastIndexOf('/'))))
                {
                    ListRows.Add(GearRow);
                }
            }
        }

        // Picks a template to drop into the world and says how. While the list shows gear, gives the row's gear to the selected character instead.
        internal string Choose(string Row)
        {
            if (BrowsingGear)
            {
                return ChooseGear(Row);
            }

            Template = Row;
            return "Release over the foot marker, or click the ground to place. Esc cancels.";
        }

        string ChooseGear(string Row)
        {
            if (Row == GearBackRow)
            {
                BrowsingGear = false;
                return "";
            }
            if (Row == SpellBackRow)
            {
                SpellHoldingGearPath = string.Empty;
                return "";
            }
            if (Selected == null)
            {
                return "Select a character to give gear to.";
            }
            if (SpellHoldingGearPath.Length > 0 && Row.StartsWith(SpellRowPrefix, StringComparison.Ordinal))
            {
                string GearPathHoldingSpell = SpellHoldingGearPath;
                SpellHoldingGearPath = string.Empty;
                string HoldingResult;
                InventoryEditing.AddGear(Selected, GearCatalog.GearKinds.Item, GearPathHoldingSpell, 1, Row.Substring(SpellRowPrefix.Length), out HoldingResult);
                return HoldingResult;
            }

            GearCatalog.GearKinds Kind;
            string GearPath;
            if (!GearCatalog.ReadRow(Row, out Kind, out GearPath))
            {
                return "";
            }

            if (Kind == GearCatalog.GearKinds.Item && new Item(GearPath, null).HoldsChosenSpell())
            {
                LifeSimCharacterParams.SpellCatalog.Prepare();
                if (!LifeSimCharacterParams.SpellCatalog.IsRead())
                {
                    return LifeSimCharacterParams.SpellCatalog.GetReadingText() + ". Click the item again in a moment.";
                }

                SpellHoldingGearPath = GearPath;
                return "Click the spell the item holds. Type to search, such as Fireball.";
            }

            string Result;
            InventoryEditing.AddGear(Selected, Kind, GearPath, 1, string.Empty, out Result);
            return Result;
        }

        // The inspector's own buttons, for the selected character. Returns what happened, empty when it says nothing.
        internal string Activate(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.InspectPage:
                    BrowsingGear = false;
                    Inspector.Show(Selected, Enum.GetValues<ResidentInspector.Pages>()[Button.Value]);
                    return "";

                case EditorControls.InspectUse:
                    if (Inspector.RowOpensGearCatalog(Button.Value))
                    {
                        BrowsingGear = true;
                        return "Click gear in the list to give it to " + Selected.Name + ". Type to search, such as Longsword.";
                    }
                    return Inspector.Use(Selected, Button.Value);

                case EditorControls.InspectScroll:
                    Inspector.First += Button.Value * Inspector.Visible;
                    return "";
            }

            return "";
        }

        // Moves a character to another slot of the player's assigned characters, or out of them with -1, as one undo step. Returns what
        // it did, or nothing when the move could not be made.
        internal static string ChangeAssignment(List<PlayerCharacter> ListAssigned, PlayerCharacter Member, int DestinationSlot, WorldEditHistory History)
        {
            CharacterAssignmentEdit Edit = new CharacterAssignmentEdit(ListAssigned, Member, DestinationSlot);
            if (!Edit.Switch())
            {
                return "";
            }

            History.Add(Edit);
            if (DestinationSlot >= 0)
            {
                return Member.Name + " is in slot " + (DestinationSlot + 1) + ". Drag a numbered slot to reorder.";
            }

            return Member.Name + " removed from assigned characters.";
        }

        // Adds the selected character to the player's assigned ones, or removes it when it is already there.
        internal string ToggleAssignment(PlayerOverseer Owner, WorldEditHistory History)
        {
            if (Owner.Session.Assigned.Contains(Selected))
            {
                return ChangeAssignment(Owner.Session.Assigned, Selected, -1, History);
            }
            if (Selected.Movement.ResidentChunk != null && (Selected.SharedMapContex.User == null || Selected.SharedMapContex.User == Owner))
            {
                return ChangeAssignment(Owner.Session.Assigned, Selected, Owner.Session.Assigned.Count, History);
            }

            return "This character is unavailable.";
        }

        // The foot marker of the template being placed, or a ring under the selected character.
        internal void DrawMarks(CustomSpriteBatch Batch, EditorRing Ring, bool HasHit, Vector3 HitPosition)
        {
            if (Template != null && HasHit)
            {
                Color Tint = Color.Salmon;
                string MarkerLabel = "Blocked";
                if (Valid)
                {
                    Tint = Color.Aquamarine;
                    MarkerLabel = Template;
                    if (Resident != null)
                    {
                        MarkerLabel = "Move " + Template;
                    }
                }
                Ring.Draw(Batch, HitPosition, PhysicsManager.CharacterRadius, Tint);
                Vector3 Pixel = Ring.ToScreen(HitPosition);
                WorldEditorUI.Label(Batch, MarkerLabel, Convert.ToInt32(Pixel.X) + 8, Convert.ToInt32(Pixel.Y) - 24, 200, Tint);
            }
            else if (Selected != null && Selected.Movement.ResidentChunk != null)
            {
                Vector3 Feet = ChunkOrigin.ModelWorld(Selected.Position, ChunkOrigin.Shift(Selected.Movement.ResidentChunk));
                Ring.Draw(Batch, Feet, PhysicsManager.CharacterRadius, Color.Gold);
            }
        }

        internal void Open()
        {
            BrowsingGear = false;
            Template = null;
            Selected = null;
            Inspector.Show(null, ResidentInspector.Pages.Roster);
            Hover = null;
            ListTemplates.Clear();
            ListTemplateTags.Clear();
            string Folder = Path.Combine("Content", "Life Sim", "Characters");
            if (Directory.Exists(Folder))
            {
                foreach (string FilePath in Directory.EnumerateFiles(Folder, "*.pec"))
                {
                    ListTemplates.Add(Path.GetFileNameWithoutExtension(FilePath));
                }
                ListTemplates.Sort(StringComparer.OrdinalIgnoreCase);
                ListTemplates.AddRange(VillagerTemplates.GetTemplates());
                foreach (string TemplateName in ListTemplates)
                {
                    ListTemplateTags.Add(PlayerCharacter.ReadTemplateTags(TemplateName));
                }
            }
            if (Directory.Exists(BestiaryEntry.FolderPath))
            {
                List<string> ListEntryRow = new List<string>();
                foreach (string EntryFilePath in Directory.EnumerateFiles(BestiaryEntry.FolderPath, "*" + BestiaryEntry.Extension, SearchOption.AllDirectories))
                {
                    string EntryPath = Path.GetRelativePath(BestiaryEntry.FolderPath, EntryFilePath).Replace(Path.DirectorySeparatorChar, '/');
                    ListEntryRow.Add(BestiaryRowPrefix + EntryPath.Substring(0, EntryPath.Length - BestiaryEntry.Extension.Length));
                }
                ListEntryRow.Sort(StringComparer.OrdinalIgnoreCase);
                foreach (string EntryRow in ListEntryRow)
                {
                    // The bestiary folder, then the folders the entry file sits in.
                    ListTemplateTags.Add(EntryRow.Substring(0, EntryRow.LastIndexOf('/')));
                }
                ListTemplates.AddRange(ListEntryRow);
            }
        }

        // Steps the pack size through 1, 3, 6, 12 and 21, then back to 1.
        internal string NextPackSize()
        {
            if (PackSize < 3)
            {
                PackSize = 3;
            }
            else if (PackSize < 6)
            {
                PackSize = 6;
            }
            else if (PackSize < 12)
            {
                PackSize = 12;
            }
            else if (PackSize < 21)
            {
                PackSize = 21;
            }
            else
            {
                PackSize = 1;
            }

            return "Bestiary rows place " + PackSize + " creatures. They are not saved with the world.";
        }

        internal void Aim(bool HitSurface, ChunkSurfaceHit Hit, IList<MapInfo> Visible)
        {
            Valid = false;
            Resident = null;
            if (Template == null || TownLife.Book == null || !HitSurface || Hit.Normal.Y < MathF.Cos(MathF.PI * .3f))
            {
                return;
            }
            Vector3 Feet = CursorGround.From(Hit.LocalPosition);
            Vector2 Ground = new Vector2(Hit.WorldPosition.X, Hit.WorldPosition.Z);
            Resident = TavernLife.ResidentAt(TownLife.Book, Template, Ground);
            float Radius = PhysicsManager.CharacterRadius;
            ListSolids.Clear();
            StructureWorld.SolidsWithin(Hit.Chunk, Feet.X - Radius, Feet.Y - Radius, Feet.X + Radius, Feet.Y + Radius, ListSolids);
            if (!SeatMotion.RoomToStand(Feet, ListSolids))
            {
                return;
            }
            foreach (MapInfo Area in Visible)
            {
                foreach (PlayerCharacter Nearby in Area.People)
                {
                    if (Resident != null && Nearby.TownPersonId == Resident.Id)
                    {
                        if (!TownLife.CanPlace(Nearby))
                        {
                            return;
                        }
                        continue;
                    }
                    Vector3 Standing = ChunkOrigin.ModelWorld(Nearby.Position, ChunkOrigin.Shift(Area));
                    Vector2 Other = new Vector2(Standing.X, Standing.Z);
                    if (Math.Abs(Standing.Y - Hit.WorldPosition.Y) < PhysicsManager.CharacterLength && Vector2.DistanceSquared(Ground, Other) < 4f * Radius * Radius)
                    {
                        return;
                    }
                }
            }
            Valid = true;
        }

        internal string Place(NavMapGameManager Manager, ChunkSurfaceHit Hit, WorldEditHistory History)
        {
            if (!Valid)
            {
                return "Choose a clear walking surface.";
            }
            if (Template.StartsWith(BestiaryRowPrefix, StringComparison.Ordinal))
            {
                string EntryPath = Template.Substring(BestiaryRowPrefix.Length);
                CreaturePackEdit PackEdit = new CreaturePackEdit(Manager, EntryPath, CursorGround.From(Hit.WorldPosition), PackSize);
                if (!PackEdit.Switch())
                {
                    return "This creature cannot be placed here.";
                }

                History.Add(PackEdit);
                return "Placed " + PackSize + " " + EntryPath + ".";
            }
            CharacterPlacementEdit Edit = new CharacterPlacementEdit(Manager, Template, CursorGround.From(Hit.WorldPosition), Resident);
            if (!Edit.Switch())
            {
                return "This character is unavailable for placement.";
            }

            Selected = Edit.Character;
            History.Add(Edit);
            if (Resident != null)
            {
                return "Moved " + Selected.Name + " to the marker.";
            }
            return "Spawned " + Selected.Name + ".";
        }
    }
}

