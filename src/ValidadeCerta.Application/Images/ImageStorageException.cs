namespace ValidadeCerta.Application.Images;

public sealed class ImageStorageException(string message, Exception innerException) : Exception(message, innerException);
