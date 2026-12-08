namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>Gia tri co the vang mat: phan biet "khong gui truong" (default) voi "gui null" trong cap nhat mot phan (PATCH).</summary>
public readonly record struct FieldValue<T>(bool IsSet, T? Value);

public static class FieldValue
{
    public static FieldValue<T> Of<T>(T? value) => new(true, value);
}
