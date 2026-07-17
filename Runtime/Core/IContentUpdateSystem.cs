using RebelKaijus.Core.Systems;

namespace RebelKaijus.ContentUpdates
{
    public interface IContentUpdateSystem<TData> : IDataSystem<TData> where TData : class, new()
    {
    }
}
