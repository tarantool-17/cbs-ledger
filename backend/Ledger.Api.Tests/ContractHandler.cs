using System.Text.RegularExpressions;
using NJsonSchema;
using NSwag;

namespace Ledger.Api.Tests;

/// <summary>Fails the test when a response does not match contracts/openapi.yaml.</summary>
public sealed class ContractHandler(HttpMessageHandler inner) : DelegatingHandler(inner)
{
    private static readonly Lazy<Task<OpenApiDocument>> Contract = new(() => OpenApiYamlDocument.FromFileAsync(FindContract()));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var response = await base.SendAsync(request, ct);
        await response.Content.LoadIntoBufferAsync(ct);
        await VerifyAsync(request.Method.Method, request.RequestUri!.AbsolutePath, (int)response.StatusCode,
            response.Content.Headers.ContentType?.MediaType, await response.Content.ReadAsStringAsync(ct));
        return response;
    }

    public static async Task VerifyAsync(string method, string path, int status, string? mediaType, string body)
    {
        var contract = await Contract.Value;
        var operation = contract.Operations.SingleOrDefault(o =>
            o.Method.Equals(method, StringComparison.OrdinalIgnoreCase) &&
            Regex.IsMatch(path, "^" + Regex.Replace(o.Path, @"\{\w+\}", "[^/]+") + "$"));
        if (operation is null)
            return; // outside the contract, such as /health

        var call = $"{method} {path} -> {status}";
        Assert.True(operation.Operation.ActualResponses.TryGetValue(status.ToString(), out var expected), $"{call}: status is not in the contract");
        Assert.True(expected.Content.TryGetValue(mediaType ?? "", out var content), $"{call}: content type '{mediaType}' is not in the contract");
        var errors = content.Schema!.Validate(body, SchemaType.OpenApi3);
        Assert.True(errors.Count == 0, $"{call}: {string.Join("; ", errors)} in {body}");
    }

    private static string FindContract()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var file = Path.Combine(dir.FullName, "contracts", "openapi.yaml");
            if (File.Exists(file))
                return file;
        }
        throw new FileNotFoundException("contracts/openapi.yaml was not found above the test directory.");
    }
}
