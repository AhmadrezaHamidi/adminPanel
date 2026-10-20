namespace OmidBank.Common.Seedwork;

/// <summary>A page of items with the total count.</summary>
public class DataList<T>
{
    public T Items { get; set; }
    public int TotalCount { get; set; }
}
