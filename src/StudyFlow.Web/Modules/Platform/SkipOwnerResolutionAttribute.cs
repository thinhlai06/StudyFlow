namespace StudyFlow.Web.Modules.Platform;

/// <summary>
/// Danh dau action hoac controller khong can khong gian an danh (trang loi /loi/*): bo loc OwnerResourceFilter bo qua,
/// khong tao Owners va khong doi cookie (US-02 AC 10).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class SkipOwnerResolutionAttribute : Attribute;
