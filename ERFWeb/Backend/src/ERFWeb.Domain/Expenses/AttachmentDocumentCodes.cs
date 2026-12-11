namespace ERFWeb.Domain.Expenses;

/// <summary>
/// Upload document types are master data (<c>attachment_document_types</c>, script 035) stored by code. The Finance
/// rules know only the built-in types, whose code is the <see cref="AttachmentDocumentType"/> name; a type the System
/// Administrator added is a label and counts for no rule.
/// </summary>
public static class AttachmentDocumentCodes
{
    public const string Receipt = nameof(AttachmentDocumentType.Receipt);

    public const int MaxCodeLength = 32;

    /// <summary>The built-in type of a stored code (null is a receipt), or null for an added type.</summary>
    public static AttachmentDocumentType? BuiltIn(string? code) =>
        code is null ? AttachmentDocumentType.Receipt
        : Enum.TryParse<AttachmentDocumentType>(code, ignoreCase: false, out var type) && type.ToString() == code ? type
        : null;

    /// <summary>The built-in types among stored codes, for the document rules; added types are left out.</summary>
    public static IReadOnlyList<AttachmentDocumentType> Counted(IEnumerable<string?> codes) =>
        codes.Select(BuiltIn).OfType<AttachmentDocumentType>().Distinct().ToList();
}
