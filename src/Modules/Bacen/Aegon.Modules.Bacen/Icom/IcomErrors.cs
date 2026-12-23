using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Icom;

// Only "forbidden" and "charset" come from the manual; the other types are the simulator's
internal static class IcomErrors
{
    public static Error LengthRequired => Error.Validation(
        "length-required", "Content-Length ou Transfer-Encoding chunked obrigatório.");

    public static Error PayloadTooLarge => Error.Validation(
        "payload-too-large", "Conteúdo muito extenso.");

    public static Error UnsupportedMediaType => Error.Validation(
        "unsupported-media-type", "Content-Type ou Content-Encoding inválido.");

    public static Error Charset => Error.Validation(
        "charset", "Charset XML inválido.");

    public static Error EmptyContent => Error.Validation(
        "empty-content", "Mensagem sem conteúdo.");

    public static Error TooManyMessages => Error.Validation(
        "too-many-messages", "Limite de mensagens por requisição excedido.");

    public static Error BadRequest => Error.Validation(
        "bad-request", "Requisição inválida.");

    public static Error NotAcceptable => Error.Validation(
        "not-acceptable", "Tipo de conteúdo não aceito.");

    public static Error NotFound => Error.NotFound(
        "not-found", "Recurso não encontrado.");

    public static Error Gone => Error.NotFound(
        "gone", "Recurso removido.");

    // 429 per section 2.2.2.10; section 2.1.4 says 503 (divergence in docs/bacen/README.md)
    public static Error TooManyStreams => Error.Conflict(
        "too-many-requests", "Limite de streams simultâneos excedido.");

    // Same type as TooManyStreams: the 429 of the token bucket (section 2.2.1.5)
    public static Error TokensExhausted => Error.Conflict(
        "too-many-requests", "Saldo de tokens esgotado.");

    public static Error MethodNotAllowed => Error.Validation(
        "method-not-allowed", "Método não permitido.");

    // Simulated unavailability: nothing was recorded (section 2.2.1.2)
    public static Error ServiceUnavailable => Error.Failure(
        "service-unavailable", "Serviço indisponível.");

    public static Error InternalServerError => Error.Failure(
        "internal-server-error", "Erro interno.");
}
