using System.Text.Json;

namespace Ras.Application.Common.Validation;

/// <summary>
/// Turns a FluentValidation property path into the camelCase key clients see, matching their JSON field names.
/// </summary>
internal static class ValidationKeys
{
    // "Address.Street" -> "address.street", "Items[0].Name" -> "items[0].name".
    public static string ToCamelCase(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
