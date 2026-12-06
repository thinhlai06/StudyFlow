using System.Text.RegularExpressions;
using Mono.Cecil;
using Mono.Cecil.Cil;
using NetArchTest.Rules;

namespace StudyFlow.Architecture.Tests;

/// <summary>
/// Luat ranh gioi module. Mot kieu nam trong StudyFlow.&lt;Layer&gt;.Modules.&lt;A&gt;... khong duoc phu thuoc kieu
/// nam trong StudyFlow.&lt;Layer&gt;.Modules.&lt;B&gt;... (B khac A), TRU khi kieu do nam trong namespace ...Modules.B.Ports.
/// Port cong khai (interface + DTO dung chung giua module) phai dat trong namespace con "Ports".
/// </summary>
public sealed partial class ModuleBoundaryRule : ICustomRule
{
    private const string PublicNamespace = "Ports";

    [GeneratedRegex(@"^StudyFlow\.(?<layer>[A-Za-z]+)\.Modules\.(?<module>[A-Za-z0-9]+)(?:\.(?<rest>.+))?$")]
    private static partial Regex ModuleNamespace();

    public bool MeetsRule(TypeDefinition type) => FindViolations(type).Count == 0;

    /// <summary>Tra ve danh sach "Module A -> kieu cua module B" vi pham.</summary>
    public static IReadOnlyList<string> FindViolations(TypeDefinition type)
    {
        ArgumentNullException.ThrowIfNull(type);

        var ownerMatch = ModuleNamespace().Match(RootNamespace(type));
        if (!ownerMatch.Success)
        {
            return [];
        }

        var ownerModule = ownerMatch.Groups["module"].Value;
        var violations = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var dependency in CollectDependencies(type))
        {
            var match = ModuleNamespace().Match(RootNamespace(dependency));
            if (!match.Success)
            {
                continue;
            }

            var dependencyModule = match.Groups["module"].Value;
            if (string.Equals(dependencyModule, ownerModule, StringComparison.Ordinal))
            {
                continue;
            }

            var rest = match.Groups["rest"].Value;
            var isPublicPort = rest == PublicNamespace || rest.StartsWith(PublicNamespace + ".", StringComparison.Ordinal);
            if (!isPublicPort)
            {
                violations.Add($"{type.FullName} ({ownerModule}) -> {dependency.FullName} ({dependencyModule})");
            }
        }

        return [.. violations];
    }

    private static string RootNamespace(TypeReference type)
    {
        var current = type;
        while (current.DeclaringType is not null)
        {
            current = current.DeclaringType;
        }

        return current.Namespace;
    }

    private static HashSet<TypeReference> CollectDependencies(TypeDefinition root)
    {
        var found = new HashSet<TypeReference>(TypeReferenceComparer.Instance);
        Visit(root);
        return found;

        void Visit(TypeDefinition type)
        {
            Add(type.BaseType);
            foreach (var @interface in type.Interfaces)
            {
                Add(@interface.InterfaceType);
            }

            foreach (var field in type.Fields)
            {
                Add(field.FieldType);
            }

            foreach (var property in type.Properties)
            {
                Add(property.PropertyType);
            }

            foreach (var @event in type.Events)
            {
                Add(@event.EventType);
            }

            foreach (var method in type.Methods)
            {
                AddMethodSignature(method);
                if (!method.HasBody)
                {
                    continue;
                }

                foreach (var variable in method.Body.Variables)
                {
                    Add(variable.VariableType);
                }

                foreach (var instruction in method.Body.Instructions)
                {
                    switch (instruction.Operand)
                    {
                        case TypeReference typeReference:
                            Add(typeReference);
                            break;
                        case MethodReference methodReference:
                            Add(methodReference.DeclaringType);
                            AddMethodSignature(methodReference);
                            break;
                        case FieldReference fieldReference:
                            Add(fieldReference.DeclaringType);
                            Add(fieldReference.FieldType);
                            break;
                    }
                }
            }

            foreach (var nested in type.NestedTypes)
            {
                Visit(nested);
            }
        }

        void AddMethodSignature(MethodReference method)
        {
            Add(method.ReturnType);
            foreach (var parameter in method.Parameters)
            {
                Add(parameter.ParameterType);
            }
        }

        void Add(TypeReference? type)
        {
            if (type is null)
            {
                return;
            }

            if (type is GenericInstanceType generic)
            {
                foreach (var argument in generic.GenericArguments)
                {
                    Add(argument);
                }
            }

            if (type is TypeSpecification specification)
            {
                Add(specification.ElementType);
                return;
            }

            found.Add(type);
        }
    }

    private sealed class TypeReferenceComparer : IEqualityComparer<TypeReference>
    {
        public static readonly TypeReferenceComparer Instance = new();

        public bool Equals(TypeReference? x, TypeReference? y) => string.Equals(x?.FullName, y?.FullName, StringComparison.Ordinal);

        public int GetHashCode(TypeReference obj) => StringComparer.Ordinal.GetHashCode(obj.FullName);
    }
}
