namespace VfxEditor.Select.Base {
    public abstract class SelectTab {
        protected readonly SelectDialog Dialog;
        protected readonly string Name;
        protected string SearchInput = "";

        public SelectTab( SelectDialog dialog, string name ) {
            Dialog = dialog;
            Name = name;
        }

        public abstract void Draw();
    }
}