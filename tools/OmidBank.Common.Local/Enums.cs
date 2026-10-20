namespace OmidBank.Common;

/// <summary>Shared enums; Identity imports them with <c>using static OmidBank.Common.Enums;</c>.</summary>
public static class Enums
{
    public enum EResponseStatusCode
    {
        DoneSuccessfully = 200,
        BadRequest = 400,
        WrongParameters = 4001,
        InvalidPassword = 4002,
        NotValidPassword = 4003,
        WrongPassword = 4004,
        InvalidOtpCode = 4005,
        InvalidPostalCode = 4006,
        InvitedCodeError = 4007,
        AgeNotValid = 4008,
        NationalCardSeries = 4009,
        MobileNumberAndNationalCodeIsRequired = 4010,
        BirthDateNotEnteredInSystem = 4011,
        ValidateInquiryLastDateSabtAhval = 4012,
        InquiryShouldFirst = 4013,
        VerifyMobileNumberError = 4014,
        InvalidOperation = 4015,
        EncryptionError = 4016,
        UnAuthorized = 401,
        UMUnAuthorized = 4011_1,
        SystemTokenNotFound = 4012_1,
        ForceChangePassword = 4013_1,
        Forbidden = 403,
        NotFound = 404,
        ItemIsNotFound = 4041,
        RegisterFirstToLogIn = 4042,
        DuplicateKey = 409,
        UserAlreadyExists = 4091,
        DuplicateUserNameForRegisterUM = 4092,
        YouAreAlreadyRegisteredAndHaveAnAccount = 4093,
        YouAreAlreadyRegisteredAndHaveAnAccountWithAnotherMobileNumber = 4094,
        YouHaYouAlreadyHaveTwoFactorAuthentication = 4095,
        UpdateCifPending = 4096,
        TooManyRequests = 429,
        Failed = 500,
        ErrorOccurred = 5001,
        InternalServerError = 5002,
        InternalServerErrors = 5003,
        ErrorRegisterUm = 5004,
        LoginUpdateMessage = 5005,
        RegisterUpdateMessage = 5006,
        CallErroProvider = 502,
        CallErrorTosan = 5021,
        CallErrorOmidTech = 5022,
        ShahkarError = 5023,
        ShahkarServiceIsNotAvailable = 5031,
        VinaraCallError = 5024,
    }

    public enum ECacheTime
    {
        OneMinutes = 1,
        TwoMinutes = 2,
        ThreeMinutes = 3,
        OneQuarter = 15,
        HalfAnHour = 30,
        AnHour = 60,
        OneDay = 1440,
        OneWeek = 10080,
    }
}
