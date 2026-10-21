using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

if (args.Length is < 2 or > 3) throw new ArgumentException("Expected source directory, NEW output file and optional comma-separated window types");
if (File.Exists(args[1])) throw new IOException("Preserve earlier evidence");
var names = args.Length == 3 ? args[2].Split(',') : new[] { "GenericMessageWindow", "GenericMessageWithPortraitWindow", "MoneyRecievedWindow" };
var inputs = new List<object>();
var scannedInputs = new List<object>();
var methods = new List<object>();
var otherMentions = new List<object>();
var errors = new List<object>();
int calls = 0;
string Hash(byte[] b) => Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
foreach (var file in Directory.GetFiles(args[0], "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
{
    if (Path.GetFileName(file) == "GoGConnector.cs") continue;
    var bytes = File.ReadAllBytes(file);
    var relative = Path.GetRelativePath(args[0], file);
    scannedInputs.Add(new { path = relative, sha256 = Hash(bytes) });
    var tree = CSharpSyntaxTree.ParseText(System.Text.Encoding.UTF8.GetString(bytes));
    var root = tree.GetRoot();
    var mentions = root.DescendantNodes().OfType<GenericNameSyntax>()
        .Where(n => n.Identifier.ValueText == "BaseWindowSingleton" &&
            n.TypeArgumentList.Arguments.Any(t => names.Contains(t.ToString()))).ToArray();
    if (mentions.Length == 0) continue;
    inputs.Add(new { file = relative, sha256 = Hash(bytes) });
    foreach (var error in tree.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error))
        errors.Add(new { file = Path.GetFileName(file), diagnostic = error.Id });
    var selected = new Dictionary<BaseMethodDeclarationSyntax, List<InvocationExpressionSyntax>>();
    foreach (var mention in mentions)
    {
        var invocation = mention.Ancestors().OfType<InvocationExpressionSyntax>().FirstOrDefault();
        var method = mention.Ancestors().OfType<BaseMethodDeclarationSyntax>().FirstOrDefault();
        bool directShow = invocation?.Expression is MemberAccessExpressionSyntax access &&
            access.Name.Identifier.ValueText.StartsWith("Show", StringComparison.Ordinal) &&
            access.Expression.ToString().StartsWith(mention.ToString() + ".Instance", StringComparison.Ordinal);
        if (!directShow || method is null)
        {
            otherMentions.Add(new { file = Path.GetFileName(file), line = tree.GetLineSpan(mention.Span).StartLinePosition.Line + 1,
                text = mention.Parent?.ToString(), kind = mention.Parent?.Kind().ToString() });
            continue;
        }
        if (!selected.TryGetValue(method, out var list)) selected[method] = list = new();
        if (!list.Contains(invocation!)) { list.Add(invocation!); calls++; }
    }
    foreach (var pair in selected.OrderBy(p => p.Key.SpanStart))
    {
        var method = pair.Key;
        methods.Add(new { uid = Path.GetFileName(file) + ":" + method.SpanStart,
            file = Path.GetFileName(file), method = method is MethodDeclarationSyntax m ? m.Identifier.ValueText : ".ctor",
            firstLine = tree.GetLineSpan(method.Span).StartLinePosition.Line + 1,
            lastLine = tree.GetLineSpan(method.Span).EndLinePosition.Line + 1,
            source = method.ToString(),
            calls = pair.Value.Select(c => new { line = tree.GetLineSpan(c.Span).StartLinePosition.Line + 1,
                receiver = c.Expression.ToString(), arguments = c.ArgumentList.Arguments.Select(a => new {
                    name = a.NameColon?.Name.ToString(), expression = a.Expression is AnonymousFunctionExpressionSyntax ? "<callback; see complete method>" : a.Expression.ToString() }) }) });
    }
}
var result = new { kind = "syntactic-message-caller-discovery-not-dataflow-acceptance", scannedInputs, inputs, calls, methods, otherMentions, errors,
    limitations = "Complete methods are preserved for manual dataflow review. Unclassified mentions require inspection. This is not a C# semantic model or runtime execution; arbitrary reflection is not proven absent." };
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1]))!);
File.WriteAllText(args[1], JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine(JsonSerializer.Serialize(new { files = inputs.Count, methods = methods.Count, calls, otherMentions = otherMentions.Count, errors = errors.Count }));
if (errors.Count > 0) Environment.ExitCode = 2;
