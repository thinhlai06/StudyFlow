namespace StudyFlow.Web.Components;

/// <summary>Trang thai trong dung chung (docs/ux/components.md): icon lon, tieu de, mot dong goi y, tuy chon mot nut.</summary>
public sealed record EmptyStateModel(string Icon, string Title, string Text, string? ActionLabel = null, string? ActionHref = null);
