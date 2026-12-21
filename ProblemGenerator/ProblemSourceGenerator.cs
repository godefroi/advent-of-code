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
		CharSpan,
	}

	private record struct LocationModel(string Path, TextSpan NodeSpan, LinePositionSpan LineSpan)
	{
		public Location CreateLocation() => Location.Create(Path, NodeSpan, LineSpan);
	}
	private record struct DiagnosticModel(LocationModel Location, DiagnosticDescriptor ErrorDesc, EquatableArray<string> ErrorParams);
	private record struct ExecuteModel(string ContainingType, InputType InputType, string? BenchmarksType, int Year, int Day, string Path);
	private record struct ItemData(LocationModel Location, ExecuteModel? ExecuteModel, EquatableArray<DiagnosticModel> Diagnostics);

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		// get our values (one from the Execute methods, one from build properties)
		var executeMethodProvider = context.SyntaxProvider.CreateSyntaxProvider(IsExecuteMethod, TransformExecuteMethod);
		var rootNsProvider = context.AnalyzerConfigOptionsProvider.Select((p, ct) => p.GlobalOptions.TryGetValue("build_property.RootNamespace", out var ns) ? ns : null);

		// get only the valid items (we're going to output these)
		var validItems = executeMethodProvider.Where(item => item.ExecuteModel != null);

		// report any per-item diagnostics
		context.RegisterSourceOutput(executeMethodProvider.SelectMany((item, ct) => item.Diagnostics), ReportItemDiagnostic);

		// check the valid items for duplicates and report them (or whatever other diagnostics we'd get from the whole group together)
		context.RegisterSourceOutput(validItems.Collect(), ReportGroupedDiagnostics);

		var itemsToWrite = validItems
			.Select((item, ct) => item.ExecuteModel!.Value)
			.Collect()
			.Combine(rootNsProvider);

		context.RegisterSourceOutput(itemsToWrite, WriteOutput);

		// TODO: add a separate pipeline to produce a diagnostic if a Problems class already exists?
	}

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
		var nodeLocation = new LocationModel(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span);
		var input = InputType.Invalid;
		var day = 0;
		var year = 0;

		// grab the symbol
		if (symbol == null) {
			return new(nodeLocation, null, new EquatableArray<DiagnosticModel>(new[] { new DiagnosticModel(nodeLocation, _cannotFindSymbol, EquatableArray<string>.Empty) }));
		}

		var diagnostics = new List<DiagnosticModel>();

		// must be static
		if (!symbol.IsStatic) {
			diagnostics.Add(new(nodeLocation, _mustBeStatic, EquatableArray<string>.Empty));
		}

		// method must be public
		if (symbol.DeclaredAccessibility != Accessibility.Public) {
			diagnostics.Add(new(nodeLocation, _mustBePublic, EquatableArray<string>.Empty));
		}

		// method cannot be generic
		if (symbol.IsGenericMethod) {
			diagnostics.Add(new(nodeLocation, _cannotBeGeneric, EquatableArray<string>.Empty));
		}

		// class must be public
		if (symbol.ContainingType.DeclaredAccessibility != Accessibility.Public) {
			diagnostics.Add(new(nodeLocation, _mustBeInPublicClass, EquatableArray<string>.Empty));
		}

		// check the parameter count
		if (symbol.Parameters.Length != 1) {
			diagnostics.Add(new(nodeLocation, _wrongParameterCount, EquatableArray<string>.Empty));
		} else {
			// check the refkind of the input parameter
			if (symbol.Parameters[0].RefKind != RefKind.None) {
				diagnostics.Add(new(nodeLocation, _wrongParameterType, EquatableArray<string>.Empty));
			} else {
				var spanType = context.SemanticModel.Compilation.GetTypeByMetadataName("System.Span`1");

				// check the input type
				input = symbol.Parameters[0].Type switch {
					{ SpecialType: SpecialType.System_String } => InputType.SingleString,
					IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_String } => InputType.StringArray,
					IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_Char } => InputType.CharArray,
					INamedTypeSymbol { IsGenericType: true } named
						when SymbolEqualityComparer.Default.Equals(named.ConstructedFrom, spanType)
						&& named.TypeArguments[0].SpecialType == SpecialType.System_Char => InputType.CharSpan,
					_ => InputType.Invalid,
				};

				if (input == InputType.Invalid) {
					diagnostics.Add(new(nodeLocation, _wrongParameterType, EquatableArray<string>.Empty));
				}
			}
		}

		// can't return void or a ref-like return (i.e. ref struct)
		if (symbol.ReturnsVoid || symbol.ReturnType.IsRefLikeType || symbol.ReturnsByRef || symbol.ReturnsByRefReadonly) {
			diagnostics.Add(new(nodeLocation, _wrongReturnType, EquatableArray<string>.Empty));
		}

		var taskType       = context.SemanticModel.Compilation.GetTypeByMetadataName("System.Threading.Tasks.Task");
		var taskTType      = context.SemanticModel.Compilation.GetTypeByMetadataName("System.Threading.Tasks.Task`1");
		var valueTaskType  = context.SemanticModel.Compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask");
		var valueTaskTType = context.SemanticModel.Compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask`1");

		// can't return Task (or we'd need to handle it specially in Main())
		if (SymbolEqualityComparer.Default.Equals(symbol.ReturnType, taskType)) {
			// It is a System.Threading.Tasks.Task
			diagnostics.Add(new(nodeLocation, _wrongReturnType, EquatableArray<string>.Empty));
		} else if (SymbolEqualityComparer.Default.Equals(symbol.ReturnType, valueTaskType)) {
			diagnostics.Add(new(nodeLocation, _wrongReturnType, EquatableArray<string>.Empty));
		} else if (symbol.ReturnType is INamedTypeSymbol namedType && namedType.IsGenericType) {
			if (SymbolEqualityComparer.Default.Equals(namedType.ConstructedFrom, taskTType)) {
				// It is a System.Threading.Tasks.Task<T>
				diagnostics.Add(new(nodeLocation, _wrongReturnType, EquatableArray<string>.Empty));
			} else if (SymbolEqualityComparer.Default.Equals(namedType.ConstructedFrom, valueTaskTType)) {
				diagnostics.Add(new(nodeLocation, _wrongReturnType, EquatableArray<string>.Empty));
			}
		}

		// the problem class will be AdventOfCode.YearNNNN.DayNN.Problem
		// so the day comes from symbol.ContainingNamespace.Name
		// the year comes from symbol.ContainingNamespace.ContainingNamespace.Name
		if (symbol.ContainingNamespace?.ContainingNamespace == null) {
			diagnostics.Add(new(nodeLocation, _wrongNamespaceFormat, EquatableArray<string>.Empty));
		} else {
			var dayNs = symbol.ContainingNamespace.Name;
			var yearNs = symbol.ContainingNamespace.ContainingNamespace.Name;

			if (!dayNs.StartsWith("Day", StringComparison.OrdinalIgnoreCase) || !int.TryParse(dayNs.Substring(3), NumberStyles.Integer, CultureInfo.InvariantCulture, out day)) {
				diagnostics.Add(new(nodeLocation, _wrongNamespaceFormat, EquatableArray<string>.Empty));
			} else if (!yearNs.StartsWith("Year", StringComparison.OrdinalIgnoreCase) || !int.TryParse(yearNs.Substring(4), NumberStyles.Integer, CultureInfo.InvariantCulture, out year)) {
				diagnostics.Add(new(nodeLocation, _wrongNamespaceFormat, EquatableArray<string>.Empty));
			}
		}

		if (diagnostics.Count > 0) {
			return new(nodeLocation, null, new(diagnostics.ToArray()));
		}

		var benchmarks = symbol.ContainingType.GetTypeMembers().FirstOrDefault(s => s.Name.EndsWith("Benchmarks", StringComparison.OrdinalIgnoreCase));

		var model = new ExecuteModel(
			ContainingType: symbol.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
			InputType: input,
			BenchmarksType: benchmarks != null ? benchmarks.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) : null,
			Year: year,
			Day: day,
			Path: Path.GetDirectoryName(location.SourceTree!.FilePath)
		);

		return new(nodeLocation, model, EquatableArray<DiagnosticModel>.Empty);
	}

	private void ReportItemDiagnostic(SourceProductionContext context, DiagnosticModel item)
	{
		context.ReportDiagnostic(Diagnostic.Create(item.ErrorDesc, item.Location.CreateLocation(), item.ErrorParams.Cast<object>().ToArray()));
	}

	private void ReportGroupedDiagnostics(SourceProductionContext context, ImmutableArray<ItemData> items)
	{
		var duplicates = items
			.GroupBy(i => (i.ExecuteModel!.Value.Year, i.ExecuteModel!.Value.Day))
			.Where(g => g.Count() > 1);

		foreach (var group in duplicates) {
			var locations = group.Select(item => item.Location.CreateLocation()).ToList();
			context.ReportDiagnostic(Diagnostic.Create(_duplicateExecuteMethod, locations.First(), locations.Skip(1), group.Key.Year, group.Key.Day));
		}
	}

	private void WriteOutput(SourceProductionContext context, (ImmutableArray<ExecuteModel> Items, string? RootNamespace) value)
	{
		if (string.IsNullOrWhiteSpace(value.RootNamespace)) {
			context.ReportDiagnostic(Diagnostic.Create(_noRootNamespace, Location.None));
			return;
		}

		using var sw = new StringWriter();

		sw.WriteLine("// <auto-generated/>");
		sw.WriteLine();
		sw.WriteLine("#nullable enable");
		sw.WriteLine();
		sw.WriteLine($"namespace {value.RootNamespace};");
		sw.WriteLine();
		sw.WriteLine("public static class Problems");
		sw.WriteLine("{");
		sw.WriteLine("\tpublic static global::System.Collections.Generic.IReadOnlyDictionary<int, global::AdventOfCode.ProblemMetadata> All { get; } = new global::System.Collections.Generic.Dictionary<int, global::AdventOfCode.ProblemMetadata> {");

		foreach (var m in value.Items.OrderBy(i => i.Year).ThenBy(i => i.Day)) {
			var main = m.InputType switch {
				InputType.SingleString => $"static input => {m.ContainingType}.Execute(input.String)",
				InputType.StringArray => $"static input => {m.ContainingType}.Execute(input.Strings)",
				InputType.CharArray => $"static input => {m.ContainingType}.Execute(input.Chars)",
				InputType.CharSpan => $"static input => {m.ContainingType}.Execute(input.Chars)",
				_ => throw new Exception("Unreachable input type"),
			};

			sw.WriteLine($"\t\t{{");
			sw.WriteLine($"\t\t\t{m.Day.ToString(CultureInfo.InvariantCulture)}, global::AdventOfCode.ProblemMetadata.Create(");
			sw.WriteLine($"\t\t\t\tyear        : {m.Year.ToString(CultureInfo.InvariantCulture)},");
			sw.WriteLine($"\t\t\t\tday         : {m.Day.ToString(CultureInfo.InvariantCulture)},");
			sw.WriteLine($"\t\t\t\tpath        : {SymbolDisplay.FormatLiteral(m.Path, true)},");
			sw.WriteLine($"\t\t\t\tproblemType : typeof({m.ContainingType}),");
			sw.WriteLine($"\t\t\t\tbenchmarks  : {(m.BenchmarksType == null ? "null" : $"typeof({m.BenchmarksType})")},");
			sw.WriteLine($"\t\t\t\tmain        : {main}");
			sw.WriteLine($"\t\t\t)");
			sw.WriteLine($"\t\t}},");
		}

		sw.WriteLine("\t};");
		sw.WriteLine("}");

		context.AddSource("Problems.g.cs", sw.ToString());
	}
}
