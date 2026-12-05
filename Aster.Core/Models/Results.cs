using System;
using System.Collections.Generic;
using System.Linq;

namespace Aster.Core.Models;

public sealed class SimpleResult : IResult
{
    private static readonly IEnumerable<string> EmptyEnumerable = Enumerable.Empty<string>();
    private static readonly SimpleResult OkResult = new(true, null);
    private static readonly SimpleResult ErrorEmptyResult = new(false, null);

    public bool IsOk => _errors is null;
    public IEnumerable<string> Errors => _errors ?? EmptyEnumerable;
    private readonly IEnumerable<string>? _errors;

    private SimpleResult(bool isOk, string? errorMessage)
    {
        if (!isOk)
            _errors = errorMessage is null ? EmptyEnumerable : GetEnumerable(errorMessage);
    }

    private static IEnumerable<string> GetEnumerable(string errorMessage)
    {
        yield return errorMessage;
    }

    public static SimpleResult Ok() => OkResult;

    public static SimpleResult Error() => ErrorEmptyResult;

    public static SimpleResult Error(string errorMessage) => new(false, errorMessage);
}

public sealed class ValueResult<T> : IResult
{
    private static readonly ValueResult<T> ErrorEmptyResult = new(SimpleResult.Error(), default);

    private readonly IResult _internalResult;

    public bool IsOk => _internalResult.IsOk;
    public IEnumerable<string> Errors => _internalResult.Errors;

    public T Value => IsOk ? _value! : throw new InvalidOperationException("Result is not ok.");
    private readonly T? _value = default;

    private ValueResult(IResult result, T? value)
    {
        _internalResult = result;
        _value = value;
    }

    public static ValueResult<T> Ok(T value) => new(SimpleResult.Ok(), value);

    public static ValueResult<T> Error() => ErrorEmptyResult;

    public static ValueResult<T> Error(IResult result) =>
        !result.IsOk
            ? new ValueResult<T>(result, default)
            : throw new InvalidOperationException("Cannot use successful results.");

    public static ValueResult<T> Error(string errorMessage) =>
        new(SimpleResult.Error(errorMessage), default);
}

public sealed class Result : IResult
{
    private static readonly IEnumerable<string> EmptyEnumerable = Enumerable.Empty<string>();

    public bool IsOk => _errors is null || _errors.Count == 0;
    public IEnumerable<string> Errors => _errors ?? EmptyEnumerable;
    private List<string>? _errors;

    private Result(string? errorMessage, List<string>? errors)
    {
        if (errorMessage is not null)
            _errors = new List<string> { errorMessage };

        if (errors is not null)
            _errors = errors;
    }

    public static Result Ok() => new(null, null);

    public static Result Error(string errorMessage) => new(errorMessage, null);

    public static Result Error(IEnumerable<string> errors) => new(null, errors.ToList());

    public static Result Error(IResult result) => Error(result.Errors);

    public void AddError(string errorMessage)
    {
        _errors ??= new List<string>();
        _errors.Add(errorMessage);
    }

    public Result MergeResult(IResult result)
    {
        using IEnumerator<string> enumerator = result.Errors.GetEnumerator();
        if (!enumerator.MoveNext())
            return this;

        _errors ??= new List<string>();

        do _errors.Add(enumerator.Current);
        while (enumerator.MoveNext());

        return this;
    }
}
