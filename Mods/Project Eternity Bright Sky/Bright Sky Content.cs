using System;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where Bright Sky finds the game's own files once imported, and how Dark Cloud asset names map to them.
    /// Models keep the layout of the Dark Cloud Explorer's glTF export, data files the layout of DATA.DAT.
    /// The HUD and menu pictures are PNG files named after the game's textures. Sound effects are one WAV file per sound number of a sound set,
    /// music one looping stereo WAV file per sequence.
    /// </summary>
    public static class BrightSkyContent
    {
        public const string ModelsPath = "Content/Bright Sky/Models/";
        public const string DataPath = "Content/Bright Sky/Data/";

        /// <summary>
        /// The powers of the weapons, one skill chain file each.
        /// </summary>
        public const string WeaponEffectsPath = "Content/Bright Sky/Weapon Effects/";
        public const string InterfacePath = "Content/Bright Sky/Interface/";
        public const string InterfaceExtension = ".png";
        public const string ModelExtension = ".glb";
        public const string PictureExtension = ".png";
        public const string SoundsPath = "Content/Bright Sky/Sounds/";
        public const string SoundExtension = ".wav";
        public const string MusicPath = "Content/Bright Sky/Music/";
        public const string HeldWeaponFolder = "commenu/weapon/";
        public const string ShadowModelEnd = "s";
        public const int FirstVoiceSound = 400;
        public const int FirstOtherSound = 500;
        private const string LooseModelSeparator = ".mds__";

        /// <summary>
        /// Sound number SoundNumber of the game's sound set SoundSet (sound/set/sndNNN.snd, with Toan's voice set for 400 to 499), such as
        /// Sounds/snd100/se160.wav. The file already plays at the pitch and default volume the game gives that number.
        /// </summary>
        public static string GetSoundPath(int SoundSet, int SoundNumber)
        {
            return SoundsPath + "snd" + SoundSet + "/se" + SoundNumber + SoundExtension;
        }

        /// <summary>
        /// Voice sound SoundNumber (400 to 499) of voice set VoiceSet (sound/voice/voiceN.snd, the controlled character's: 0 Toan to 5 Osmond),
        /// such as Sounds/voice1/se401.wav.
        /// </summary>
        public static string GetVoicePath(int VoiceSet, int SoundNumber)
        {
            return SoundsPath + "voice" + VoiceSet + "/se" + SoundNumber + SoundExtension;
        }

        /// <summary>
        /// True for the numbers GetSeInfo takes from the controlled character's voice set.
        /// </summary>
        public static bool IsVoiceSound(int SoundNumber)
        {
            return SoundNumber >= FirstVoiceSound && SoundNumber < FirstOtherSound;
        }

        /// <summary>
        /// Special sound SpecialNumber (sound/special/spN.snd, played by SndSPSePlay), such as Sounds/special/sp25.wav.
        /// </summary>
        public static string GetSpecialSoundPath(int SpecialNumber)
        {
            return SoundsPath + "special/sp" + SpecialNumber + SoundExtension;
        }

        /// <summary>
        /// Sequence Track of the game's music set MusicSet (sound/bgm/bgmNNN.snd, the order of its list), such as Music/bgm100/sq0.wav: the
        /// sequence played into a looping stereo file at the set's default volume, its smpl chunk looping back to the sequence's loop start.
        /// </summary>
        public static string GetMusicPath(int MusicSet, int Track)
        {
            return MusicPath + "bgm" + MusicSet + "/sq" + Track + SoundExtension;
        }

        /// <summary>
        /// Sequence Track of the ambient port of sound set SoundSet (its "e" sequences, played by SndAmbientPlay), such as Music/snd100/sq0.wav:
        /// the dungeon's battle music, which the game fades in over the floor's music when monsters come near.
        /// </summary>
        public static string GetAmbientMusicPath(int SoundSet, int Track)
        {
            return MusicPath + "snd" + SoundSet + "/sq" + Track + SoundExtension;
        }

        /// <summary>
        /// A model packed in a file, as the Explorer names its export: the pack path, two underscores, then the member name.
        /// </summary>
        public static string GetPackedModelPath(string PackPath, string MemberName)
        {
            return ModelsPath + PackPath + "__" + MemberName + ModelExtension;
        }

        /// <summary>
        /// A character file packed inside a pack, which the import writes as a folder: Models, the pack path, then the member's .chr folder holding
        /// its .mds, such as dun/pack/maindat.pac__ceffe_s.chr/ceffe_s.mds.glb.
        /// </summary>
        public static string GetPackedCharacterModelPath(string PackPath, string CharacterName)
        {
            return ModelsPath + PackPath + "__" + CharacterName + ".chr/" + CharacterName + ".mds" + ModelExtension;
        }

        /// <summary>
        /// A map character's model: the character file packed in the map pack, written as a folder holding its .mds, such as
        /// dun/mpd_pack/d03main_b.mpd__d03v01.chr/d03v01.mds.glb.
        /// </summary>
        public static string GetMapCharacterModelPath(string MapPackPath, string CharacterFile, string ModelName)
        {
            return ModelsPath + MapPackPath + "__" + CharacterFile + "/" + ModelName + ModelExtension;
        }

        /// <summary>
        /// The pack path the import gives a map character's cfg in the dungeon's event models: the map pack, then its character file.
        /// </summary>
        public static string GetMapCharacterPackPath(string MapPackPath, string CharacterFile)
        {
            return MapPackPath + "/" + CharacterFile;
        }

        /// <summary>
        /// A picture of a map character's texture banks its texture animations take or draw on, written beside its model, such as
        /// dun/mpd_pack/d01main_a.mpd__d01o03_m.chr/d01b20.png.
        /// </summary>
        public static string GetMapCharacterPicturePath(string MapPackPath, string CharacterFile, string PictureName)
        {
            return ModelsPath + MapPackPath + "__" + CharacterFile + "/" + PictureName + PictureExtension;
        }

        /// <summary>
        /// A collision mesh of a map pack, which the import copies out of the pack: Data, the pack path, then the member name.
        /// </summary>
        public static string GetCollisionMeshPath(string PackPath, string MemberName)
        {
            return DataPath + PackPath + "/" + MemberName;
        }

        /// <summary>
        /// The main model of a character pack, such as dun/monstor/e03a for dun/monstor/e03a.chr holding e03a.mds.
        /// </summary>
        public static string GetCharacterModelPath(string CharacterPath)
        {
            return GetPackedModelPath(CharacterPath + ".chr", Path.GetFileName(CharacterPath) + ".mds");
        }

        /// <summary>
        /// A picture of a character pack's texture banks, which the import writes as a PNG file when a texture animation takes it or draws on it,
        /// such as dun/monstor/c17a.chr__c17a02_an.png for c17a02_an in dun/monstor/c17a.chr.
        /// </summary>
        public static string GetCharacterPicturePath(string CharacterPath, string PictureName)
        {
            return ModelsPath + CharacterPath + ".chr__" + PictureName + PictureExtension;
        }

        /// <summary>
        /// Another model of a character pack, such as dun/mainchara/c04b and c04bhand.mds for Xiao's hand in dun/mainchara/c04b.chr.
        /// </summary>
        public static string GetCharacterPackModelPath(string CharacterPath, string ModelName)
        {
            return GetPackedModelPath(CharacterPath + ".chr", ModelName);
        }

        /// <summary>
        /// The body model of a character pack: its MODEL line in base.cfg, which most packs name after themselves (c01d.chr holds c01d.mds) but
        /// not all (Goro's c06b.chr holds c06a.mds). The export is looked for: the model named after the pack, else the first other model of the
        /// pack that is not its shadow (SHADOW_MODEL, the one ending in s, such as c06s.mds), else its only model even if its name ends in s (the
        /// Dark Genie's beam c23_beem_s.chr holds c17_beem_s.mds). The path named after the pack when none is found.
        /// </summary>
        public static string FindCharacterModelPath(string CharacterPath)
        {
            string NamedPath = GetCharacterModelPath(CharacterPath);
            string ModelFolder = ModelsPath + Path.GetDirectoryName(CharacterPath).Replace('\\', '/');
            if (File.Exists(NamedPath) || !Directory.Exists(ModelFolder))
            {
                return NamedPath;
            }

            string PackPrefix = Path.GetFileName(CharacterPath) + ".chr__";
            string[] ArrayModelPath = Directory.GetFiles(ModelFolder, PackPrefix + "*" + ShadowModelEnd + ".mds" + ModelExtension);
            string[] ArrayAnyModelPath = Directory.GetFiles(ModelFolder, PackPrefix + "*.mds" + ModelExtension);
            Array.Sort(ArrayAnyModelPath, StringComparer.Ordinal);
            foreach (string ModelPath in ArrayAnyModelPath)
            {
                if (Array.IndexOf(ArrayModelPath, ModelPath) < 0)
                {
                    return ModelPath.Replace('\\', '/');
                }
            }

            if (ArrayAnyModelPath.Length == 1)
            {
                return ArrayAnyModelPath[0].Replace('\\', '/');
            }

            return NamedPath;
        }

        /// <summary>
        /// The glTF export of a loose model of the game, such as dun/item/main_data/chicken for dun/item/main_data/chicken.mds. The Explorer names it
        /// after the file and its first object (chicken.mds__chicken__chicken___0.glb), so the file is looked for; empty when there is none.
        /// </summary>
        public static string GetLooseModelPath(string GameModelPath)
        {
            string ModelFolder = ModelsPath + Path.GetDirectoryName(GameModelPath).Replace('\\', '/');
            string ModelName = Path.GetFileName(GameModelPath);
            if (!Directory.Exists(ModelFolder))
            {
                return string.Empty;
            }

            string[] ArrayModelPath = Directory.GetFiles(ModelFolder, ModelName + LooseModelSeparator + ModelName + "__*" + ModelExtension);
            if (ArrayModelPath.Length == 0)
            {
                return string.Empty;
            }

            Array.Sort(ArrayModelPath, StringComparer.Ordinal);
            return ArrayModelPath[0].Replace('\\', '/');
        }

        /// <summary>
        /// The model a character holds for a weapon, from the weapon's item model such as dun/item/main_wep/c01w00: commenu/weapon/c01w00.chr,
        /// which LoadWeapon2 loads for every weapon (dun/mainchara/c01w.pac only holds the first 20). Its MODEL line does not always bear the
        /// pack's name: Flamingo's c04w11.chr holds c04w12.mds and Matador's c04w12.chr holds c04w13.mds.
        /// </summary>
        public static string GetHeldWeaponModelPath(string WeaponModelPath)
        {
            return FindCharacterModelPath(HeldWeaponFolder + Path.GetFileName(WeaponModelPath));
        }
    }
}
