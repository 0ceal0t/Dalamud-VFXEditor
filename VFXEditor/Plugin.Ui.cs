using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VfxEditor.Data;
using VfxEditor.FileManager;
using VfxEditor.FileManager.Interfaces;
using VfxEditor.Interop.Penumbra;
using VfxEditor.Ui.Components;
using VfxEditor.Utils;

namespace VfxEditor {
    public unsafe partial class Plugin {
        public static bool InGpose => Dalamud.ClientState.IsGPosing;
        public static IGameObject GposeTarget => Dalamud.Objects.CreateObjectReference( new IntPtr( TargetSystem.Instance()->GPoseTarget ) );
        public static IGameObject PlayerObject => InGpose ? GposeTarget : Dalamud.Objects?.LocalPlayer;
        public static IGameObject TargetObject => InGpose ? GposeTarget : Dalamud.TargetManager?.Target;

        private static readonly List<string> ModalsToOpen = [];
        public static readonly Dictionary<string, Modal> Modals = [];

        private static readonly Dictionary<string, string> ManagerTooltips = new() {
            ["vfx"] = "Visual effects, such as particles and glows",
            ["tex"] = "Textures for VFXs, UI elements, and models",
            ["tmb"] = "Timelines which trigger VFXs, animations, and sounds",
            ["pap"] = "Character animations",
            ["scd"] = "Music and sound effects",
            ["uld"] = "Layouts of UI elements",
            ["sklb"] = "Skeletons and bone definitions",
            ["skp"] = "Skeleton parameters",
            ["phyb"] = "Bone physics, such as for hair and clothing",
            ["eid"] = "Bind points used to attach VFXs to models",
            ["atch"] = "Attachment points for weapons and accessories",
            ["kdb"] = "Bones which are driven by the movement of other bones",
            ["pbd"] = "Bone deformations used to fit models to different races",
            ["mdl"] = "Models",
            ["mtrl"] = "Model materials",
            ["shpk"] = "Packages of shaders",
            ["shcd"] = "Shaders",
        };

        public static void Draw() {
            IsImguiSafe = true;
            KeyboardState.Update( AnyWindowFocused ); // Focus from the previous frame
            if( CheckWorkspaceLoadState() ) return;

            PenumbraRequiredWindow.Tick();

            PenumbraTempMod.Tick();

            AnyWindowFocused = false;
            WindowSystem.Draw();
            foreach( var manager in Managers.OfType<FileManagerBase>() ) manager.Draw();

            CheckWorkspaceKeybinds(); // After the windows are drawn, so that we know if any of them are focused

            TrackerManager.Draw();

            CheckAutoSave();

            if( ModalsToOpen.Count > 0 ) {
                foreach( var title in ModalsToOpen ) ImGui.OpenPopup( UiUtils.WindowId( title ) );
                ModalsToOpen.Clear();
            }
            foreach( var modal in Modals.Values.ToList() ) modal.Draw(); // a modal can open another one
        }

        private static void CheckWorkspaceKeybinds() {
            if( !AnyWindowFocused ) return;
            if( Configuration.OpenKeybind.KeyPressed() ) OpenWorkspace( true );
            if( Configuration.SaveKeybind.KeyPressed() ) SaveWorkspace();
            if( Configuration.SaveAsKeybind.KeyPressed() ) SaveAsWorkspace();
        }

        public static void DrawFileMenu( FileManagerWindowBase window, FileManagerBase manager ) {
            using var _ = ImRaii.PushId( "Menu" );

            if( ImGui.BeginMenu( "File" ) ) {
                if( ImGui.MenuItem( "New Window" ) ) manager.NewWindow();
                UiUtils.Tooltip( "Open another window of this editor, with its own set of documents" );
                manager.DrawCloseWindow( window );

                ImGui.Separator();
                if( ImGui.MenuItem( "New" ) ) NewWorkspace();
                UiUtils.Tooltip( "Start a new, empty workspace" );
                if( ImGui.MenuItem( "Open" ) ) OpenWorkspace( true );
                UiUtils.Tooltip( "Open a workspace file" );
                if( ImGui.BeginMenu( "Open Recent" ) ) {
                    foreach( var (recent, idx) in Configuration.RecentWorkspaces.WithIndex() ) {
                        if( ImGui.MenuItem( $"{recent.Item1}##{idx}" ) ) {
                            if( File.Exists( recent.Item2 ) ) {
                                OpenWorkspaceAsync( recent.Item2, true );
                            }
                            else {
                                Dalamud.Error( $"{recent.Item2} does not exist" );
                            }
                            break;
                        }
                        UiUtils.Tooltip( recent.Item2 );
                    }
                    ImGui.EndMenu();
                }
                if( ImGui.MenuItem( "Append" ) ) OpenWorkspace( false );
                UiUtils.Tooltip( "Add the contents of a workspace file to the current one" );
                if( ImGui.MenuItem( "Save" ) ) SaveWorkspace();
                UiUtils.Tooltip( "Save all open documents to the current workspace file" );
                if( ImGui.MenuItem( "Save As" ) ) SaveAsWorkspace();
                UiUtils.Tooltip( "Save all open documents to a new workspace file" );

                ImGui.Separator();
                if( ImGui.MenuItem( "Settings" ) ) ConfigWindow.Show();
                if( ImGui.BeginMenu( "Penumbra" ) ) {
                    if( ImGui.MenuItem( "Open Mod" ) ) OpenWorkspacePenumbra( true );
                    UiUtils.Tooltip( "Load files from an installed Penumbra mod, replacing all documents which are currently open" );
                    if( ImGui.MenuItem( "Append Mod" ) ) OpenWorkspacePenumbra( false );
                    UiUtils.Tooltip( "Load files from an installed Penumbra mod, keeping all open documents" );
                    ImGui.EndMenu();
                }

                ImGui.Separator();
                if( ImGui.MenuItem( "Tools" ) ) ToolsDialog.Show();
                if( ImGui.BeginMenu( "Help" ) ) {
                    if( ImGui.MenuItem( "Github" ) ) UiUtils.OpenUrl( "https://github.com/0ceal0t/Dalamud-VFXEditor" );
                    if( ImGui.MenuItem( "Report an Issue" ) ) UiUtils.OpenUrl( "https://github.com/0ceal0t/Dalamud-VFXEditor/issues" );
                    if( ImGui.MenuItem( "Wiki" ) ) UiUtils.OpenUrl( "https://github.com/0ceal0t/Dalamud-VFXEditor/wiki" );
                    ImGui.EndMenu();
                }

                ImGui.EndMenu();
            }
        }

        public static void DrawManagersMenu( FileManagerBase currentManager ) {
            using var _ = ImRaii.PushId( "Menu" );

            // Manually specify the order since it's different than the load order
            var categories = new List<IFileManager[]> {
                new IFileManager[]{
                    AvfxManager,
                    TextureManager
                },
                new IFileManager[]{
                    TmbManager,
                    PapManager,
                },
                new IFileManager[]{
                    ScdManager
                },
                new IFileManager[]{
                    UldManager
                },
                new IFileManager[]{
                    SklbManager,
                    SkpManager,
                    PhybManager,
                    EidManager,
                    AtchManager,
                    KdbManager,
                    PbdManager,
                },
                new IFileManager[]{
                    MdlManager,
                    MtrlManager,
                    ShpkManager,
                    ShcdManager
                }
            };

            var dropdown = false;
            var managerCount = categories.Sum( x => x.Length );
            var managerIdx = 0;

            foreach( var (category, categoryIdx) in categories.WithIndex() ) {
                foreach( var manager in category ) {
                    if( !dropdown && managerIdx < ( managerCount - 1 ) ) { // no need for a dropdown for the last one
                        var width = ImGui.CalcTextSize( manager.GetName() ).X + ( 2 * ImGui.GetStyle().ItemSpacing.X ) + 10;

                        if( width > ImGui.GetContentRegionAvail().X ) {
                            dropdown = true;
                            using var font = ImRaii.PushFont( UiBuilder.IconFont );
                            if( !ImGui.BeginMenu( FontAwesomeIcon.EllipsisH.ToIconString() ) ) return; // Menu hidden, just skip the rest
                        }
                    }

                    using( var disabled = ImRaii.Disabled( manager == currentManager ) ) {
                        if( ImGui.MenuItem( manager.GetName() ) ) manager.Show();
                    }
                    if( ManagerTooltips.TryGetValue( manager.GetName(), out var tooltip ) ) UiUtils.Tooltip( tooltip );

                    managerIdx++;
                }

                if( categoryIdx < categories.Count - 1 ) ImGui.Separator();
            }

            if( dropdown ) ImGui.EndMenu();
        }

        public static void AddModal( Modal modal ) {
            Modals[modal.Title] = modal;
            ModalsToOpen.Add( modal.Title ); // To eliminate Imgui ID weirdness
        }

        public static void AddDefaultDocuments() {
            foreach( var manager in Managers ) manager.AddDefaultDocument();
        }
    }
}