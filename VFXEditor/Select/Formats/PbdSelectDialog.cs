using VfxEditor.Formats.PbdFormat;
using VfxEditor.Select.Tabs.Common;

namespace VfxEditor.Select.Formats {
    public class PbdSelectDialog : SelectDialog {
        public PbdSelectDialog( string id, PbdManagerWindow window, bool isSourceDialog ) : base( id, "pbd", window, isSourceDialog ) {
            GameTabs.AddRange( [
                new CommonTabPbd( this, "Common" ),
            ] );
        }
    }
}