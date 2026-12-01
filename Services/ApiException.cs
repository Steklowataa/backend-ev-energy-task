namespace backend.Services;

public class ApiException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }

    public ApiException(int statusCode, string code, string message) : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }
}

public sealed class UpstreamDataException : ApiException
{
    public UpstreamDataException(string message)
        : base(StatusCodes.Status502BadGateway, ErrorCodes.UpstreamUnavailable, message) { }
}

public static class ErrorCodes
{
    public const string InvalidHours = "invalid_hours";
    public const string StartInPast = "start_in_past";
    public const string ChargerNotFound = "charger_not_found";
    public const string ReservationNotFound = "reservation_not_found";
    public const string SlotTaken = "slot_taken";
    public const string ReservationFinished = "reservation_finished";
    public const string MissingClientId = "missing_client_id";
    public const string UpstreamUnavailable = "upstream_unavailable";
    public const string InvalidRequest = "invalid_request";
    public const string Unexpected = "unexpected_error";
}