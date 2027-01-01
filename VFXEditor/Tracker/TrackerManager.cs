using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Data;
using VfxEditor.Utils;

namespace VfxEditor.Tracker {
    public struct TrackerItem {
        public string Path;
        public bool Removed;
    }

    public struct TrackerItemWithPosition {
        public TrackerItem Item;
        public Vector3 Position;
    }

    public unsafe class TrackerManager {
        private static bool WatchingCutscene => Dalamud.ClientState != null && Dalamud.Condition[ConditionFlag.OccupiedInCutSceneEvent] || Dalamud.Condition[ConditionFlag.WatchingCutscene78];

        private const float CopyOffset = 20f; // between the longest path and the "COPY" button

        private static readonly ClosenessComparator Comparator = new();

        public bool Enabled { get; private set; }
        public bool AnyEnabled => Vfx.Enabled || Tmb.Enabled || Sklb.Enabled;

        public readonly VfxTracker Vfx = new();
        public readonly TmbTracker Tmb = new();
        public readonly SklbTracker Sklb = new();

        private readonly Tracker[] Trackers;

        private IEnumerable<Tracker> EnabledTrackers => Trackers.Where( x => x.Enabled );

        public TrackerManager() {
            Trackers = [Vfx, Tmb, Sklb];
        }

        public void Draw() {
            if( !AnyEnabled ) return;
            using var _ = ImRaii.PushId( "Tracker" );

            var playerPosition = Plugin.PlayerObject?.Position;
            if( !playerPosition.HasValue ) return;
            var windowPosition = ImGuiHelpers.MainViewport.Pos;
            var removeTime = DateTime.Now.AddSeconds( -1 * Plugin.Configuration.OverlayRemoveDelay );

            foreach( var tracker in EnabledTrackers ) tracker.RemoveStale( removeTime );

            if( WatchingCutscene ) {
                var paths = new HashSet<TrackerItem>();
                foreach( var tracker in EnabledTrackers ) tracker.PopulateAll( paths );

                var pos = windowPosition + new Vector2( 15, 15 );
                DrawOverlayItems( pos, paths, 0 );
                return;
            }

            var floatingItems = new List<TrackerItemWithPosition>();
            var actorIdToItems = new Dictionary<ulong, HashSet<TrackerItem>>();
            var addressToItems = new Dictionary<IntPtr, HashSet<TrackerItem>>();

            foreach( var tracker in EnabledTrackers ) {
                tracker.Populate( floatingItems, actorIdToItems, addressToItems );
            }

            var camera = CameraManager.Instance()->GetActiveCamera();
            if( camera == null ) return;
            var sceneCamera = camera->CameraBase.SceneCamera;

            var overlays = new List<TrackerOverlay>();

            foreach( var group in floatingItems.GroupBy( item => item.Position, item => item.Item, Comparator ) ) {
                var paths = new HashSet<TrackerItem>( group );

                if( !sceneCamera.WorldToScreen( new() {
                    X = group.Key.X,
                    Y = group.Key.Y,
                    Z = group.Key.Z,
                }, out var screenPos ) ) continue;

                if( Distance( playerPosition.Value, group.Key ) > 100f && Plugin.Configuration.OverlayLimit ) continue;

                AddOverlay( overlays, new Vector2( screenPos.X, screenPos.Y ), paths );
            }

            // Skip going through every actor if nothing is attached to one
            var hasActorItems = actorIdToItems.Count > 0 || addressToItems.Count > 0;
            foreach( var actor in hasActorItems ? Dalamud.Objects : Enumerable.Empty<IGameObject>() ) {
                if( actor == null ) continue;

                var hasId = actorIdToItems.TryGetValue( actor.GameObjectId, out var idItems );
                var hasAddress = addressToItems.TryGetValue( actor.Address, out var addressItems );
                if( !hasId && !hasAddress ) continue;

                var paths = new HashSet<TrackerItem>();
                if( hasId ) paths.UnionWith( idItems );
                if( hasAddress ) paths.UnionWith( addressItems );

                var pos = new Vector3 {
                    X = actor.Position.X,
                    Y = actor.Position.Y,
                    Z = actor.Position.Z
                };

                if( !sceneCamera.WorldToScreen( new() {
                    X = actor.Position.X,
                    Y = actor.Position.Y,
                    Z = actor.Position.Z,
                }, out var screenPos ) ) continue;

                if( Distance( playerPosition.Value, pos ) > 100f && Plugin.Configuration.OverlayLimit ) continue;

                AddOverlay( overlays, new Vector2( screenPos.X, screenPos.Y ), paths );
            }

            TrackerOverlay.Merge( overlays, GetOverlaySize );
            foreach( var (overlay, idx) in overlays.WithIndex() ) DrawOverlayItems( overlay.Position, overlay.Items, idx );
        }

        private static void AddOverlay( List<TrackerOverlay> overlays, Vector2 pos, HashSet<TrackerItem> items ) {
            if( FitsOnScreen( pos, items ) ) overlays.Add( new( pos, GetOverlaySize( pos, items ), items ) );
        }

        private static float GetTextWidth( HashSet<TrackerItem> items ) {
            var longestString = "";
            foreach( var item in items ) {
                if( item.Path.Length > longestString.Length ) longestString = item.Path;
            }
            return ImGui.CalcTextSize( longestString ).X;
        }

        private static float GetOverlayWidth( HashSet<TrackerItem> items ) {
            var style = ImGui.GetStyle();
            return GetTextWidth( items ) + CopyOffset + ImGui.CalcTextSize( "COPY" ).X + 2 * style.FramePadding.X + style.WindowPadding.X;
        }

        private static int GetMaxDisplay( Vector2 pos ) {
            var style = ImGui.GetStyle();
            var viewport = ImGui.GetMainViewport();
            var available = viewport.Pos.Y + viewport.Size.Y - pos.Y - 2 * style.WindowPadding.Y + style.ItemSpacing.Y;
            return ( int )Math.Floor( available / ImGui.GetFrameHeightWithSpacing() );
        }

        private static bool FitsOnScreen( Vector2 pos, HashSet<TrackerItem> items ) {
            var viewport = ImGui.GetMainViewport();
            return GetMaxDisplay( pos ) > 0 && pos.X + GetOverlayWidth( items ) <= viewport.Pos.X + viewport.Size.X;
        }

        private static Vector2 GetOverlaySize( Vector2 pos, HashSet<TrackerItem> items ) {
            var style = ImGui.GetStyle();
            var rows = Math.Min( items.Count, GetMaxDisplay( pos ) );
            return new( GetOverlayWidth( items ), rows * ImGui.GetFrameHeightWithSpacing() - style.ItemSpacing.Y + 2 * style.WindowPadding.Y );
        }

        private static void DrawOverlayItems( Vector2 pos, HashSet<TrackerItem> items, int idx ) {
            if( !FitsOnScreen( pos, items ) ) return;

            var textWidth = GetTextWidth( items );
            var maxDisplay = GetMaxDisplay( pos );

            ImGui.SetNextWindowPos( pos, ImGuiCond.Always );
            ImGui.SetNextWindowBgAlpha( 0.5f );
            ImGuiHelpers.ForceNextWindowMainViewport();

            if( ImGui.Begin( UiUtils.WindowId( $"TrackerWindow{idx}" ),
                ImGuiWindowFlags.NoDecoration |
                ImGuiWindowFlags.AlwaysAutoResize |
                ImGuiWindowFlags.NoSavedSettings |
                ImGuiWindowFlags.NoMove |
                ImGuiWindowFlags.NoDocking |
                ImGuiWindowFlags.NoFocusOnAppearing |
                ImGuiWindowFlags.NoNav ) ) {

                using var _ = ImRaii.PushId( $"Tracker{idx}" );

                var i = 0;
                foreach( var item in items ) {
                    if( i >= maxDisplay ) break;

                    using var __ = ImRaii.PushId( i );

                    if( item.Removed ) ImGui.TextDisabled( item.Path );
                    else ImGui.Text( item.Path );

                    ImGui.SameLine( textWidth + CopyOffset );
                    if( ImGui.Button( "COPY" ) ) ImGui.SetClipboardText( item.Path );
                    i++;
                }
            }
            ImGui.End();
        }

        private class ClosenessComparator : IEqualityComparer<Vector3> {
            public bool Equals( Vector3 x, Vector3 y ) => ( x - y ).Length() < 2;
            public int GetHashCode( Vector3 obj ) => 0;
        }

        private static float Distance( Vector3 p1, Vector3 p2 ) => ( float )Math.Sqrt( Math.Pow( p1.X - p2.X, 2 ) + Math.Pow( p1.Y - p2.Y, 2 ) + Math.Pow( p1.Z - p2.Z, 2 ) );
    }
}