using FFXIVClientStructs.FFXIV.Client.Graphics.Vfx;

namespace VfxEditor.Interop.Structs.Vfx {
    public abstract unsafe class BaseVfx {
        public string Path;

        public BaseVfx( string path ) {
            Path = path;
        }

        public abstract void Remove();

        public abstract nint GetAddress();

        protected abstract VfxResourceInstance* GetInstance();

        public bool IsPaused {
            get {
                var instance = GetInstance();
                return instance != null && Plugin.ResourceLoader != null && Plugin.ResourceLoader.VfxIsPaused( instance ) != 0;
            }
        }

        public void SetPaused( bool paused ) {
            var instance = GetInstance();
            if( instance == null || Plugin.ResourceLoader == null || IsPaused == paused ) return;
            Plugin.ResourceLoader.VfxTogglePause( instance );
        }

        // 1 = normal speed
        public virtual void SetSpeed( float speed ) {
            var instance = GetInstance();
            if( instance == null || Plugin.ResourceLoader == null ) return;
            Plugin.ResourceLoader.VfxSetSpeed( instance, speed );
        }
    }
}