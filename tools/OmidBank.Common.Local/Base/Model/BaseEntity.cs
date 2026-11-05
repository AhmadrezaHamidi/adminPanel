namespace OmidBank.Common.Base.Model;

public abstract class BaseEntity<TKey>
{
    public TKey Id { get; set; }
}
