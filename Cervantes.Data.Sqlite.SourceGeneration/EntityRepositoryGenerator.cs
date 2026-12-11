using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace Cervantes.Data.Sqlite.SourceGeneration
{
    [Generator]
    public class EntityRepositoryGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            //Debugger.Launch();

            var provider = context.SyntaxProvider
                .CreateSyntaxProvider(
                    predicate: static (s, _) => s is ClassDeclarationSyntax classDecl && classDecl.AttributeLists.Count > 0,
                    transform: static (ctx, _) =>
                    {
                        var classDeclaration = ctx.Node as ClassDeclarationSyntax;
                        if (classDeclaration is not null)
                        {
                            // Only return if any attribute contains "EntityRepository" in its name
                            foreach (var attributeList in classDeclaration.AttributeLists)
                            {
                                foreach (var attribute in attributeList.Attributes)
                                {
                                    var name = attribute.Name.ToString();
                                    // .NET Standard 2.0 does not support the 2-argument Contains, so use IndexOf
                                    if (name.IndexOf("EntityRepository", StringComparison.Ordinal) >= 0)
                                    {
                                        return classDeclaration;
                                    }
                                }
                            }
                        }
                        return null;
                    })
                .Where(static x => x is not null);

            var compilation = context.CompilationProvider.Combine(provider.Collect());
            context.RegisterSourceOutput(compilation, AddRepositories);
            context.RegisterSourceOutput(compilation, AddRepositoryRegistrations);
            context.RegisterPostInitializationOutput(i => AddAttributeMarkerRepository(i));
            context.RegisterPostInitializationOutput(i => AddAttributeMarkerDto(i));
        }

        private void AddAttributeMarkerRepository(IncrementalGeneratorPostInitializationContext i)
        {
            var attributeSource = @"namespace Cervantes.Data.Sqlite.Attributes
                {
                [AttributeUsage(AttributeTargets.Class)]
                public class EntityRepositoryAttribute(string context) : System.Attribute
                {
                public string Context { get; } = context;
                }
                }
            ";

            i.AddSource("EntityRepositoryAttribute.g.cs", attributeSource);
        }

        private void AddAttributeMarkerDto(IncrementalGeneratorPostInitializationContext i)
        {
            var attributeSource = @"namespace Cervantes.Mvvm.Attributes
                {
                [AttributeUsage(AttributeTargets.Class)]
                public class EntityDtoAttribute() : System.Attribute
                {
                }
                }
            ";

            i.AddSource("EntityDtoAttribute.g.cs", attributeSource);
        }

        private void AddRepositoryRegistrations(SourceProductionContext context, (Compilation Left, ImmutableArray<ClassDeclarationSyntax?> Right) tuple)
        {
            var (compilation, classes) = tuple;
            var dbContext = string.Empty;
            var entityData = new List<(string ClassName, string BaseNamespace)>();

            foreach (var classDeclaration in classes)
            {
                if (classDeclaration is null)
                    continue;

                var attribute = classDeclaration.AttributeLists
                    .SelectMany(al => al.Attributes)
                    .FirstOrDefault(a => a.Name.ToString().Contains("EntityRepository"));
                if (attribute is null)
                    continue;

                dbContext = attribute.ArgumentList?.Arguments.FirstOrDefault()?.ToString().Trim('"') ?? string.Empty;
                var baseNs = GetNamespace(classDeclaration).Replace(".Entities", "");
                var className = classDeclaration.Identifier.Text;
                entityData.Add((className, baseNs));
            }

            if (entityData.Count == 0 || string.IsNullOrWhiteSpace(dbContext))
                return;

            var commonPrefix = GetCommonNamespacePrefix(entityData.Select(e => e.BaseNamespace));
            if (string.IsNullOrWhiteSpace(commonPrefix))
                return;

            var source = $$"""
using Microsoft.Extensions.DependencyInjection;

namespace {{commonPrefix}}.Support.Extensions
{
    public static partial class RegistrationExtensions
    {
        public static IServiceCollection RegisterRepositories(this IServiceCollection services)
        {
            services.AddSingleton<Cervantes.Data.Sqlite.Interfaces.INrsDbContextFactory<{{commonPrefix}}.Implementations.{{dbContext}}>, {{commonPrefix}}.Implementations.{{dbContext}}Factory>();

""";
            foreach (var (className, baseNs) in entityData)
            {
                source += $"            services.AddScoped<{baseNs}.Interfaces.I{className}Repository, {baseNs}.Implementations.{className}Repository>();\n";
            }

            source += $$"""
            return services;
        }
    }
}
""";

            context.AddSource($"RegistrationExtensions.g.cs", source);
        }

        private static string GetCommonNamespacePrefix(IEnumerable<string> namespaces)
        {
            var parts = namespaces.Select(ns => ns.Split('.')).ToList();
            if (parts.Count == 0)
                return string.Empty;

            var common = parts[0].ToList();
            foreach (var p in parts.Skip(1))
            {
                var count = Math.Min(common.Count, p.Length);
                var newCommon = new List<string>();
                for (int i = 0; i < count; i++)
                {
                    if (common[i] == p[i])
                        newCommon.Add(common[i]);
                    else
                        break;
                }
                common = newCommon;
            }

            return string.Join(".", common);
        }

        private void AddRepositories(SourceProductionContext context, (Compilation Left, ImmutableArray<ClassDeclarationSyntax?> Right) tuple)
        {
            var (compilation, classes) = tuple;

            var entityData = new List<(string ClassName, string BaseNamespace, string DbContext)>();

            foreach (var classDeclaration in classes)
            {
                if (classDeclaration is null)
                    continue;

                var attribute = classDeclaration.AttributeLists
                    .SelectMany(al => al.Attributes)
                    .FirstOrDefault(a => a.Name.ToString().Contains("EntityRepository"));
                if (attribute is null)
                    continue;

                var dbContext = attribute.ArgumentList?.Arguments.FirstOrDefault()?.ToString().Trim('"');
                if (string.IsNullOrEmpty(dbContext))
                    continue;

                var nameSpace = GetNamespace(classDeclaration).Replace(".Entities", "");
                var className = classDeclaration.Identifier.Text;
                entityData.Add((className, nameSpace, dbContext!));
            }

            if (entityData.Count == 0)
                return;

            var contextNamespace = GetCommonNamespacePrefix(entityData.Select(e => e.BaseNamespace));

            foreach (var (className, nameSpace, dbContext) in entityData)
            {
                var repositoryInterfaceCode = GenerateRepositoryInterfaceCode(className, nameSpace);
                context.AddSource($"I{className}Repository.g.cs", repositoryInterfaceCode);

                var repositoryCode = GenerateRepositoryCode(className, nameSpace, dbContext, contextNamespace);
                context.AddSource($"{className}Repository.g.cs", repositoryCode);
            }
        }

        private string GenerateRepositoryCode(string className, string nameSpace, string dbContext, string contextNamespace)
        {
            return $$"""
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using {{nameSpace}}.Entities;
using {{nameSpace}}.Interfaces;
using {{contextNamespace}}.Implementations;
using Cervantes.Data.Sqlite.Implementations;
using Cervantes.Data.Sqlite.Interfaces;

namespace {{nameSpace}}.Implementations
{
    public partial class {{className}}Repository(INrsDbContextFactory<{{dbContext}}> contextFactory, IMemoryCache memoryCache, IDbSettings settings)
        : BaseCacheRepository<{{className}}, {{dbContext}}>(contextFactory, memoryCache, settings), I{{className}}Repository
    {
    }
}
""";
        }

        private string GenerateRepositoryInterfaceCode(string className, string nameSpace)
        {
            return $$"""
using {{nameSpace}}.Entities;
using Cervantes.Data.Sqlite.Interfaces;

namespace {{nameSpace}}.Interfaces
{
    public partial interface I{{className}}Repository : IBaseCacheRepository<{{className}}>
    {
    }
}
""";
        }

        static string GetNamespace(BaseTypeDeclarationSyntax syntax)
        {
            // If we don't have a namespace at all we'll return an empty string
            // This accounts for the "default namespace" case
            string nameSpace = string.Empty;

            // Get the containing syntax node for the type declaration
            // (could be a nested type, for example)
            SyntaxNode? potentialNamespaceParent = syntax.Parent;

            // Keep moving "out" of nested classes etc until we get to a namespace
            // or until we run out of parents
            while (potentialNamespaceParent != null &&
                    potentialNamespaceParent is not NamespaceDeclarationSyntax
                    && potentialNamespaceParent is not FileScopedNamespaceDeclarationSyntax)
            {
                potentialNamespaceParent = potentialNamespaceParent.Parent;
            }

            // Build up the final namespace by looping until we no longer have a namespace declaration
            if (potentialNamespaceParent is BaseNamespaceDeclarationSyntax namespaceParent)
            {
                // We have a namespace. Use that as the type
                nameSpace = namespaceParent.Name.ToString();

                // Keep moving "out" of the namespace declarations until we 
                // run out of nested namespace declarations
                while (true)
                {
                    if (namespaceParent.Parent is not NamespaceDeclarationSyntax parent)
                    {
                        break;
                    }

                    // Add the outer namespace as a prefix to the final namespace
                    nameSpace = $"{namespaceParent.Name}.{nameSpace}";
                    namespaceParent = parent;
                }
            }

            // return the final namespace
            return nameSpace;
        }
    }
}
