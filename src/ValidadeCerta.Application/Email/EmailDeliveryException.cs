namespace ValidadeCerta.Application.Email;

public sealed class EmailDeliveryException(string message, Exception innerException) : Exception(message, innerException);
