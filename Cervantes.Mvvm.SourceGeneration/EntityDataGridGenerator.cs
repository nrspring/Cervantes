using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace Cervantes.Mvvm.SourceGeneration
{
    [Generator]
    public class EntityDataGridGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            // Use a compilation provider to access all types, including referenced assemblies
            context.RegisterSourceOutput(context.CompilationProvider, (spc, compilation) =>
            {
                var entityDtoTypes = GetEntityDtoTypes(compilation);
                foreach (var type in entityDtoTypes)
                {
                    var dtoSource = GenerateDtoSource(type);
                    var dtoName = type.Name + "_DataGrid";
                    spc.AddSource(dtoName + ".g.txt", SourceText.From(dtoSource, Encoding.UTF8));
                }
            });
        }

        private IEnumerable<INamedTypeSymbol> GetEntityDtoTypes(Compilation compilation)
        {
            // Find the EntityDto attribute symbol
            var entityDtoAttr = compilation.GetTypeByMetadataName("Cervantes.Mvvm.Attributes.EntityDtoAttribute");
            if (entityDtoAttr == null)
                yield break;

            // Traverse all namespaces/types in the main assembly and referenced assemblies
            var assemblies = new List<IAssemblySymbol> { compilation.Assembly };
            foreach (var reference in compilation.References)
            {
                if (compilation.GetAssemblyOrModuleSymbol(reference) is IAssemblySymbol symbol)
                    assemblies.Add(symbol);
            }

            foreach (var asm in assemblies)
            {
                foreach (var type in asm.GlobalNamespace.GetNamespaceTypesRecursive())
                {
                    foreach (var attr in type.GetAttributes())
                    {
                        if (SymbolEqualityComparer.Default.Equals(attr.AttributeClass, entityDtoAttr))
                        {
                            yield return type;
                            break;
                        }
                    }
                }
            }
        }

        private string GenerateDtoSource(INamedTypeSymbol type)
        {
            var className = type.Name;
            var sb = new StringBuilder();
            sb.AppendLine($"/*");

            foreach (var member in type.GetMembers().OfType<IPropertySymbol>())
            {
                if (member.DeclaredAccessibility == Accessibility.Public
                    && !member.IsStatic
                    && member.Name != "StandardizedId")
                {
                    string dataType = member.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                    if (dataType.StartsWith("global::"))
                        dataType = dataType.Substring(8);
                    if (dataType == "string")
                        dataType = "string?";

                    sb.AppendLine($"<DataGridTextColumn Header=\"{member.Name}\"  Binding=\"{{Binding {member.Name}}}\"/>");
                }
            }

            sb.AppendLine();
            sb.AppendLine();

            foreach (var member in type.GetMembers().OfType<IPropertySymbol>())
            {
                if (member.DeclaredAccessibility == Accessibility.Public
                    && !member.IsStatic
                    && member.Name != "StandardizedId")
                {
                    string dataType = member.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                    if (dataType.StartsWith("global::"))
                        dataType = dataType.Substring(8);
                    if (dataType == "string")
                        dataType = "string?";

                    sb.AppendLine($"<DataGridTemplateColumn Header=\"Custom\">");
                    sb.AppendLine($"  <DataGridTemplateColumn.CellTemplate>");
                    sb.AppendLine($"    <DataTemplate>");
                    sb.AppendLine($"      <StackPanel Orientation=\"Horizontal\">");
                    sb.AppendLine($"        <TextBlock Text=\"{{Binding {member.Name}}}\" />");
                    sb.AppendLine($"        <Button Content=\"Edit\" Command=\"{{Binding EditCommand}}\" />");
                    sb.AppendLine($"      </StackPanel>");
                    sb.AppendLine($"    </DataTemplate>");
                    sb.AppendLine($"  </DataGridTemplateColumn.CellTemplate>");
                    sb.AppendLine($"</DataGridTemplateColumn>");
                    sb.AppendLine();
                }
            }

            sb.AppendLine("*/");
            return sb.ToString();
        }

        private string LowercaseFirstLetter(string str)
        {
            if (string.IsNullOrEmpty(str) || char.IsLower(str[0]))
                return str;
            return char.ToLowerInvariant(str[0]) + str.Substring(1);
        }
    }
}
