namespace ValidadeCerta.Application.Images;

public sealed class InvalidImageException(string message) : Exception(message);
