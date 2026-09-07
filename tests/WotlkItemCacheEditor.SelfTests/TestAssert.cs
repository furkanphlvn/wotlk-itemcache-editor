namespace WotlkItemCacheEditor.SelfTests;

internal static class TestAssert
{
    public static void True(bool condition, string? message = null)
    {
        if (!condition)
        {
            throw new TestFailureException(message ?? "Expected true, but found false.");
        }
    }

    public static void Equal<T>(T expected, T actual, string? message = null)
        where T : notnull
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new TestFailureException(message ?? $"Expected <{expected}> but found <{actual}>.");
        }
    }

    public static TException Throws<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            return exception;
        }
        catch (Exception exception)
        {
            throw new TestFailureException(
                $"Expected {typeof(TException).Name}, but {exception.GetType().Name} was thrown.");
        }

        throw new TestFailureException($"Expected {typeof(TException).Name}, but no exception was thrown.");
    }
}

internal sealed class TestFailureException(string message) : Exception(message);

internal sealed class TestSkippedException(string message) : Exception(message);

