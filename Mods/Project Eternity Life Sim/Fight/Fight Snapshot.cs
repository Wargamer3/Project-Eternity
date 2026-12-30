using System;
using System.Collections.Generic;
using System.Reflection;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Everything a fight is made of at a moment: the values of its creatures, of what they carry, of the spells that last and of the turns. Restored, each object takes its values
    // back, so that what happened since never did. What is under way is left out (EncounterSequence), as what the fight only reads, the content, the map and the menus, and what is
    // only shown, the bodies and the log. The creatures and the weapons on the ground go back to their place in the world.
    public sealed class FightSnapshot
    {
        private const BindingFlags OwnFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        // What the fight reads without changing it, or what goes on whatever the fight does.
        private static readonly List<Type> ListLeftOutType = new List<Type>()
        {
            typeof(EncounterSequence),
            typeof(ProjectEternity.Core.Item.ActionPanel),
            typeof(ProjectEternity.Core.Item.ActionPanelHolder),
            typeof(PlayerOverseer),
            typeof(NavMapGameManager),
            typeof(MapInfo),
            typeof(PhysicsManager),
            typeof(FightRecord),
            typeof(CharacterRendering),
            typeof(CharacterAnimation),
            typeof(CharacterSpellEffects),
            typeof(CharacterProjectiles),
            typeof(CharacterLastingEffects),
            typeof(ActionLogHolder),
            typeof(Unlockable),
            typeof(UnlcokableItemType),
            typeof(SpellFieldEffects),
            typeof(LevelUpChoice),
            typeof(LevelUpChoiceOption),
            typeof(CharacterCapability),
            typeof(LifeSimCharacterParams),
            typeof(WorldRules),
            typeof(Spell),
            typeof(Feat),
            typeof(Trait),
            typeof(BestiaryEntry)
        };
        private static readonly Dictionary<Type, bool> DicIsKeptByType = new Dictionary<Type, bool>();
        private static readonly Dictionary<Type, List<FieldInfo>> DicFieldByType = new Dictionary<Type, List<FieldInfo>>();

        private readonly Dictionary<object, object[]> DicValueByObject;
        private readonly Dictionary<Array, Array> DicCopyByArray;
        private readonly Queue<object> ObjectsToRead;
        private readonly Skirmish Fight;
        private readonly List<PlayerCharacter> ListBody;
        private readonly List<FramedPoint> ListBodyPlace;
        private readonly List<MapInfo> ListBodyChunk;
        private readonly List<ActiveSpell> ListSpell;
        private readonly Dictionary<MapInfo, List<DroppedWeapon>> DicDroppedWeaponsByChunk;

        public FightSnapshot(Skirmish Fight)
        {
            this.Fight = Fight;
            ListBody = new List<PlayerCharacter>(Fight.Bodies);
            ListBodyPlace = new List<FramedPoint>();
            ListBodyChunk = new List<MapInfo>();
            ListSpell = new List<ActiveSpell>();
            DicDroppedWeaponsByChunk = new Dictionary<MapInfo, List<DroppedWeapon>>();
            foreach (PlayerCharacter Body in ListBody)
            {
                MapInfo Chunk = CombatFrame.FrameOf(Body);
                ListBodyPlace.Add(FramedPoint.GetPlaceOf(Body));
                ListBodyChunk.Add(Chunk);
                ListSpell.AddRange(Body.ActiveSpells.GetCastSpells());
                if (Chunk != null && !DicDroppedWeaponsByChunk.ContainsKey(Chunk))
                {
                    DicDroppedWeaponsByChunk.Add(Chunk, new List<DroppedWeapon>(Chunk.ListDroppedWeapon));
                }
            }

            DicValueByObject = new Dictionary<object, object[]>(ReferenceEqualityComparer.Instance);
            DicCopyByArray = new Dictionary<Array, Array>(ReferenceEqualityComparer.Instance);
            ObjectsToRead = new Queue<object>();
            ObjectsToRead.Enqueue(Fight);
            while (ObjectsToRead.Count > 0)
            {
                Read(ObjectsToRead.Dequeue());
            }
        }

        private void Read(object ReadObject)
        {
            Type ReadType = ReadObject.GetType();
            if (!IsKept(ReadType))
            {
                return;
            }

            if (ReadType.IsArray)
            {
                ReadElements((Array)ReadObject);
                return;
            }

            if (DicValueByObject.ContainsKey(ReadObject))
            {
                return;
            }

            List<FieldInfo> ListField = GetFields(ReadType);
            object[] ArrayValue = new object[ListField.Count];
            DicValueByObject.Add(ReadObject, ArrayValue);
            for (int F = 0; F < ListField.Count; F++)
            {
                ArrayValue[F] = ListField[F].GetValue(ReadObject);
                Follow(ArrayValue[F], ListField[F].FieldType);
            }
        }

        private void ReadElements(Array KeptArray)
        {
            if (DicCopyByArray.ContainsKey(KeptArray))
            {
                return;
            }

            DicCopyByArray.Add(KeptArray, (Array)KeptArray.Clone());
            Type ElementType = KeptArray.GetType().GetElementType();
            if (IsPlain(ElementType))
            {
                return;
            }

            foreach (object Element in KeptArray)
            {
                Follow(Element, ElementType);
            }
        }

        // The objects a value leads to are read too. A structure is a value: only what it leads to is.
        private void Follow(object Value, Type ValueType)
        {
            if (Value == null || IsPlain(ValueType))
            {
                return;
            }

            if (!ValueType.IsValueType)
            {
                ObjectsToRead.Enqueue(Value);
                return;
            }

            // One of another library, as the handle of a body, leads to nothing of the fight.
            if (!IsKept(ValueType))
            {
                return;
            }

            foreach (FieldInfo ValueField in GetFields(ValueType))
            {
                Follow(ValueField.GetValue(Value), ValueField.FieldType);
            }
        }

        private static bool IsPlain(Type ValueType)
        {
            return ValueType.IsPrimitive || ValueType.IsEnum || ValueType == typeof(string);
        }

        // The objects of the game and the collections that hold them.
        private static bool IsKept(Type ReadType)
        {
            bool IsKeptType;
            if (DicIsKeptByType.TryGetValue(ReadType, out IsKeptType))
            {
                return IsKeptType;
            }

            IsKeptType = ReadType.IsArray || ReadType.Namespace == typeof(List<int>).Namespace || ReadType.Namespace == typeof(Skirmish).Namespace;
            foreach (Type LeftOutType in ListLeftOutType)
            {
                IsKeptType &= !LeftOutType.IsAssignableFrom(ReadType);
            }

            DicIsKeptByType.Add(ReadType, IsKeptType);
            return IsKeptType;
        }

        private static List<FieldInfo> GetFields(Type ReadType)
        {
            List<FieldInfo> ListField;
            if (DicFieldByType.TryGetValue(ReadType, out ListField))
            {
                return ListField;
            }

            ListField = new List<FieldInfo>();
            Type DeclaringType = ReadType;
            while (DeclaringType != null && DeclaringType != typeof(object))
            {
                ListField.AddRange(DeclaringType.GetFields(OwnFields));
                DeclaringType = DeclaringType.BaseType;
            }

            DicFieldByType.Add(ReadType, ListField);
            return ListField;
        }

        // False once the fight joined another one, or once a creature that no spell called came into it: it would be lost with the moments that didn't happen.
        public bool CanRestore(Skirmish CurrentFight)
        {
            if (CurrentFight != Fight)
            {
                return false;
            }

            foreach (PlayerCharacter Body in Fight.Bodies)
            {
                if (!ListBody.Contains(Body) && Body.Combat.Owner == null)
                {
                    return false;
                }
            }

            return true;
        }

        public void Restore()
        {
            // What was cast since ends first, so that its walls, its lights and its creatures leave the world.
            List<PlayerCharacter> ListArrival = new List<PlayerCharacter>();
            foreach (PlayerCharacter Body in new List<PlayerCharacter>(Fight.Bodies))
            {
                foreach (ActiveSpell LaterSpell in new List<ActiveSpell>(Body.ActiveSpells.GetCastSpells()))
                {
                    if (!ListSpell.Contains(LaterSpell))
                    {
                        Body.ActiveSpells.EndSpell(LaterSpell);
                    }
                }

                if (!ListBody.Contains(Body))
                {
                    ListArrival.Add(Body);
                }
            }

            PlaceBodies();
            RestoreValues();
            foreach (KeyValuePair<MapInfo, List<DroppedWeapon>> KeptWeapons in DicDroppedWeaponsByChunk)
            {
                KeptWeapons.Key.ListDroppedWeapon.Clear();
                KeptWeapons.Key.ListDroppedWeapon.AddRange(KeptWeapons.Value);
            }

            PlaceBodies();
            foreach (PlayerCharacter Arrival in ListArrival)
            {
                OverworldEncounter Encounter = Arrival.Combat.CombatEncounter;
                if (Encounter != null)
                {
                    Encounter.Banish(Arrival);
                }
            }
        }

        // Each creature stands where it did, in the chunk it was in. One that left the world since comes back to it.
        private void PlaceBodies()
        {
            for (int B = 0; B < ListBody.Count; B++)
            {
                PlayerCharacter Body = ListBody[B];
                MapInfo Chunk = ListBodyChunk[B];
                if (Chunk != null && Body.Movement.ResidentChunk == null)
                {
                    Chunk.Adopt(Body);
                }

                if (Body.Movement.BodyPhysics != null)
                {
                    Body.Movement.BodyPhysics.Adopt(Body);
                }

                Body.Movement.PlaceAt(ListBodyPlace[B].GetPointFor(Body));
            }
        }

        private void RestoreValues()
        {
            foreach (KeyValuePair<object, object[]> KeptObject in DicValueByObject)
            {
                List<FieldInfo> ListField = GetFields(KeptObject.Key.GetType());
                for (int F = 0; F < ListField.Count; F++)
                {
                    ListField[F].SetValue(KeptObject.Key, KeptObject.Value[F]);
                }
            }

            foreach (KeyValuePair<Array, Array> KeptArray in DicCopyByArray)
            {
                Array.Copy(KeptArray.Value, KeptArray.Key, KeptArray.Key.Length);
            }
        }
    }
}
