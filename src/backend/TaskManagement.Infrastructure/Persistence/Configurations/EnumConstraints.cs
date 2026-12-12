namespace TaskManagement.Infrastructure.Persistence.Configurations;

/// <summary>Builds CHECK-constraint SQL from the enum itself so the database can never drift from the code.</summary>
internal static class EnumConstraints
{
    /// <summary>Example: <c>[Status] IN (1,2,3,4)</c>.</summary>
    public static string InSet<TEnum>(string column) where TEnum : struct, Enum
    {
        var values = Enum.GetValues<TEnum>().Select(v => Convert.ToByte(v).ToString(System.Globalization.CultureInfo.InvariantCulture));
        return $"[{column}] IN ({string.Join(",", values)})";
    }
}
