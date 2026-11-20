using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class LifeOrder
    {
        public const float Reach = 28f;

        static Dictionary<string, LifeInteraction> DicInteractionByName;
        static readonly HashSet<Assembly> SetScannedAssemblies;

        public static IReadOnlyDictionary<string, LifeInteraction> Interactions
        {
            get
            {
                LoadInteractionsIfNeeded();
                return DicInteractionByName;
            }
        }

        static LifeOrder()
        {
            SetScannedAssemblies = new HashSet<Assembly>();
        }

        public static void Load(Assembly Source)
        {
            LoadInteractionsIfNeeded();
            LoadInteractionsFromAssembly(Source);
        }

        static void LoadInteractionsIfNeeded()
        {
            if (DicInteractionByName != null)
            {
                return;
            }

            DicInteractionByName = new Dictionary<string, LifeInteraction>();
            LoadInteractionsFromAssembly(typeof(LifeOrder).Assembly);
            foreach (Assembly LoadedAssembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                LoadInteractionsFromAssembly(LoadedAssembly);
            }

            string Folder = null;
            try
            {
                Folder = Path.GetDirectoryName(typeof(LifeOrder).Assembly.Location);
            }
            catch (System.Exception)
            {
                Folder = null;
            }

            if (string.IsNullOrEmpty(Folder) || !Directory.Exists(Folder))
            {
                return;
            }

            string[] ArrayFiles;
            try
            {
                ArrayFiles = Directory.GetFiles(Folder, "*Interaction*.dll");
            }
            catch (System.Exception)
            {
                return;
            }

            for (int F = 0; F < ArrayFiles.Length; F++)
            {
                LoadInteractionsFromAssembly(ReflectionHelper.LoadPluginAssembly(ArrayFiles[F]));
            }
        }

        static void LoadInteractionsFromAssembly(Assembly Source)
        {
            if (Source == null || SetScannedAssemblies.Contains(Source))
            {
                return;
            }

            SetScannedAssemblies.Add(Source);
            Type[] ArrayTypes;
            try
            {
                ArrayTypes = Source.GetTypes();
            }
            catch (ReflectionTypeLoadException Broken)
            {
                ArrayTypes = Broken.Types;
            }
            catch (System.Exception)
            {
                return;
            }

            if (ArrayTypes == null)
            {
                return;
            }

            List<Type> ListConcrete = new List<Type>();
            for (int T = 0; T < ArrayTypes.Length; T++)
            {
                if (ArrayTypes[T] != null)
                {
                    ListConcrete.Add(ArrayTypes[T]);
                }
            }

            List<LifeInteraction> ListFound = ReflectionHelper.GetObjectsFromBaseTypes<LifeInteraction>(typeof(LifeInteraction), ListConcrete.ToArray());
            for (int F = 0; F < ListFound.Count; F++)
            {
                LifeInteraction Item = ListFound[F];
                if (Item != null && !string.IsNullOrEmpty(Item.Name))
                {
                    DicInteractionByName[Item.Name] = Item;
                }
            }
        }

        public static List<InteractionChoice> Choices(InteractionContext Context)
        {
            if (Context != null && Context.Area == null && Context.Actor != null)
            {
                Context.Area = Context.Actor.SharedMapContex.CurrentMapInfo;
            }

            LoadInteractionsIfNeeded();
            List<InteractionChoice> ListFound = new List<InteractionChoice>();
            foreach (LifeInteraction Item in DicInteractionByName.Values)
            {
                Item.Offer(Context, ListFound);
            }

            ListFound.Sort(CompareChoice);
            return ListFound;
        }

        static int CompareChoice(InteractionChoice A, InteractionChoice B)
        {
            int Order = A.Order.CompareTo(B.Order);
            if (Order != 0)
            {
                return Order;
            }

            return string.Compare(A.Label, B.Label, StringComparison.Ordinal);
        }

        public static List<InteractTarget> Nearby(PlayerCharacter InteractingCharacter, Vector3 Cursor, int Floor, IList<FurnitureItem> Room, IList<PlayerCharacter> People, InteractionContext Shared)
        {
            List<InteractTarget> ListFound = new List<InteractTarget>();
            if (Room != null)
            {
                for (int R = 0; R < Room.Count; R++)
                {
                    AddTarget(InteractingCharacter, Room[R], Cursor, Floor, Room, People, Shared, ListFound);
                }
            }

            IList<GatherNode> ListNodes;

            if (Shared != null)
            {
                if (Shared.Area != null)
                {
                    ListNodes = Shared.Area.ResourceNodes;
                }
                else
                {
                    ListNodes = null;
                }
            }
            else
            {
                ListNodes = null;
            }
            if (ListNodes != null)
            {
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    AddTarget(InteractingCharacter, ListNodes[N], Cursor, Floor, Room, People, Shared, ListFound);
                }
            }

            MapInfo Area;
            if (Shared == null)
            {
                Area = null;
            }
            else
            {
                Area = Shared.Area;
            }
            if (Area != null && InteractingCharacter != null && InteractingCharacter.AI.Belief != null)
            {
                foreach (WorldMarker Marker in Area.ListMarker)
                {
                    if (Marker == null || Marker.Kind != WorldMarkerKind.Door)
                    {
                        continue;
                    }

                    BelievedObject Known = InteractingCharacter.AI.Belief.FindObject(Marker.Name);
                    if (Known == null || Known.Kind != WorldMarkerKind.Door || Known.Chunk != Area)
                    {
                        continue;
                    }

                    AddTarget(InteractingCharacter, new PassageInteractable(Area, Marker), Cursor, Floor, Room, People, Shared, ListFound);
                }
            }

            if (People != null)
            {
                for (int P = 0; P < People.Count; P++)
                {
                    PlayerCharacter NearbyCharacter = People[P];
                    if (!Near(NearbyCharacter, Cursor, Floor) || NearbyCharacter == InteractingCharacter)
                    {
                        continue;
                    }

                    InteractionContext One;
                    if (Shared == null)
                    {
                        One = new InteractionContext();
                    }
                    else
                    {
                        One = Shared.Copy();
                    }
                    One.Actor = InteractingCharacter;
                    One.Other = NearbyCharacter;
                    One.Target = null;
                    One.Room = Room;
                    One.People = People;
                    List<InteractionChoice> ListOffered = Choices(One);
                    if (ListOffered.Count == 0)
                    {
                        continue;
                    }

                    InteractTarget Target = new InteractTarget();
                    if (string.IsNullOrEmpty(NearbyCharacter.Name))
                    {
                        Target.Label = "Someone";
                    }
                    else
                    {
                        Target.Label = NearbyCharacter.Name;
                    }
                    Target.Person = NearbyCharacter;
                    Target.Choices = ListOffered;
                    ListFound.Add(Target);
                }
            }

            return ListFound;
        }

        static void AddTarget(PlayerCharacter InteractingCharacter, ILifeInteractable Target, Vector3 Cursor, int Floor, IList<FurnitureItem> Room, IList<PlayerCharacter> People, InteractionContext Shared,
            List<InteractTarget> ListTargets)
        {
            MapInfo InteractionArea = null;
            if (Shared != null)
            {
                InteractionArea = Shared.Area;
            }

            if (InteractionArea == null && Target is PlacedPiece && InteractingCharacter != null)
            {
                InteractionArea = InteractingCharacter.SharedMapContex.CurrentMapInfo;
            }

            if (Target == null || !Target.TryGetInteractionPosition(InteractionArea, out Vector3 Position))
            {
                return;
            }

            if (!Near(Target, Position, Cursor, Floor))
            {
                return;
            }

            InteractionContext Context;
            if (Shared == null)
            {
                Context = new InteractionContext();
            }
            else
            {
                Context = Shared.Copy();
            }
            Context.Actor = InteractingCharacter;
            Context.Other = null;
            Context.Target = Target;
            Context.Room = Room;
            Context.People = People;
            List<InteractionChoice> ListOffered = Choices(Context);
            if (ListOffered.Count == 0)
            {
                return;
            }

            InteractTarget Found = new InteractTarget();
            if (string.IsNullOrEmpty(Target.InteractionName))
            {
                Found.Label = "Something";
            }
            else
            {
                Found.Label = Target.InteractionName;
            }
            Found.Target = Target;
            Found.Choices = ListOffered;
            ListTargets.Add(Found);
        }

        static bool Near(ILifeInteractable Target, Vector3 Position, Vector3 Cursor, int Floor)
        {
            return Target != null && Target.InteractionFloor == Floor && System.Math.Abs(Cursor.X - Position.X) <= Target.InteractionWidth * 0.5f + Reach
                && System.Math.Abs(Cursor.Y - Position.Y) <= Target.InteractionLength * 0.5f + Reach;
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
