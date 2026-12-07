namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>
/// Mot muc o menu ben trai. Moi module dang ky muc cua minh trong AddXxxModule() bang
/// <c>services.AddSingleton(new NavItem(...))</c>; layout chung doc het va sap theo <see cref="Order"/>.
/// Module khong sua layout chung.
/// </summary>
/// <param name="Key">Ma on dinh, duy nhat (vi du "calendar").</param>
/// <param name="Label">Chu hien thi, tieng Viet.</param>
/// <param name="Icon">Ten Bootstrap Icons khong co tien to bi- (vi du "calendar3"); xem docs/ux/icon-guidelines.md.</param>
/// <param name="Path">Duong dan bat dau bang "/".</param>
/// <param name="Order">Thu tu hien thi, nho truoc.</param>
public sealed record NavItem(string Key, string Label, string Icon, string Path, int Order);
