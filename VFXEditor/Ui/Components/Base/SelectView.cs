using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using VfxEditor.FileBrowser;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Components.Base {
    public abstract class SelectView<T> where T : class {
        public readonly string Id;
        public readonly List<T> Items;

        protected T Selected = null;

        public SelectView( string id, List<T> items ) {
            Id = id;
            Items = items;
        }

        public T GetSelected() => Selected;

        public void SetSelected( T selected ) {
            Selected = selected;
        }

        public void ClearSelected() {
            Selected = null;
        }

        public virtual string GetText( T item, int idx ) => $"{Id} {idx}";

        protected virtual bool DoColor( T item, out Vector4 color ) {
            color = new( 1 );
            return false;
        }

        protected abstract void DrawSelected();

        protected virtual void DrawControls() { }

        protected void ClearSelectedIfRemoved() {
            if( Selected != null && !Items.Contains( Selected ) ) Selected = null;
        }

        protected void DrawSelectable( T item, int idx ) {
            if( ImGui.Selectable( GetText( item, idx ), item == Selected ) ) Selected = item;
        }

        // ======= CONTROLS =======

        protected virtual void DrawNewDeleteControls( Action onNew, Action<T> onDelete ) {
            DrawNewControl( onNew );
            ImGui.SameLine();
            DrawDeleteControl( onDelete );
        }

        protected static void DrawNewControl( Action onNew ) {
            using var font = ImRaii.PushFont( UiBuilder.IconFont );
            if( ImGui.Button( FontAwesomeIcon.Plus.ToIconString() ) ) onNew();
        }

        protected void DrawDeleteControl( Action<T> onDelete ) {
            using var disabled = ImRaii.Disabled( Selected == null );
            using var font = ImRaii.PushFont( UiBuilder.IconFont );
            if( UiUtils.RemoveButton( FontAwesomeIcon.Trash.ToIconString() ) && Items.Contains( Selected ) ) {
                onDelete( Selected );
                Selected = null;
            }
        }

        protected static void DrawImportControl( string tooltip, string filter, Action<byte[]> onImport ) {
            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                if( ImGui.Button( FontAwesomeIcon.Upload.ToIconString() ) ) {
                    FileBrowserManager.OpenFileDialog( "Select a File", filter, ( ok, res ) => {
                        if( !ok ) return;
                        try {
                            onImport( File.ReadAllBytes( res ) );
                        }
                        catch( Exception e ) {
                            Dalamud.Error( e, "Could not import data" );
                        }
                    } );
                }
            }
            UiUtils.Tooltip( tooltip );
        }

        protected void DrawExportControl( string tooltip, string extension, string defaultName, Func<T, byte[]> toBytes ) {
            using var disabled = ImRaii.Disabled( Selected == null );
            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                if( ImGui.Button( FontAwesomeIcon.Save.ToIconString() ) ) {
                    var selected = Selected;
                    FileBrowserManager.SaveFileDialog( "Select a Save Location", $".{extension},.*", defaultName, extension, ( ok, res ) => {
                        if( ok && selected != null ) File.WriteAllBytes( res, toBytes( selected ) );
                    } );
                }
            }
            UiUtils.Tooltip( tooltip );
        }
    }
}