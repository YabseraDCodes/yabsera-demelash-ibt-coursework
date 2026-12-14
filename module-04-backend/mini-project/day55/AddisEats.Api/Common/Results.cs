namespace AddisEats.Api.Common;

public record Error(string Code, string Message, int Status);

public class Result<T>
{
    public T? Value { get; private set; }
    public Error? Error { get; private set; }
    public bool IsSuccess => Error == null;

    private Result(T? value, Error? error)
    {
        Value = value;
        Error = error;
    }

    public static Result<T> Ok(T value) => new Result<T>(value, null);

    public static Result<T> Fail(string code, string message, int status)
        => new Result<T>(default, new Error(code, message, status));
}
