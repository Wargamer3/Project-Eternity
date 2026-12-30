using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Finds what the interacting character can act on near the cursor, and the life capabilities it can activate on each target.
    /// </summary>
    public static class LifeOrder
    {
        public const float Reach = 28f;

        public static List<InteractTarget> Nearby(PlayerCharacter InteractingCharacter, Vector3 Cursor, int Floor, IList<FurnitureItem> Room, IList<PlayerCharacter> People, MapInfo Area,
            PlaySession Session)
        {
            List<InteractTarget> ListFound = new List<InteractTarget>();
            if (InteractingCharacter == null)
            {
                return ListFound;
            }

            if (Area == null)
            {
                Area = InteractingCharacter.SharedMapContex.CurrentMapInfo;
            }

            if (Room != null)
            {
                for (int R = 0; R < Room.Count; R++)
                {
                    AddFurnitureTarget(InteractingCharacter, Session, Area, Room[R], Cursor, Floor, ListFound);
                }
            }

            if (Area != null && Area.Structures != null)
            {
                List<PieceGroup> ListGroups = new List<PieceGroup>();
                List<Structure> ListNearStructure = new List<Structure>();
                StructureWorld.Near(Area, Cursor.X - Reach, Cursor.Y - Reach, Cursor.X + Reach, Cursor.Y + Reach, ListNearStructure, ListGroups);
                foreach (PieceGroup Group in ListGroups)
                {
                    if (Group.Furniture == Room)
                    {
                        continue;
                    }

                    foreach (FurnitureItem Leaf in Group.Furniture)
                    {
                        if (Leaf.Kind == BoxKind.DoorLeaf)
                        {
                            AddFurnitureTarget(InteractingCharacter, Session, Area, Leaf, Cursor, Floor, ListFound);
                        }
                    }
                }

                // A building on no lot, such as a dungeon's room, belongs to nobody: whoever stands near its furniture can use it.
                foreach (Structure NearStructure in ListNearStructure)
                {
                    if (NearStructure.Lot != null || NearStructure.Furniture == Room)
                    {
                        continue;
                    }

                    foreach (FurnitureItem NearFurniture in NearStructure.Furniture)
                    {
                        if (NearFurniture.Kind != BoxKind.DoorLeaf)
                        {
                            AddFurnitureTarget(InteractingCharacter, Session, Area, NearFurniture, Cursor, Floor, ListFound);
                        }
                    }
                }
            }

            if (Area != null && Area.ResourceNodes != null)
            {
                for (int N = 0; N < Area.ResourceNodes.Count; N++)
                {
                    AddGatherNodeTarget(InteractingCharacter, Session, Area, Area.ResourceNodes[N], Cursor, Floor, ListFound);
                }
            }

            if (Area != null && InteractingCharacter.Combat.CombatEncounter == null)
            {
                foreach (DroppedWeapon Drop in Area.ListDroppedWeapon)
                {
                    if (Near(Drop, Drop.Position, Cursor, Floor) && CanPickUpGroundWeapon(InteractingCharacter, Drop))
                    {
                        ListFound.Add(new InteractTarget { Label = Drop.Weapon.Name, Target = Drop, GroundWeapon = Drop, PickingCharacter = InteractingCharacter });
                    }
                }
            }

            if (Area != null && InteractingCharacter.AI.Belief != null)
            {
                foreach (WorldMarker Marker in Area.ListMarker)
                {
                    if (Marker == null || Marker.Kind != WorldMarkerKind.Door)
                    {
                        continue;
                    }

                    BelievedObject KnownDoor = InteractingCharacter.AI.Belief.FindObject(Marker.Name);
                    if (KnownDoor == null || KnownDoor.Kind != WorldMarkerKind.Door || KnownDoor.Chunk != Area)
                    {
                        continue;
                    }

                    AddPassageTarget(InteractingCharacter, Session, Area, new PassageInteractable(Area, Marker), KnownDoor, Cursor, Floor, ListFound);
                }
            }

            foreach (PlayerCharacter NearbyCharacter in GetPeopleNear(People, Area, Cursor, Floor))
            {
                if (NearbyCharacter == InteractingCharacter)
                {
                    continue;
                }

                InteractTarget Found = new InteractTarget();
                Found.Label = GetPersonLabel(NearbyCharacter, InteractingCharacter);
                Found.Person = NearbyCharacter;
                Found.InteractingCharacter = InteractingCharacter;
                Found.Session = Session;
                AddTargetWithCapabilities(Found, ListFound);
            }

            return ListFound;
        }

        // People: those of the area. The ones of the chunks around it are added.
        private static List<PlayerCharacter> GetPeopleNear(IList<PlayerCharacter> People, MapInfo Area, Vector3 Cursor, int Floor)
        {
            List<PlayerCharacter> ListPersonNear = new List<PlayerCharacter>();
            if (People != null)
            {
                foreach (PlayerCharacter Person in People)
                {
                    if (Near(Person, Cursor, Floor))
                    {
                        ListPersonNear.Add(Person);
                    }
                }
            }

            if (Area == null || Area.Kind != GroundKind.Heightmap || ChunkCross.Maps == null)
            {
                return ListPersonNear;
            }

            foreach (MapInfo OtherChunk in ChunkCross.Maps)
            {
                if (OtherChunk == Area || OtherChunk.People == null || OtherChunk.People.Count == 0)
                {
                    continue;
                }

                Vector3 CursorThere = ChunkOrigin.Rebase(Cursor, Area, OtherChunk);
                foreach (PlayerCharacter Person in OtherChunk.People)
                {
                    if (Near(Person, CursorThere, Floor))
                    {
                        ListPersonNear.Add(Person);
                    }
                }
            }

            return ListPersonNear;
        }

        // The name, and how a resident of a town feels about the character who comes to them.
        private static string GetPersonLabel(PlayerCharacter Person, PlayerCharacter InteractingCharacter)
        {
            if (string.IsNullOrEmpty(Person.Name))
            {
                return "Someone";
            }

            if (string.IsNullOrEmpty(Person.TownPersonId) || AttitudeRules.IsOfHousehold(Person))
            {
                return Person.Name;
            }

            return Person.Name + ", " + AttitudeRules.GetName(AttitudeRules.GetAttitude(Person, InteractingCharacter));
        }

        internal static bool PickUpGroundWeapon(PlayerCharacter Character, DroppedWeapon Drop)
        {
            return CanPickUpGroundWeapon(Character, Drop) && Character.SharedMapContex.CurrentMapInfo.PickUpDroppedWeapon(Character, Drop);
        }

        private static bool CanPickUpGroundWeapon(PlayerCharacter Character, DroppedWeapon Drop)
        {
            MapInfo Area = Character.SharedMapContex.CurrentMapInfo;
            return Character.Combat.CombatEncounter == null && Area != null && Vector3.Distance(Character.Position, Drop.Position) <= Reach && Area.CanPickUpDroppedWeapon(Character, Drop);
        }

        static void AddFurnitureTarget(PlayerCharacter InteractingCharacter, PlaySession Session, MapInfo Area, FurnitureItem TargetFurniture, Vector3 Cursor, int Floor,
            List<InteractTarget> ListTargets)
        {
            if (TargetFurniture == null || !TargetFurniture.TryGetInteractionPosition(Area, out Vector3 Position))
            {
                return;
            }

            if (TargetFurniture.Kind == BoxKind.DoorLeaf)
            {
                BoxVolume Volume = BuiltDoor.Visible(TargetFurniture);
                Volume.Position = ChunkOrigin.PieceToChunk(Area, TargetFurniture, Volume.Position);
                Volume.MapToLocal(Cursor.X, Cursor.Y, out float Across, out float Depth);
                float GapX = Math.Max(0f, Math.Abs(Across) - Volume.Width * .5f);
                float GapY = Math.Max(0f, Math.Abs(Depth) - Volume.Length * .5f);
                if (TargetFurniture.Floor != Floor || GapX * GapX + GapY * GapY > Reach * Reach)
                {
                    return;
                }
            }
            else if (!Near(TargetFurniture, Position, Cursor, Floor))
            {
                return;
            }

            InteractTarget Found = new InteractTarget();
            Found.Label = GetTargetLabel(TargetFurniture);
            Found.InteractingCharacter = InteractingCharacter;
            Found.Session = Session;
            Found.SetFurnitureTarget(Area, TargetFurniture);
            AddTargetWithCapabilities(Found, ListTargets);
        }

        static void AddGatherNodeTarget(PlayerCharacter InteractingCharacter, PlaySession Session, MapInfo Area, GatherNode TargetNode, Vector3 Cursor, int Floor, List<InteractTarget> ListTargets)
        {
            if (TargetNode == null || !TargetNode.TryGetInteractionPosition(Area, out Vector3 Position) || !Near(TargetNode, Position, Cursor, Floor))
            {
                return;
            }

            InteractTarget Found = new InteractTarget();
            Found.Label = GetTargetLabel(TargetNode);
            Found.Target = TargetNode;
            Found.TargetGatherNode = TargetNode;
            Found.InteractingCharacter = InteractingCharacter;
            Found.Session = Session;
            AddTargetWithCapabilities(Found, ListTargets);
        }

        static void AddPassageTarget(PlayerCharacter InteractingCharacter, PlaySession Session, MapInfo Area, PassageInteractable Passage, BelievedObject KnownDoor, Vector3 Cursor, int Floor,
            List<InteractTarget> ListTargets)
        {
            if (!Passage.TryGetInteractionPosition(Area, out Vector3 Position) || !Near(Passage, Position, Cursor, Floor))
            {
                return;
            }

            InteractTarget Found = new InteractTarget();
            Found.Label = GetTargetLabel(Passage);
            Found.Target = Passage;
            Found.TargetObject = KnownDoor;
            Found.TargetUsePosition = KnownDoor.LocalPosition;
            Found.InteractingCharacter = InteractingCharacter;
            Found.Session = Session;
            AddTargetWithCapabilities(Found, ListTargets);
        }

        // Keeps the target when the interacting character can activate at least one life capability on it.
        public static void AddTargetWithCapabilities(InteractTarget Found, List<InteractTarget> ListTargets)
        {
            foreach (CharacterCapability LifeCapability in LifeSimCharacterParams.ListLifeCapability)
            {
                Found.PrepareCapabilityActivation(LifeCapability);
                if (LifeCapability.ListActionEffect[0].CanActivate(LifeCapability))
                {
                    Found.ListCapability.Add(LifeCapability);
                }
            }

            if (Found.ListCapability.Count > 0)
            {
                ListTargets.Add(Found);
            }
        }

        static string GetTargetLabel(ILifeInteractable Target)
        {
            if (string.IsNullOrEmpty(Target.InteractionName))
            {
                return "Something";
            }

            return Target.InteractionName;
        }

        static bool Near(ILifeInteractable Target, Vector3 Position, Vector3 Cursor, int Floor)
        {
            if (Target == null)
            {
                return false;
            }

            return IsOnFloor(Target, Floor) && System.Math.Abs(Cursor.X - Position.X) <= Target.InteractionWidth * 0.5f + Reach
                && System.Math.Abs(Cursor.Y - Position.Y) <= Target.InteractionLength * 0.5f + Reach;
        }

        static bool IsOnFloor(ILifeInteractable Target, int Floor)
        {
            bool SameFloor = Target.InteractionFloor == Floor;
            bool UpperLadder = Target.InteractionName == BuiltLadder.Name && Target.InteractionFloor + 1 == Floor;
            return SameFloor || UpperLadder;
        }

        // Furniture is reached along its own sides, whichever way it is turned.
        static bool Near(FurnitureItem Furniture, Vector3 Position, Vector3 Cursor, int Floor)
        {
            if (Furniture == null || !IsOnFloor(Furniture, Floor))
            {
                return false;
            }

            BoxVolume Volume = Furniture.Body;
            Volume.Position = Position;
            Volume.MapToLocal(Cursor.X, Cursor.Y, out float Across, out float Depth);
            return System.Math.Abs(Across) <= Volume.Width * 0.5f + Reach && System.Math.Abs(Depth) <= Volume.Length * 0.5f + Reach;
        }

        public static bool Near(FurnitureItem Furniture, Vector3 Cursor, int Floor)
        {
            Vector3 SelectedPosition;

            if (Furniture == null)
            {
                SelectedPosition = Vector3.Zero;
            }
            else
            {
                SelectedPosition = Furniture.Position;
            }

            return Near(Furniture, SelectedPosition, Cursor, Floor);
        }

        public static bool Near(PlayerCharacter NearbyCharacter, Vector3 Cursor, int Floor)
        {
            if (NearbyCharacter == null || BuildFloor.Index(NearbyCharacter.Position.Z) != Floor)
            {
                return false;
            }

            float DX = NearbyCharacter.Position.X - Cursor.X;
            float DY = NearbyCharacter.Position.Y - Cursor.Y;
            return DX * DX + DY * DY <= 40f * 40f;
        }

    }
}
