using Dalamud.Bindings.ImGui;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VfxEditor.Select.Base;
using VfxEditor.Utils;

namespace VfxEditor.Select.Penumbra {
    public class SelectPenumbraTab : SelectItemTab<SelectPenumbraTabItem, PenumbraMod> {
        private static DateTime LastLoad = DateTime.MinValue;
        private static int ItemsVersion = 0;
        private int SearchedVersion = 0;

        public SelectPenumbraTab( SelectDialog dialog ) : base( dialog, "Penumbra", "Penumbra-Shared" ) { }

        protected override bool IsDisabled() => !Plugin.PenumbraIpc.PenumbraEnabled;

        // Don't need to worry about doing this async
        // Mods can be changed externally, so check every once in a while
        public override void Load() {
            if( ( DateTime.Now - LastLoad ).TotalSeconds > 1 ) {
                LastLoad = DateTime.Now;
                LoadData();
            }

            if( SearchedVersion != ItemsVersion ) {
                SearchedVersion = ItemsVersion;
                Searched = null;
            }
            State.WaitingForItems = false;
            State.ItemsLoaded = true;
        }

        public override void LoadData() {
            var mods = Plugin.PenumbraIpc.GetMods();
            if( mods.SequenceEqual( Items.Select( x => x.Name ) ) ) return;

            // Keep existing items, so that they stay selected
            var existing = Items.ToLookup( x => x.Name );
            var newItems = mods.Select( x => existing[x].FirstOrDefault() ?? new SelectPenumbraTabItem( x ) ).ToList();
            Items.Clear();
            Items.AddRange( newItems );
            ItemsVersion++;
        }

        // $"{group} {option}" -> (gamePath, localPath)
        public override void LoadSelection( SelectPenumbraTabItem item, out PenumbraMod loaded ) {
            PenumbraUtils.LoadFromName( item.Name, Dialog.Extensions, out loaded );
        }

        protected override void DrawSelected() {
            if( Loaded.Meta != null ) {
                ImGui.TextDisabled( $"by {Loaded.Meta.Author}" );
            }

            var files = Dialog.IsSource ? Loaded.SourceFiles : Loaded.ReplaceFiles;
            if( files != null ) {
                Dialog.DrawPathGroups( files.Select( x => new SelectPathGroup( x.Key, SelectPath.Indexed( x.Value ) ) ), Selected.Name, SelectResultType.Local );
            }
        }
    }
}