namespace OrderTracking.Application.Common;

public static class ValidationErrors
{
    public static IReadOnlyDictionary<string, string[]> ForTitle(string message)
    {
        return new Dictionary<string, string[]>
        {
            ["title"] = [message]
        };
    }

    public static IReadOnlyDictionary<string, string[]> ForPriority(string message)
    {
        return new Dictionary<string, string[]>
        {
            ["priority"] = [message]
        };
    }
}
