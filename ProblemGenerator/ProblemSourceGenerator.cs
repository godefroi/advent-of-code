using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AdventOfCode;

[Generator]
public class ProblemSourceGenerator : IIncrementalGenerator
{
	private static readonly DiagnosticDescriptor _cannotFindSymbol = new("AC0001", "Cannot find symbol", "Cannot locate symbol for token", "ProblemGenerator", DiagnosticSeverity.Error, true);
	private static readonly DiagnosticDescriptor _duplicateExecuteMethod = new("AC0002", "Duplicate Execute method", "Execute method duplicated for year {0} day {1}", "ProblemGenerator", DiagnosticSeverity.Error, true);
	private static readonly DiagnosticDescriptor _wrongParameterCount = new("AC0003", "Wrong parameter count", "Execute method has the wrong parameter count (should be 1)", "ProblemGenerator", DiagnosticSeverity.Error, true);
	private static readonly DiagnosticDescriptor _mustBeStatic = new("AC0004", "Must be static", "Execute method must be static", "ProblemGenerator", DiagnosticSeverity.Error, true);
	private static readonly DiagnosticDescriptor _mustBePublic = new("AC0005", "Must be public", "Execute method must be public", "ProblemGenerator", DiagnosticSeverity.Error, true);
	private static readonly DiagnosticDescriptor _mustBeInPublicClass = new("AC0006", "Must be public class", "Execute method must be contained in a public class", "ProblemGenerator", DiagnosticSeverity.Error, true);
	private static readonly DiagnosticDescriptor _wrongParameterType = new("AC0007", "Wrong parameter type", "Execute method has an unsupported parameter type", "ProblemGenerator", DiagnosticSeverity.Error, true);
	private static readonly DiagnosticDescriptor _wrongNamespaceFormat = new("AC0008", "Wrong namespace format", "Unable to determine year/day from namespace: use YearNNNN.DayNN", "ProblemGenerator", DiagnosticSeverity.Error, true);
	private static readonly DiagnosticDescriptor _wrongReturnType = new("AC0009", "Wrong return type", "Execute method has an incorrect return type", "ProblemGenerator", DiagnosticSeverity.Error, true);
	private static readonly DiagnosticDescriptor _cannotBeGeneric = new("AC0010", "Cannot be generic", "Execute method cannot be generic", "ProblemGenerator", DiagnosticSeverity.Error, true);
	private static readonly DiagnosticDescriptor _noRootNamespace = new("AC0011", "No root namespace", "No root namespace could be determined", "ProblemGenerator", DiagnosticSeverity.Error, true);

	private enum InputType
	{
		Invalid,
		SingleString,
		StringArray,
		CharArray,
	}

	private record struct ExecuteModel(string ContainingType, InputType InputType, string ReturnType, int Year, int Day, string Path);
	private record struct ItemData(string Path, TextSpan NodeSpan, LinePositionSpan LineSpan, DiagnosticDescriptor? ErrorDesc, EquatableArray<string>? ErrorParams, ExecuteModel? ExecuteModel);

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		// Locations in the model have a cost. Any edit that shifts lines above an Execute, even whitespace, changes the item's
		// spans, so the output step reruns. For ten files that doesn't matter. Larger generators split into two pipelines from
		// the same provider: one carries locations and only reports diagnostics, the other carries only the facts the generated
		// code needs. Treat that as an option, not a to-do.

		var executeMethodProvider = context.SyntaxProvider.CreateSyntaxProvider(IsExecuteMethod, TransformExecuteMethod).Collect();
		var rootNsProvider = context.AnalyzerConfigOptionsProvider.Select((p, ct) => p.GlobalOptions.TryGetValue("build_property.RootNamespace", out var ns) ? ns : null);

		context.RegisterSourceOutput(executeMethodProvider.Combine(rootNsProvider), WriteOutput);

		// TODO: add a separate pipeline to produce a diagnostic if a Problems class already exists.
	}

	private bool IsProblemsClass(SyntaxNode syntaxNode, CancellationToken cancellationToken = default) =>
		syntaxNode is ClassDeclarationSyntax classDeclaration
		&& classDeclaration.Identifier.ValueText.Equals("Problems");

	private bool IsExecuteMethod(SyntaxNode syntaxNode, CancellationToken cancellationToken = default)
	{
		// we're only interested in method declarations
		if (syntaxNode is not MethodDeclarationSyntax methodDeclaration) {
			return false;
		}

		// we're only interested in method declarations that are in classes
		if (methodDeclaration.Parent == null || methodDeclaration.Parent is not ClassDeclarationSyntax classDeclaration) {
			return false;
		}

		// we're only interested in methods called Execute
		if (!methodDeclaration.Identifier.ValueText.Equals("Execute", StringComparison.Ordinal)) {
			return false;
		}

		// we're only interested in methods in classes called "Problem"
		if (!classDeclaration.Identifier.ValueText.Equals("Problem")) {
			return false;
		}

		return true;
	}

	private ItemData TransformExecuteMethod(GeneratorSyntaxContext context, CancellationToken cancellationToken)
	{
		var node = (MethodDeclarationSyntax)context.Node;
		var symbol = context.SemanticModel.GetDeclaredSymbol(node, cancellationToken);
		var location = node.Identifier.GetLocation();

		// grab the symbol
		if (symbol == null) {
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _cannotFindSymbol, null, null);
		}

		// must be static
		if (!symbol.IsStatic) {
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _mustBeStatic, null, null);
		}

		// method must be public
		if (symbol.DeclaredAccessibility != Accessibility.Public) {
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _mustBePublic, null, null);
		}

		// method cannot be generic
		if (symbol.IsGenericMethod) {
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _cannotBeGeneric, null, null);
		}

		// class must be public
		if (symbol.ContainingType.DeclaredAccessibility != Accessibility.Public) {
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _mustBeInPublicClass, null, null);
		}

		// check the parameter count
		if (symbol.Parameters.Length != 1) {
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _wrongParameterCount, null, null);
		}

		// check the refkind of the input parameter
		if (symbol.Parameters[0].RefKind != RefKind.None) {
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _wrongParameterType, null, null);
		}

		// check the input type
		var input = symbol.Parameters[0].Type switch {
			{ SpecialType: SpecialType.System_String } => InputType.SingleString,
			IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_String } => InputType.StringArray,
			IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_Char } => InputType.CharArray,
			_ => InputType.Invalid,
		};

		if (input == InputType.Invalid) {
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _wrongParameterType, null, null);
		}

		// can't return void or a ref-like return (i.e. ref struct)
		if (symbol.ReturnsVoid || symbol.ReturnType.IsRefLikeType || symbol.ReturnsByRef || symbol.ReturnsByRefReadonly) {
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _wrongReturnType, null, null);
		}

		var taskType       = context.SemanticModel.Compilation.GetTypeByMetadataName("System.Threading.Tasks.Task");
		var taskTType      = context.SemanticModel.Compilation.GetTypeByMetadataName("System.Threading.Tasks.Task`1");
		var valueTaskType  = context.SemanticModel.Compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask");
		var valueTaskTType = context.SemanticModel.Compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask`1");

		// can't return Task (or we'd need to handle it specially in Main())
		if (SymbolEqualityComparer.Default.Equals(symbol.ReturnType, taskType)) {
			// It is a System.Threading.Tasks.Task
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _wrongReturnType, null, null);
		} else if (SymbolEqualityComparer.Default.Equals(symbol.ReturnType, valueTaskType)) {
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _wrongReturnType, null, null);
		} else if (symbol.ReturnType is INamedTypeSymbol namedType && namedType.IsGenericType) {
			if (SymbolEqualityComparer.Default.Equals(namedType.ConstructedFrom, taskTType)) {
				// It is a System.Threading.Tasks.Task<T>
				return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _wrongReturnType, null, null);
			} else if (SymbolEqualityComparer.Default.Equals(namedType.ConstructedFrom, valueTaskTType)) {
				return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _wrongReturnType, null, null);
			}
		}

		// $"name: {symbol.Name} type: {symbol.GetType().FullName}"
		// the problem class will be AdventOfCode.YearNNNN.DayNN.Problem
		// so the day comes from symbol.ContainingNamespace.Name
		// the year comes from symbol.ContainingNamespace.ContainingNamespace.Name
		var dayNs = symbol.ContainingNamespace.Name;
		var yearNs = symbol.ContainingNamespace.ContainingNamespace.Name;

		if (!dayNs.StartsWith("Day", StringComparison.OrdinalIgnoreCase) || !int.TryParse(dayNs.Substring(3), NumberStyles.Integer, CultureInfo.InvariantCulture, out var day)) {
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _wrongNamespaceFormat, null, null);
		}

		if (!yearNs.StartsWith("Year", StringComparison.OrdinalIgnoreCase) || !int.TryParse(yearNs.Substring(4), NumberStyles.Integer, CultureInfo.InvariantCulture, out var year)) {
			return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, _wrongNamespaceFormat, null, null);
		}

		var model = new ExecuteModel(
			ContainingType: symbol.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
			InputType: input,
			ReturnType: "... maybe we don't need this",
			Year: year,
			Day: day,
			Path: Path.GetDirectoryName(location.SourceTree!.FilePath)
		);

		return new(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span, null, null, model);
	}

	private void WriteOutput(SourceProductionContext context, (ImmutableArray<ItemData> Items, string? RootNamespace) value)
	{
		var (items, rootNs) = value;

		using var sw = new StringWriter();

		// TODO: report a diagnostic if rootNs is null or empty (there'll be a big pile of compiler errors here if it is)
		if (string.IsNullOrWhiteSpace(rootNs)) {
			context.ReportDiagnostic(Diagnostic.Create(_noRootNamespace, Location.None));
		}

		sw.WriteLine("// <auto-generated/>");
		sw.WriteLine();
		sw.WriteLine("#nullable enable");
		sw.WriteLine();
		sw.WriteLine($"namespace {rootNs};");
		sw.WriteLine();
		sw.WriteLine("public static class Problems");
		sw.WriteLine("{");
		sw.WriteLine("\tpublic static global::System.Collections.Generic.IReadOnlyDictionary<int, global::AdventOfCode.ProblemMetadata> All { get; } = new global::System.Collections.Generic.Dictionary<int, global::AdventOfCode.ProblemMetadata> {");

		var duplicates = items
			.Where(i => i.ExecuteModel != null)
			.GroupBy(i => (i.ExecuteModel?.Year, i.ExecuteModel?.Day))
			.Where(g => g.Count() > 1);

		foreach (var group in duplicates) {
			var locations = group.Select(item => Location.Create(item.Path, item.NodeSpan, item.LineSpan)).ToList();
			context.ReportDiagnostic(Diagnostic.Create(_duplicateExecuteMethod, locations.First(), locations.Skip(1), group.Key.Year, group.Key.Day));
		}

		foreach (var item in items.OrderBy(i => i.ExecuteModel?.Year).ThenBy(i => i.ExecuteModel?.Day)) {
			// if the item produced an error, turn it into a diagnostic and report it
			if (item.ErrorDesc != null) {
				context.ReportDiagnostic(Diagnostic.Create(item.ErrorDesc, Location.Create(item.Path, item.NodeSpan, item.LineSpan), item.ErrorParams != null ? item.ErrorParams.Value.Cast<object>().ToArray() : null));
			}

			// if the item produced something that can be output, then do that
			if (item.ExecuteModel != null) {
				var m = item.ExecuteModel.Value;

				var main = m.InputType switch {
					InputType.SingleString => $"static input => {m.ContainingType}.Execute(input.String)",
					InputType.StringArray => $"static input => {m.ContainingType}.Execute(input.Strings)",
					InputType.CharArray => $"static input => {m.ContainingType}.Execute(input.Chars)",
					_ => throw new Exception("Unreachable input type"),
				};

				//sw.WriteLine($"\t\t\t// {m}");
				sw.WriteLine($"\t\t{{");
				sw.WriteLine($"\t\t\t{m.Day.ToString(CultureInfo.InvariantCulture)}, new global::AdventOfCode.ProblemMetadata {{");
				sw.WriteLine($"\t\t\t\tYear    = {m.Year.ToString(CultureInfo.InvariantCulture)},");
				sw.WriteLine($"\t\t\t\tDay     = {m.Day.ToString(CultureInfo.InvariantCulture)},");
				sw.WriteLine($"\t\t\t\tMain    = {main},");
				sw.WriteLine($"\t\t\t\tPath    = {SymbolDisplay.FormatLiteral(m.Path, true)},");
				sw.WriteLine($"\t\t\t\tProblem = typeof({m.ContainingType})");
				sw.WriteLine($"\t\t\t}}");
				sw.WriteLine($"\t\t}},");
			}
		}

		sw.WriteLine("\t};");
		sw.WriteLine("}");

		if (!string.IsNullOrWhiteSpace(rootNs)) {
			context.AddSource("Problems.g.cs", sw.ToString());
		}
	}
}
