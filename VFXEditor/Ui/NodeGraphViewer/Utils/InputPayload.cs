using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace VfxEditor.Ui.NodeGraphViewer.Utils {
    // Kept between frames. Every viewer needs its own, since they can overlap and would otherwise use up each other's movement
    public class MouseDragState {
        public Vector2? LastDelta = null;
        public bool WasDragged = false;
    }

    public class InputPayload {
        private static DateTime LastMouseClicked = DateTime.MinValue;
        private static DateTime LastKeyClicked = DateTime.MinValue;
        private static DateTime LastWheelWheeled = DateTime.MinValue;
        private const double MouseClickValidityThreshold = 150;
        private const double KeyClickValidityThreshold = 250;
        private static readonly float DelayBetweenMouseWheelCapture = 100;
        private static readonly List<ImGuiKey> KeysToCheck = [ImGuiKey.Delete, ImGuiKey.C, ImGuiKey.V];
        private static readonly Dictionary<ImGuiKey, bool> KeysDown = [];
        private static double DeltaLastMouseClick() => ( DateTime.Now - LastMouseClicked ).TotalMilliseconds;
        private static double DeltaLastKeyClick() => ( DateTime.Now - LastKeyClicked ).TotalMilliseconds;
        public static bool CheckMouseClickValidity() {
            if( DeltaLastMouseClick() > MouseClickValidityThreshold ) {
                LastMouseClicked = DateTime.Now;
                return true;
            }
            return false;
        }
        public static bool CheckKeyClickValidity() {
            if( DeltaLastKeyClick() > KeyClickValidityThreshold ) {
                LastKeyClicked = DateTime.Now;
                return true;
            }
            return false;
        }

        private readonly MouseDragState DragState;

        public bool IsHovered = false;
        public bool IsMouseRmb = false;
        public bool IsMouseLmb = false;
        public bool IsMouseMid = false;
        public bool IsMouseRmbDown = false;
        public bool IsMouseLmbDown = false;
        public bool IsKeyShift = false;
        public bool IsKeyAlt = false;
        public bool IsKeyCtrl = false;
        public bool IsKeyDel = false;
        public bool IsKeyC = false;
        public bool IsKeyV = false;
        public Vector2 MousePos = Vector2.Zero;
        private Vector2? FirstMouseLeftHoldPos = null;
        public bool IsALmbDragRelease = false;
        public bool IsMouseDragLeft = false;
        public bool IsMouseDragRight = false;
        public Vector2? LmbDragDelta = null;
        public float MouseWheelValue = 0;

        public InputPayload( MouseDragState dragState ) {
            DragState = dragState;
        }

        public void CaptureInput( bool pCaptureMouseWheel = false, bool pCaptureMouseDrag = false, HashSet<ImGuiKey> pExtraKeyboardInputs = null ) {
            var io = ImGui.GetIO();
            if( io.KeyShift ) IsKeyShift = true;
            if( io.KeyAlt ) IsKeyAlt = true;
            if( io.KeyCtrl ) IsKeyCtrl = true;
            if( io.MouseReleased[0] ) IsMouseLmb = true;
            if( io.MouseReleased[1] ) IsMouseRmb = true;
            if( io.MouseReleased[2] ) IsMouseMid = true;
            if( io.MouseDown[0] ) IsMouseLmbDown = true;
            if( io.MouseDown[1] ) IsMouseRmbDown = true;
            MousePos = io.MousePos;
            IsALmbDragRelease = DragState.WasDragged;

            if( pCaptureMouseDrag ) {
                CaptureMouseDragDelta();
            }
            if( pCaptureMouseWheel ) CaptureMouseWheel();
            if( !IsMouseLmbDown && !IsMouseLmb ) {
                DragState.WasDragged = false;
                IsALmbDragRelease = DragState.WasDragged;
            }

            // extra-inputs
            if( pExtraKeyboardInputs != null ) {
                foreach( var imKey in KeysToCheck ) {
                    // Try get state: Down
                    if( pExtraKeyboardInputs.Contains( imKey ) ) {
                        if( !KeysDown.TryAdd( imKey, true ) )
                            KeysDown[imKey] = true;
                    }
                    else {
                        // Try get state: Released
                        if( KeysDown.TryGetValue( imKey, out var isKeyDown ) && isKeyDown ) {
                            switch( imKey ) {
                                case ImGuiKey.Delete: IsKeyDel = true; break;
                                case ImGuiKey.C: IsKeyC = true; break;
                                case ImGuiKey.V: IsKeyV = true; break;
                            }
                            KeysDown[imKey] = false;
                        }
                    }
                }
            }
            if( ImGui.IsKeyPressed( ImGuiKey.Delete ) ) IsKeyDel = true;
        }

        private Vector2? CaptureMouseDragDeltaInternal() {
            // Get first left hold.
            if( IsMouseLmbDown && FirstMouseLeftHoldPos == null ) { FirstMouseLeftHoldPos = MousePos; }
            if( IsMouseLmb ) { FirstMouseLeftHoldPos = null; }

            Vector2? tRes = null;
            IsMouseDragLeft = ImGui.IsMouseDragging( ImGuiMouseButton.Left );
            IsMouseDragRight = ImGui.IsMouseDragging( ImGuiMouseButton.Right );
            if( IsMouseDragLeft ) {
                if( DragState.LastDelta == null ) {
                    DragState.LastDelta = ImGui.GetMouseDragDelta();
                    // Imgui's MouseDelta does not recognize tiny drag under certain threshold (prob to distinguish click vs drag)
                    // So this is a compensation which adds an extra distance equal to that threshold if the node is being dragged.
                    tRes = DragState.LastDelta + ( MousePos - FirstMouseLeftHoldPos );
                }
                else {
                    var d = ImGui.GetMouseDragDelta();
                    if( IsMouseDragLeft ) {
                        tRes = d - DragState.LastDelta;
                        tRes = tRes.Value + tRes.Value * 0;   // dragging loss is around 16% without compensation
                    }
                    DragState.LastDelta = d;
                }
            }
            else {
                DragState.LastDelta = null;
            }


            // distinguishing between a release from click or drag
            if( IsMouseLmbDown ) {
                if( tRes.HasValue ) DragState.WasDragged = true;
            }
            else if( !IsMouseLmb ) {
                DragState.WasDragged = false;
                IsALmbDragRelease = DragState.WasDragged;
            }
            return tRes;
        }

        public void CaptureMouseDragDelta() {
            LmbDragDelta = CaptureMouseDragDeltaInternal();
        }

        private static float CaptureMouseWheelInternal() {
            var tRes = ImGui.GetIO().MouseWheel;
            if( tRes != 0
                && ( DateTime.Now - LastWheelWheeled ).TotalMilliseconds < DelayBetweenMouseWheelCapture ) {
                LastWheelWheeled = DateTime.Now;
            }
            return ImGui.GetIO().MouseWheel;
        }
        public void CaptureMouseWheel() {
            MouseWheelValue = CaptureMouseWheelInternal();
        }
    }
}