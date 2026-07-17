using RebelKaijus.Core.Systems;

namespace RebelKaijus.ContentUpdates
{
    public class ContentUpdateSystem<TData> : SystemBase<TData>, IContentUpdateSystem<TData> where TData : class, new()
    {
    }
}
