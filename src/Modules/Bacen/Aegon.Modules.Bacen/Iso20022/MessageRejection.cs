namespace Aegon.Modules.Bacen.Iso20022;

// The acervo has no domain for RjctgPtyRsn: the texts follow the admi.002 examples of the 5.13.2 package
internal sealed record MessageRejection(string Reason, string? Location, string? Description, string? AdditionalData = null)
{
    public static MessageRejection InvalidXml(string? location, string description) =>
        new("XML inválido", location, description);

    public static MessageRejection UnsupportedVersion(string ns) =>
        new("Versão de mensagem não aceita", null, $"O namespace '{ns}' não está no catálogo de entrada.");

    public static MessageRejection WrongSender(string sender, string ispb) =>
        new("Remetente incorreto", "Fr", $"O remetente {sender} difere do ISPB {ispb} do envio.");

    public static MessageRejection ProcessingError(string endToEndId, string description) =>
        new("Erro no processamento do SPI", null, description, $"EndToEndId={endToEndId}");
}
