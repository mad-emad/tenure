using System.Reflection;
using System.Reflection.Emit;
using Tenure.Api.Common.Errors;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// A module references another module's <c>Domain</c> types only (05-architecture.md API-07,
/// 07-testing.md TEST-25). Signatures and the IL of every method body are both read, so a call
/// inside a method counts as much as a parameter type.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class ModuleBoundaryTests
{
    private const string CommonNamespace = "Tenure.Api.Common.";
    private const string FeaturesNamespace = "Tenure.Api.Features.";

    private const BindingFlags Declared =
        BindingFlags.Public
        | BindingFlags.NonPublic
        | BindingFlags.Instance
        | BindingFlags.Static
        | BindingFlags.DeclaredOnly;

    private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => (OpCode)f.GetValue(null)!)
        .ToDictionary(o => o.Value);

    [Fact]
    [Trait("Req", "API-07")]
    public void No_module_references_another_modules_non_domain_types()
    {
        Assert.Empty(Violations(typeof(ErrorCode).Assembly.GetTypes()));
    }

    [Fact]
    [Trait("Req", "API-07")]
    public void A_reference_to_another_modules_use_case_is_caught()
    {
        Assert.Equal("Setup", ModuleOf(typeof(Tenure.Api.Features.Setup.SetupErrors)));
        Assert.True(IsCrossing("Setup", typeof(Tenure.Api.Features.Identity.IdentityErrors)));
        Assert.False(IsCrossing("Setup", typeof(Tenure.Api.Features.Identity.Domain.Account)));
        Assert.False(IsCrossing("Setup", typeof(ErrorCode)));

        // Probe names IdentityErrors only inside its body, so only the IL walk can see it.
        Assert.NotNull(Probe());
        Assert.Contains(References(typeof(ModuleBoundaryTests)), r =>
            r == typeof(Tenure.Api.Features.Identity.IdentityErrors)
        );
    }

    [Fact]
    [Trait("Req", "API-04")]
    public void Common_cannot_reference_feature_use_cases()
    {
        Assert.True(
            IsCrossing(typeof(ErrorCode), typeof(Tenure.Api.Features.Identity.IdentityErrors))
        );
        Assert.False(
            IsCrossing(typeof(ErrorCode), typeof(Tenure.Api.Features.Identity.Domain.Account))
        );
    }

    private static ErrorCode Probe() => Tenure.Api.Features.Identity.IdentityErrors.LinkInvalid;

    public static IEnumerable<string> Violations(IEnumerable<Type> types) =>
        types
            .Where(type =>
                ModuleOf(type) is not null
                || type.Namespace?.StartsWith(CommonNamespace, StringComparison.Ordinal) == true
            )
            .SelectMany(type =>
                References(type)
                    .Where(r => IsCrossing(type, r))
                    .Select(r => $"{type.FullName} references {r.FullName}")
            )
            .Distinct(StringComparer.Ordinal);

    private static string? ModuleOf(Type type) =>
        type.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) == true
            ? type.Namespace[FeaturesNamespace.Length..].Split('.')[0]
            : null;

    private static bool IsCrossing(Type source, Type referenced)
    {
        // These adapters translate demo policy refusals into the existing public error codes.
        if (
            string.Equals(
                referenced.FullName,
                "Tenure.Api.Features.Demo.DemoErrors",
                StringComparison.Ordinal
            )
            && source.FullName
                is "Tenure.Api.Common.Auth.DemoRestrictions"
                    or "Tenure.Api.Common.Auth.ProblemAuthorizationResultHandler"
        )
        {
            return false;
        }

        return IsCrossing(ModuleOf(source), referenced);
    }

    private static bool IsCrossing(string? module, Type referenced)
    {
        var other = ModuleOf(referenced);
        return other is not null
            && !string.Equals(other, module, StringComparison.Ordinal)
            && !string.Equals(
                referenced.Namespace,
                $"{FeaturesNamespace}{other}.Domain",
                StringComparison.Ordinal
            )
            && referenced.Namespace?.StartsWith(
                $"{FeaturesNamespace}{other}.Domain.",
                StringComparison.Ordinal
            ) != true;
    }

    private static List<Type> References(Type type)
    {
        var found = new List<Type>();
        found.AddRange(Expand(type.BaseType));
        found.AddRange(type.GetInterfaces().SelectMany(Expand));
        found.AddRange(type.CustomAttributes.Select(a => a.AttributeType));
        found.AddRange(type.GetFields(Declared).SelectMany(f => Expand(f.FieldType)));
        found.AddRange(type.GetProperties(Declared).SelectMany(p => Expand(p.PropertyType)));
        foreach (
            var method in type.GetMethods(Declared)
                .Cast<MethodBase>()
                .Concat(type.GetConstructors(Declared))
        )
        {
            found.AddRange(method.GetParameters().SelectMany(p => Expand(p.ParameterType)));
            if (method is MethodInfo info)
            {
                found.AddRange(Expand(info.ReturnType));
            }

            found.AddRange(MethodBodyReferences(method));
        }

        return found;
    }

    private static List<Type> MethodBodyReferences(MethodBase method)
    {
        var body = method.GetMethodBody();
        if (body is null)
        {
            return [];
        }

        var found = new List<Type>();
        found.AddRange(body.LocalVariables.SelectMany(l => Expand(l.LocalType)));
        var il = body.GetILAsByteArray() ?? [];
        var typeArguments = method.DeclaringType is { IsGenericType: true } owner
            ? owner.GetGenericArguments()
            : null;
        var methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;
        var position = 0;
        while (position < il.Length)
        {
            short value = il[position++];
            if (value == 0xFE)
            {
                value = unchecked((short)(0xFE00 | il[position++]));
            }

            var operandType = OpCodesByValue[value].OperandType;
            if (
                operandType
                is OperandType.InlineType
                    or OperandType.InlineMethod
                    or OperandType.InlineField
                    or OperandType.InlineTok
            )
            {
                var token = BitConverter.ToInt32(il, position);
                found.AddRange(Resolve(method.Module, token, typeArguments, methodArguments));
            }

            position += OperandSize(operandType, il, position);
        }

        return found;
    }

    private static IEnumerable<Type> Resolve(
        Module module,
        int token,
        Type[]? typeArguments,
        Type[]? methodArguments
    )
    {
        MemberInfo member;
        try
        {
            member = module.ResolveMember(token, typeArguments, methodArguments)!;
        }
        catch (ArgumentException)
        {
            return [];
        }

        return member switch
        {
            Type type => Expand(type),
            MethodInfo method => Expand(method.DeclaringType)
                .Concat(
                    method.IsGenericMethod ? method.GetGenericArguments().SelectMany(Expand) : []
                )
                .Concat(Expand(method.ReturnType)),
            _ => Expand(member.DeclaringType),
        };
    }

    // A type and the types it is built from: element types and generic arguments.
    private static IEnumerable<Type> Expand(Type? type)
    {
        if (type is null || type.IsGenericParameter)
        {
            yield break;
        }

        if (type.HasElementType)
        {
            foreach (var inner in Expand(type.GetElementType()))
            {
                yield return inner;
            }

            yield break;
        }

        yield return type.IsGenericType ? type.GetGenericTypeDefinition() : type;
        if (type.IsConstructedGenericType)
        {
            foreach (var inner in type.GetGenericArguments().SelectMany(Expand))
            {
                yield return inner;
            }
        }
    }

    private static int OperandSize(OperandType operandType, byte[] il, int position) =>
        operandType switch
        {
            OperandType.InlineNone => 0,
            OperandType.ShortInlineBrTarget
            or OperandType.ShortInlineI
            or OperandType.ShortInlineVar => 1,
            OperandType.InlineVar => 2,
            OperandType.InlineI8 or OperandType.InlineR => 8,
            OperandType.InlineSwitch => 4 + (4 * BitConverter.ToInt32(il, position)),
            _ => 4,
        };
}
