namespace ValidadeCerta.Application.Images;

public interface IImageProcessor
{
    ProcessedImage ToWebp(Stream source);
}
