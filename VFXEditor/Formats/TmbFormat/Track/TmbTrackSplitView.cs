using Dalamud.Bindings.ImGui;
using System.Numerics;
using VfxEditor.Formats.TmbFormat.Actor;
using VfxEditor.Formats.TmbFormat.Entries;
using VfxEditor.Ui.Components.SplitViews;

namespace VfxEditor.Formats.TmbFormat.Track {
    public class TmbTrackSplitView : UiSplitView<Tmtr> {
        public readonly Tmac Actor;

        public TmbTrackSplitView( Tmac actor ) : base( "Tracks", actor.Tracks ) {
            Actor = actor;
        }

        public override string GetText( Tmtr item, int idx ) => $"Track {idx}";

        protected override bool DoColor( Tmtr item, out Vector4 color ) => TmbEntry.DoColor( item.MaxDanger, out color );

        protected override void DrawControls() {
            DrawNewControl( Actor.AddTrack );
            ImGui.SameLine();
            DrawImportControl( "Import track", "TMB entry{.tmbtrack},.*", Actor.ImportTrack );
            ImGui.SameLine();
            DrawExportControl( "Export track", "tmbtrack", "ExportedTmbTrack", x => x.ToBytes() );
            ImGui.SameLine();
            DrawDeleteControl( Actor.DeleteTrack );
        }

        protected override bool DrawLeftItem( Tmtr item, int idx ) {
            DrawSelectable( item, idx );
            item.DragDrop();
            return false;
        }
    }
}