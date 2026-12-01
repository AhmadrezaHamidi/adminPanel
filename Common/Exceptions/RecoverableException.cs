namespace OmidBank.Common.Exceptions;

public class RecoverableException(string message, Exception? inner = null) : BaseException(message, inner);
