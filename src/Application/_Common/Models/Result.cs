namespace ArtsakhApp.Application._Common.Models;
public class Result
{
    public bool Succeeded { get; }
    public bool Failed => !Succeeded;
    public ResultError? Error { get; }

    protected Result(bool succeeded, ResultError? error)
    {
        Succeeded = succeeded;
        Error = error;
    }

    public static Result Success() => new(true, null);

    public static Result Failure(ResultError error) => new(false, error);

    public static implicit operator Result(ResultError error)
    {
        return Failure(error);
    }
}

public class Result<T> : Result
{
    public T? Value { get; }

    private Result(bool succeeded, T? value, ResultError? error)
        : base(succeeded, error)
    {
        Value = value;
    }

    public static Result<T> Success(T value) => new(true, value, null);

    public static new Result<T> Failure(ResultError error) => new(false, default, error);

    public static implicit operator Result<T>(ResultError error)
    {
        return Failure(error);
    }
}
