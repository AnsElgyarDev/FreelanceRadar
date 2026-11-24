namespace FreelanceRadar.Helpers;

// Collects field-level validation errors and turns them into the standard
// 400 "validation problem" response ({ "errors": { "field": ["message"] } }),
// the same shape the template's /auth/register already returns.
public class FieldErrors
{
    private readonly Dictionary<string, List<string>> _errors = new();

    public bool HasErrors => _errors.Count > 0;

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var list))
        {
            list = new List<string>();
            _errors[field] = list;
        }
        list.Add(message);
    }

    public IResult ToResult() =>
        Results.ValidationProblem(_errors.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray()));

    public static IResult Single(string field, string message)
    {
        var e = new FieldErrors();
        e.Add(field, message);
        return e.ToResult();
    }

    // Trimmed text. Empty/whitespace counts as "not provided" (null).
    public string? Text(string field, string? value, bool required, int maxLength)
    {
        var v = value?.Trim();
        if (string.IsNullOrEmpty(v))
        {
            if (required) Add(field, $"{field} is required.");
            return null;
        }
        if (v.Length > maxLength) Add(field, $"{field} must be at most {maxLength} characters.");
        return v;
    }

    public string? Url(string field, string? value)
    {
        var v = Text(field, value, false, 500);
        if (v is not null &&
            !(Uri.TryCreate(v, UriKind.Absolute, out var uri) &&
              (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
        {
            Add(field, $"{field} must be a valid http or https URL.");
        }
        return v;
    }

    // Exact, case-sensitive enum names only ("Senior", not "senior" and not "2").
    public T? EnumValue<T>(string field, string? value) where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var names = Enum.GetNames<T>();
        if (!names.Contains(value))
        {
            Add(field, $"{field} must be one of: {string.Join(", ", names)}.");
            return null;
        }
        return Enum.Parse<T>(value);
    }

    public void Years(string field, decimal? value)
    {
        if (!value.HasValue) return;

        if (value.Value is < 0m or > 60m)
        {
            Add(field, $"{field} must be between 0 and 60.");
            return;
        }

        var normalized = decimal.Truncate(value.Value * 10m) / 10m;

        if (normalized != value.Value)
        {
            Add(field, $"{field} can have at most 1 decimal place.");
        }
    }

    // Matches decimal(18,2): not negative, at most 2 decimals, at most 16 integer digits.
    public void Money(string field, decimal? value)
    {
        if (value is null) return;
        if (value < 0) Add(field, $"{field} must not be negative.");
        else if (decimal.Round(value.Value, 2) != value) Add(field, $"{field} allows at most 2 decimal places.");
        else if (value >= 10_000_000_000_000_000m) Add(field, $"{field} is too large.");
    }
}
