using System;
using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What an attachment gives to the weapon it is fused with (ATTACH_USED): the ten values (attack, durability, then the 8 elements) and
    /// the special powers (WeaponEffect.Name). A Spectrumized item keeps what it was made of: its item, its name, its level and its spectrum value.
    /// </summary>
    public class DarkCloud2Attachment
    {
        /// <summary>
        /// SPECTOL_TYPE: a weapon of level 5 or more, an attachment, a weapon under level 5, any other item.
        /// </summary>
        public enum SpectrumTypes { None, Weapon, Attachment, LowWeapon, Item }

        public const int StatusCount = 10;
        public const int StatusAttack = 0;
        public const int StatusEndurance = 1;
        public const int StatusFirstElement = 2;

        /// <summary>
        /// CheckParamLimmit: an attachment's highest values.
        /// </summary>
        private const int StatusLimit = 999;

        public readonly int[] ArrayStatus;
        public SpectrumTypes SpectrumType;
        public int SpectrumValue;
        public readonly List<string> ListEffectName;
        public int SourceItem;
        public int Level;
        public string Name;

        public DarkCloud2Attachment()
        {
            ArrayStatus = new int[StatusCount];
            ListEffectName = new List<string>();
            Clear();
        }

        public void Clear()
        {
            Array.Clear(ArrayStatus, 0, StatusCount);
            SpectrumType = SpectrumTypes.None;
            SpectrumValue = 0;
            ListEffectName.Clear();
            SourceItem = 0;
            Level = 0;
            Name = string.Empty;
        }

        public void Copy(DarkCloud2Attachment Source)
        {
            Array.Copy(Source.ArrayStatus, ArrayStatus, StatusCount);
            SpectrumType = Source.SpectrumType;
            SpectrumValue = Source.SpectrumValue;
            ListEffectName.Clear();
            ListEffectName.AddRange(Source.ListEffectName);
            SourceItem = Source.SourceItem;
            Level = Source.Level;
            Name = Source.Name;
        }

        public void CheckLimits()
        {
            for (int S = 0; S < StatusCount; ++S)
            {
                ArrayStatus[S] = Math.Min(ArrayStatus[S], StatusLimit);
            }
        }

        /// <summary>
        /// GetName(ITEM_NAME_TYPE_LEVEL): the name with the level of the weapon it was, if it has one.
        /// </summary>
        public string GetNameWithLevel()
        {
            if (Level > 0)
            {
                return Name + "+" + Level;
            }

            return Name;
        }

        public void Save(BinaryWriter BW)
        {
            foreach (int ActiveStatus in ArrayStatus)
            {
                BW.Write(ActiveStatus);
            }

            BW.Write((byte)SpectrumType);
            BW.Write(SpectrumValue);
            BW.Write(ListEffectName.Count);
            foreach (string EffectName in ListEffectName)
            {
                BW.Write(EffectName);
            }

            BW.Write(SourceItem);
            BW.Write(Level);
            BW.Write(Name);
        }

        public void Load(BinaryReader BR)
        {
            for (int S = 0; S < StatusCount; ++S)
            {
                ArrayStatus[S] = BR.ReadInt32();
            }

            SpectrumType = (SpectrumTypes)BR.ReadByte();
            SpectrumValue = BR.ReadInt32();
            ListEffectName.Clear();
            int ListEffectNameCount = BR.ReadInt32();
            for (int E = 0; E < ListEffectNameCount; ++E)
            {
                ListEffectName.Add(BR.ReadString());
            }

            SourceItem = BR.ReadInt32();
            Level = BR.ReadInt32();
            Name = BR.ReadString();
        }
    }
}
