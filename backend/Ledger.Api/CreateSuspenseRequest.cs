using System.Text.Json;
using System.Text.RegularExpressions;
using Ledger.Api.Data;

namespace Ledger.Api;

/// <summary>The fields that could be read, and an error code if the request is invalid.</summary>
public sealed record CreateSuspenseInput(string? Reference, long? AmountMinor, string? Error);

/// <summary>
/// Reads the creation body by hand, because model binding cannot tell the contract's three 400 codes apart.
/// </summary>
public static partial class CreateSuspenseRequest
{
    public const int MaxBodyBytes = 16 * 1024;

    public static async Task<CreateSuspenseInput> ReadAsync(HttpRequest request)
    {
        if (!request.HasJsonContentType())
            return Invalid(ErrorCodes.InvalidRequest);

        try
        {
            using var body = await JsonDocument.ParseAsync(request.Body, cancellationToken: request.HttpContext.RequestAborted);
            if (body.RootElement.ValueKind != JsonValueKind.Object)
                return Invalid(ErrorCodes.InvalidRequest);

            var hasReference = body.RootElement.TryGetProperty("reference", out var reference);
            var hasAmount = body.RootElement.TryGetProperty("amountMinor", out var amount);

            var text = hasReference ? ReadString(reference) : null;
            if (text is null || !IsValidReference(text))
                return Invalid(ErrorCodes.InvalidReference, text);

            // TryGetInt64 also refuses fractions, exponents and values beyond 64 bits.
            if (!hasAmount || amount.ValueKind != JsonValueKind.Number || !amount.TryGetInt64(out var amountMinor) || amountMinor <= 0)
                return Invalid(ErrorCodes.InvalidAmount, text);

            return new CreateSuspenseInput(text, amountMinor, null);
        }
        // InvalidOperationException: a property name with broken Unicode. BadHttpRequestException: body too large.
        catch (Exception e) when (e is JsonException or InvalidOperationException or BadHttpRequestException)
        {
            return Invalid(ErrorCodes.InvalidRequest);
        }
    }

    public static bool IsValidReference(string reference) =>
        reference.Length <= SuspenseTransaction.MaxReferenceLength && reference is not ("." or "..") && ReferencePattern().IsMatch(reference);

    private static string? ReadString(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.String)
            return null;
        try
        {
            return element.GetString();
        }
        catch (InvalidOperationException) // broken Unicode, such as a lone surrogate
        {
            return null;
        }
    }

    private static CreateSuspenseInput Invalid(string code, string? reference = null) => new(reference, null, code);

    // \z rather than $, which would also accept a trailing line break.
    [GeneratedRegex(@"\A[A-Za-z0-9._~-]+\z")]
    private static partial Regex ReferencePattern();
}
