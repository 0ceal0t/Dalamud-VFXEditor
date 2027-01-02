using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using FFXIVClientStructs.FFXIV.Client.UI;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace VfxEditor.Data {
    // https://github.com/UnknownX7/QoLBar/blob/a63a5a75f899259ceab3a6794f87cf1f410e3bf7/Keybind.cs#L261
    public static partial class KeyboardState {
        private static readonly Dictionary<VirtualKey, double> DownSince = [];
        private static double Time = 0;
        private static double LastTime = 0;
        private static bool WasActive = false;
        private static bool GameTextActive = false;
        private static bool LastGameTextActive = false;

        public static bool IsGameTextInput => GameTextActive || LastGameTextActive;

        public static void Update( bool windowFocused ) {
            LastTime = Time;
            Time = ImGui.GetTime();
            LastGameTextActive = GameTextActive;
            GameTextActive = IsGameTextInputActive();

            if( !windowFocused || !IsGameForeground() ) {
                DownSince.Clear();
                WasActive = false;
                return;
            }

            foreach( var key in Dalamud.KeyState.GetValidVirtualKeys() ) {
                if( !IsPhysicallyDown( key ) ) DownSince.Remove( key );
                else DownSince.TryAdd( key, WasActive ? Time : double.NegativeInfinity ); // Ignore keys which were already held before focusing
            }
            WasActive = true;
        }

        public static bool IsDown( VirtualKey key ) => DownSince.ContainsKey( key );

        public static bool IsPressed( VirtualKey key, bool repeat ) {
            if( !DownSince.TryGetValue( key, out var start ) || double.IsInfinity( start ) ) return false;
            if( start == Time ) return true;
            return repeat && GetRepeatCount( Time - start ) > GetRepeatCount( LastTime - start );
        }

        private static int GetRepeatCount( double duration ) {
            var io = ImGui.GetIO();
            if( duration < io.KeyRepeatDelay ) return 0;
            return 1 + ( int )( ( duration - io.KeyRepeatDelay ) / Math.Max( io.KeyRepeatRate, 0.01f ) );
        }

        // ====================

        private static unsafe bool IsGameTextInputActive() {
            var module = RaptureAtkModule.Instance();
            return module != null && module->AtkModule.IsTextInputActive();
        }

        private static bool IsPhysicallyDown( VirtualKey key ) => ( GetAsyncKeyState( ( int )key ) & 0x8000 ) != 0;

        private static bool IsGameForeground() {
            _ = GetWindowThreadProcessId( GetForegroundWindow(), out var processId );
            return processId == Environment.ProcessId;
        }

        [LibraryImport( "user32.dll" )]
        private static partial short GetAsyncKeyState( int key );

        [LibraryImport( "user32.dll" )]
        private static partial nint GetForegroundWindow();

        [LibraryImport( "user32.dll" )]
        private static partial uint GetWindowThreadProcessId( nint window, out uint processId );
    }
}