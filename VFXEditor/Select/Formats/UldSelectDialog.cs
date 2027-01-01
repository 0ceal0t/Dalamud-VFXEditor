using VfxEditor.Formats.UldFormat;
using VfxEditor.Select.Tabs.Common;

namespace VfxEditor.Select.Formats {
    public class UldSelectDialog : SelectDialog {
        public UldSelectDialog( string id, UldManagerWindow window, bool isSourceDialog ) : base( id, "uld", window, isSourceDialog ) {
            GameTabs.AddRange( [
                new CommonTabUld( this, "Common" ),
            ] );
        }
    }
}