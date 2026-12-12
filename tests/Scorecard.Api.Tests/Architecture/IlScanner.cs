using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Scorecard.Api.Tests.Architecture;

/// <summary>A method call found in IL: who calls (type and namespace) and what is called.</summary>
internal sealed record CallSite(string CallerNamespace, string CallerType, string CallerMethod, string CalleeType, string CalleeMethod)
{
    public override string ToString() => $"{CallerType}.{CallerMethod} -> {CalleeType}.{CalleeMethod}";
}

/// <summary>
/// Scans compiled IL for method calls (FD-3, FD-4, FD-5). Works on call level, not type level:
/// a dependency check cannot tell IgnoreQueryFilters() from any other EF Core call.
/// Compiler-generated nested types (async state machines, lambdas) are attributed to the type that declares them;
/// the namespace is always the outermost type's (nested types have none of their own in IL).
/// </summary>
internal static class IlScanner
{
    public static IReadOnlyList<CallSite> Calls(string assemblyPath)
    {
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(assemblyPath)!);
        using var assembly = AssemblyDefinition.ReadAssembly(assemblyPath, new ReaderParameters { AssemblyResolver = resolver });

        var calls = new List<CallSite>();
        foreach (var type in assembly.MainModule.GetTypes())
        {
            var owner = UserDeclared(type);
            var ns = Outermost(type).Namespace;
            foreach (var method in type.Methods.Where(m => m.HasBody))
            {
                foreach (var instruction in method.Body.Instructions)
                {
                    if (instruction.OpCode.FlowControl == FlowControl.Call && instruction.Operand is MethodReference callee)
                    {
                        calls.Add(new CallSite(ns, owner.FullName.Replace('/', '+'), method.Name, callee.DeclaringType.FullName, callee.Name));
                    }
                }
            }
        }

        return calls;
    }

    private static TypeDefinition UserDeclared(TypeDefinition type)
    {
        while (type.DeclaringType is not null && type.Name.StartsWith('<'))
        {
            type = type.DeclaringType;
        }

        return type;
    }

    private static TypeDefinition Outermost(TypeDefinition type)
    {
        while (type.DeclaringType is not null)
        {
            type = type.DeclaringType;
        }

        return type;
    }
}
