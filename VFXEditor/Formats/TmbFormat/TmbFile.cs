using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VfxEditor.Data.Command;
using VfxEditor.FileManager;
using VfxEditor.Formats.TmbFormat.Actor;
using VfxEditor.Formats.TmbFormat.Components.Timeline;
using VfxEditor.Formats.TmbFormat.Entries;
using VfxEditor.Formats.TmbFormat.Root;
using VfxEditor.Formats.TmbFormat.Tmfcs;
using VfxEditor.Formats.TmbFormat.Track;
using VfxEditor.Formats.TmbFormat.Utils;
using VfxEditor.Ui.Components.SplitViews;
using VfxEditor.Ui.Components.Timeline;
using VfxEditor.Utils;

// Rework based on https://github.com/AsgardXIV/XAT
namespace VfxEditor.Formats.TmbFormat {
    public class TmbFile : FileManagerFile {
        public readonly Tmdh HeaderTmdh;
        public readonly Tmpp HeaderTmpp;
        public readonly Tmal HeaderTmal;

        public readonly List<Tmfc> Tmfcs = [];
        public readonly List<Tmac> Actors = [];
        public readonly List<Tmtr> AllTracks = [];
        public readonly List<TmbEntry> AllEntries = [];

        public readonly TmbActorDropdown ActorsDropdown;
        public readonly TmfcDropdown TmfcDropdown;

        private TmbEntry DraggingEntry = null;

        public readonly TmbTimelineCanvas TimelineCanvas;
        private readonly List<Tmtr> UnusedTracks;
        private readonly UiSplitView<Tmtr> UnusedTrackView;

        public TmbFile( BinaryReader binaryReader, bool verify ) : this( binaryReader, null, verify ) { }

        public TmbFile( BinaryReader binaryReader, CommandManager manager, bool verify ) : base( manager ) {
            ActorsDropdown = new( this );
            TmfcDropdown = new( this );
            TimelineCanvas = new( this );

            var startPos = binaryReader.BaseStream.Position;
            var reader = new TmbReader( binaryReader );

            reader.ReadInt32(); // TMLB
            var size = reader.ReadInt32();
            var numEntries = reader.ReadInt32(); // entry count (not including TMLB)

            HeaderTmdh = new Tmdh( this, reader );
            HeaderTmpp = new Tmpp( this, reader );
            HeaderTmal = new Tmal( this, reader );

            for( var i = 0; i < numEntries - ( HeaderTmpp.IsAssigned ? 3 : 2 ); i++ ) {
                reader.ParseItem( this, Actors, AllTracks, AllEntries, Tmfcs, ref Verified );
            }

            HeaderTmal.PickActors( reader );
            Actors.ForEach( x => x.PickTracks( reader ) );
            AllTracks.ForEach( x => x.PickEntries( reader ) );

            RefreshIds();

            if( verify ) Verified = FileUtils.Verify( binaryReader, ToBytes() );

            binaryReader.BaseStream.Position = startPos + size;

            UnusedTracks = [.. AllTracks.Where( x => !Actors.Where( a => a.Tracks.Contains( x ) ).Any() )];
            UnusedTrackView = new( "Track", UnusedTracks, false );
        }

        public override void Write( BinaryWriter writer ) {
            var startPos = writer.BaseStream.Position;
            FileUtils.WriteString( writer, "TMLB" );
            writer.Write( 0 ); // placeholder for size

            RefreshIds();

            var timelineCount = Actors.Count + Actors.Select( x => x.Tracks.Count ).Sum() + AllTracks.Select( x => x.Entries.Count ).Sum();

            var items = new List<TmbItem> { HeaderTmdh };
            if( HeaderTmpp.IsAssigned ) items.Add( HeaderTmpp );
            items.Add( HeaderTmal );
            items.AddRange( Actors );
            items.AddRange( AllTracks );
            items.AddRange( AllEntries );

            var itemLength = items.Sum( x => x.Size );
            var extraLength = items.Sum( x => x.ExtraSize );
            var timelineLength = timelineCount * sizeof( short );
            var tmbWriter = new TmbWriter( itemLength, extraLength, timelineLength );

            writer.Write( items.Count );
            foreach( var item in items ) {
                tmbWriter.StartPosition = tmbWriter.Position;
                item.Write( tmbWriter );
            }

            tmbWriter.WriteTo( writer );
            tmbWriter.Dispose();

            // Fill in size placeholder
            var endPos = writer.BaseStream.Position;
            writer.BaseStream.Position = startPos + 4;
            writer.Write( ( int )( endPos - startPos ) );
            writer.BaseStream.Position = endPos;
        }

        public override void Draw() {
            var maxDanger = AllEntries.Count == 0 ? DangerLevel.None : AllEntries.Select( x => x.Danger ).Max();
            if( maxDanger == DangerLevel.DontAddRemove ) DontAddRemoveWarning();
            else if( maxDanger == DangerLevel.Detectable || Tmfcs.Count > 0 ) DetectableWarning();

            using var tabBar = ImRaii.TabBar( "Tabs", ImGuiTabBarFlags.NoCloseWithMiddleMouseButton );
            if( !tabBar ) return;

            using( var tab = ImRaii.TabItem( "Timeline" ) ) {
                if( tab ) TimelineCanvas.Draw();
            }

            DrawParameters();

            using( var tab = ImRaii.TabItem( "Actors" ) ) {
                if( tab ) ActorsDropdown.Draw();
            }

            using( var tab = ImRaii.TabItem( "F-Curves" ) ) {
                if( tab ) TmfcDropdown.Draw();
            }

            DrawUnused();
        }

        private void DrawParameters() {
            using var tabItem = ImRaii.TabItem( "Parameters" );
            if( !tabItem ) return;

            HeaderTmdh.Draw();
            HeaderTmpp.Draw();
        }

        private void DrawUnused() {
            if( UnusedTracks.Count == 0 ) return;

            using var tabItem = ImRaii.TabItem( "Unused" );
            if( !tabItem ) return;

            ImGui.TextDisabled( "These are leftover tracks which are never actually triggered, and are only useful for research purposes" );
            ImGui.Separator();
            UnusedTrackView.Draw();
        }

        public void RefreshIds() {
            short id = 2;
            foreach( var actor in Actors ) actor.Id = id++;
            foreach( var track in AllTracks ) track.Id = id++;
            foreach( var entry in AllEntries ) entry.Id = id++;
        }

        public void StartDragging( TmbEntry entry ) {
            UiUtils.StartDragDrop( "TMB_ENTRY", entry );
            DraggingEntry = entry;
        }

        public void StopDragging( Tmtr destination ) {
            if( !UiUtils.AcceptDragDrop( "TMB_ENTRY", DraggingEntry ) ) return;

            var entry = DraggingEntry;
            DraggingEntry = null;
            if( destination.Entries.Contains( entry ) ) return; // Already in this track

            var commands = new List<ICommand>();
            foreach( var track in AllTracks ) track.DeleteEntry( commands, entry );
            destination.AddEntry( commands, entry );
            CommandManager.Add( new CompoundCommand( commands, RefreshIds ) );
        }

        // ===============

        public static TmbFile FromPapEmbedded( string path, CommandManager manager ) {
            if( !File.Exists( path ) ) return null;
            using BinaryReader br = new( File.OpenRead( path ) );
            return new TmbFile( br, manager, true );
        }

        public static void DetectableWarning() {
            ImGui.PushStyleColor( ImGuiCol.Text, UiUtils.RED_COLOR );
            ImGui.TextWrapped( "Changes to this file are potentially detectable" );
            ImGui.PopStyleColor();
            ImGui.SameLine();
            if( ImGui.SmallButton( "Guide" ) ) UiUtils.OpenUrl( "https://github.com/0ceal0t/Dalamud-VFXEditor/wiki/Notes-on-TMFC" );
        }

        public static void GenericWarning() {
            ImGui.PushStyleColor( ImGuiCol.Text, UiUtils.RED_COLOR );
            ImGui.TextWrapped( "Please don't do anything stupid with this" );
            ImGui.PopStyleColor();
        }

        public static void DontAddRemoveWarning() {
            ImGui.PushStyleColor( ImGuiCol.Text, UiUtils.RED_COLOR );
            ImGui.TextWrapped( "Don't add or remove entries in this file" );
            ImGui.PopStyleColor();
        }
    }
}