namespace OmidBank.Common.Exceptions;

public class NonRecoverableException(string message, Exception? inner = null) : BaseException(message, inner);
