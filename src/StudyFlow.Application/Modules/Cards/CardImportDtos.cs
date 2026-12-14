using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Chinh sach xu ly the trung mat truoc khi nhap hang loat (docs/api/schemas/cards.yaml).</summary>
public enum DuplicatePolicy
{
    Skip = 0,
    AddAnyway = 1,
}

/// <summary>Dau vao cho xem truoc va nhap the hang loat.</summary>
public sealed record CardImportInput(
    string? Text,
    ImportSeparator Separator,
    DuplicatePolicy Duplicates = DuplicatePolicy.Skip);

/// <summary>Loi mot dong khi xem truoc nhap the.</summary>
public sealed record ImportLineErrorDto(int Line, string Message);

/// <summary>Ket qua xem truoc nhap the hang loat (ImportPreview).</summary>
public sealed record ImportPreviewDto(
    int ValidCount,
    int DuplicateCount,
    IReadOnlyList<ImportLineErrorDto> Errors);

/// <summary>Ket qua nhap the hang loat (ImportResult).</summary>
public sealed record ImportResultDto(int Added, int Skipped);
