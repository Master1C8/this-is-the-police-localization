using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

if(args.Length!=2)throw new ArgumentException("Expected decompiled-source directory and NEW output file");
var input=Path.GetFullPath(args[0]);var output=Path.GetFullPath(args[1]);
if(File.Exists(output))throw new IOException("Inventory exists; preserve it and choose a new review version");
var records=new List<object>();var inputs=new List<object>();var errors=new List<object>();
var excluded=new List<string>();int withheld=0;
string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
foreach(var file in Directory.GetFiles(input,"*.cs",SearchOption.AllDirectories).Order(StringComparer.Ordinal)) {
    var relative=Path.GetRelativePath(input,file);
    // Platform authentication is not a semantic source. Never extract its embedded credentials.
    if(Path.GetFileName(file)=="GoGConnector.cs"){excluded.Add(relative);continue;}
    var bytes=File.ReadAllBytes(file);var hash=Hash(bytes);inputs.Add(new {path=relative,sha256=hash});
    var tree=CSharpSyntaxTree.ParseText(Encoding.UTF8.GetString(bytes));var root=tree.GetRoot();
    foreach(var error in tree.GetDiagnostics().Where(x=>x.Severity==DiagnosticSeverity.Error))
        errors.Add(new {file=relative,line=error.Location.GetLineSpan().StartLinePosition.Line+1,id=error.Id});
    foreach(var node in root.DescendantNodes().Where(n=>n is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.StringLiteralExpression) || n is InterpolatedStringExpressionSyntax)) {
        // Nested literals inside interpolation holes are separate occurrences with their own spans.
        string value=node is LiteralExpressionSyntax literal ? literal.Token.ValueText :
            string.Concat(((InterpolatedStringExpressionSyntax)node).Contents.Select(c=>c is InterpolatedStringTextSyntax t ? t.TextToken.ValueText : "{runtime-value}"));
        if(!value.Any(c=>c is >= 'A' and <= 'Z' or >= 'a' and <= 'z'))continue;
        if(value.Any(c=>c is >= '\u0400' and <= '\u04ff')){withheld++;continue;}
        var ancestors=node.Ancestors().ToArray();
        var invocation=ancestors.OfType<InvocationExpressionSyntax>().FirstOrDefault();
        var assignment=ancestors.OfType<AssignmentExpressionSyntax>().FirstOrDefault();
        var method=ancestors.OfType<BaseMethodDeclarationSyntax>().FirstOrDefault();
        var owner=ancestors.OfType<TypeDeclarationSyntax>().FirstOrDefault();
        string call=invocation?.Expression.ToString()??"";
        string bucket=ancestors.Any(a=>a is AttributeSyntax) ? "metadata" :
            call is "TextDatabase.GetLocalizedText" ? "main-table-key-expression" :
            call.StartsWith("Debug.Log",StringComparison.Ordinal) ? "diagnostic-log" :
            ancestors.Any(a=>a is ThrowStatementSyntax or ThrowExpressionSyntax) ? "diagnostic-exception" :
            "needs-source-review";
        records.Add(new {uid=relative+":"+node.SpanStart,file=relative,line=tree.GetLineSpan(node.Span).StartLinePosition.Line+1,
            owner=owner?.Identifier.ValueText,method=method is MethodDeclarationSyntax m ? m.Identifier.ValueText : method is ConstructorDeclarationSyntax ctor ? ctor.Identifier.ValueText : null,
            kind=node is InterpolatedStringExpressionSyntax ? "interpolated" : "literal",value,
            invocation=call,assignment=assignment?.Left.ToString(),bucket,sourceSha256=hash});
    }
}
var document=new {schemaVersion=1,status="syntactic-discovery-not-semantic-acceptance",parser="SDK-bundled Roslyn CSharpSyntaxTree",
    sourceLanguage="en",inputs,excludedCredentialIntegrationFiles=excluded,withheldNonSourceLanguageLiterals=withheld,parseErrors=errors,
    limits="Syntactic context is evidence only. Every needs-source-review occurrence still requires classification. Return/getter callers, interpolated expressions and diagnostic-to-UI paths are not proven by buckets. No translated game resources read.",records};
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
File.WriteAllText(output,JsonSerializer.Serialize(document,new JsonSerializerOptions{WriteIndented=true})+"\n");
Console.WriteLine(JsonSerializer.Serialize(new {files=inputs.Count,literals=records.Count,parseErrors=errors.Count,withheldNonSourceLanguageLiterals=withheld,excludedFiles=excluded.Count}));
if(errors.Count!=0)Environment.ExitCode=2;
