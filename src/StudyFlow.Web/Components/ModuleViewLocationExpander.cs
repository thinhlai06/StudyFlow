using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Razor;

namespace StudyFlow.Web.Components;

/// <summary>
/// View cua module nam trong <c>Modules/&lt;Ten&gt;/Views/...</c> (khong don vao Views/ chung). Ten module lay tu namespace
/// cua controller: <c>StudyFlow.Web.Modules.&lt;Ten&gt;</c>. View chung (layout, partial) van o <c>Views/Shared</c>.
/// </summary>
public sealed class ModuleViewLocationExpander : IViewLocationExpander
{
    private const string Key = "sf-module";
    private const string Marker = ".Modules.";

    public void PopulateValues(ViewLocationExpanderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var ns = (context.ActionContext.ActionDescriptor as ControllerActionDescriptor)?.ControllerTypeInfo.Namespace;
        context.Values[Key] = ModuleOf(ns) ?? string.Empty;
    }

    public IEnumerable<string> ExpandViewLocations(ViewLocationExpanderContext context, IEnumerable<string> viewLocations)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewLocations);

        if (context.Values.TryGetValue(Key, out var module) && !string.IsNullOrEmpty(module))
        {
            yield return $"/Modules/{module}/Views/{{1}}/{{0}}.cshtml";
            yield return $"/Modules/{module}/Views/{{0}}.cshtml";
        }

        foreach (var location in viewLocations)
        {
            yield return location;
        }
    }

    private static string? ModuleOf(string? controllerNamespace)
    {
        var index = controllerNamespace?.IndexOf(Marker, StringComparison.Ordinal) ?? -1;
        if (index < 0)
        {
            return null;
        }

        var rest = controllerNamespace![(index + Marker.Length)..];
        var dot = rest.IndexOf('.', StringComparison.Ordinal);
        return dot < 0 ? rest : rest[..dot];
    }
}
