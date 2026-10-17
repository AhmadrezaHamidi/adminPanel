// stub: انواع پکیج‌های بیرونی (OmidBank.Common، MongoDB.Driver) که Domain اصلی به آن‌ها ارجاع می‌دهد.
// فقط برای کامپایل base (src/IdentityService.Domain/_base)؛ نام نوع‌ها از base inventory است، namespace و امضا حدسی است.

namespace MongoDB.Bson
{
    public struct ObjectId
    {
        public static ObjectId GenerateNewId() => default;
    }
}

namespace OmidBank.Common.Base
{
    public abstract class BaseEntity<TKey>
    {
        public TKey Id { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public abstract class BaseViewModel
    {
    }

    public interface IAggregateRoot
    {
    }

    public interface IBaseGenericRepository<TEntity, TKey> where TEntity : class
    {
    }

    public class DataList<T>
    {
        public T Data { get; set; }
        public int TotalCount { get; set; }
    }
}
