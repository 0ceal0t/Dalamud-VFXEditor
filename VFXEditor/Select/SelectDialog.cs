using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Data;
using VfxEditor.FileManager;
using VfxEditor.FileManager.Interfaces;
using VfxEditor.Select.Base;
using VfxEditor.Select.Favorite;
using VfxEditor.Select.Lists;
using VfxEditor.Select.Penumbra;
using VfxEditor.Ui;
using VfxEditor.Utils;

namespace VfxEditor.Select {
    public abstract partial class SelectDialog : DalamudWindow {
        public static readonly ConcurrentQueue<string> LoggedFiles = []; // added to from game threads

        public readonly ISelectDialogOwner Owner;

        public readonly List<string> Extensions;

        public readonly bool IsSource;

        private readonly Action<SelectResult> Action;

        private readonly Action<SelectResult> OnAddAction;

        protected readonly List<SelectTab> GameTabs = [];

        protected readonly List<SelectFavoriteItem> FavoritedItems;

        protected readonly SelectRecentTab RecentTab;

        protected readonly SelectFavoriteTab FavoritesTab;

        protected readonly SelectPenumbraTab PenumbraTab;

        private string GamePathInput = "";
        private string LocalPathInput = "";
        private string LoggedFilesSearch = "";

        public SelectDialog( string name, string extension, FileManagerWindowBase window, bool isSource ) :
            this( name, extension, window, isSource,
               isSource ? ( ( SelectResult result ) => window.SetSource( result ) ) : ( ( SelectResult result ) => window.SetReplace( result ) ),
               isSource ? window.OpenAsNewDocumentAndShow : null
            ) { }

        public SelectDialog( string name, string extensions, ISelectDialogOwner owner, bool isSource,
            Action<SelectResult> action,
            Action<SelectResult> onAddAction = null ) :
            base( $"{name}##{owner.GetWindowId()}", false, new( 800, 500 ), owner.GetWindowSystem() ) {

            Owner = owner;
            Extensions = [.. extensions.Split( '|' )];

            FavoritedItems = owner.GetConfig().FavoritedItems;

            IsSource = isSource;
            Action = action;
            OnAddAction = onAddAction;

            RecentTab = new( this, "Recent", owner.GetConfig().RecentItems );
            FavoritesTab = new( this, "Favorites", FavoritedItems );
            PenumbraTab = new( this );
        }

        public void Invoke( SelectResult result ) => Action?.Invoke( result );

        protected bool HasAddAction => OnAddAction != null && IsSource;

        public void InvokeAddAction( SelectResult result ) {
            if( !HasAddAction ) return;
            OnAddAction?.Invoke( result );
        }

        public virtual bool CanPlay => false;

        public virtual void PlayButton( string path ) { }

        public virtual void PlayPopupItems( string path ) { }

        public override void DrawBody() {
            using var _ = ImRaii.PushId( $"{Owner.GetId()}/{WindowName}" );

            using var tabBar = ImRaii.TabBar( "Tabs", ImGuiTabBarFlags.NoCloseWithMiddleMouseButton );
            if( !tabBar ) return;

            DrawGameTabs();
            DrawPathsTab();
            PenumbraTab.Draw();
            RecentTab.Draw();
            FavoritesTab.Draw();
        }

        // ============= GAME =================

        private void DrawGameTabs() {
            if( GameTabs.Count == 0 ) return;
            using var _ = ImRaii.PushId( "Game" );

            using var tabItem = ImRaii.TabItem( "Game Items" );
            if( !tabItem ) return;

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 2 );

            using var tabBar = ImRaii.TabBar( "Tabs" );
            if( !tabBar ) return;

            foreach( var tab in GameTabs ) tab.Draw();
        }

        // ======== FAVORITES ======

        public bool DrawFavorite( SelectResult selectResult ) {
            var res = false;
            var isFavorite = IsFavorite( selectResult );

            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) )
            using( var color = ImRaii.PushColor( ImGuiCol.Text, UiUtils.YELLOW_ACCENT, isFavorite ) ) {
                ImGui.Text( FontAwesomeIcon.Star.ToIconString() );

                if( ImGui.IsItemClicked() ) {
                    if( isFavorite ) RemoveFavorite( selectResult );
                    else AddFavoriteToRoot( selectResult );
                    res = true;
                }
            }
            return res;
        }

        private bool IsFavorite( SelectResult result ) => IsFavorite( result, FavoritedItems );

        private static bool IsFavorite( SelectResult result, List<SelectFavoriteItem> items ) {
            foreach( var item in items ) {
                if( !item.IsFolder ) {
                    if( result.IsSameAs( item.Result ) ) {
                        return true; // found it
                    }
                }
                else {
                    if( IsFavorite( result, item.Items ) ) return true; // don't need to keep looking anymore
                }
            }
            return false;
        }

        private void AddFavoriteToRoot( SelectResult result ) {
            FavoritedItems.Add( new SelectFavoriteItem() {
                Result = result,
                IsFolder = false
            } );
            Plugin.Configuration.Save();
        }

        private void RemoveFavorite( SelectResult result ) {
            RemoveFavorite( result, FavoritedItems );
            Plugin.Configuration.Save();
        }

        private static bool RemoveFavorite( SelectResult result, List<SelectFavoriteItem> items ) {
            foreach( var item in items ) {
                if( !item.IsFolder ) {
                    if( result.IsSameAs( item.Result ) ) {
                        items.Remove( item ); // successfully removed
                        return true;
                    }
                }
                else {
                    if( RemoveFavorite( result, item.Items ) ) return true; // don't need to keep looking anymore
                }
            }
            return false;
        }
    }
}