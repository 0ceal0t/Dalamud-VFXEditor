using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Data.Command.ListCommands;
using VfxEditor.FileBrowser;
using VfxEditor.Formats.TmbFormat.Components.Timeline;
using VfxEditor.Formats.TmbFormat.Entries;
using VfxEditor.Formats.TmbFormat.Utils;
using VfxEditor.Parsing;
using VfxEditor.Parsing.Bool;
using VfxEditor.Ui.Interfaces;
using VfxEditor.Utils;

namespace VfxEditor.Formats.TmbFormat.Track {
    public class Tmtr : TmbItemWithTime, IUiItem {
        public override string Magic => "TMTR";
        public override int Size => 0x18;
        public override int ExtraSize => !LuaAssigned.Value ? 0 : 8 + ( 12 * LuaEntries.Count );

        public readonly TmbTrackRow Row;
        public readonly List<TmbEntry> Entries = [];
        private readonly List<int> TempIds;
        public DangerLevel MaxDanger => Entries.Count == 0 ? DangerLevel.None : Entries.Select( x => x.Danger ).Max();

        private TmtrLuaEntry DraggingItem;
        private readonly ParsedByteBool LuaAssigned = new( "Use Lua Condition", value: false );
        public readonly List<TmtrLuaEntry> LuaEntries = [];

        public int AllEntriesIdx {
            get {
                for( var i = File.AllTracks.IndexOf( this ); i >= 0; i-- ) {
                    var lastIdx = File.AllTracks[i].Entries.Select( x => File.AllEntries.IndexOf( x ) ).DefaultIfEmpty( -1 ).Max();
                    if( lastIdx >= 0 ) return lastIdx + 1;
                }
                return 0;
            }
        }

        private string NewSearchInput = "";

        private const string TimeName = "Time (Unused)";

        public Tmtr( TmbFile file ) : base( file, TimeName ) {
            Row = new( this );
        }

        public Tmtr( TmbFile file, TmbReader reader ) : base( file, reader, TimeName ) {
            Row = new( this );
            TempIds = reader.ReadOffsetTimeline();

            reader.ReadAtOffset( ( binaryReader ) => {
                LuaAssigned.Value = true;

                binaryReader.ReadInt32(); // 8
                var count = binaryReader.ReadInt32();
                for( var i = 0; i < count; i++ ) LuaEntries.Add( new TmtrLuaEntry( binaryReader, File, this ) );
            } );
        }

        public void PickEntries( TmbReader reader ) => Entries.AddRange( reader.Pick<TmbEntry>( TempIds ) );

        public override void Write( TmbWriter writer ) {
            base.Write( writer );
            writer.WriteOffsetTimeline( Entries );
            if( !LuaAssigned.Value ) writer.Write( 0 );
            else {
                writer.WriteExtra( ( binaryWriter ) => {
                    binaryWriter.Write( 8 );
                    binaryWriter.Write( LuaEntries.Count );
                    LuaEntries.ForEach( x => x.Write( binaryWriter ) );
                } );
            }
        }

        public void Draw() {
            DrawBasic();
            DrawEntries();
        }

        public void DrawBasic() {
            DrawLua();
            DrawHeader();
        }

        public void DragDrop() {
            if( ImGui.BeginDragDropTarget() ) {
                File.StopDragging( this );
                ImGui.EndDragDropTarget();
            }
        }

        private void DrawLua() {
            LuaAssigned.Draw();
            ImGui.SameLine();
            UiUtils.HelpMarker( "The current value of Lua variables can be found in the \"Lua Variables\" tab of File > Tools" );

            if( !LuaAssigned.Value ) return;

            using var _ = ImRaii.PushId( "Lua" );
            using( var indent = ImRaii.PushIndent( 5f ) ) {
                ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 2 );

                var currentX = 0f;
                var maxX = ImGui.GetContentRegionAvail().X;
                foreach( var (lua, idx) in LuaEntries.WithIndex() ) {
                    using var __ = ImRaii.PushId( idx );

                    if( lua.Draw( idx == 0, maxX, ref currentX ) ) break;
                    if( UiUtils.DrawDragDrop( LuaEntries, lua, lua.Text, ref DraggingItem, "LUA", true ) ) break;
                }

                if( UiUtils.IconButton( FontAwesomeIcon.Plus, "New" ) ) {
                    CommandManager.Add( new ListAddCommand<TmtrLuaEntry>( LuaEntries, new TmtrLuaEntry( File, this ) ) );
                }
            }

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 2 );
            ImGui.Separator();
            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 2 );
        }

        private void DrawEntries() {
            for( var idx = 0; idx < Entries.Count; idx++ ) {
                using var _ = ImRaii.PushId( idx );
                if( Entries[idx].Draw( this ) ) break;
            }

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 2 );
            ImGui.Separator();
            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 2 );

            if( UiUtils.IconButton( FontAwesomeIcon.Plus, "New" ) ) ImGui.OpenPopup( "NewEntryPopup" );

            if( ImGui.BeginPopup( "NewEntryPopup" ) ) {
                DrawNewPopup( out var _ );
                ImGui.EndPopup();
            }
        }

        // ====== ENTRY MANIPULATION ========

        public void DuplicateEntry( TmbEntry entry ) => ImportEntry( entry.ToBytes() );

        private void ImportEntry( byte[] data ) {
            TmbReader.Import( File, data, out var _, out var _, out var entries, out var _, false );
            var commands = new List<ICommand>();
            AddEntry( commands, entries[0] );
            CommandManager.Add( new CompoundCommand( commands, File.RefreshIds ) );
        }

        public void AddEntry( List<ICommand> commands, TmbEntry entry ) {
            commands.Add( new ListAddCommand<TmbEntry>( Entries, entry ) );
            commands.Add( new ListAddCommand<TmbEntry>( File.AllEntries, entry, AllEntriesIdx ) );
        }

        private TmbEntry AddEntry( Type type ) {
            var constructor = type.GetConstructor( [typeof( TmbFile )] );
            var commands = new List<ICommand>();
            var entry = ( TmbEntry )constructor.Invoke( [File] );
            AddEntry( commands, entry );
            CommandManager.Add( new CompoundCommand( commands, File.RefreshIds ) );
            return entry;
        }

        public void DeleteEntry( TmbEntry entry ) {
            if( !Entries.Contains( entry ) ) return;
            var commands = new List<ICommand>();
            DeleteEntry( commands, entry );
            CommandManager.Add( new CompoundCommand( commands, File.RefreshIds ) );
        }

        public void DeleteEntry( List<ICommand> commands, TmbEntry entry ) {
            if( !Entries.Contains( entry ) ) return;
            commands.Add( new ListRemoveCommand<TmbEntry>( Entries, entry ) );
            if( File.AllTracks.Any( x => x.Entries.Contains( entry ) ) ) return; // Still used by another track
            commands.Add( new ListRemoveCommand<TmbEntry>( File.AllEntries, entry ) );
        }

        public void DeleteAllEntries( List<ICommand> commands ) {
            foreach( var entry in new List<TmbEntry>( Entries ) ) DeleteEntry( commands, entry );
        }

        // =========================

        public byte[] ToBytes() {
            var tmbWriter = new TmbWriter( Size + Entries.Sum( x => x.Size ), ExtraSize + Entries.Sum( x => x.ExtraSize ), Entries.Count * sizeof( short ) );

            tmbWriter.StartPosition = tmbWriter.Position;
            Write( tmbWriter );

            foreach( var entry in Entries ) {
                tmbWriter.StartPosition = tmbWriter.Position;
                entry.Write( tmbWriter );
            }

            using var ms = new MemoryStream();
            using var writer = new BinaryWriter( ms );
            writer.Write( Entries.Count + 1 );
            tmbWriter.WriteTo( writer );
            tmbWriter.Dispose();
            return ms.ToArray();
        }

        public bool DrawNewPopup( out TmbEntry entry ) {
            using var _ = ImRaii.PushId( "NewEntry" );
            var ret = false;
            entry = null;

            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                if( ImGui.Button( FontAwesomeIcon.Upload.ToIconString() ) ) ImportDialog();
                UiUtils.Tooltip( "Import entry" );
            }

            var resetScroll = false;

            using( var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( 4, 4 ) ) ) {
                ImGui.SameLine();
                ImGui.SetNextItemWidth( 200f );
                resetScroll = ImGui.InputTextWithHint( "##Search", "Search", ref NewSearchInput, 255 );
            }

            ImGui.Separator();

            var maxLength = TmbUtils.ItemTypes.Select( x => ImGui.CalcTextSize( $"{x.Key} | {x.Value.DisplayName}" ).X ).Max();
            var imguiStyle = ImGui.GetStyle();

            using var child = ImRaii.Child( "Child", new Vector2( maxLength + imguiStyle.FramePadding.X * 3 + imguiStyle.ScrollbarSize, 800 ) );

            if( resetScroll ) ImGui.SetScrollHereY();

            foreach( var option in TmbUtils.ItemTypes ) {
                if( !string.IsNullOrEmpty( NewSearchInput ) ) {
                    var combinedText = $"{option.Key} {option.Value.DisplayName}".ToLowerInvariant();
                    if( !combinedText.Contains( NewSearchInput, StringComparison.CurrentCultureIgnoreCase ) ) continue;
                }

                ImGui.TextDisabled( option.Key );
                ImGui.SameLine();
                if( ImGui.Selectable( $"{option.Value.DisplayName}##{option.Key}", false, ImGuiSelectableFlags.SpanAllColumns ) ) {
                    ret = true;
                    entry = AddEntry( option.Value.Type );
                }
            }

            return ret;
        }

        private void ImportDialog() {
            FileBrowserManager.OpenFileDialog( "Select a File", "TMB entry{.tmbentry},.*", ( ok, res ) => {
                if( !ok ) return;
                try {
                    ImportEntry( System.IO.File.ReadAllBytes( res ) );
                }
                catch( Exception e ) {
                    Dalamud.Error( e, "Could not import data" );
                }
            } );
        }
    }
}