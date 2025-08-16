namespace PixelBadger.ContextualRetrieval.Application.Commands;

public interface IResponse
{
    Status Status { get; set; } 
}

public enum Status
{
    Success,
    ValidationError,
    SystemError
}
