using RebelKaijus.Core.Install.Base;
using RebelKaijus.Core.Install.Ports;

namespace RebelKaijus.ContentUpdates.Installers
{
    public abstract class ContentUpdateSystemInstallerBase : ISystemInstaller
    {
        private IContentUpdateSystem _system;

        public void DefineReferences(IReferencesRepository referencesLocator)
        {
            _system = new ContentUpdateSystem(
                CreateVersionComparer(),
                CreateStateProvider());

            ConfigureContentUpdates(_system);
            referencesLocator.AddReference<IContentUpdateSystem>(_system);
        }

        public virtual void Install(IReferencesRepository referencesLocator)
        {
        }

        public void Initialize()
        {
            _system.Initialize();
        }

        public void Tick(float deltaTime)
        {
            _system.Tick(deltaTime);
        }

        public void Dispose()
        {
            _system.Dispose();
        }

        public void Uninstall(IReferencesRepository referencesLocator)
        {
            referencesLocator.RemoveReference<IContentUpdateSystem>();
            _system = null;
        }

        protected virtual IContentVersionComparer CreateVersionComparer()
        {
            return new DefaultContentVersionComparer();
        }

        protected virtual IContentStateProvider CreateStateProvider()
        {
            return new InMemoryContentStateProvider();
        }

        protected virtual void ConfigureContentUpdates(IContentUpdateSystem system)
        {
        }
    }
}
