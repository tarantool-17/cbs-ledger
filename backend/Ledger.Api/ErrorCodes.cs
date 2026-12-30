namespace Ledger.Api;

/// <summary>Error codes, titles and statuses from contracts/openapi.yaml.</summary>
public static class ErrorCodes
{
    public const string InvalidRequest = "invalid_request";
    public const string InvalidReference = "invalid_reference";
    public const string InvalidAmount = "invalid_amount";
    public const string UnknownReference = "unknown_reference";
    public const string ReferenceConflict = "reference_conflict";
    public const string InsufficientFunds = "insufficient_funds";
    public const string AlreadyCommitted = "already_committed";
    public const string AlreadyUnwound = "already_unwound";
    public const string LedgerUnavailable = "ledger_unavailable";
    public const string InternalError = "internal_error";

    public static IResult ToProblem(string code)
    {
        var (status, title) = Describe(code);
        return Results.Json(new { title, status, code }, contentType: "application/problem+json", statusCode: status);
    }

    public static (int Status, string Title) Describe(string code) =>
        code switch
        {
            InvalidRequest => (400, "The request body must be a JSON object."),
            InvalidReference => (400, "The reference is invalid."),
            InvalidAmount => (400, "The amount must be a positive whole number of cents."),
            UnknownReference => (404, "No suspense exists with this reference."),
            ReferenceConflict => (409, "The reference is already used with a different amount."),
            InsufficientFunds => (409, "The amount exceeds the available balance."),
            AlreadyCommitted => (409, "The suspense has already been committed."),
            AlreadyUnwound => (409, "The suspense has already been unwound."),
            LedgerUnavailable => (503, "The ledger is temporarily unavailable. Try again."),
            _ => (500, "An unexpected error occurred."),
        };
}
