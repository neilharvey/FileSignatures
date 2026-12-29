using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace FileSignatures.SourceGenerator;

[Generator(LanguageNames.CSharp)]
public sealed class FileFormatRegistryGenerator : IIncrementalGenerator
{
    /// <summary>
    /// Registers generated built-in file formats in <see cref="FileSignatures.FileFormatLocator"/>.
    /// </summary>
    /// <param name="context">The source generation context.</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var declarations = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax,
                static (syntaxContext, _) => syntaxContext.SemanticModel.GetDeclaredSymbol(syntaxContext.Node) as INamedTypeSymbol)
            .Where(static type => type is not null)
            .Select(static (type, _) => type!);

        var compilationAndTypes = context.CompilationProvider.Combine(declarations.Collect());

        context.RegisterSourceOutput(compilationAndTypes, static (productionContext, source) =>
        {
            Generate(productionContext, source.Left, source.Right);
        });
    }

    private static void Generate(
        SourceProductionContext context,
        Compilation compilation,
        IEnumerable<INamedTypeSymbol> declaredTypes)
    {
        var fileFormatType = compilation.GetTypeByMetadataName("FileSignatures.FileFormat");
        if (fileFormatType is null)
        {
            return;
        }

        var formatTypes = declaredTypes
            .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
            .Where(type => IsBuiltInFormat(type, fileFormatType))
            .OrderBy(type => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), StringComparer.Ordinal)
            .ToArray();

        var source = new StringBuilder();
        source.AppendLine("namespace FileSignatures");
        source.AppendLine("{");
        source.AppendLine("    public static partial class FileFormatLocator");
        source.AppendLine("    {");
        source.AppendLine("        private static global::System.Collections.Generic.IEnumerable<global::FileSignatures.FileFormat> GetBuiltInFormats()");
        source.AppendLine("        {");
        source.AppendLine("            return new global::FileSignatures.FileFormat[]");
        source.AppendLine("            {");

        foreach (var type in formatTypes)
        {
            source.Append("                new ")
                .Append(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                .AppendLine("(),");
        }

        source.AppendLine("            };");
        source.AppendLine("        }");
        source.AppendLine("    }");
        source.AppendLine("}");

        context.AddSource("BuiltInFileFormats.g.cs", source.ToString());
    }

    private static bool IsBuiltInFormat(INamedTypeSymbol type, INamedTypeSymbol fileFormatType)
    {
        if (type.IsAbstract || type.TypeKind != TypeKind.Class || HasTypeParameters(type))
        {
            return false;
        }

        if (!type.InstanceConstructors.Any(constructor =>
                constructor.DeclaredAccessibility == Accessibility.Public &&
                constructor.Parameters.Length == 0))
        {
            return false;
        }

        if (!IsAccessibleFromGeneratedCode(type))
        {
            return false;
        }

        for (var baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(baseType, fileFormatType))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasTypeParameters(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.Arity != 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAccessibleFromGeneratedCode(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility is not Accessibility.Public
                and not Accessibility.Internal
                and not Accessibility.ProtectedOrInternal)
            {
                return false;
            }
        }

        return true;
    }
}
