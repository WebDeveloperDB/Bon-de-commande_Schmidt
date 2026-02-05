namespace BonDeCommande.Shared.Models;

/// <summary>
/// Classe standardisée pour gérer les erreurs API
/// </summary>
public class ApiErrorResponse
{
    /// <summary>
    /// Code d'erreur HTTP (400, 404, 500, etc.)
    /// </summary>
    public int StatusCode { get; set; }

    /// <summary>
    /// Message d'erreur principal (compréhensible par l'utilisateur)
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Détails techniques de l'erreur (pour le debug)
    /// </summary>
    public string? Details { get; set; }

    /// <summary>
    /// Type d'erreur (Validation, NotFound, Forbidden, ServerError, etc.)
    /// </summary>
    public string ErrorType { get; set; } = "Error";

    /// <summary>
    /// Timestamp de l'erreur
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Champ concerné par l'erreur (utile pour les erreurs de validation)
    /// </summary>
    public string? Field { get; set; }
}

/// <summary>
/// Résultat standardisé d'une opération API
/// </summary>
/// <typeparam name="T">Type de données retournées en cas de succès</typeparam>
public class ApiResult<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string Message { get; set; } = string.Empty;
    public ApiErrorResponse? Error { get; set; }

    public static ApiResult<T> Ok(T data, string message = "")
    {
        return new ApiResult<T>
        {
            Success = true,
            Data = data,
            Message = message
        };
    }

    public static ApiResult<T> Fail(string message, int statusCode = 500, string? details = null, string errorType = "Error")
    {
        return new ApiResult<T>
        {
            Success = false,
            Message = message,
            Error = new ApiErrorResponse
            {
                StatusCode = statusCode,
                Message = message,
                Details = details,
                ErrorType = errorType
            }
        };
    }
}
