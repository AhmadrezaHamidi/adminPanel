namespace OmidBank.Common.Domain;

public static class BusinessIds
{
    public static Guid New() => Guid.CreateVersion7();

    public static Guid Require(Guid businessId)
    {
        if (businessId == Guid.Empty)
            throw new ArgumentException("A business id is required.", nameof(businessId));

        return businessId;
    }

    public static Guid? Optional(Guid? businessId)
    {
        if (businessId == Guid.Empty)
            throw new ArgumentException("A business id is required.", nameof(businessId));

        return businessId;
    }
}
