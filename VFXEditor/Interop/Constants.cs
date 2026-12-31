using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;

namespace VfxEditor.Interop {
    public static class Constants {
        public const string StaticVfxRunSig = "E8 ?? ?? ?? ?? B0 02 EB 02";
        public const string StaticVfxRemoveSig = "40 53 48 83 EC 20 48 8B D9 48 8B 89 ?? ?? ?? ?? 48 85 C9 74 28 33 D2 E8 ?? ?? ?? ?? 48 8B 8B ?? ?? ?? ?? 48 85 C9";

        public const string ActorVfxCreateSig = "40 53 55 56 57 48 81 EC ?? ?? ?? ?? 0F 29 B4 24 ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 84 24 ?? ?? ?? ?? 0F B6 AC 24 ?? ?? ?? ?? 0F 28 F3 49 8B F8";
        public const string ActorVfxRemoveSig = "0F 11 48 10 48 8D 05"; // the weird one

        // https://github.com/Etheirys/Brio/blob/main/Brio/Game/Core/VFXService.cs

        public const string VfxTogglePauseSig = "E8 ?? ?? ?? ?? 48 8B CB E8 ?? ?? ?? ?? 0F 2E C7 7A ?? 74 ?? 0F 28 CF 48 8B CB E8";

        public const string VfxIsPausedSig = "48 89 5C 24 ?? 48 89 74 24 ?? 57 48 83 EC 20 48 8B 59 60 48 8B F1 48 8B FB 48 C1 EF 20 E8 ?? ?? ?? ?? 81 FF 00 08 00 00 73 ?? 85 DB 74 ?? 48 69 CF 88 00 00 00 48 03 88 ?? ?? ?? ?? 39 99 ?? ?? ?? ?? 75 ?? 48 8B 91";

        public const string VfxSetSpeedSig = "48 89 5C 24 ?? 57 48 83 EC 30 48 8B 59 60";

        public const string GetMatrixSig = "E8 ?? ?? ?? ?? 48 8D 4C 24 ?? 48 89 4c 24 ?? 4C 8D 4D ?? 4C 8D 44 24 ??";

        // https://github.com/Ottermandias/Penumbra.GameData/blob/main/Offsets.cs

        public const string LuaManagerSig = "48 8B 0D ?? ?? ?? ?? BA 0F 00 00 10";

        public const string LuaActorVariableSig = "4C 8D 0D ?? ?? ?? ?? B9 ?? ?? ?? ?? 66 90 48 8B D1 48 D1 EA 4C 8B C2";

        public const string LuaGetVariableSig = "44 8B C2 C1 FA 1C 41 81 E0 FF FF FF 0F";

        public const string LuaReadSig = "E8 ?? ?? ?? ?? 89 03 B0 01 48 8B 5C 24 ?? 48 83 C4 20";

        // ========

        public const string HavokInterleavedVtblSig = "48 89 07 48 8B CD 48 89 77 38";

        public const string HavokMapperVtblSig = "48 89 5C 24 ?? 48 89 74 24 ?? 57 48 83 EC 20 48 8D 05 ?? ?? ?? ?? C7 41 ?? ?? ?? ?? ?? 48 89 01 48 8B F1 48 83 C1 10 48 8B FA";

        public const string HavokSplineCtorSig = "48 89 5C 24 ?? 57 48 83 EC 40 48 8B DA 48 8B F9 E8 ?? ?? ?? ?? 48 8D 05 ?? ?? ?? ??";

        // https://github.com/lmcintyre/Dalamud.FindAnything/blob/a093b2f9e0c20e7d0479c091125ccca5ea09d683/Dalamud.FindAnything/Game/GameWindow.cs#L250

        public const string PlaySoundSig = "E8 ?? ?? ?? ?? E9 ?? ?? ?? ?? FE C2";

        public const string InitSoundSig = "E8 ?? ?? ?? ?? 8B 5D 77";
    }
}