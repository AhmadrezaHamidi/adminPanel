namespace OmidBank.Common.Requests;

public enum DeviceTypeEnum : byte
{
    Swagger = 0,
    Web = 1,
    Android = 2,
    Ios = 3,
    Pos = 4,
    CashLess = 5,
    Ussd = 6,
    Mixed = 7,
    InternalApi = 8,
    Other = 9
}
