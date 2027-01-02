using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using VfxEditor.Utils;

namespace VfxEditor.Data.Keybinds {
    [Serializable]
    public class KeybindConfiguration {
        public enum KeybindModifierKeys {
            Alt,
            Ctrl,
            Shift,
            Ctrl_Shift,
            Ctrl_Alt,
            None,
            Alt_Shift,
            Ctrl_Alt_Shift
        }

        private static int LastCaptureFrame = -2;
        private static KeybindConfiguration? LastCaptured;

        public KeybindModifierKeys Modifier = KeybindModifierKeys.Ctrl;
        public VirtualKey Key = VirtualKey.NONCONVERT;

        private bool Unassigned => Key == VirtualKey.NONCONVERT;

        private bool IsSupported => CanBind( Key ) && Dalamud.KeyState.IsVirtualKeyValid( Key );

        public KeybindConfiguration() { }

        public KeybindConfiguration( KeybindModifierKeys modifier, VirtualKey key ) {
            Modifier = modifier;
            Key = key;
        }

        public bool ConflictsWith( KeybindConfiguration other ) => !Unassigned && Key == other.Key && Modifier == other.Modifier;

        public string GetText() => Unassigned ? "[NONE]" : $"{GetModifierText( Modifier )}{Key.GetFancyName()}";

        public bool Draw( string name, List<string> conflicts ) {
            using var _ = ImRaii.PushId( name );

            var ret = false;

            var inputPreview = GetText();
            if( LastCaptured == this && IsCapturing ) {
                var held = GetModifierText( GetHeldModifier() );
                inputPreview = held == "" ? "Press keys..." : held;
            }

            ImGui.SetNextItemWidth( 175f );
            ImGui.InputText( "##Input", ref inputPreview, 255, ImGuiInputTextFlags.ReadOnly );
            if( ImGui.IsItemActive() ) {
                LastCaptureFrame = ImGui.GetFrameCount();
                LastCaptured = this;
                if( TryCapture() ) {
                    ret = true;
                    LastCaptured = null;
                    ImGuiP.ClearActiveID();
                }
            }
            else UiUtils.Tooltip( "Click, then press a key combination. Press Escape to cancel" );

            ImGui.SameLine();
            ImGui.SetCursorPosX( ImGui.GetCursorPosX() - 5 );

            using( var dimmed = ImRaii.PushStyle( ImGuiStyleVar.Alpha, 0.5f, Unassigned ) )
            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                if( UiUtils.RemoveButton( FontAwesomeIcon.Times.ToIconString() ) ) {
                    Modifier = KeybindModifierKeys.Ctrl;
                    Key = VirtualKey.NONCONVERT;
                    ret = true;
                }
            }

            ImGui.SameLine();
            ImGui.SetCursorPosY( ImGui.GetCursorPosY() - 1 );

            if( Unassigned ) ImGui.TextDisabled( name );
            else ImGui.Text( name );

            if( !Unassigned && !IsSupported ) DrawWarning( "This key can't be detected, so the keybind won't work. Please pick a different one" );
            else if( conflicts.Count > 0 ) DrawWarning( $"Also used by: {string.Join( ", ", conflicts )}" );

            return ret;
        }

        private bool TryCapture() {
            foreach( var key in Dalamud.KeyState.GetValidVirtualKeys() ) {
                if( key == VirtualKey.ESCAPE || !CanBind( key ) ) continue;
                if( !CheckState( key, false ) ) continue;

                Modifier = GetHeldModifier();
                Key = key;
                return true;
            }
            return false;
        }

        private static void DrawWarning( string text ) {
            ImGui.SameLine();
            using( var color = ImRaii.PushColor( ImGuiCol.Text, UiUtils.YELLOW_ACCENT ) ) {
                UiUtils.IconText( FontAwesomeIcon.ExclamationTriangle );
            }
            UiUtils.Tooltip( text );
        }

        public bool KeyPressed( bool repeat = false ) {
            if( Unassigned ) return false;
            if( ImGui.GetIO().WantTextInput || KeyboardState.IsGameTextInput || IsCapturing ) return false;
            return Modifier == GetHeldModifier() && CheckState( Key, repeat );
        }

        // ====================

        private static bool IsCapturing => ImGui.GetFrameCount() - LastCaptureFrame <= 1;

        private static KeybindModifierKeys GetHeldModifier() {
            return (KeyboardState.IsDown( VirtualKey.CONTROL ), KeyboardState.IsDown( VirtualKey.MENU ), KeyboardState.IsDown( VirtualKey.SHIFT )) switch {
                (true, true, true ) => KeybindModifierKeys.Ctrl_Alt_Shift,
                (true, true, false ) => KeybindModifierKeys.Ctrl_Alt,
                (true, false, true ) => KeybindModifierKeys.Ctrl_Shift,
                (true, false, false ) => KeybindModifierKeys.Ctrl,
                (false, true, true ) => KeybindModifierKeys.Alt_Shift,
                (false, true, false ) => KeybindModifierKeys.Alt,
                (false, false, true ) => KeybindModifierKeys.Shift,
                _ => KeybindModifierKeys.None
            };
        }

        private static string GetModifierText( KeybindModifierKeys modifier ) =>
            modifier == KeybindModifierKeys.None ? "" : $"{modifier.ToString().Replace( "_", " + " )} + ";

        private static bool CanBind( VirtualKey key ) => key is not (
            VirtualKey.LBUTTON or VirtualKey.RBUTTON or VirtualKey.MBUTTON or VirtualKey.XBUTTON1 or VirtualKey.XBUTTON2 or
            VirtualKey.CONTROL or VirtualKey.LCONTROL or VirtualKey.RCONTROL or
            VirtualKey.SHIFT or VirtualKey.LSHIFT or VirtualKey.RSHIFT or
            VirtualKey.MENU or VirtualKey.LMENU or VirtualKey.RMENU or
            VirtualKey.LWIN or VirtualKey.RWIN );

        public static bool CheckState( VirtualKey key, bool repeat ) => KeyboardState.IsPressed( key, repeat );

        public static bool UpState() => CheckState( VirtualKey.UP, true );

        public static bool DownState() => CheckState( VirtualKey.DOWN, true );

        public static bool NavigateUpDown<T>( List<T> items, T selected, out T newSelected ) where T : class {
            newSelected = selected;
            if( KeyboardState.IsGameTextInput || !ImGui.IsWindowFocused( ImGuiFocusedFlags.RootAndChildWindows ) ) return false;
            if( items == null ) return false;
            if( items.Count == 0 ) return false;
            var up = UpState();
            var down = DownState();

            if( selected == null ) { // if nothing selected, up/down select the first item
                if( up || down ) {
                    newSelected = items[0];
                    return true;
                }
                return false;
            }

            var idx = items.IndexOf( selected );
            if( idx == -1 ) return false;

            if( up ) {
                if( idx == 0 ) return false; // alread the first item
                newSelected = items[idx - 1];
                return true;
            }
            else if( down ) {
                if( idx == ( items.Count - 1 ) ) return false; // already at the end
                newSelected = items[idx + 1];
                return true;
            }

            return false;
        }

    }
}