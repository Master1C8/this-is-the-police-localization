using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

if (args.Length != 2) throw new ArgumentException("Expected source directory and new output path");
var directory = Path.GetFullPath(args[0]);
var output = Path.GetFullPath(args[1]);
if (File.Exists(output)) throw new IOException("Keep previous evidence immutable");
string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
var inputs = new List<object>();
var calls = new List<object>();
var withheldFiles = new List<string>();
foreach (var file in Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal)) {
    var relative = Path.GetRelativePath(directory, file);
    if (Path.GetFileName(file) is "GoGConnector.cs" or "AssetServerConnector.cs") {
        withheldFiles.Add(relative);
        continue;
    }
    var bytes = File.ReadAllBytes(file);
    var hash = Hash(bytes);
    inputs.Add(new { path = relative, sha256 = hash });
    var tree = CSharpSyntaxTree.ParseText(Encoding.UTF8.GetString(bytes));
    if (tree.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error))
        throw new InvalidDataException("Source parse error: " + relative);
    foreach (var call in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()) {
        if (call.Expression.ToString() != "TextDatabase.GetLocalizedText") continue;
        if (call.ArgumentList.Arguments.Count != 1) throw new InvalidDataException("Unexpected key-call arity");
        var expression = call.ArgumentList.Arguments[0].Expression;
        var member = call.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault();
        string owner = member switch {
            MethodDeclarationSyntax m => m.Identifier.ValueText,
            PropertyDeclarationSyntax p => p.Identifier.ValueText,
            FieldDeclarationSyntax f => f.Declaration.Variables.First().Identifier.ValueText,
            _ => member?.Kind().ToString() ?? "unknown"
        };
        var literal = expression as LiteralExpressionSyntax;
        string? staticKey = literal?.IsKind(SyntaxKind.StringLiteralExpression) == true ? literal.Token.ValueText : null;
        calls.Add(new {
            uid = relative + ":" + call.SpanStart,
            file = relative,
            line = tree.GetLineSpan(call.Span).StartLinePosition.Line + 1,
            member = owner,
            argument = expression.ToString(),
            staticKey,
            sourceSha256 = hash
        });
    }
}
File.WriteAllText(output, JsonSerializer.Serialize(new {
    kind = "all-explicit-canonical-TextDatabase-key-call-sites-not-dataflow-proof",
    parser = "SDK Roslyn",
    inputs,
    withheldFiles,
    limitation = "Exact canonical receiver only; aliases and reflection are not resolved. No translated game resource decoded.",
    calls
}, new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine(JsonSerializer.Serialize(new { files = inputs.Count, calls = calls.Count }));
