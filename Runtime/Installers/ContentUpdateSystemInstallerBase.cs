using RebelKaijus.Core.Install.Base;
using RebelKaijus.Core.Install.Ports;

namespace RebelKaijus.ContentUpdates.Installers
{
    public abstract class ContentUpdateSystemInstallerBase<TData> : ISystemInstaller where TData : class, new()
    {
        private IContentUpdateSystem<TData> _system;

        public void DefineReferences(IReferencesRepository references)
        {
            _system = CreateSystem();
            references.AddReference<IContentUpdateSystem<TData>>(_system);
        }

        public virtual void Install(IReferencesRepository references) { }

        public void Initialize() => _system.Initialize();
        public void Tick(float deltaTime) => _system.Tick(deltaTime);
        public void Dispose() => _system.Dispose();

        public void Uninstall(IReferencesRepository references)
        {
            references.RemoveReference<IContentUpdateSystem<TData>>();
            _system = null;
        }

        protected virtual IContentUpdateSystem<TData> CreateSystem() => new ContentUpdateSystem<TData>();
    }
}
