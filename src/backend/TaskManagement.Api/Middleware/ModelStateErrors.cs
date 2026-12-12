using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace TaskManagement.Api.Middleware;

/// <summary>Converts MVC model-state failures to the contract's <c>errors</c> map (camelCase field → messages).</summary>
internal static class ModelStateErrors
{
    private const string GenericMessage = "The value is invalid.";

    private const string BodyKey = "request";

    public static Dictionary<string, string[]> ToFieldErrors(ModelStateDictionary modelState)
    {
        var errors = modelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .GroupBy(entry => FieldName(entry.Key), StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.SelectMany(e => e.Value!.Errors.Select(error => Message(e.Key, error))).Distinct().ToArray(),
                StringComparer.Ordinal);

        // A failed JSON conversion also makes MVC report the body parameter as "required";
        // that is noise once a concrete field error explains the failure.
        if (errors.Count > 1)
        {
            errors.Remove(BodyKey);
        }
        else if (errors.TryGetValue(BodyKey, out var body) && body.Length > 1)
        {
            errors[BodyKey] = body.Where(m => !m.EndsWith(" field is required.", StringComparison.Ordinal)).ToArray();
        }

        return errors;
    }

    // JSON binding failures (keys are JSON paths such as "$.status") carry type names, line numbers and
    // parser internals in their messages; never echo them.
    private static string Message(string key, ModelError error)
    {
        if (key.StartsWith('$'))
        {
            return key == "$" ? "The request body is not valid JSON." : GenericMessage;
        }

        return error.Exception is null && !string.IsNullOrWhiteSpace(error.ErrorMessage) ? error.ErrorMessage : GenericMessage;
    }

    private static string FieldName(string key)
    {
        var path = key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;
        if (path.Length == 0 || path == "$")
        {
            return "request";
        }

        return string.Join('.', path.Split('.').Select(segment => char.ToLowerInvariant(segment[0]) + segment[1..]));
    }
}
