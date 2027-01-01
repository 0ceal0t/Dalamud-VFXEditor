using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VfxEditor.Data;
using VfxEditor.FileManager;
using VfxEditor.Formats.ScdFormat.Attribute;
using VfxEditor.Formats.ScdFormat.Entries;
using VfxEditor.Formats.ScdFormat.Headers;
using VfxEditor.Formats.ScdFormat.Layout;
using VfxEditor.Formats.ScdFormat.Music;
using VfxEditor.Formats.ScdFormat.Music.Data;
using VfxEditor.Formats.ScdFormat.Sound;
using VfxEditor.Formats.ScdFormat.Track;
using VfxEditor.Formats.ScdFormat.Utils;
using VfxEditor.Ui.Components.SplitViews;
using VfxEditor.Utils;

namespace VfxEditor.Formats.ScdFormat {
    public class ScdFile : FileManagerFile {
        private readonly ScdHeader Header;

        public readonly List<ScdAudioEntry> Audio = [];
        public readonly List<ScdSoundEntry> Sounds = [];
        private List<ScdLayoutEntry> Layouts => [.. Sounds.Select( x => x.Layout )];
        public readonly List<ScdTrackEntry> Tracks = [];
        public readonly List<ScdAttributeEntry> Attributes = [];

        public readonly ScdAudioEntrySplitView AudioSplitView;
        public readonly CommandSplitView<ScdSoundEntry> SoundView;
        public readonly CommandSplitView<ScdTrackEntry> TrackView;
        public readonly UiSplitView<ScdAttributeEntry> AttributeView;

        private readonly short UnknownOffset;
        private readonly int EofPaddingSize;

        public ScdFile( BinaryReader reader, bool verify ) : base() {
            Header = new( reader );
            var offsets = new ScdReader( reader );
            UnknownOffset = offsets.UnknownOffset;
            EofPaddingSize = offsets.EofPaddingSize;

            // The acutal sound effect/music data
            foreach( var offset in offsets.AudioOffsets.Where( x => x != 0 ) ) {
                var newAudio = new ScdAudioEntry( this );
                newAudio.Read( reader, offset );
                Audio.Add( newAudio );
            }

            var layouts = new List<ScdLayoutEntry>();
            foreach( var offset in offsets.LayoutOffsets.Where( x => x != 0 ) ) {
                var newLayout = new ScdLayoutEntry();
                newLayout.Read( reader, offset );
                layouts.Add( newLayout );
            }

            foreach( var offset in offsets.TrackOffsets.Where( x => x != 0 ) ) {
                var newTrack = new ScdTrackEntry();
                newTrack.Read( reader, offset );
                Tracks.Add( newTrack );
            }

            foreach( var offset in offsets.AttributeOffsets.Where( x => x != 0 ) ) {
                var newAttribute = new ScdAttributeEntry();
                newAttribute.Read( reader, offset );
                Attributes.Add( newAttribute );
            }

            foreach( var (offset, index) in offsets.SoundOffsets.Where( x => x != 0 ).WithIndex() ) {
                var newSound = new ScdSoundEntry( layouts[index] );
                newSound.Read( reader, offset );
                Sounds.Add( newSound );
            }

            if( verify ) Verified = FileUtils.Verify( reader, ToBytes() );
            if( offsets.Modded || Audio.Any( x => x.Data is ScdVorbis vorbis && vorbis.LegacyImported ) ) {
                Verified = VerifiedStatus.UNSUPPORTED;
            }

            AudioSplitView = new( this, Audio );
            SoundView = new( "Sound", Sounds, true, null, () => new ScdSoundEntry() );
            TrackView = new( "Track", Tracks, false, null, () => new ScdTrackEntry() );
            AttributeView = new( "Attribute", Attributes, false );
        }

        public override void Draw() {
            using var tabBar = ImRaii.TabBar( "Tabs", ImGuiTabBarFlags.NoCloseWithMiddleMouseButton );
            if( !tabBar ) return;

            DrawAudio();
            DrawSounds();
            DrawTracks();
            DrawAttributes();
        }

        private void DrawAudio() {
            using var tabItem = ImRaii.TabItem( "Audio" );
            if( !tabItem ) return;

            using var _ = ImRaii.PushId( "Audio" );

            if( ImGui.CollapsingHeader( "Settings" ) ) {
                using var indent = ImRaii.PushIndent( 10f );

                ImGui.TextDisabled( "Audio player settings. These do not have any effect on the .scd file" );
                if( ImGui.Checkbox( "Loop Music", ref Plugin.Configuration.LoopMusic ) ) Plugin.Configuration.Save();
                if( ImGui.Checkbox( "Loop Sound Effects", ref Plugin.Configuration.LoopSoundEffects ) ) Plugin.Configuration.Save();
                if( ImGui.Checkbox( "Simulate Loop Start/End", ref Plugin.Configuration.SimulateScdLoop ) ) Plugin.Configuration.Save();
                ImGui.SetNextItemWidth( 50 );
                if( ImGui.InputFloat( "Volume", ref Plugin.Configuration.ScdVolume ) ) {
                    Plugin.Configuration.Save();
                    Audio.ForEach( x => x.Player.UpdateVolume() );
                }
            }

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 1 );
            ImGui.Separator();
            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 1 );

            AudioSplitView.Draw();
        }

        private void DrawSounds() {
            using var tabItem = ImRaii.TabItem( "Sounds" );
            if( !tabItem ) return;

            using var _ = ImRaii.PushId( "Sounds" );
            SoundView.Draw();
        }

        private void DrawTracks() {
            using var tabItem = ImRaii.TabItem( "Tracks" );
            if( !tabItem ) return;

            using var _ = ImRaii.PushId( "Tracks" );
            TrackView.Draw();
        }

        private void DrawAttributes() {
            using var tabItem = ImRaii.TabItem( "Attributes" );
            if( !tabItem ) return;

            using var _ = ImRaii.PushId( "Attributes" );
            AttributeView.Draw();
        }

        public override void Write( BinaryWriter writer ) {
            Header.Write( writer );

            writer.Write( ( short )Sounds.Count );
            writer.Write( ( short )Tracks.Count );
            writer.Write( ( short )Audio.Count );
            writer.Write( UnknownOffset );

            var placeholders = writer.BaseStream.Position;
            writer.Write( 0 ); // track
            writer.Write( 0 ); // audio
            writer.Write( 0 ); // layout
            writer.Write( 0 ); // routing
            writer.Write( 0 ); // attribute
            writer.Write( EofPaddingSize );

            var soundOffset = PopulateOffsetPlaceholders( writer, Sounds, false );
            var trackOffset = PopulateOffsetPlaceholders( writer, Tracks, false );
            var audioOffset = PopulateOffsetPlaceholders( writer, Audio, false );
            var layoutOffset = PopulateOffsetPlaceholders( writer, Layouts, false );
            var attributeOffset = PopulateOffsetPlaceholders( writer, Attributes, true );

            // Update placeholders
            var savePos = writer.BaseStream.Position;
            writer.BaseStream.Position = placeholders;
            writer.Write( trackOffset );
            writer.Write( audioOffset );
            writer.Write( layoutOffset );
            writer.Write( 0 ); // routing
            writer.Write( attributeOffset );
            writer.BaseStream.Position = savePos;

            UpdateOffsets( writer, Sounds.Select( x => x.Layout ).ToList(), layoutOffset, ( bw, item ) => {
                item.Write( writer );
            } );
            FileUtils.PadTo( writer, 16 );

            UpdateOffsets( writer, Sounds, soundOffset, ( bw, item ) => {
                item.Write( writer );
            } );
            FileUtils.PadTo( writer, 16 );

            UpdateOffsets( writer, Tracks, trackOffset, ( bw, item ) => {
                item.Write( writer );
            } );
            FileUtils.PadTo( writer, 16 );

            UpdateOffsets( writer, Attributes, attributeOffset, ( bw, item ) => {
                item.Write( writer );
            } );
            FileUtils.PadTo( writer, 16 );

            // Sounds
            long paddingSubtract = 0;
            UpdateOffsets( writer, Audio, audioOffset, ( bw, music ) => {
                music.Write( writer, out var padding );
                paddingSubtract += padding;
            } );
            if( ( paddingSubtract % 16 ) > 0 ) paddingSubtract -= paddingSubtract % 16;

            ScdHeader.UpdateFileSize( writer, paddingSubtract ); // end with this
        }

        public void Replace( ScdAudioEntry entry, ScdAudioEntry newEntry ) {
            if( entry == null || newEntry == null || entry == newEntry ) return;
            if( !Audio.Contains( entry ) ) {
                Dalamud.ErrorNotification( "Could not replace audio, the original entry no longer exists" );
                return;
            }
            Command.AddAndExecute( new ScdAudioReplaceCommand( this, entry, newEntry ) );
        }

        public override void Dispose() {
            base.Dispose();
            Audio.ForEach( x => x.Dispose() );
        }

        private static readonly object ImportLock = new();

        public async void Import( string path, ScdAudioEntry entry ) {
            try {
                var newEntry = await Task.Run( () => {
                    if( !entry.Data.GetImportActions().TryGetValue( Path.GetExtension( path ).Replace( ".", "" ), out var importFunc ) ) return null;
                    ScdAudioEntry result;
                    lock( ImportLock ) result = importFunc( path, entry );
                    if( result != null ) SetDefaultLoop( entry, result );
                    return result;
                } );
                // Audio is read by the UI every frame, so only modify it on the main thread
                if( newEntry != null ) await Dalamud.Framework.RunOnFrameworkThread( () => Replace( entry, newEntry ) );
            }
            catch( Exception e ) {
                Dalamud.Error( e, $"Error importing audio: {path}" );
                Dalamud.ErrorNotification( "Error importing audio" );
            }
        }

        private static void SetDefaultLoop( ScdAudioEntry oldEntry, ScdAudioEntry newEntry ) {
            if( oldEntry.LoopStart == 0 && oldEntry.LoopEnd == 0 ) return;
            if( newEntry.LoopStart != 0 || newEntry.LoopEnd != 0 ) return;

            try {
                using var stream = newEntry.Data.GetStream();
                var duration = ( float )stream.TotalTime.TotalSeconds;
                if( duration <= 0 ) return;
                newEntry.LoopTime = new( duration * 0.1f, duration * 0.9f );
            }
            catch( Exception e ) {
                Dalamud.Error( e, "Could not set default loop points" );
            }
        }

        private static int PopulateOffsetPlaceholders<T>( BinaryWriter writer, List<T> items, bool defaultZero ) {
            if( items.Count == 0 ) return defaultZero ? 0 : ( int )writer.BaseStream.Position;
            var offset = writer.BaseStream.Position;
            foreach( var _ in items ) writer.Write( 0 );
            FileUtils.PadTo( writer, 16 );
            return ( int )offset;
        }

        private static void UpdateOffsets<T>( BinaryWriter writer, List<T> items, int offsetLocation, Action<BinaryWriter, T> action ) where T : ScdEntry {
            List<int> positions = [];
            foreach( var item in items ) {
                positions.Add( ( int )writer.BaseStream.Position );
                action.Invoke( writer, item );
            }
            var savePos = writer.BaseStream.Position;

            writer.BaseStream.Position = offsetLocation;
            foreach( var position in positions ) {
                writer.Write( position );
            }

            writer.BaseStream.Position = savePos;
        }
    }
}