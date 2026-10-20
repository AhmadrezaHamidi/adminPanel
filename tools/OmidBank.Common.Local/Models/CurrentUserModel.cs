namespace OmidBank.Common.Models;

public class CurrentUserModel
{
    public int Id { get; set; }
    public long UserId { get; set; }
    public string UserName { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string NationalCode { get; set; }
    public long? BankCustomerNumber { get; set; }
    public string TosanToken { get; set; }
}
