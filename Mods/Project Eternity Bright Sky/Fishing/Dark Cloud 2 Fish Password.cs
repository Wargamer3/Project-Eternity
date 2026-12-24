using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The password of a fish (password.cpp and CGameDataUsed::TransToPassword): what it is and what it can do in 12 bytes, scrambled with a check that also
    /// counts its name, and written as two numbers of eleven characters. It is the game's own: a fish goes from one to the other.
    /// </summary>
    public static class DarkCloud2FishPassword
    {
        public const int Length = GroupLength * GroupCount;

        private const string Characters = "0123456789abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";
        private const int GroupLength = 11;
        private const int GroupCount = 2;
        private const int GroupSize = 8;
        private const int DataSize = GroupSize * GroupCount;
        private const int ScrambledSize = DataSize - 2;
        private const int NameSize = 20;

        private const uint CheckStart = 0xFFFF;
        private const uint CheckPolynomial = 0x1021;
        private const uint CheckMask = 0x62D3;
        private const uint MaskSeed = 0x5888F27;
        private const uint SwapSeed = 0x14A76E0;
        private const uint SeedRate = 0x21FC436;

        /// <summary>
        /// PackedFish: the first bit of each value and how many it has.
        /// </summary>
        private const int ItemBit = 0;
        private const int ItemBitCount = 9;
        private const int SexBit = 9;
        private const int ColorBit = 10;
        private const int ColorBitCount = 5;
        private const int SizeBit = 32;
        private const int WeightBit = 48;
        private const int MeasureBitCount = 15;
        private const int VarietyBit = 78;
        private const int VarietyBitCount = 2;
        private const int FlagsBit = 87;
        private const int FlagsBitCount = 8;
        private const int StatBitCount = 7;

        /// <summary>
        /// The first bit of each ability, by DarkCloud2Fish.Stats.
        /// </summary>
        private static readonly int[] ArrayStatBit = { 64, 71, 80, 23, 16 };

        public static string GetPassword(PartyBagSlot FishSlot, string FishName)
        {
            DarkCloud2Fish PackedFish = FishSlot.Fish;
            byte[] ArrayData = new byte[DataSize];
            SetBits(ArrayData, ItemBit, ItemBitCount, FishSlot.ItemNumber);
            SetBits(ArrayData, SexBit, 1, (int)PackedFish.Sex);
            SetBits(ArrayData, ColorBit, ColorBitCount, PackedFish.Color);
            SetBits(ArrayData, SizeBit, MeasureBitCount, PackedFish.Size);
            SetBits(ArrayData, WeightBit, MeasureBitCount, PackedFish.Weight);
            SetBits(ArrayData, VarietyBit, VarietyBitCount, PackedFish.Variety);
            SetBits(ArrayData, FlagsBit, FlagsBitCount, PackedFish.Flags);
            for (int S = 0; S < DarkCloud2Fish.StatCount; ++S)
            {
                SetBits(ArrayData, ArrayStatBit[S], StatBitCount, PackedFish.ArrayStat[S]);
            }

            uint Check = GetDataCheck(ArrayData, FishName);
            ArrayData[ScrambledSize] = (byte)Check;
            ArrayData[ScrambledSize + 1] = (byte)(Check >> 8);
            Scramble(ArrayData, Check);
            SwapCheck(ArrayData);
            string Password = string.Empty;
            for (int G = 0; G < GroupCount; ++G)
            {
                ulong Group = BitConverter.ToUInt64(ArrayData, G * GroupSize);
                for (int C = 0; C < GroupLength; ++C)
                {
                    Password += Characters[(int)(Group % (ulong)Characters.Length)];
                    Group /= (ulong)Characters.Length;
                }
            }

            return Password;
        }

        /// <summary>
        /// Puts the fish of a password into an empty place. False when it is not one of a fish of this name.
        /// </summary>
        public static bool Read(string Password, string FishName, PartyBagSlot Place)
        {
            byte[] ArrayData = new byte[DataSize];
            if (Password.Length != Length || !ReadCharacters(Password, ArrayData))
            {
                return false;
            }

            SwapCheck(ArrayData);
            uint Check = (uint)(ArrayData[ScrambledSize] | (ArrayData[ScrambledSize + 1] << 8));
            Scramble(ArrayData, Check);
            int ItemNumber = GetBits(ArrayData, ItemBit, ItemBitCount);
            if (Check != GetDataCheck(ArrayData, FishName) || DarkCloud2FishTable.GetKindNumberOfItem(ItemNumber) == DarkCloud2FishTable.KindNothing)
            {
                return false;
            }

            Place.Clear();
            Place.ItemNumber = ItemNumber;
            Place.Count = 1;
            DarkCloud2Fish NewFish = Place.Fish;
            NewFish.Name = FishName;
            NewFish.Health = DarkCloud2Fish.FullHealth;
            NewFish.Sex = (DarkCloud2Fish.Sexes)GetBits(ArrayData, SexBit, 1);
            NewFish.Color = GetBits(ArrayData, ColorBit, ColorBitCount);
            NewFish.Size = GetBits(ArrayData, SizeBit, MeasureBitCount);
            NewFish.Weight = GetBits(ArrayData, WeightBit, MeasureBitCount);
            NewFish.Variety = GetBits(ArrayData, VarietyBit, VarietyBitCount);
            NewFish.Flags = GetBits(ArrayData, FlagsBit, FlagsBitCount);
            for (int S = 0; S < DarkCloud2Fish.StatCount; ++S)
            {
                NewFish.ArrayStat[S] = GetBits(ArrayData, ArrayStatBit[S], StatBitCount);
            }

            return true;
        }

        private static bool ReadCharacters(string Password, byte[] ArrayData)
        {
            for (int G = 0; G < GroupCount; ++G)
            {
                ulong Group = 0;
                for (int C = GroupLength - 1; C >= 0; --C)
                {
                    int Digit = Characters.IndexOf(Password[G * GroupLength + C]);
                    if (Digit < 0)
                    {
                        return false;
                    }

                    Group = Group * (ulong)Characters.Length + (ulong)Digit;
                }

                BitConverter.GetBytes(Group).CopyTo(ArrayData, G * GroupSize);
            }

            return true;
        }

        private static void SetBits(byte[] ArrayData, int FirstBit, int BitCount, int Value)
        {
            for (int B = 0; B < BitCount; ++B)
            {
                if ((Value & (1 << B)) != 0)
                {
                    ArrayData[(FirstBit + B) / 8] |= (byte)(1 << ((FirstBit + B) % 8));
                }
            }
        }

        private static int GetBits(byte[] ArrayData, int FirstBit, int BitCount)
        {
            int Value = 0;
            for (int B = 0; B < BitCount; ++B)
            {
                if ((ArrayData[(FirstBit + B) / 8] & (1 << ((FirstBit + B) % 8))) != 0)
                {
                    Value |= 1 << B;
                }
            }

            return Value;
        }

        private static uint GetDataCheck(byte[] ArrayData, string FishName)
        {
            byte[] ArrayName = new byte[NameSize];
            for (int C = 0; C < Math.Min(NameSize, FishName.Length); ++C)
            {
                ArrayName[C] = (byte)FishName[C];
            }

            return GetCheck(ArrayData, ScrambledSize) ^ CheckMask ^ GetCheck(ArrayName, NameSize);
        }

        /// <summary>
        /// GetCRC.
        /// </summary>
        private static uint GetCheck(byte[] ArrayChecked, int Size)
        {
            uint Check = CheckStart;
            for (int D = 0; D < Size; ++D)
            {
                Check ^= (uint)ArrayChecked[D] << 8;
                for (int B = 0; B < 8; ++B)
                {
                    bool IsHighBitSet = (Check & 0x8000) != 0;
                    Check <<= 1;
                    if (IsHighBitSet)
                    {
                        Check ^= CheckPolynomial;
                    }
                }
            }

            return ~Check & 0xFFFF;
        }

        /// <summary>
        /// Hides the values with numbers that come from their check; a second time shows them again.
        /// </summary>
        private static void Scramble(byte[] ArrayData, uint Check)
        {
            uint Seed = Check + MaskSeed;
            for (int D = 0; D < ScrambledSize; ++D)
            {
                Seed = Seed * SeedRate + 1;
                ArrayData[D] ^= (byte)(Seed >> 24);
            }
        }

        private static void SwapCheck(byte[] ArrayData)
        {
            uint Seed = SwapSeed;
            uint Place = (Seed * SeedRate + 1) % ScrambledSize;
            byte CheckByte = ArrayData[ScrambledSize];
            ArrayData[ScrambledSize] = ArrayData[Place];
            ArrayData[Place] = CheckByte;
        }
    }
}
