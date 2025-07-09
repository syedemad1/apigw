namespace ApiGw.SharedKernel.External.AuthServer.Contracts
{
    public class ValidateSessionRequest
    {
        public Guid SessionId {  get; set; }
    }

    public class ValidateSessionResponse
    {
        public ValueObject? Value { get; set; }
        public bool IsSuccess { get; set; }
        public bool IsFailure { get; set; }
        public ErrorObject? Error { get; set; }

        public class ValueObject
        {
            public string? ResCode { get; set; }
            public string? ResDesc { get; set; }
        }

        public class ErrorObject
        {
            public string? Code { get; set; }
            public string? Description { get; set; }
            public int? Type { get; set; }
            public Dictionary<string, string>? Arguments { get; set; }
        }
    }   
}
