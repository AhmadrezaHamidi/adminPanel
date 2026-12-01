namespace OmidBank.Common.Exceptions;

public class DomainRuleViolationException(string message, Exception? inner = null) : BaseException(message, inner);
