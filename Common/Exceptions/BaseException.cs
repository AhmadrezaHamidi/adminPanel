namespace OmidBank.Common.Exceptions;

public abstract class BaseException(string message, Exception? inner = null) : Exception(message, inner);
