using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cervantes.Mvvm.SourceGeneration
{
    public static class SymbolExtensions
    {
        public static IEnumerable<INamedTypeSymbol> GetNamespaceTypesRecursive(this INamespaceSymbol ns)
        {
            foreach (var member in ns.GetTypeMembers())
                yield return member;
            foreach (var nested in ns.GetNamespaceMembers())
            {
                foreach (var t in nested.GetNamespaceTypesRecursive())
                    yield return t;
            }
        }
    }
}
